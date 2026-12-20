using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin;
using Flummeri.Core.Servers;

namespace Flummeri.Platform
{
    /// <summary>
    /// Asks the local network which Jellyfin servers are there: broadcasts
    /// Jellyfin's discovery message and gathers the answers for a moment.
    /// Servers with discovery turned off, or on another network (Tailscale),
    /// don't answer; those are added by address.
    /// </summary>
    public static class ServerDiscovery
    {
        public static readonly TimeSpan ListenFor = TimeSpan.FromSeconds(2);

        /// <exception cref="SocketException">The headset has no network to broadcast on.</exception>
        public static async Task<IReadOnlyList<ServerAnswer>> FindAsync(CancellationToken cancellationToken)
        {
            var found = new List<ServerAnswer>();
            using var udp = new UdpClient(0) { EnableBroadcast = true };
            var message = Encoding.UTF8.GetBytes(DiscoveryReply.Message);
            await udp.SendAsync(message, message.Length, new IPEndPoint(IPAddress.Broadcast, DiscoveryReply.Port));

            var listening = Task.Delay(ListenFor, cancellationToken);
            while (true)
            {
                var receive = udp.ReceiveAsync();
                if (await Task.WhenAny(receive, listening) != receive)
                {
                    // Closing the socket ends the wait with an error nobody needs to see.
                    _ = receive.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
                    break;
                }

                var answer = DiscoveryReply.Parse(Encoding.UTF8.GetString(receive.Result.Buffer));
                if (answer != null && !found.Any(f => JellyfinIds.Same(f.Info.Id, answer.Info.Id)))
                {
                    found.Add(answer);
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            return found;
        }
    }
}
