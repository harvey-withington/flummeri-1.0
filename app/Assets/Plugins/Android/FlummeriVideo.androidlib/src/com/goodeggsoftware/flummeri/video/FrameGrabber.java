package com.goodeggsoftware.flummeri.video;

import android.graphics.ImageFormat;
import android.media.Image;
import android.media.MediaCodec;
import android.media.MediaCodecInfo;
import android.media.MediaFormat;
import android.net.Uri;
import android.util.Log;

import androidx.media3.datasource.DefaultHttpDataSource;
import androidx.media3.extractor.DefaultExtractorsFactory;
import androidx.media3.inspector.MediaExtractorCompat;

import java.nio.ByteBuffer;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * Reads a few small frames of a film from the server on a background thread,
 * for tuning its picture: the player's own frames go straight to the
 * compositor, where the app can't see them. Media3's extractors find the
 * frames (Android's MediaExtractor couldn't seek in MKV over HTTP: it read
 * from the start), MediaCodec decodes them into memory, and the luma plane
 * is sampled directly (8- or 10-bit, limited range): Android's
 * MediaMetadataRetriever returned all-black frames for 10-bit films on the
 * Quest (December 2026). Each frame comes out as grey packed ARGB,
 * level = the pixel's luma, so the measuring stays in Core. Unity polls
 * {@link #status()} and takes {@link #pixels()} once done.
 */
public final class FrameGrabber {
    public static final int STATUS_RUNNING = 0;
    public static final int STATUS_DONE = 1;
    public static final int STATUS_FAILED = 2;

    private static final String TAG = "FlummeriVideo";
    private static final long TIMEOUT_US = 10_000;
    // Give up on a frame after this long (a key frame plus what follows it, at 4K).
    private static final long FRAME_DEADLINE_MS = 8_000;

    private volatile int status = STATUS_RUNNING;
    private volatile int frames;
    private volatile int[] pixels = new int[0];
    private volatile String error = "";
    private volatile boolean cancelled;

    /**
     * headers: alternating names and values. exact: the frame at each time
     * (decodes on from the key frame before it), rather than that key frame.
     * maxSide: frames are sampled on a grid this many points across the longer side.
     */
    public FrameGrabber(String url, String[] headers, long[] timesMs, boolean exact, int maxSide) {
        Map<String, String> properties = new HashMap<>();
        for (int i = 0; i + 1 < headers.length; i += 2) {
            properties.put(headers[i], headers[i + 1]);
        }
        Thread thread = new Thread(() -> run(url, properties, timesMs, exact, maxSide), "FlummeriFrames");
        thread.setPriority(Thread.MIN_PRIORITY);
        thread.start();
    }

    private void run(String url, Map<String, String> headers, long[] timesMs, boolean exact, int maxSide) {
        DefaultHttpDataSource.Factory http = new DefaultHttpDataSource.Factory()
                .setDefaultRequestProperties(headers)
                .setAllowCrossProtocolRedirects(false)
                .setConnectTimeoutMs(15_000)
                .setReadTimeoutMs(20_000);
        MediaExtractorCompat extractor = new MediaExtractorCompat(new DefaultExtractorsFactory(), http);
        MediaCodec codec = null;
        try {
            extractor.setDataSource(Uri.parse(url), 0);
            int track = videoTrack(extractor);
            MediaFormat format = extractor.getTrackFormat(track);
            extractor.selectTrack(track);
            codec = startDecoder(format);

            List<int[]> grabbed = new ArrayList<>();
            int total = 0;
            for (long timeMs : timesMs) {
                if (cancelled) {
                    return;
                }
                int[] frame = decodeAt(extractor, codec, timeMs * 1000, exact, maxSide);
                if (frame == null) {
                    Log.w(TAG, "No frame at " + timeMs + " ms");
                    continue;
                }
                grabbed.add(frame);
                total += frame.length;
                frames = grabbed.size();
            }
            if (grabbed.isEmpty()) {
                throw new IllegalStateException("no frames could be decoded");
            }
            int[] all = new int[total];
            int at = 0;
            for (int[] frame : grabbed) {
                System.arraycopy(frame, 0, all, at, frame.length);
                at += frame.length;
            }
            pixels = all;
            status = STATUS_DONE;
        } catch (Exception e) {
            Log.w(TAG, "Reading frames failed", e);
            error = e.getMessage() == null ? e.getClass().getSimpleName() : e.getMessage();
            status = STATUS_FAILED;
        } finally {
            if (codec != null) {
                try {
                    codec.stop();
                } catch (Exception ignored) {
                    // Never started, or already failed.
                }
                codec.release();
            }
            extractor.release();
        }
    }

    private static int videoTrack(MediaExtractorCompat extractor) {
        for (int i = 0; i < extractor.getTrackCount(); i++) {
            String mime = extractor.getTrackFormat(i).getString(MediaFormat.KEY_MIME);
            if (mime != null && mime.startsWith("video/")) {
                return i;
            }
        }
        throw new IllegalStateException("no video track");
    }

    // Decodes into memory as flexible YUV; a decoder that won't is tried with its own choice of layout.
    private static MediaCodec startDecoder(MediaFormat format) throws Exception {
        MediaCodec codec = MediaCodec.createDecoderByType(format.getString(MediaFormat.KEY_MIME));
        try {
            format.setInteger(MediaFormat.KEY_COLOR_FORMAT, MediaCodecInfo.CodecCapabilities.COLOR_FormatYUV420Flexible);
            codec.configure(format, null, null, 0);
        } catch (Exception flexibleRefused) {
            codec.reset();
            format.removeKey(MediaFormat.KEY_COLOR_FORMAT);
            codec.configure(format, null, null, 0);
        }
        codec.start();
        return codec;
    }

    private int[] decodeAt(MediaExtractorCompat extractor, MediaCodec codec, long timeUs, boolean exact, int maxSide) {
        extractor.seekTo(timeUs, MediaExtractorCompat.SEEK_TO_PREVIOUS_SYNC);
        codec.flush();
        MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
        boolean inputDone = false;
        long deadline = System.currentTimeMillis() + FRAME_DEADLINE_MS;
        while (!cancelled && System.currentTimeMillis() < deadline) {
            if (!inputDone) {
                int input = codec.dequeueInputBuffer(TIMEOUT_US);
                if (input >= 0) {
                    ByteBuffer buffer = codec.getInputBuffer(input);
                    int size = buffer == null ? -1 : extractor.readSampleData(buffer, 0);
                    if (size < 0) {
                        codec.queueInputBuffer(input, 0, 0, 0, MediaCodec.BUFFER_FLAG_END_OF_STREAM);
                        inputDone = true;
                    } else {
                        codec.queueInputBuffer(input, 0, size, extractor.getSampleTime(), 0);
                        extractor.advance();
                    }
                }
            }

            int output = codec.dequeueOutputBuffer(info, TIMEOUT_US);
            if (output < 0) {
                continue;
            }
            boolean last = (info.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0;
            boolean wanted = !exact || info.presentationTimeUs >= timeUs || last;
            int[] frame = null;
            if (wanted && info.size > 0) {
                Image image = codec.getOutputImage(output);
                if (image != null) {
                    frame = sampleLuma(image, maxSide);
                    Log.i(TAG, "Frame at " + (info.presentationTimeUs / 1000) + " ms (asked " + (timeUs / 1000) + "): "
                            + image.getWidth() + "x" + image.getHeight() + " format " + image.getFormat()
                            + ", mean level " + meanLevel(frame));
                    image.close();
                }
            }
            codec.releaseOutputBuffer(output, false);
            if (frame != null || last) {
                return frame;
            }
        }
        return null;
    }

    // Luma on a grid, as grey ARGB at 8 bits: limited range (16-235, or 64-940 at 10 bits) stretched to 0-255.
    private static int[] sampleLuma(Image image, int maxSide) {
        Image.Plane plane = image.getPlanes()[0];
        ByteBuffer buffer = plane.getBuffer();
        int rowStride = plane.getRowStride();
        int pixelStride = plane.getPixelStride();
        boolean wide = image.getFormat() == ImageFormat.YCBCR_P010 || pixelStride >= 2;
        int width = image.getWidth();
        int height = image.getHeight();
        float scale = (float) maxSide / Math.max(width, height);
        int across = Math.max(1, Math.round(width * scale));
        int down = Math.max(1, Math.round(height * scale));
        int[] grey = new int[across * down];
        for (int y = 0; y < down; y++) {
            int row = (int) ((y + 0.5f) * height / down) * rowStride;
            for (int x = 0; x < across; x++) {
                int at = row + (int) ((x + 0.5f) * width / across) * pixelStride;
                float level;
                if (wide) {
                    // P010: ten significant bits at the top of a little-endian 16-bit sample.
                    int sample = ((buffer.get(at) & 0xFF) | ((buffer.get(at + 1) & 0xFF) << 8)) >> 6;
                    level = (sample - 64) / 876f;
                } else {
                    level = ((buffer.get(at) & 0xFF) - 16) / 219f;
                }
                int value = Math.round(Math.max(0f, Math.min(1f, level)) * 255f);
                grey[y * across + x] = 0xFF000000 | (value << 16) | (value << 8) | value;
            }
        }
        return grey;
    }

    // The average 8-bit level, to tell a real frame from a blank one in the log.
    private static long meanLevel(int[] pixels) {
        long sum = 0;
        for (int pixel : pixels) {
            sum += pixel & 0xFF;
        }
        return pixels.length == 0 ? 0 : sum / pixels.length;
    }

    public int status() {
        return status;
    }

    /** Frames read so far. */
    public int frames() {
        return frames;
    }

    public int[] pixels() {
        return pixels;
    }

    public String error() {
        return error;
    }

    /** Stops after the frame being read; the result is never delivered. */
    public void cancel() {
        cancelled = true;
    }
}
