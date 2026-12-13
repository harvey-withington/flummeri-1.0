package com.goodeggsoftware.flummeri.video;

import android.content.Context;
import android.media.MediaCodecInfo;
import android.media.MediaCodecList;
import android.net.Uri;
import android.os.Handler;
import android.os.Looper;
import android.util.Log;
import android.view.Surface;

import androidx.media3.common.C;
import androidx.media3.common.Format;
import androidx.media3.common.MediaItem;
import androidx.media3.common.PlaybackException;
import androidx.media3.common.Player;
import androidx.media3.common.TrackSelectionOverride;
import androidx.media3.common.Tracks;
import androidx.media3.common.VideoSize;
import androidx.media3.common.util.Size;
import androidx.media3.datasource.DefaultHttpDataSource;
import androidx.media3.exoplayer.DefaultLoadControl;
import androidx.media3.exoplayer.DecoderReuseEvaluation;
import androidx.media3.exoplayer.ExoPlayer;
import androidx.media3.exoplayer.Renderer;
import androidx.media3.exoplayer.analytics.AnalyticsListener;
import androidx.media3.exoplayer.source.DefaultMediaSourceFactory;
import androidx.media3.exoplayer.util.EventLogger;

import java.util.ArrayList;
import java.util.TreeSet;
import java.util.Collections;
import java.util.HashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;

/**
 * Media3 ExoPlayer for FLUMMERI, called from Unity's thread through JNI.
 * Every player call runs on the main looper; Unity reads the latest state
 * from volatile fields with {@link #state()}, so polling never blocks.
 * The picture goes to whatever Surface Unity hands over: an OpenXR
 * compositor surface, so frames never pass through the app's renderer.
 */
public final class FlummeriVideoPlayer {
    public static final int STATUS_IDLE = 0;
    public static final int STATUS_BUFFERING = 1;
    public static final int STATUS_READY = 2;
    public static final int STATUS_ENDED = 3;
    public static final int STATUS_FAILED = 4;

    private static final long TICK_MS = 100;
    private static final String TAG = "FlummeriVideo";

    private final Handler main = new Handler(Looper.getMainLooper());
    private final Context context;
    private ExoPlayer player;
    private FlummeriRenderersFactory renderers;
    private Size toneMappedSize; // the surface's size, while HDR is tone-mapped on the GPU
    private boolean released;

    private volatile int status = STATUS_IDLE;
    private volatile boolean playing;
    private volatile long positionMs;
    private volatile long durationMs;
    private volatile long bufferedMs;
    private volatile int tracksVersion;
    private volatile String error = "";
    private volatile String[] audioTracks = new String[0];
    private final Map<String, TrackSelectionOverride> audioChoices = new HashMap<>();
    private volatile String videoDecoder = "";
    private volatile String videoFormat = "";
    private volatile String audioDecoder = "";
    private volatile String audioFormat = "";
    private volatile long droppedFrameCount;

    private final Runnable tick = new Runnable() {
        @Override
        public void run() {
            if (player == null) {
                return;
            }
            positionMs = player.getCurrentPosition();
            bufferedMs = player.getBufferedPosition();
            long duration = player.getDuration();
            durationMs = duration == C.TIME_UNSET ? 0 : duration;
            main.postDelayed(this, TICK_MS);
        }
    };

    /** The video MIME types this device has decoders for (video/avc, video/hevc...). */
    public static String[] decodableVideoTypes() {
        return decodableTypes("video/");
    }

    /** The audio MIME types the headset has decoders for (DTS and TrueHD aren't among them on a Quest 3). */
    public static String[] decodableAudioTypes() {
        return decodableTypes("audio/");
    }

    private static String[] decodableTypes(String kind) {
        TreeSet<String> types = new TreeSet<>();
        for (MediaCodecInfo codec : new MediaCodecList(MediaCodecList.ALL_CODECS).getCodecInfos()) {
            if (codec.isEncoder()) {
                continue;
            }
            for (String type : codec.getSupportedTypes()) {
                if (type.startsWith(kind)) {
                    types.add(type.toLowerCase(Locale.ROOT));
                }
            }
        }
        return types.toArray(new String[0]);
    }

    public FlummeriVideoPlayer(Context context) {
        this.context = context.getApplicationContext();
        main.post(this::create);
    }

    private void create() {
        DefaultLoadControl loadControl = new DefaultLoadControl.Builder()
                // Big frames (8K VR) need a deep byte budget; time thresholds win over size.
                .setBufferDurationsMs(8_000, 20_000, 1_500, 3_000)
                .setTargetBufferBytes(160 * 1024 * 1024)
                .setPrioritizeTimeOverSizeThresholds(true)
                .build();
        renderers = new FlummeriRenderersFactory(context);
        renderers.setEnableDecoderFallback(true);
        player = new ExoPlayer.Builder(context, renderers)
                .setLoadControl(loadControl)
                .setSeekParameters(androidx.media3.exoplayer.SeekParameters.CLOSEST_SYNC)
                .build();
        // Decoder choice, sizes, drops and errors to logcat (tag EventLogger); spike diagnostics.
        player.addAnalyticsListener(new EventLogger());
        player.addAnalyticsListener(new AnalyticsListener() {
            @Override
            public void onVideoDecoderInitialized(AnalyticsListener.EventTime eventTime, String decoderName,
                    long initializedTimestampMs, long initializationDurationMs) {
                videoDecoder = decoderName;
            }

            @Override
            public void onAudioDecoderInitialized(AnalyticsListener.EventTime eventTime, String decoderName,
                    long initializedTimestampMs, long initializationDurationMs) {
                audioDecoder = decoderName;
            }

            @Override
            public void onVideoInputFormatChanged(AnalyticsListener.EventTime eventTime, Format format,
                    DecoderReuseEvaluation decoderReuseEvaluation) {
                videoFormat = describeVideo(format);
            }

            @Override
            public void onAudioInputFormatChanged(AnalyticsListener.EventTime eventTime, Format format,
                    DecoderReuseEvaluation decoderReuseEvaluation) {
                audioFormat = describeAudio(format);
            }

            @Override
            public void onDroppedVideoFrames(AnalyticsListener.EventTime eventTime, int droppedFrames, long elapsedMs) {
                droppedFrameCount += droppedFrames;
            }
        });
        player.addListener(new Player.Listener() {
            @Override
            public void onVideoSizeChanged(VideoSize size) {
                Log.i(TAG, "Decoded video " + size.width + "x" + size.height
                        + " pixel aspect " + size.pixelWidthHeightRatio);
            }

            @Override
            public void onRenderedFirstFrame() {
                Log.i(TAG, "First frame on the surface");
            }

            @Override
            public void onPlaybackStateChanged(int state) {
                switch (state) {
                    case Player.STATE_BUFFERING: status = STATUS_BUFFERING; break;
                    case Player.STATE_READY: status = STATUS_READY; break;
                    case Player.STATE_ENDED: status = STATUS_ENDED; break;
                    default: status = STATUS_IDLE; break;
                }
            }

            @Override
            public void onIsPlayingChanged(boolean isPlaying) {
                playing = isPlaying;
            }

            @Override
            public void onPlayerError(PlaybackException e) {
                error = e.getErrorCodeName() + ": " + e.getMessage();
                status = STATUS_FAILED;
            }

            @Override
            public void onTracksChanged(Tracks tracks) {
                readAudioTracks(tracks);
            }
        });
        main.post(tick);
    }

    /** Where frames go. Pass null to detach before the surface is destroyed. */
    public void setSurface(Surface surface) {
        main.post(() -> {
            if (player != null) {
                player.setVideoSurface(surface);
                if (surface != null) {
                    sendSurfaceSize();
                }
            }
        });
    }

    /** headers: alternating names and values, e.g. Authorization, value. */
    public void open(String url, String[] headers, long startMs) {
        main.post(() -> {
            if (player == null) {
                return;
            }
            Map<String, String> properties = new HashMap<>();
            for (int i = 0; i + 1 < headers.length; i += 2) {
                properties.put(headers[i], headers[i + 1]);
            }
            DefaultHttpDataSource.Factory http = new DefaultHttpDataSource.Factory()
                    .setDefaultRequestProperties(properties)
                    .setAllowCrossProtocolRedirects(false)
                    .setConnectTimeoutMs(15_000)
                    .setReadTimeoutMs(20_000);
            error = "";
            status = STATUS_BUFFERING;
            player.setMediaSource(new DefaultMediaSourceFactory(http).createMediaSource(MediaItem.fromUri(Uri.parse(url))));
            player.prepare();
            if (startMs > 0) {
                player.seekTo(startMs);
            }
            player.play();
        });
    }

    public void play() {
        main.post(() -> { if (player != null) player.play(); });
    }

    public void pause() {
        main.post(() -> { if (player != null) player.pause(); });
    }

    public void seekTo(long positionMs) {
        main.post(() -> { if (player != null) player.seekTo(Math.max(0, positionMs)); });
    }

    public void selectAudioTrack(String id) {
        main.post(() -> {
            TrackSelectionOverride choice = audioChoices.get(id);
            if (player == null || choice == null) {
                return;
            }
            player.setTrackSelectionParameters(player.getTrackSelectionParameters().buildUpon()
                    .setOverrideForType(choice)
                    .build());
        });
    }

    /**
     * Whether to tone-map HDR to SDR on the GPU (for an HDR film). Call before
     * open: it routes frames through Media3's video graph instead of straight
     * to the surface, so only HDR films pay for it.
     */
    public void toneMapHdr(boolean on, int width, int height) {
        main.post(() -> {
            SdrVideoRenderer video = renderers == null ? null : renderers.video();
            if (player == null || video == null || !on) {
                return;
            }
            video.setGlToneMapping(true);
            toneMappedSize = new Size(width, height);
            player.setVideoEffects(Collections.emptyList());
            sendSurfaceSize();
        });
    }

    /**
     * The video graph draws at the output surface's size, which a bare Surface
     * doesn't tell ExoPlayer (setVideoSurface reports it as unknown). Our
     * surfaces are the frame's size, so say so after every surface change.
     */
    private void sendSurfaceSize() {
        SdrVideoRenderer video = renderers == null ? null : renderers.video();
        if (player == null || video == null || toneMappedSize == null) {
            return;
        }
        player.createMessage(video)
                .setType(Renderer.MSG_SET_VIDEO_OUTPUT_RESOLUTION)
                .setPayload(toneMappedSize)
                .send();
    }

    /** ISO 639 code (e.g. "eng") to pick the audio track by; "" for the headset's language. Call before open. */
    public void preferAudioLanguage(String language) {
        main.post(() -> {
            if (player == null) {
                return;
            }
            String chosen = language == null || language.isEmpty() ? Locale.getDefault().getLanguage() : language;
            player.setTrackSelectionParameters(player.getTrackSelectionParameters().buildUpon()
                    .setPreferredAudioLanguage(chosen)
                    .build());
        });
    }

    /** 1 is normal speed; pitch is kept. */
    public void setSpeed(float speed) {
        main.post(() -> { if (player != null) player.setPlaybackSpeed(speed); });
    }

    /** [video decoder, video format, audio decoder, audio format, dropped frames, HDR handling]; "" when not known yet. */
    public String[] decoderInfo() {
        SdrVideoRenderer video = renderers == null ? null : renderers.video();
        int hdr = video == null ? SdrVideoRenderer.HDR_NONE : video.hdr();
        return new String[] { videoDecoder, videoFormat, audioDecoder, audioFormat, Long.toString(droppedFrameCount),
                Integer.toString(hdr) };
    }

    public void release() {
        main.post(() -> {
            if (released) {
                return;
            }
            released = true;
            main.removeCallbacks(tick);
            if (player != null) {
                player.release();
                player = null;
            }
            status = STATUS_IDLE;
            playing = false;
        });
    }

    /** [status, playing (0/1), position ms, duration ms, buffered ms, audio tracks version]. */
    public long[] state() {
        return new long[] { status, playing ? 1 : 0, positionMs, durationMs, bufferedMs, tracksVersion };
    }

    public String error() {
        return error;
    }

    /** One entry per audio track: id, label, language and selected (1/0), tab-separated. */
    public String[] audioTracks() {
        return audioTracks;
    }

    private void readAudioTracks(Tracks tracks) {
        List<String> entries = new ArrayList<>();
        audioChoices.clear();
        List<Tracks.Group> groups = tracks.getGroups();
        for (int g = 0; g < groups.size(); g++) {
            Tracks.Group group = groups.get(g);
            if (group.getType() != C.TRACK_TYPE_AUDIO) {
                continue;
            }
            for (int t = 0; t < group.length; t++) {
                if (!group.isTrackSupported(t)) {
                    continue;
                }
                Format format = group.getTrackFormat(t);
                String id = g + ":" + t;
                audioChoices.put(id, new TrackSelectionOverride(group.getMediaTrackGroup(), t));
                String language = format.language == null ? "" : format.language;
                entries.add(id + "\t" + labelOf(format) + "\t" + language + "\t" + (group.isTrackSelected(t) ? "1" : "0"));
            }
        }
        audioTracks = entries.toArray(new String[0]);
        tracksVersion++;
    }

    private static String describeVideo(Format format) {
        StringBuilder text = new StringBuilder();
        append(text, format.codecs != null ? format.codecs : format.sampleMimeType);
        if (format.width != Format.NO_VALUE && format.height != Format.NO_VALUE) {
            append(text, format.width + "x" + format.height);
        }
        if (format.frameRate != Format.NO_VALUE) {
            append(text, String.format(Locale.ROOT, "%.3g fps", format.frameRate));
        }
        if (format.bitrate != Format.NO_VALUE) {
            append(text, String.format(Locale.ROOT, "%.1f Mb/s", format.bitrate / 1_000_000f));
        }
        if (format.colorInfo != null && format.colorInfo.colorTransfer != Format.NO_VALUE
                && format.colorInfo.colorTransfer != C.COLOR_TRANSFER_SDR) {
            append(text, "HDR");
        }
        return text.toString();
    }

    private static String describeAudio(Format format) {
        StringBuilder text = new StringBuilder();
        append(text, format.codecs != null ? format.codecs : format.sampleMimeType);
        if (format.channelCount != Format.NO_VALUE) {
            append(text, format.channelCount + " ch");
        }
        if (format.sampleRate != Format.NO_VALUE) {
            append(text, (format.sampleRate / 1000f) + " kHz");
        }
        return text.toString();
    }

    private static void append(StringBuilder text, String part) {
        if (part == null || part.isEmpty()) {
            return;
        }
        if (text.length() > 0) {
            text.append(" \u00b7 ");
        }
        text.append(part);
    }

    private static String labelOf(Format format) {
        StringBuilder label = new StringBuilder();
        if (format.label != null && !format.label.isEmpty()) {
            label.append(format.label);
        } else if (format.language != null && !format.language.isEmpty()) {
            label.append(Locale.forLanguageTag(format.language).getDisplayLanguage());
        }
        if (format.channelCount != Format.NO_VALUE) {
            if (label.length() > 0) {
                label.append(" \u00b7 ");
            }
            label.append(format.channelCount).append(" ch");
        }
        if (format.codecs != null && !format.codecs.isEmpty()) {
            if (label.length() > 0) {
                label.append(" \u00b7 ");
            }
            label.append(format.codecs);
        }
        return label.toString();
    }
}
