package com.goodeggsoftware.flummeri.video;

import android.content.Context;
import android.media.MediaFormat;
import android.util.Log;

import androidx.media3.common.C;
import androidx.media3.common.Format;
import androidx.media3.exoplayer.video.MediaCodecVideoRenderer;
import androidx.media3.exoplayer.video.PlaybackVideoGraphWrapper;
import androidx.media3.exoplayer.video.VideoFrameReleaseControl;

/**
 * The video renderer, able to tone-map HDR (PQ or HLG) to SDR on the GPU.
 * The compositor shows every frame as SDR BT.709, so HDR passed through
 * untouched looks flat and washed out, and the Quest's decoder ignores
 * MediaCodec's tone-mapping request (tried December 2026). With
 * {@link #setGlToneMapping} on, the player's video graph (set up by
 * {@code setVideoEffects}) converts each frame in a shader on its way to the
 * surface; off, frames go straight from the decoder to the surface.
 */
final class SdrVideoRenderer extends MediaCodecVideoRenderer {
    static final int HDR_NONE = 0;
    static final int HDR_TONE_MAPPED = 1;
    static final int HDR_UNCONVERTED = 2;

    private static final String TAG = "FlummeriVideo";

    private volatile boolean glToneMapping;
    private volatile int hdr = HDR_NONE;

    SdrVideoRenderer(MediaCodecVideoRenderer.Builder builder) {
        super(builder);
    }

    /** Set before the player is prepared; takes effect with the video graph it builds. */
    void setGlToneMapping(boolean on) {
        glToneMapping = on;
    }

    /** One of the HDR_ constants, for the film playing now. */
    int hdr() {
        return hdr;
    }

    @Override
    protected PlaybackVideoGraphWrapper createPlaybackVideoGraphWrapper(
            Context context, VideoFrameReleaseControl videoFrameReleaseControl) {
        PlaybackVideoGraphWrapper wrapper = super.createPlaybackVideoGraphWrapper(context, videoFrameReleaseControl);
        wrapper.setRequestOpenGlToneMapping(glToneMapping);
        Log.i(TAG, "Video graph built, GPU tone mapping " + (glToneMapping ? "on" : "off"));
        return wrapper;
    }

    @Override
    protected void onOutputFormatChanged(Format format, MediaFormat mediaFormat) {
        super.onOutputFormatChanged(format, mediaFormat);
        boolean hdrIn = format.colorInfo != null
                && (format.colorInfo.colorTransfer == C.COLOR_TRANSFER_ST2084
                        || format.colorInfo.colorTransfer == C.COLOR_TRANSFER_HLG);
        hdr = !hdrIn ? HDR_NONE : glToneMapping ? HDR_TONE_MAPPED : HDR_UNCONVERTED;
        Log.i(TAG, "Video output: HDR " + (hdrIn ? (glToneMapping ? "tone-mapped on the GPU" : "not converted") : "no"));
    }
}
