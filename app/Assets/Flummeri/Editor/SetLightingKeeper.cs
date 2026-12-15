using Flummeri.Cinema.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Flummeri.Editor
{
    /// <summary>
    /// When a cinema set's scene is saved, copies its Lighting window settings
    /// (ambient light, fog) onto its <see cref="CinemaSet"/>, which puts them on
    /// in the app. (Unity keeps those settings per scene, and the app's scene
    /// is the one whose settings apply.)
    /// </summary>
    [InitializeOnLoad]
    public static class SetLightingKeeper
    {
        static SetLightingKeeper() => EditorSceneManager.sceneSaving += Keep;

        static void Keep(Scene scene, string path)
        {
            var set = CinemaSet.In(scene);
            if (set == null)
            {
                return;
            }

            // RenderSettings are the active scene's: read them with the set's scene active.
            var active = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            set.KeepLighting(SetLighting.Current());
            SceneManager.SetActiveScene(active);
            EditorUtility.SetDirty(set);
        }
    }
}
