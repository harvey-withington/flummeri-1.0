using System;
using UnityEngine;

namespace Flummeri.UI.Widgets
{
    /// <summary>Calls back once a frame while its object is alive, for screens (plain classes) that poll.</summary>
    public sealed class EveryFrame : MonoBehaviour
    {
        private Action? _tick;

        public static EveryFrame Attach(Component host, Action tick)
        {
            var every = host.gameObject.AddComponent<EveryFrame>();
            every._tick = tick;
            return every;
        }

        private void Update() => _tick?.Invoke();
    }
}
