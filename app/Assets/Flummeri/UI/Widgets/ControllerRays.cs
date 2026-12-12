using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Flummeri.UI.Widgets
{
    /// <summary>
    /// The controllers' pointer rays as the user sees them drawn (the XR Interaction
    /// Toolkit's far rays). Interactors are found once and again only if the rig
    /// changes.
    /// </summary>
    public static class ControllerRays
    {
        public static readonly XRNode[] Hands = { XRNode.RightHand, XRNode.LeftHand };

        private static readonly List<XRBaseInteractor> Interactors = new List<XRBaseInteractor>();

        /// <summary>Where the hand's far ray (the one drawn) starts and points, in world space.</summary>
        public static bool TryGetRay(XRNode hand, out Ray ray)
        {
            foreach (var ui in UIInteractors(hand))
            {
                if (IsFarRay(ui) && ui.TryGetUIModel(out var model))
                {
                    ray = new Ray(model.position, model.orientation * Vector3.forward);
                    return true;
                }
            }

            ray = default;
            return false;
        }

        // The starter rig gives each hand a poke interactor as well as the far ray,
        // and both are UI interactors: taking whichever came first could put the
        // "ray" at the fingertip, and the panel stopped catching the trigger and grip.
        private static bool IsFarRay(IUIInteractor ui) => ui is NearFarInteractor || ui is XRRayInteractor;

        private static IEnumerable<IUIInteractor> UIInteractors(XRNode hand)
        {
            var handedness = hand == XRNode.LeftHand ? InteractorHandedness.Left : InteractorHandedness.Right;
            if (Interactors.Count == 0 || Interactors.Exists(interactor => interactor == null))
            {
                Interactors.Clear();
                Interactors.AddRange(Object.FindObjectsByType<XRBaseInteractor>(FindObjectsInactive.Exclude));
            }

            foreach (var interactor in Interactors)
            {
                if (interactor.handedness == handedness && interactor.isActiveAndEnabled && interactor is IUIInteractor ui)
                {
                    yield return ui;
                }
            }
        }
    }
}
