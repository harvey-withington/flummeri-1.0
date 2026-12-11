using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEngine;

namespace Flummeri.Editor
{
    /// <summary>
    /// One-time imports a fresh checkout already has committed: TextMeshPro's
    /// essential resources and the XR Interaction Toolkit's Starter Assets
    /// (the XR rig with controller rays that drive the UI). Kept so they can
    /// be re-imported after a package upgrade. Each step skips itself when
    /// already done. Run them in separate batch-mode launches: an import
    /// finishes on the next editor update.
    /// </summary>
    public static class ProjectBootstrap
    {
        public const string TmpFolder = "Assets/TextMesh Pro";
        const string XriPackage = "com.unity.xr.interaction.toolkit";
        const string StarterAssets = "Starter Assets";

        [MenuItem("FLUMMERI/Setup/Import TextMeshPro essentials")]
        public static void ImportTmpEssentials()
        {
            if (AssetDatabase.IsValidFolder(TmpFolder))
            {
                Debug.Log("[FLUMMERI] TextMeshPro essentials already imported.");
                return;
            }

            var package = Directory.GetFiles(
                    Path.GetFullPath("Packages/com.unity.ugui"), "TMP Essential Resources.unitypackage", SearchOption.AllDirectories)
                .Single();
            if (Application.isBatchMode)
            {
                // The import completes on a later editor update; launch without -quit.
                AssetDatabase.importPackageCompleted += _ =>
                {
                    Debug.Log("[FLUMMERI] Imported TextMeshPro essentials.");
                    EditorApplication.Exit(0);
                };
                AssetDatabase.importPackageFailed += (_, error) =>
                {
                    Debug.LogError("[FLUMMERI] TextMeshPro import failed: " + error);
                    EditorApplication.Exit(1);
                };
            }

            AssetDatabase.ImportPackage(package, false);
        }

        [MenuItem("FLUMMERI/Setup/Import XR Interaction Toolkit Starter Assets")]
        public static void ImportXriStarterAssets()
        {
            var sample = Sample.FindByPackage(XriPackage, null).Single(s => s.displayName == StarterAssets);
            if (sample.isImported)
            {
                Debug.Log("[FLUMMERI] XRI Starter Assets already imported.");
                return;
            }

            sample.Import(Sample.ImportOptions.HideImportWindow);
            Debug.Log("[FLUMMERI] Imported XRI Starter Assets to " + sample.importPath);
        }

        /// <summary>The XR rig prefab from the imported Starter Assets.</summary>
        public static GameObject XrOriginPrefab()
        {
            var sample = Sample.FindByPackage(XriPackage, null).Single(s => s.displayName == StarterAssets);
            var root = "Assets" + sample.importPath.Substring(Application.dataPath.Length);
            var path = AssetDatabase.FindAssets("t:Prefab \"XR Origin (XR Rig)\"", new[] { root })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Single(p => Path.GetFileNameWithoutExtension(p) == "XR Origin (XR Rig)");
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
    }
}
