using System.Collections.Generic;
using UnityEngine;

namespace Flummeri.Cinema.Shared
{
    /// <summary>
    /// A minimal glass ship round the viewer: a round deck with a glass dome on
    /// it, one arch over the dome just ahead of the eye (outside the view
    /// looking ahead), and a low console with a yoke. Built round the eye's
    /// height and kept out of the film's way: nothing stands in front but the
    /// glass, and the console and yoke sit below the player's controls.
    /// The frame, console, yoke and the deck's rings glow like neon. While the
    /// film is watched (<see cref="Watching"/>) the neon flickers down to a dim
    /// glow (<see cref="NeonFlicker"/>) and the glass tints, dimming the view
    /// outside; call <see cref="Tick"/> every frame.
    /// </summary>
    public sealed class GlassShip
    {
        private const float Radius = 1.6f;    // the deck's and the dome's
        private const float HeadRoom = 0.75f; // the dome's top above the eye
        private const float FrameRadius = 0.022f;
        private const int ArchSteps = 48;
        private const float TintSeconds = 1.5f;

        // The arch stands just ahead of the eye, outside the headset's view when looking
        // ahead (it passes some 70° overhead and 80° to the sides).
        private const float ArchAhead = 0.3f;

        // The console's middle and the yoke's grip, ahead of the eye (m): far enough to be
        // beyond the knees of someone sitting back, and below the player's controls, which
        // float about 20° below eye level 1 m away (the console is behind them).
        private const float ConsoleAhead = 1.15f;
        private const float YokeAhead = 0.9f;
        private const float ConsoleBelowEye = 0.85f;

        private static readonly Color Cyan = new Color(0.2f, 0.85f, 1f);
        private static readonly Color Amber = new Color(1f, 0.5f, 0.15f);

        private static readonly int GlowDirectionId = Shader.PropertyToID("_GlowDirection");
        private static readonly int NeonId = Shader.PropertyToID("_Neon");
        private static readonly int LevelId = Shader.PropertyToID("_Level");
        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private readonly Material _glass;
        private readonly List<Material> _metals = new List<Material>();
        private readonly List<Material> _lit = new List<Material>(); // everything the neon level dims
        private bool _watching;
        private float _sinceChange = float.MaxValue;
        private float _tint;

        /// <param name="eyeHeight">The viewer's eye above the floor (m), which the ship is built round.</param>
        public GlassShip(CinemaParts parts, Transform parent, float eyeHeight)
        {
            Root = new GameObject("Glass ship").transform;
            Root.SetParent(parent, false);
            var height = eyeHeight + HeadRoom;

            // A whole ellipsoid, its lower half hidden under the deck.
            _glass = parts.Material("Flummeri/Glass");
            var dome = CinemaParts.Part("Dome", Root, CinemaParts.Primitive(PrimitiveType.Sphere), _glass);
            dome.localScale = new Vector3(Radius, height, Radius) * 2f;

            BuildDeck(parts);
            BuildArch(parts, height);
            BuildConsole(parts, eyeHeight);
        }

        public Transform Root { get; }

        /// <summary>Whether the film is being watched: the neon flickers down and the glass tints.</summary>
        public bool Watching
        {
            get => _watching;
            set
            {
                if (value != _watching)
                {
                    _watching = value;
                    _sinceChange = 0f;
                }
            }
        }

        /// <summary>Where the environment's light comes from (world), for the frame's glow.</summary>
        public void LightFrom(Vector3 direction)
        {
            foreach (var metal in _metals)
            {
                metal.SetVector(GlowDirectionId, direction.normalized);
            }
        }

        /// <summary>Moves the neon's flicker and the glass's tint on by <paramref name="seconds"/>.</summary>
        public void Tick(float seconds)
        {
            if (!NeonFlicker.Settled(_watching, _sinceChange))
            {
                _sinceChange += seconds;
                var level = NeonFlicker.Level(_watching, _sinceChange);
                foreach (var material in _lit)
                {
                    material.SetFloat(LevelId, level);
                }
            }

            var target = _watching ? 1f : 0f;
            if (!Mathf.Approximately(_tint, target))
            {
                _tint = Mathf.MoveTowards(_tint, target, seconds / TintSeconds);
                _glass.SetFloat(TintId, Mathf.SmoothStep(0f, 1f, _tint));
            }
        }

        private void BuildDeck(CinemaParts parts)
        {
            var deck = Lit(parts.Material("Flummeri/Solid"));
            deck.SetColor("_Color", new Color(0.03f, 0.035f, 0.045f));
            deck.SetColor("_RingColor", Cyan * 0.45f);
            deck.SetFloat("_Rings", 4f);
            deck.SetColor("_RimColor", Amber);
            deck.SetFloat("_RimWidth", 0.03f);
            var floor = CinemaParts.Part("Deck", Root, parts.Own(CinemaMeshes.Disc(Radius, 96)), deck);
            floor.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // Over the dome from one side of the deck to the other, on the glass.
        private void BuildArch(CinemaParts parts, float height)
        {
            var across = Mathf.Sqrt(1f - ArchAhead * ArchAhead / (Radius * Radius));
            var arch = new List<Vector3>();
            for (var i = 0; i <= ArchSteps; i++)
            {
                var t = Mathf.PI * i / ArchSteps;
                arch.Add(new Vector3(Mathf.Cos(t) * Radius * across, Mathf.Sin(t) * height * across, ArchAhead));
            }

            Tube(parts, "Arch", arch, Neon(parts, Cyan * 0.8f));
        }

        // Low and close, below where the player's controls float, tilted towards the viewer.
        private void BuildConsole(CinemaParts parts, float eyeHeight)
        {
            var cube = CinemaParts.Primitive(PrimitiveType.Cube);
            var consoleHeight = eyeHeight - ConsoleBelowEye;
            var body = Neon(parts, Cyan * 0.3f);
            var column = CinemaParts.Part("Console column", Root, cube, body);
            column.localPosition = new Vector3(0f, consoleHeight / 2f, ConsoleAhead + 0.04f);
            column.localScale = new Vector3(0.12f, consoleHeight, 0.12f);

            var console = CinemaParts.Part("Console", Root, cube, body);
            console.localPosition = new Vector3(0f, consoleHeight, ConsoleAhead);
            console.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            console.localScale = new Vector3(0.62f, 0.05f, 0.3f);

            var lights = new[] { Cyan, Amber, Cyan };
            for (var i = 0; i < lights.Length; i++)
            {
                var light = Lit(parts.Material("Flummeri/Solid"));
                light.SetColor("_Color", lights[i]);
                var strip = CinemaParts.Part("Console light", console, cube, light);
                strip.localPosition = new Vector3(-0.3f + 0.3f * i, 0.55f, 0.1f);
                strip.localScale = new Vector3(0.18f, 0.2f, 0.12f);
            }

            var yokeNeon = Neon(parts, Amber * 0.85f);
            var grip = consoleHeight + 0.1f;
            var stem = new[] { new Vector3(0f, consoleHeight + 0.02f, ConsoleAhead - 0.08f), new Vector3(0f, grip, YokeAhead) };
            Tube(parts, "Yoke column", stem, yokeNeon, 0.018f);
            var yoke = new[]
            {
                new Vector3(-0.16f, grip + 0.08f, YokeAhead - 0.02f),
                new Vector3(-0.16f, grip, YokeAhead - 0.01f),
                new Vector3(-0.1f, grip - 0.02f, YokeAhead),
                new Vector3(0.1f, grip - 0.02f, YokeAhead),
                new Vector3(0.16f, grip, YokeAhead - 0.01f),
                new Vector3(0.16f, grip + 0.08f, YokeAhead - 0.02f),
            };
            Tube(parts, "Yoke", yoke, yokeNeon, 0.016f);
        }

        // Dark metal glowing <paramref name="neon"/>.
        private Material Neon(CinemaParts parts, Color neon)
        {
            var metal = Lit(parts.Material("Flummeri/Metal"));
            metal.SetColor(NeonId, neon);
            _metals.Add(metal);
            return metal;
        }

        private Material Lit(Material material)
        {
            _lit.Add(material);
            return material;
        }

        private void Tube(CinemaParts parts, string name, IReadOnlyList<Vector3> path, Material material, float radius = FrameRadius) =>
            CinemaParts.Part(name, Root, parts.Own(CinemaMeshes.Tube(path, radius)), material);
    }
}
