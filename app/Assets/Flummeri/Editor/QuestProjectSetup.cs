using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace Flummeri.Editor
{
    /// <summary>
    /// Applies the Quest 3 player and OpenXR settings described in app/README.md.
    /// Safe to run repeatedly: every step sets a value rather than toggling it.
    /// Run from the menu or in batch mode with
    /// <c>-executeMethod Flummeri.Editor.QuestProjectSetup.Apply</c>.
    /// </summary>
    public static class QuestProjectSetup
    {
        public const string ApplicationId = "com.goodeggsoftware.flummeri";
        const string ProductName = "FLUMMERI";
        const string CompanyName = "Good Egg Software";
        const string OpenXRLoaderType = "UnityEngine.XR.OpenXR.OpenXRLoader";

        // OpenXR features enabled for Android, matched by type name so this
        // file doesn't depend on each feature's assembly.
        static readonly string[] AndroidFeatures =
        {
            "MetaQuestFeature",
            "MetaQuestTouchPlusControllerProfile",
            "OculusTouchControllerProfile",
            "OpenXRCompositionLayersFeature",
        };

        [MenuItem("FLUMMERI/Apply Quest project settings")]
        public static void Apply()
        {
            ApplyPlayerSettings();
            ApplyXRSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[FLUMMERI] Quest project settings applied.");
        }

        static void ApplyPlayerSettings()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            var android = NamedBuildTarget.Android;
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.SetApplicationIdentifier(android, ApplicationId);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            // Jellyfin is reached over the LAN; the cleartext allow-list comes later.
            PlayerSettings.Android.forceInternetPermission = true;
        }

        static void ApplyXRSettings()
        {
            var perTarget = GetOrCreatePerTargetSettings();
            if (!perTarget.HasSettingsForBuildTarget(BuildTargetGroup.Android))
                perTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);
            if (!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))
                perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);

            var general = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            general.InitManagerOnStart = true;
            var manager = perTarget.ManagerSettingsForBuildTarget(BuildTargetGroup.Android);
            if (!manager.activeLoaders.Any(l => l != null && l.GetType().FullName == OpenXRLoaderType))
                XRPackageMetadataStore.AssignLoader(manager, OpenXRLoaderType, BuildTargetGroup.Android);
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(manager);

            var openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            openXR.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            foreach (var feature in openXR.GetFeatures())
            {
                if (AndroidFeatures.Contains(feature.GetType().Name))
                {
                    feature.enabled = true;
                    EditorUtility.SetDirty(feature);
                }
            }
            EditorUtility.SetDirty(openXR);
        }

        static XRGeneralSettingsPerBuildTarget GetOrCreatePerTargetSettings()
        {
            if (EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget existing)
                && existing != null)
                return existing;

            const string path = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
            var created = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(created, path);
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, created, true);
            return created;
        }
    }
}
