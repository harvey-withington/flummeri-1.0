using System.Collections.Generic;
using UnityEngine;

namespace Flummeri.Cinema.Shared
{
    /// <summary>
    /// A minimal glass ship round the viewer: a round deck with a glass dome on
    /// it, one dark arch over the dome just ahead of the eye (outside the view
    /// looking ahead), and a low console with a yoke. Built round the eye's
    /// height and kept out of the film's way: nothing stands in front but the
    /// glass, and the console and yoke sit below the player's controls. Its
    /// glass tints (<see cref="Glass"/>'s _Tint).
    /// </summary>
    public sealed class GlassShip
    {
        private const float Radius = 1.6f;    // the deck's and the dome's
        private const float HeadRoom = 0.75f; // the dome's top above the eye
        private const float FrameRadius = 0.022f;
        private const int ArchSteps = 48;

        // The arch stands just ahead of the eye, outside the headset's view when looking
        // ahead (it passes some 70° overhead and 80° to the sides).
        private const float ArchAhead = 0.3f;

        // The console's middle and the yoke's grip, ahead of the eye (m): far enough to be
        // beyond the knees of someone sitting back, and below the player's controls, which
        // float about 20° below eye level 1 m away (the console is behind them).
        private const float ConsoleAhead = 1.15f;
        private const float YokeAhead = 0.9f;
        private const float ConsoleBelowEye = 0.85f;

        private static readonly int GlowDirectionId = Shader.PropertyToID("_GlowDirection");

        private readonly Material _metal;

        /// <param name="eyeHeight">The viewer's eye above the floor (m), which the ship is built round.</param>
        public GlassShip(CinemaParts parts, Transform parent, float eyeHeight)
        {
            Root = new GameObject("Glass ship").transform;
            Root.SetParent(parent, false);
            var height = eyeHeight + HeadRoom;

            // A whole ellipsoid, its lower half hidden under the deck.
            Glass = parts.Material("Flummeri/Glass");
            var dome = CinemaParts.Part("Dome", Root, CinemaParts.Primitive(PrimitiveType.Sphere), Glass);
            dome.localScale = new Vector3(Radius, height, Radius) * 2f;

            _metal = parts.Material("Flummeri/Metal");
            BuildDeck(parts);
            BuildArch(parts, height);
            BuildConsole(parts, eyeHeight);
        }

        public Transform Root { get; }

        /// <summary>The glass's material: set _Tint (0 clear to 1 dark) to dim the view outside.</summary>
        public Material Glass { get; }

        /// <summary>Where the environment's light comes from (world), for the frame's glow.</summary>
        public void LightFrom(Vector3 direction) => _metal.SetVector(GlowDirectionId, direction.normalized);

        private void BuildDeck(CinemaParts parts)
        {
            var deck = parts.Material("Flummeri/Solid");
            deck.SetColor("_Color", new Color(0.03f, 0.035f, 0.045f));
            deck.SetColor("_RingColor", new Color(0.05f, 0.07f, 0.1f));
            deck.SetFloat("_Rings", 4f);
            deck.SetColor("_RimColor", new Color(0.9f, 0.5f, 0.2f));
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

            Frame(parts, "Arch", arch);
        }

        // Low and close, below where the player's controls float, tilted towards the viewer.
        private void BuildConsole(CinemaParts parts, float eyeHeight)
        {
            var cube = CinemaParts.Primitive(PrimitiveType.Cube);
            var consoleHeight = eyeHeight - ConsoleBelowEye;
            var column = CinemaParts.Part("Console column", Root, cube, _metal);
            column.localPosition = new Vector3(0f, consoleHeight / 2f, ConsoleAhead + 0.04f);
            column.localScale = new Vector3(0.12f, consoleHeight, 0.12f);

            var console = CinemaParts.Part("Console", Root, cube, _metal);
            console.localPosition = new Vector3(0f, consoleHeight, ConsoleAhead);
            console.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            console.localScale = new Vector3(0.62f, 0.05f, 0.3f);

            var lights = new[] { new Color(0.2f, 0.85f, 1f), new Color(1f, 0.6f, 0.15f), new Color(0.2f, 0.85f, 1f) };
            for (var i = 0; i < lights.Length; i++)
            {
                var light = parts.Material("Flummeri/Solid");
                light.SetColor("_Color", lights[i] * 0.8f);
                var strip = CinemaParts.Part("Console light", console, cube, light);
                strip.localPosition = new Vector3(-0.3f + 0.3f * i, 0.55f, 0.1f);
                strip.localScale = new Vector3(0.18f, 0.2f, 0.12f);
            }

            var grip = consoleHeight + 0.1f;
            var stem = new[] { new Vector3(0f, consoleHeight + 0.02f, ConsoleAhead - 0.08f), new Vector3(0f, grip, YokeAhead) };
            Frame(parts, "Yoke column", stem, 0.018f);
            var yoke = new[]
            {
                new Vector3(-0.16f, grip + 0.08f, YokeAhead - 0.02f),
                new Vector3(-0.16f, grip, YokeAhead - 0.01f),
                new Vector3(-0.1f, grip - 0.02f, YokeAhead),
                new Vector3(0.1f, grip - 0.02f, YokeAhead),
                new Vector3(0.16f, grip, YokeAhead - 0.01f),
                new Vector3(0.16f, grip + 0.08f, YokeAhead - 0.02f),
            };
            Frame(parts, "Yoke", yoke, 0.016f);
        }

        private void Frame(CinemaParts parts, string name, IReadOnlyList<Vector3> path, float radius = FrameRadius) =>
            CinemaParts.Part(name, Root, parts.Own(CinemaMeshes.Tube(path, radius)), _metal);
    }
}
