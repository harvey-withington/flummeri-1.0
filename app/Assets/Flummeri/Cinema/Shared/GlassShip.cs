using System.Collections.Generic;
using UnityEngine;

namespace Flummeri.Cinema.Shared
{
    /// <summary>
    /// A minimal glass ship round the viewer, like sitting in a see-through
    /// Beetle: an egg of glass (its floor glass too) on a thin dark frame, a
    /// small round deck, and a low console with a yoke. Built round the eye's
    /// height and kept out of the film's way: the windscreen in front is clear
    /// to well past the biggest screen, and the console and yoke sit below the
    /// player's controls. Its glass tints (<see cref="Glass"/>'s _Tint).
    /// </summary>
    public sealed class GlassShip
    {
        private const float HalfWidth = 1.45f;
        private const float HalfLength = 2.3f;
        private const float NoseAhead = 0.35f;     // the egg's middle is this far ahead of the eye
        private const float HeadRoom = 0.75f;      // glass above the eye
        private const float BelowDeck = 0.9f;      // glass floor below the deck
        private const float DeckRadius = 1.3f;
        private const float FrameRadius = 0.022f;
        private const int FrameSteps = 40;

        private static readonly int GlowDirectionId = Shader.PropertyToID("_GlowDirection");

        private readonly Material _metal;
        private readonly Vector3 _centre;
        private readonly Vector3 _half;

        /// <param name="eyeHeight">The viewer's eye above the floor (m), which the ship is built round.</param>
        public GlassShip(CinemaParts parts, Transform parent, float eyeHeight)
        {
            Root = new GameObject("Glass ship").transform;
            Root.SetParent(parent, false);
            var top = eyeHeight + HeadRoom;
            _centre = new Vector3(0f, (top - BelowDeck) / 2f, NoseAhead);
            _half = new Vector3(HalfWidth, (top + BelowDeck) / 2f, HalfLength);

            Glass = parts.Material("Flummeri/Glass");
            var glass = CinemaParts.Part("Glass", Root, CinemaParts.Primitive(PrimitiveType.Sphere), Glass);
            glass.localPosition = _centre;
            glass.localScale = _half * 2f;

            _metal = parts.Material("Flummeri/Metal");
            BuildFrame(parts);
            BuildDeck(parts);
            BuildConsole(parts, eyeHeight);
        }

        public Transform Root { get; }

        /// <summary>The glass's material: set _Tint (0 clear to 1 dark) to dim the view outside.</summary>
        public Material Glass { get; }

        /// <summary>Where the environment's light comes from (world), for the frame's glow.</summary>
        public void LightFrom(Vector3 direction) => _metal.SetVector(GlowDirectionId, direction.normalized);

        private void BuildFrame(CinemaParts parts)
        {
            // A rail round the deck, hoops over the top from the windscreen back, and a spine.
            // Nothing in front of the first hoop: that's all windscreen, clear for the film.
            Frame(parts, "Rail", Loop(t => new Vector3(Mathf.Sin(t), 0f, Mathf.Cos(t)), 0f, Mathf.PI * 2f, 64, y: 0f));
            foreach (var z in new[] { 0.85f, -0.3f, -1.35f })
            {
                Frame(parts, "Hoop", Loop(t => new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f), -0.25f, Mathf.PI + 0.25f, FrameSteps, z: z));
            }

            var spine = new List<Vector3>();
            for (var i = 0; i <= FrameSteps; i++)
            {
                var z = Mathf.Lerp(0.85f, _centre.z - _half.z * 0.97f, (float)i / FrameSteps);
                spine.Add(OnGlass(new Vector3(0f, _centre.y + _half.y, z), keepZ: true));
            }

            Frame(parts, "Spine", spine);
        }

        private void BuildDeck(CinemaParts parts)
        {
            var deck = parts.Material("Flummeri/Solid");
            deck.SetColor("_Color", new Color(0.03f, 0.035f, 0.045f));
            deck.SetColor("_RingColor", new Color(0.05f, 0.07f, 0.1f));
            deck.SetFloat("_Rings", 4f);
            deck.SetColor("_RimColor", new Color(0.9f, 0.5f, 0.2f));
            deck.SetFloat("_RimWidth", 0.04f);
            var floor = CinemaParts.Part("Deck", Root, parts.Own(CinemaMeshes.Disc(DeckRadius, 96)), deck);
            floor.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // Low and close, below where the player's controls float, tilted towards the viewer.
        private void BuildConsole(CinemaParts parts, float eyeHeight)
        {
            var cube = CinemaParts.Primitive(PrimitiveType.Cube);
            var consoleHeight = eyeHeight - 0.78f;
            var column = CinemaParts.Part("Console column", Root, cube, _metal);
            column.localPosition = new Vector3(0f, consoleHeight / 2f, 0.62f);
            column.localScale = new Vector3(0.12f, consoleHeight, 0.12f);

            var console = CinemaParts.Part("Console", Root, cube, _metal);
            console.localPosition = new Vector3(0f, consoleHeight, 0.58f);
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
            var stem = new[] { new Vector3(0f, consoleHeight + 0.02f, 0.5f), new Vector3(0f, grip, 0.38f) };
            Frame(parts, "Yoke column", stem, 0.018f);
            var yoke = new[]
            {
                new Vector3(-0.16f, grip + 0.08f, 0.36f),
                new Vector3(-0.16f, grip, 0.37f),
                new Vector3(-0.1f, grip - 0.02f, 0.38f),
                new Vector3(0.1f, grip - 0.02f, 0.38f),
                new Vector3(0.16f, grip, 0.37f),
                new Vector3(0.16f, grip + 0.08f, 0.36f),
            };
            Frame(parts, "Yoke", yoke, 0.016f);
        }

        // Points round an ellipse of the glass's cross-section: through the middle at height y, or across it at z.
        private List<Vector3> Loop(System.Func<float, Vector3> unit, float from, float to, int steps, float? y = null, float? z = null)
        {
            var points = new List<Vector3>();
            for (var i = 0; i <= steps; i++)
            {
                var t = Mathf.Lerp(from, to, (float)i / steps);
                var direction = unit(t);
                var target = _centre + Vector3.Scale(direction, _half * 2f);
                if (y is float height)
                {
                    target.y = height;
                }

                if (z is float depth)
                {
                    target.z = depth;
                }

                var point = OnGlass(target, keepY: y.HasValue, keepZ: z.HasValue);
                if (point.y >= -0.01f)
                {
                    points.Add(point);
                }
            }

            return points;
        }

        // Moves a point onto the glass straight out from the egg's middle, holding y or z where asked.
        private Vector3 OnGlass(Vector3 point, bool keepY = false, bool keepZ = false)
        {
            var q = Vector3.Scale(point - _centre, new Vector3(1f / _half.x, 1f / _half.y, 1f / _half.z));
            if (keepY || keepZ)
            {
                // Scale only the other two axes so the held one stays put.
                var held = keepY ? q.y : q.z;
                var rest = 1f - held * held;
                var free = keepY ? new Vector2(q.x, q.z) : new Vector2(q.x, q.y);
                free = free.normalized * Mathf.Sqrt(Mathf.Max(rest, 0f));
                q = keepY ? new Vector3(free.x, held, free.y) : new Vector3(free.x, free.y, held);
            }
            else
            {
                q.Normalize();
            }

            return _centre + Vector3.Scale(q, _half);
        }

        private void Frame(CinemaParts parts, string name, IReadOnlyList<Vector3> path, float radius = FrameRadius)
        {
            if (path.Count >= 2)
            {
                CinemaParts.Part(name, Root, parts.Own(CinemaMeshes.Tube(path, radius)), _metal);
            }
        }
    }
}
