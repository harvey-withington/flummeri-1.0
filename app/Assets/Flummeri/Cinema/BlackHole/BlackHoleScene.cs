using System.Collections.Generic;
using Flummeri.Cinema.Shared;
using UnityEngine;

namespace Flummeri.Cinema.BlackHole
{
    /// <summary>
    /// Watching from a glass ship parked on the front lip of a black hole's
    /// glowing disk, facing the hole, the screen in its shadow. Everything is
    /// drawn with a few cheap unlit shaders and two textures made at start-up
    /// (<see cref="BlackHoleTextures"/>); the light bent over and under the
    /// shadow is painted, not simulated. The glass tints to dim it all while
    /// the film plays (<see cref="Tinted"/>).
    /// </summary>
    public sealed class BlackHoleScene : MonoBehaviour
    {
        // The hole's centre, straight ahead (m). Far enough that both eyes see the
        // same picture: it's scenery, not something to focus on.
        private const float HoleDistance = 80f;

        // How wide the shadow looks: wide enough to frame the default screen.
        private const float ShadowHalfAngle = 33f;

        // The disk, in shadow radii, from just outside the shadow out past the ship.
        private const float DiskInner = 1.2f;
        private const float DiskOuterPastShip = 3f;

        // The ship: a glass sphere round a small round deck you sit on, its floor glass too.
        private const float ShipRadius = 2.6f;
        private const float DeckRadius = 1.4f;

        // The disk's surface, just under the ship's glass: it's parked on the lip.
        private const float DiskBelowDeck = ShipRadius + 0.2f;

        // The halo's square, in shadow radii either side of the hole (the shader's _Shadow is its inverse).
        private const float HaloReach = 1.7f;

        private const float SkyRadius = 600f;
        private const float TintSeconds = 1.5f;

        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private readonly List<Object> _owned = new List<Object>();
        private Transform _hole = null!;
        private Transform _shadow = null!;
        private Transform _halo = null!;
        private Material _glass = null!;
        private float _tint;

        /// <summary>Whether the glass is darkened, dimming the view outside the ship (it fades).</summary>
        public bool Tinted { get; set; }

        public static BlackHoleScene Create()
        {
            var scene = new GameObject("Black hole").AddComponent<BlackHoleScene>();
            scene.Build();
            return scene;
        }

        /// <summary>Parks the ship under <paramref name="eye"/> (on the floor), facing the hole along <paramref name="facing"/>.</summary>
        public void Place(Vector3 eye, Quaternion facing)
        {
            var forward = Vector3.ProjectOnPlane(facing * Vector3.forward, Vector3.up);
            forward = forward.sqrMagnitude < 0.0001f ? Vector3.forward : forward.normalized;
            transform.SetPositionAndRotation(new Vector3(eye.x, 0f, eye.z), Quaternion.LookRotation(forward, Vector3.up));
            AimAt(eye);
        }

        private void Build()
        {
            var shadowRadius = HoleDistance * Mathf.Tan(ShadowHalfAngle * Mathf.Deg2Rad);
            var streaks = BlackHoleTextures.Streaks;

            var sky = Part("Sky", transform, Primitive(PrimitiveType.Sphere), Make("Flummeri/BlackHole/Sky"));
            sky.localScale = Vector3.one * SkyRadius * 2f;
            sky.GetComponent<MeshRenderer>().sharedMaterial.SetTexture("_Galaxy", BlackHoleTextures.Galaxy);

            _hole = new GameObject("Hole").transform;
            _hole.SetParent(transform, false);
            _hole.localPosition = new Vector3(0f, -DiskBelowDeck, HoleDistance);

            var disk = Make("Flummeri/BlackHole/Disk");
            disk.SetTexture("_Streaks", streaks);
            var outer = HoleDistance + DiskOuterPastShip;
            Part("Disk", _hole, Own(CinemaMeshes.Ring(shadowRadius * DiskInner, outer, 256, 16)), disk);

            _shadow = Part("Shadow", _hole, Own(CinemaMeshes.Disc(shadowRadius, 128)), Make("Flummeri/Solid"));

            var halo = Make("Flummeri/BlackHole/Halo");
            halo.SetTexture("_Streaks", streaks);
            halo.SetFloat("_Shadow", 1f / HaloReach);
            _halo = Part("Halo", _hole, Own(CinemaMeshes.Square(shadowRadius * HaloReach * 2f)), halo);

            BuildShip();
        }

        private void BuildShip()
        {
            var deck = Make("Flummeri/Solid");
            deck.SetColor("_Color", new Color(0.03f, 0.035f, 0.05f));
            deck.SetColor("_RingColor", new Color(0.05f, 0.07f, 0.1f));
            deck.SetFloat("_Rings", 4f);
            deck.SetColor("_RimColor", new Color(0.9f, 0.5f, 0.2f));
            deck.SetFloat("_RimWidth", 0.04f);
            var floor = Part("Deck", transform, Own(CinemaMeshes.Disc(DeckRadius, 96)), deck);
            floor.localRotation = Quaternion.Euler(90f, 0f, 0f);

            _glass = Make("Flummeri/Glass");
            var dome = Part("Glass", transform, Primitive(PrimitiveType.Sphere), _glass);
            dome.localScale = Vector3.one * ShipRadius * 2f;
        }

        // The shadow and halo face the viewer, so the circle is round from where they sit.
        private void AimAt(Vector3 eye)
        {
            var toward = _hole.position - eye;
            var facing = Quaternion.LookRotation(toward, Vector3.up);
            _shadow.rotation = facing;
            _halo.rotation = facing;
            // Just behind the shadow, so the shadow hides the halo's middle.
            _halo.position = _hole.position + toward.normalized * 2f;
        }

        private void Update()
        {
            var target = Tinted ? 1f : 0f;
            if (!Mathf.Approximately(_tint, target))
            {
                _tint = Mathf.MoveTowards(_tint, target, Time.unscaledDeltaTime / TintSeconds);
                _glass.SetFloat(TintId, Mathf.SmoothStep(0f, 1f, _tint));
            }
        }

        private Material Make(string shader) => Own(new Material(Resources.Load<Shader>(shader)));

        private T Own<T>(T thing) where T : Object
        {
            _owned.Add(thing);
            return thing;
        }

        private Mesh Primitive(PrimitiveType type)
        {
            var source = GameObject.CreatePrimitive(type);
            var mesh = source.GetComponent<MeshFilter>().sharedMesh;
            Destroy(source);
            return mesh;
        }

        private static Transform Part(string name, Transform parent, Mesh mesh, Material material)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part.transform;
        }

        private void OnDestroy()
        {
            foreach (var thing in _owned)
            {
                Destroy(thing);
            }
        }
    }
}
