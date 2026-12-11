using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.Core.Servers;
using UnityEngine;
using UnityEngine.Networking;

namespace Flummeri.Platform
{
    /// <summary>
    /// The server list built into this copy of the app. A Quest build gets it
    /// from the private plan/ repo at build time (see the Editor's
    /// AndroidServerConfig); in the Editor it's read from plan/ directly.
    /// </summary>
    public static class BundledServers
    {
        /// <summary>Where the private list lives, relative to the Unity project folder.</summary>
        public const string PlanPath = "../plan/build/" + KnownServers.FileName;

        public static async Task<IReadOnlyList<KnownServer>> LoadAsync(CancellationToken cancellationToken)
        {
            if (Application.isEditor)
            {
                var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", PlanPath));
                return KnownServers.Parse(File.Exists(path) ? File.ReadAllText(path) : null);
            }

            // On Android, streaming assets sit inside the APK and need a web request.
            using var web = UnityWebRequest.Get(Application.streamingAssetsPath + "/" + KnownServers.FileName);
            await WebRequests.SendAsync(web, cancellationToken);
            return KnownServers.Parse(web.result == UnityWebRequest.Result.Success ? web.downloadHandler.text : null);
        }
    }
}
