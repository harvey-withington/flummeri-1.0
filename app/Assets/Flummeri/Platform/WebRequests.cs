using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.Networking;

namespace Flummeri.Platform
{
    /// <summary>Awaits a UnityWebRequest, aborting it if the caller cancels.</summary>
    internal static class WebRequests
    {
        public static Task SendAsync(UnityWebRequest web, CancellationToken cancellationToken)
        {
            var done = new TaskCompletionSource<bool>();
            var registration = cancellationToken.Register(() =>
            {
                web.Abort();
                done.TrySetCanceled(cancellationToken);
            });
            web.SendWebRequest().completed += _ =>
            {
                registration.Dispose();
                done.TrySetResult(true);
            };
            return done.Task;
        }
    }
}
