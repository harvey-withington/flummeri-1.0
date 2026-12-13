using Flummeri.Cinema.Shared;
using UnityEngine;

namespace Flummeri.Cinema.BlackHole
{
    /// <summary>
    /// Watching from a glass ship (<see cref="GlassShip"/>) parked on the front
    /// lip of a black hole's glowing disk, facing the hole, the screen in its
    /// shadow. Everything is drawn with a few cheap unlit shaders and two
    /// textures made at start-up (<see cref="BlackHoleTextures"/>); the light
    /// bent over and under the shadow, and the disk's far side swept up into
    /// it, are painted, not simulated. The glass tints to dim it all while the
    /// film plays (<see cref="Tinted"/>).
    /// </summary>
    public sealed class BlackHoleScene : MonoBehaviour
    {
        // The hole's centre, straight ahead (m). Far enough that both eyes see the
        // same picture: it's scenery, not something to focus on.
        private const float HoleDistance = 80f;

        // How wide the shadow looks: wide enough to frame the default screen.
        private const float ShadowHalfAngle = 33f;

        // The disk, in shadow radii, from hard by the shadow (no starry gap between them) out past the ship.
        private const float DiskInner = 1.05f;
        private const float DiskOuterPastShip = 3f;

        // The disk's surface, just under the ship's deck: it's parked on the lip.
        private const float DiskBelowDeck = 0.3f;

        // The halo's square, in shadow radii either side of the hole (the shader's _Shadow is its inverse).
        private const float HaloReach = 2.8f;

        private const float SkyRadius = 600f;
        private const float TintSeconds = 1.5f;

        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private readonly CinemaParts _parts = new CinemaParts();
        private Transform _hole = null!;
        private Transform _shadow = null!;
        private Transform _halo = null!;
        private GlassShip _ship = null!;
        private float _tint;

        /// <summary>Whether the glass is darkened, dimming the view outside the ship (it fades).</summary>
        public bool Tinted { get; set; }

        /// <summary>Builds the scene round a viewer at <paramref name="eye"/>, facing the hole along <paramref name="facing"/>.</summary>
        public static BlackHoleScene Create(Vector3 eye, Quaternion facing)
        {
            var scene = new GameObject("Black hole").AddComponent<BlackHoleScene>();
            scene.Build(eye.y);
            scene.Place(eye, facing);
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

        private void Build(float eyeHeight)
        {
            var shadowRadius = HoleDistance * Mathf.Tan(ShadowHalfAngle * Mathf.Deg2Rad);
            var streaks = BlackHoleTextures.Streaks;

            var sky = _parts.Material("Flummeri/BlackHole/Sky");
            sky.SetTexture("_Galaxy", BlackHoleTextures.Galaxy);
            CinemaParts.Part("Sky", transform, CinemaParts.Primitive(PrimitiveType.Sphere), sky).localScale = Vector3.one * SkyRadius * 2f;

            _hole = new GameObject("Hole").transform;
            _hole.SetParent(transform, false);
            _hole.localPosition = new Vector3(0f, -DiskBelowDeck, HoleDistance);

            var disk = _parts.Material("Flummeri/BlackHole/Disk");
            disk.SetTexture("_Streaks", streaks);
            var outer = HoleDistance + DiskOuterPastShip;
            CinemaParts.Part("Disk", _hole, _parts.Own(CinemaMeshes.Ring(shadowRadius * DiskInner, outer, 256, 16)), disk);

            _shadow = CinemaParts.Part("Shadow", _hole, _parts.Own(CinemaMeshes.Disc(shadowRadius, 128)), _parts.Material("Flummeri/Solid"));

            var halo = _parts.Material("Flummeri/BlackHole/Halo");
            halo.SetTexture("_Streaks", streaks);
            halo.SetFloat("_Shadow", 1f / HaloReach);
            _halo = CinemaParts.Part("Halo", _hole, _parts.Own(CinemaMeshes.Square(shadowRadius * HaloReach * 2f)), halo);

            _ship = new GlassShip(_parts, transform, eyeHeight);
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
            // The disk's light reaches the frame from ahead and below.
            _ship.LightFrom(transform.forward + Vector3.down * 0.6f);
        }

        private void Update()
        {
            var target = Tinted ? 1f : 0f;
            if (!Mathf.Approximately(_tint, target))
            {
                _tint = Mathf.MoveTowards(_tint, target, Time.unscaledDeltaTime / TintSeconds);
                _ship.Glass.SetFloat(TintId, Mathf.SmoothStep(0f, 1f, _tint));
            }
        }

        private void OnDestroy() => _parts.DestroyAll();
    }
}
