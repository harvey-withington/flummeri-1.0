using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin.Dto;

namespace Flummeri.Core.Jellyfin
{
    /// <summary>Signing in and out: the users a server lists, and ending this device's session.</summary>
    public sealed partial class JellyfinClient
    {
        /// <summary>The same server and user, reached at another of the server's addresses.</summary>
        public JellyfinClient AtAddress(Uri serverUrl) => new JellyfinClient(serverUrl, _client, _transport, Session);

        /// <summary>The users the server shows on its sign-in screen; none if it hides them all.</summary>
        public async Task<IReadOnlyList<PublicUser>> GetPublicUsersAsync(CancellationToken cancellationToken)
        {
            var users = await SendAsync<UserDto[]>(HttpVerb.Get, "Users/Public", null, null, cancellationToken);
            return users
                .Where(u => !string.IsNullOrEmpty(u.Id) && !string.IsNullOrWhiteSpace(u.Name))
                .Select(u => new PublicUser(u.Id, u.Name!, u.HasPassword))
                .ToArray();
        }

        /// <summary>Ends this device's session on the server, so its token stops working.</summary>
        public Task SignOutAsync(CancellationToken cancellationToken)
        {
            RequireSession();
            return SendWithoutAnswerAsync(HttpVerb.Post, "Sessions/Logout", null, cancellationToken);
        }
    }
}
