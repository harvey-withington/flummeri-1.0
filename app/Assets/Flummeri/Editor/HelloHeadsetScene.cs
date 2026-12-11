using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;

namespace Flummeri.Editor
{
    /// <summary>
    /// Generates a throwaway scene that proves the build reaches the headset:
    /// a head-tracked camera, a floor and three jelly-coloured blocks two metres
    /// ahead. Replaced by the real bootstrap scene in Spike 1.
    /// </summary>
    public static class HelloHeadsetScene
    {
        public const string ScenePath = "Assets/Flummeri/Smoke/HelloHeadset.unity";
        const string MaterialFolder = "Assets/Flummeri/Smoke/Materials";

        [MenuItem("FLUMMERI/Generate Hello Headset scene")]
        public static void Generate()
        {
            EnsureFolder("Assets/Flummeri/Smoke");
            EnsureFolder(MaterialFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.32f, 0.38f);

            CreateCamera();
            CreateLight();

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.GetComponent<Renderer>().sharedMaterial = Material("Floor", new Color(0.18f, 0.16f, 0.2f));

            CreateBlock("Raspberry", new Vector3(-0.6f, 1.2f, 2f), new Color(0.86f, 0.16f, 0.36f));
            CreateBlock("Lemon", new Vector3(0f, 1.4f, 2f), new Color(0.98f, 0.84f, 0.25f));
            CreateBlock("Lime", new Vector3(0.6f, 1.2f, 2f), new Color(0.45f, 0.82f, 0.3f));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[FLUMMERI] Generated " + ScenePath);
        }

        static void CreateCamera()
        {
            var rig = new GameObject("Rig");
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(rig.transform, false);

            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.06f, 0.1f);
            camera.nearClipPlane = 0.05f;
            cameraObject.AddComponent<AudioListener>();

            var pose = cameraObject.AddComponent<TrackedPoseDriver>();
            pose.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            pose.positionInput = new InputActionProperty(
                new InputAction("Head Position", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
            pose.rotationInput = new InputActionProperty(
                new InputAction("Head Rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
        }

        static void CreateLight()
        {
            var lightObject = new GameObject("Key Light");
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
        }

        static void CreateBlock(string name, Vector3 position, Color colour)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.position = position;
            block.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            block.transform.rotation = Quaternion.Euler(0f, 30f, 0f);
            block.GetComponent<Renderer>().sharedMaterial = Material(name, colour);
        }

        static Material Material(string name, Color colour)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", 0.85f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
