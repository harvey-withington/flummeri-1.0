using System;
using System.Threading;
using System.Threading.Tasks;

namespace Flummeri.UI.Widgets
{
    /// <summary>Fire-and-forget async work for views, tied to their lifetime.</summary>
    public static class AsyncWork
    {
        /// <summary>
        /// Runs <paramref name="work"/>. Cancellation by <paramref name="lifetime"/>
        /// is silent; any other failure goes to <paramref name="onError"/>, so
        /// nothing ends up only in the log.
        /// </summary>
        public static async void Run(Func<CancellationToken, Task> work, CancellationToken lifetime, Action<Exception> onError)
        {
            try
            {
                await work(lifetime);
            }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
            {
            }
            catch (Exception e)
            {
                if (!lifetime.IsCancellationRequested)
                {
                    onError(e);
                }
            }
        }
    }
}
