package com.goodeggsoftware.flummeri.video;

import android.content.Context;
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
import androidx.media3.datasource.DefaultHttpDataSource;
import androidx.media3.exoplayer.DefaultLoadControl;
import androidx.media3.exoplayer.DefaultRenderersFactory;
import androidx.media3.exoplayer.ExoPlayer;
import androidx.media3.exoplayer.source.DefaultMediaSourceFactory;
import androidx.media3.exoplayer.util.EventLogger;

import java.util.ArrayList;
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
        DefaultRenderersFactory renderers = new DefaultRenderersFactory(context)
                .setEnableDecoderFallback(true);
        player = new ExoPlayer.Builder(context, renderers)
                .setLoadControl(loadControl)
                .setSeekParameters(androidx.media3.exoplayer.SeekParameters.CLOSEST_SYNC)
                .build();
        // Decoder choice, sizes, drops and errors to logcat (tag EventLogger); spike diagnostics.
        player.addAnalyticsListener(new EventLogger());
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

    private static String labelOf(Format format) {
        StringBuilder label = new StringBuilder();
        if (format.label != null && !format.label.isEmpty()) {
            label.append(format.label);
        } else if (format.language != null && !format.language.isEmpty()) {
            label.append(Locale.forLanguageTag(format.language).getDisplayLanguage());
        }
        if (format.channelCount != Format.NO_VALUE) {
            if (label.length() > 0) {
                label.append(" · ");
            }
            label.append(format.channelCount).append(" ch");
        }
        if (format.codecs != null && !format.codecs.isEmpty()) {
            if (label.length() > 0) {
                label.append(" · ");
            }
            label.append(format.codecs);
        }
        return label.toString();
    }
}
