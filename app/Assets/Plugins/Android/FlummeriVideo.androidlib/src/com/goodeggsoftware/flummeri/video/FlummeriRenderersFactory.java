package com.goodeggsoftware.flummeri.video;

import android.content.Context;
import android.os.Handler;

import androidx.media3.exoplayer.DefaultRenderersFactory;
import androidx.media3.exoplayer.Renderer;
import androidx.media3.exoplayer.mediacodec.MediaCodecSelector;
import androidx.media3.exoplayer.video.MediaCodecVideoRenderer;
import androidx.media3.exoplayer.video.VideoRendererEventListener;

import java.util.ArrayList;

/** Media3's renderers, with {@link SdrVideoRenderer} for video (MediaCodec only; no extension decoders). */
final class FlummeriRenderersFactory extends DefaultRenderersFactory {
    private SdrVideoRenderer video;

    FlummeriRenderersFactory(Context context) {
        super(context);
    }

    /** The video renderer once the player is built, else null. */
    SdrVideoRenderer video() {
        return video;
    }

    @Override
    protected void buildVideoRenderers(Context context, int extensionRendererMode, MediaCodecSelector mediaCodecSelector,
            boolean enableDecoderFallback, Handler eventHandler, VideoRendererEventListener eventListener,
            long allowedVideoJoiningTimeMs, ArrayList<Renderer> out) {
        video = new SdrVideoRenderer(new MediaCodecVideoRenderer.Builder(context)
                .setMediaCodecSelector(mediaCodecSelector)
                .setCodecAdapterFactory(getCodecAdapterFactory())
                .setAllowedJoiningTimeMs(allowedVideoJoiningTimeMs)
                .setEnableDecoderFallback(enableDecoderFallback)
                .setEventHandler(eventHandler)
                .setEventListener(eventListener)
                .setMaxDroppedFramesToNotify(MAX_DROPPED_VIDEO_FRAME_COUNT_TO_NOTIFY));
        out.add(video);
    }
}
