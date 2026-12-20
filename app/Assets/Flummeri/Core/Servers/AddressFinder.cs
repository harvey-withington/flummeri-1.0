using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Library;

namespace Flummeri.Core.Servers
{
    /// <summary>An address a server answered at, and what it said about itself.</summary>
    public sealed record ServerAnswer(Uri Address, ServerInfo Info);

    /// <summary>
    /// Finds which of a server's addresses it answers at now: asks them all at
    /// once, each with a time limit, and takes the first to answer as the
    /// right server. So at home the home address wins, and away the Tailscale
    /// one does, without waiting for the other to time out.
    /// </summary>
    public static class AddressFinder
    {
        public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(6);

        /// <param name="serverId">The server expected; null takes whichever answers first.</param>
        /// <param name="ask">Asks one address who it is (Jellyfin's public system info).</param>
        /// <exception cref="JellyfinException">
        /// No address answered as the server: the first address's own failure, or
        /// <see cref="JellyfinErrorKind.WrongServer"/> when another server answered there.
        /// </exception>
        public static async Task<ServerAnswer> FindAsync(
            IReadOnlyList<Uri> addresses,
            string? serverId,
            Func<Uri, CancellationToken, Task<ServerInfo>> ask,
            TimeSpan timeout,
            CancellationToken cancellationToken)
        {
            if (addresses.Count == 0)
            {
                throw new ArgumentException("No addresses to try.", nameof(addresses));
            }

            using var search = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            search.CancelAfter(timeout);
            var pending = addresses.Select(address => AskAsync(address, serverId, ask, search.Token)).ToList();
            var tries = pending.ToArray();
            while (pending.Count > 0)
            {
                var done = await Task.WhenAny(pending);
                pending.Remove(done);
                if (done.Result.Answer is { } answer)
                {
                    search.Cancel();
                    return answer;
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            throw tries[0].Result.Error!;
        }

        // One address's answer, or why it gave none; never throws, so the others carry on.
        private static async Task<(ServerAnswer? Answer, JellyfinException? Error)> AskAsync(
            Uri address, string? serverId, Func<Uri, CancellationToken, Task<ServerInfo>> ask, CancellationToken cancellationToken)
        {
            try
            {
                var info = await ask(address, cancellationToken);
                if (serverId != null && !JellyfinIds.Same(info.Id, serverId))
                {
                    return (null, new JellyfinException(JellyfinErrorKind.WrongServer, $"A different server answers at {address.Authority}."));
                }

                return (new ServerAnswer(address, info), null);
            }
            catch (JellyfinException e)
            {
                return (null, e);
            }
            catch (OperationCanceledException e)
            {
                return (null, new JellyfinException(JellyfinErrorKind.Network, $"{address.Authority} didn't answer in time.", null, e));
            }
        }
    }
}
