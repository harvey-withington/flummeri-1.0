using System.Threading;
using System.Threading.Tasks;

namespace Flummeri.Core.Playback
{
    /// <summary>Tells the server about playback, so watched state and resume points follow the user (the Jellyfin client does).</summary>
    public interface IPlaybackReports
    {
        Task ReportStartedAsync(PlaybackReport report, CancellationToken cancellationToken);

        Task ReportProgressAsync(PlaybackReport report, CancellationToken cancellationToken);

        /// <summary>The server marks the film watched when this comes near its end.</summary>
        Task ReportStoppedAsync(PlaybackReport report, CancellationToken cancellationToken);
    }
}
