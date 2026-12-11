using System;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Library;

namespace Flummeri.Core.Jellyfin
{
    /// <summary>A Quick Connect code to show the user, and the secret to poll with.</summary>
    public sealed record QuickConnectCode(string Code, string Secret);

    /// <summary>
    /// Sign-in with Quick Connect: show a code, the user approves it in another
    /// Jellyfin app, and this signs in. Polls every 5 s until the code is
    /// approved, expires or the caller cancels (e.g. the user picks password
    /// sign-in instead). A dropped connection while polling is retried.
    /// </summary>
    public sealed class QuickConnectFlow
    {
        public static readonly TimeSpan DefaultPollInterval = TimeSpan.FromSeconds(5);

        private readonly JellyfinClient _client;
        private readonly TimeSpan _pollInterval;
        private readonly Func<TimeSpan, CancellationToken, Task> _delay;

        public QuickConnectFlow(
            JellyfinClient client,
            TimeSpan? pollInterval = null,
            Func<TimeSpan, CancellationToken, Task>? delay = null)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _pollInterval = pollInterval ?? DefaultPollInterval;
            _delay = delay ?? Task.Delay;
        }

        public async Task<QuickConnectCode> StartAsync(CancellationToken cancellationToken)
        {
            if (!await _client.IsQuickConnectEnabledAsync(cancellationToken))
            {
                throw new JellyfinException(JellyfinErrorKind.QuickConnectDisabled, "Quick Connect is turned off on this server.");
            }

            var started = await _client.InitiateQuickConnectAsync(cancellationToken);
            return new QuickConnectCode(started.Code, started.Secret);
        }

        public async Task<AuthSession> WaitForApprovalAsync(QuickConnectCode code, CancellationToken cancellationToken)
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (await IsApprovedAsync(code, cancellationToken))
                {
                    return await _client.AuthenticateWithQuickConnectAsync(code.Secret, cancellationToken);
                }

                await _delay(_pollInterval, cancellationToken);
            }
        }

        private async Task<bool> IsApprovedAsync(QuickConnectCode code, CancellationToken cancellationToken)
        {
            try
            {
                var state = await _client.GetQuickConnectStateAsync(code.Secret, cancellationToken);
                return state.Authenticated;
            }
            catch (JellyfinException e) when (e.Kind == JellyfinErrorKind.NotFound || e.Kind == JellyfinErrorKind.Unauthorized)
            {
                throw new JellyfinException(JellyfinErrorKind.QuickConnectExpired, "The Quick Connect code expired.", e.StatusCode, e);
            }
            catch (JellyfinException e) when (e.Kind == JellyfinErrorKind.Network)
            {
                return false;
            }
        }
    }
}
