using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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
        const string QuestPipelineAsset = "Assets/Settings/Mobile_RPAsset.asset";
        const float QuestRenderScale = 1.25f;

        // OpenXR features enabled for Android, matched by type name so this
        // file doesn't depend on each feature's assembly.
        static readonly string[] AndroidFeatures =
        {
            "MetaQuestFeature",
            "MetaQuestTouchPlusControllerProfile",
            "OculusTouchControllerProfile",
            "OpenXRCompositionLayersFeature",
            "SurfaceSwapchainFeature",
        };

        [MenuItem("FLUMMERI/Apply Quest project settings")]
        public static void Apply()
        {
            ApplyPlayerSettings();
            ApplyRenderSettings();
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
            PlayerSettings.Android.forceInternetPermission = true;
            // Jellyfin is plain HTTP on the LAN / Tailscale. Unity's own switch is
            // all-or-nothing; AndroidServerConfig narrows it to the bundled hosts.
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
        }

        static void ApplyRenderSettings()
        {
            // The template's mobile pipeline (Android's quality level) renders at 0.8
            // with no MSAA: posters and text look soft in the headset. Render above
            // the runtime's recommended eye size and anti-alias panel edges.
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(QuestPipelineAsset);
            pipeline.renderScale = QuestRenderScale;
            pipeline.msaaSampleCount = 4;
            // Video plays on a layer under the eye buffer and shows through where the
            // buffer's alpha is 0. HDR's 32-bit buffer (R11G11B10) has no alpha, and
            // render scale forces an intermediate buffer, so keep LDR RGBA8.
            pipeline.supportsHDR = false;
            EditorUtility.SetDirty(pipeline);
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
            // Adds feature assets for feature types that are new since the settings were made (ours included).
            UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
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
