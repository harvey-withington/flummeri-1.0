using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Flummeri.UI.Widgets
{
    /// <summary>Runs code on a UI object's pointer events (enter, exit, down, up) without a MonoBehaviour per use.</summary>
    public static class PointerEvents
    {
        public static void On(GameObject target, EventTriggerType type, Action action)
        {
            if (!target.TryGetComponent<EventTrigger>(out var trigger))
            {
                trigger = target.AddComponent<EventTrigger>();
            }

            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }
    }
}
