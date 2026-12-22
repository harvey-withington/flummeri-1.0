using System.Collections.Generic;
using System.Linq;
using Flummeri.UI.App;
using Flummeri.UI.Theme;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Flummeri.Editor
{
    /// <summary>
    /// Generates the app's one scene: the XRI Starter Assets rig with controller
    /// rays, an event system that takes XR input, a plain room and the
    /// <see cref="FlummeriApp"/> that builds the UI at runtime. Regenerate it
    /// rather than editing it by hand, so it stays reviewable.
    /// </summary>
    public static class MainSceneBuilder
    {
        public const string ScenePath = "Assets/Flummeri/Scenes/Main.unity";
        public const string ThemePath = "Assets/Flummeri/UI/Theme/FlummeriTheme.asset";
        const string FloorMaterialPath = "Assets/Flummeri/Scenes/Floor.mat";
        const string DefaultInputActions = "XRI Default Input Actions";

        // No locomotion: the thumbsticks scroll, seek and size the picture, and the
        // grip places panels and the picture, so turning isn't needed (docs/UI-CONVENTIONS.md, Input).
        static readonly string[] DisabledRigParts = { "Move", "Turn", "Grab Move", "Teleportation", "Climb", "Gravity", "Jump", "Teleport Interactor" };

        [MenuItem("FLUMMERI/Generate main scene")]
        public static void Generate()
        {
            EnsureFolder("Assets/Flummeri/Scenes");
            // NewScene unloads unused assets, so load the theme after it.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var theme = LoadOrCreateTheme();
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(theme.Backdrop, Color.white, 0.35f);

            CreateRig(theme);
            CreateEventSystem();
            var room = CreateRoom(theme);

            var app = new GameObject("FLUMMERI").AddComponent<FlummeriApp>();
            var serialized = new SerializedObject(app);
            serialized.FindProperty("_theme").objectReferenceValue = theme;
            serialized.FindProperty("_room").objectReferenceValue = room;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[FLUMMERI] Generated " + ScenePath);
        }

        static FlummeriTheme LoadOrCreateTheme()
        {
            var theme = AssetDatabase.LoadAssetAtPath<FlummeriTheme>(ThemePath);
            if (theme != null)
            {
                return theme;
            }

            theme = ScriptableObject.CreateInstance<FlummeriTheme>();
            AssetDatabase.CreateAsset(theme, ThemePath);
            return theme;
        }

        static void CreateRig(FlummeriTheme theme)
        {
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(ProjectBootstrap.XrOriginPrefab());
            foreach (var part in rig.GetComponentsInChildren<Transform>(true).Where(t => DisabledRigParts.Contains(t.name)))
            {
                part.gameObject.SetActive(false);
            }

            var camera = rig.GetComponentInChildren<Camera>(true);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = theme.Backdrop;

            var actions = AssetDatabase.FindAssets($"t:InputActionAsset \"{DefaultInputActions}\"")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<InputActionAsset>)
                .Single(a => a.name == DefaultInputActions);
            var manager = new GameObject("Input Action Manager").AddComponent<InputActionManager>();
            manager.actionAssets = new List<InputActionAsset> { actions };

            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
        }

        static void CreateEventSystem()
        {
            var events = new GameObject("Event System");
            events.AddComponent<EventSystem>();
            events.AddComponent<XRUIInputModule>();
        }

        /// <summary>The room around the browser, hidden while a video plays.</summary>
        static GameObject CreateRoom(FlummeriTheme theme)
        {
            var room = new GameObject("Room");
            var light = new GameObject("Key Light").AddComponent<Light>();
            light.transform.SetParent(room.transform);
            light.type = LightType.Directional;
            light.intensity = 0.8f;
            light.transform.rotation = Quaternion.Euler(55f, -25f, 0f);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.SetParent(room.transform);
            floor.transform.localPosition = Vector3.up * theme.FloorHeight;
            floor.transform.localScale = new Vector3(3f, 1f, 3f);
            var material = AssetDatabase.LoadAssetAtPath<Material>(FloorMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, FloorMaterialPath);
            }

            material.SetColor("_BaseColor", theme.Floor);
            material.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(material);
            floor.GetComponent<Renderer>().sharedMaterial = material;
            return room;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
