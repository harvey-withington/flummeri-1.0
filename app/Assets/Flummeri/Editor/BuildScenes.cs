using System.Linq;
using UnityEditor;

namespace Flummeri.Editor
{
    /// <summary>
    /// The scenes in the build: the app's own first, then every cinema set (each
    /// scene under <see cref="SetsFolder"/>), which the app loads by name while a
    /// film plays. A new set's scene is picked up by the next build.
    /// </summary>
    public static class BuildScenes
    {
        public const string SetsFolder = "Assets/Flummeri/Cinema";

        public static void Sync()
        {
            var sets = AssetDatabase.FindAssets("t:Scene", new[] { SetsFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path);
            EditorBuildSettings.scenes = new[] { MainSceneBuilder.ScenePath }
                .Concat(sets)
                .Select(path => new EditorBuildSettingsScene(path, true))
                .ToArray();
        }
    }
}
