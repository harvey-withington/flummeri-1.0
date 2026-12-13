using System;
using UnityEngine;

namespace Flummeri.UI.Widgets
{
    /// <summary>
    /// Tells a plain C# view what happens to one of its GameObjects: destroyed
    /// (with its parent, say), so it can give back what it holds, or resized by
    /// the layout, so it can recheck what fits.
    /// </summary>
    public sealed class ViewSignals : MonoBehaviour
    {
        public event Action? Destroyed;

        public event Action? Resized;

        /// <summary>The signals for <paramref name="target"/>, added the first time.</summary>
        public static ViewSignals For(GameObject target) =>
            target.TryGetComponent<ViewSignals>(out var signals) ? signals : target.AddComponent<ViewSignals>();

        private void OnRectTransformDimensionsChange() => Resized?.Invoke();

        private void OnDestroy() => Destroyed?.Invoke();
    }
}
