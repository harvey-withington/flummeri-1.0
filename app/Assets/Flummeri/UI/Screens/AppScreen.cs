using System;
using System.Threading;
using System.Threading.Tasks;
using Flummeri.UI.Widgets;
using UnityEngine;

namespace Flummeri.UI.Screens
{
    /// <summary>
    /// One full-panel screen. Owns its objects and its async work: disposing
    /// it cancels whatever it was waiting on and removes it from the panel.
    /// </summary>
    public abstract class AppScreen : IDisposable
    {
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();

        protected AppScreen(UiKit kit, Transform parent, string name)
        {
            Kit = kit;
            Root = kit.Column(name, parent);
            UiKit.Stretch(Root);
        }

        protected UiKit Kit { get; }

        protected RectTransform Root { get; }

        protected CancellationToken Lifetime => _lifetime.Token;

        /// <summary>Hides the screen without ending it, e.g. the library while a video plays over it.</summary>
        public void SetVisible(bool visible) => Root.gameObject.SetActive(visible);

        public void Dispose()
        {
            // Cancelled but not disposed: a screen is often disposed from inside
            // its own async work (a callback switches screens), which still reads the token.
            _lifetime.Cancel();
            if (Root != null)
            {
                UnityEngine.Object.Destroy(Root.gameObject);
            }

            OnDisposed();
        }

        protected virtual void OnDisposed()
        {
        }

        /// <summary>
        /// Runs async work tied to this screen. Cancellation is silent; any
        /// other failure goes to <paramref name="onError"/>, so nothing ends
        /// up only in the log.
        /// </summary>
        protected async void Run(Func<CancellationToken, Task> work, Action<Exception> onError)
        {
            try
            {
                await work(Lifetime);
            }
            catch (OperationCanceledException) when (Lifetime.IsCancellationRequested)
            {
            }
            catch (Exception e)
            {
                if (!Lifetime.IsCancellationRequested)
                {
                    onError(e);
                }
            }
        }
    }
}
