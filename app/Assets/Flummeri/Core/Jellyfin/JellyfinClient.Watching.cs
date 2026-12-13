using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Jellyfin.Dto;
using Flummeri.Core.Library;

namespace Flummeri.Core.Jellyfin
{
    /// <summary>Series and what to watch next: seasons, episodes, Continue Watching and Next Up, and the libraries kept off them.</summary>
    public sealed partial class JellyfinClient
    {
        public async Task<ItemPage> GetSeasonsAsync(string seriesId, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var result = await SendAsync<BaseItemDtoQueryResult>(
                HttpVerb.Get,
                $"Shows/{Uri.EscapeDataString(seriesId)}/Seasons",
                Params(("userId", session.UserId), ("isMissing", "false"), ("enableUserData", "true"),
                    ("fields", ItemQuery.ListFields)),
                null,
                cancellationToken);
            return DtoMapper.ToPage(result);
        }

        /// <summary>One season's episodes; fetched per season so long series stay quick.</summary>
        public async Task<ItemPage> GetEpisodesAsync(string seriesId, string seasonId, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var result = await SendAsync<BaseItemDtoQueryResult>(
                HttpVerb.Get,
                $"Shows/{Uri.EscapeDataString(seriesId)}/Episodes",
                Params(("userId", session.UserId), ("seasonId", seasonId), ("isMissing", "false"),
                    ("enableUserData", "true"), ("fields", ItemQuery.ListFields + ",Overview")),
                null,
                cancellationToken);
            return DtoMapper.ToPage(result);
        }

        /// <summary>
        /// The libraries the user keeps out of Jellyfin's Latest media (and so out
        /// of Continue Watching and Next Up): the private ones, which the app
        /// keeps out of sight till asked. Compare with <see cref="JellyfinIds.Same"/>.
        /// </summary>
        public async Task<IReadOnlyList<string>> GetPrivateLibraryIdsAsync(CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var user = await SendAsync<UserDto>(
                HttpVerb.Get, $"Users/{Uri.EscapeDataString(session.UserId)}", null, null, cancellationToken);
            return (IReadOnlyList<string>?)user.Configuration?.LatestItemsExcludes ?? Array.Empty<string>();
        }

        /// <summary>What the user is part-way through, most recently watched first.</summary>
        public async Task<ItemPage> GetContinueWatchingAsync(int limit, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var result = await SendAsync<BaseItemDtoQueryResult>(
                HttpVerb.Get,
                "UserItems/Resume",
                Params(("userId", session.UserId), ("limit", Invariant(limit)),
                    ("includeItemTypes", "Movie,Episode,Video"), ("enableUserData", "true"),
                    ("fields", ItemQuery.ListFields)),
                null,
                cancellationToken);
            return DtoMapper.ToPage(result);
        }

        /// <summary>The next episode to start in each series the user is watching.</summary>
        public async Task<ItemPage> GetNextUpAsync(int limit, CancellationToken cancellationToken)
        {
            var session = RequireSession();
            var result = await SendAsync<BaseItemDtoQueryResult>(
                HttpVerb.Get,
                "Shows/NextUp",
                Params(("userId", session.UserId), ("limit", Invariant(limit)), ("enableResumable", "false"),
                    ("enableUserData", "true"), ("fields", ItemQuery.ListFields)),
                null,
                cancellationToken);
            return DtoMapper.ToPage(result);
        }
    }
}
