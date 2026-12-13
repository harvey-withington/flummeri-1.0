using System;
using Flummeri.Core.Formats;
using Flummeri.Core.Playback;
using Unity.XR.CompositionLayers;
using Unity.XR.CompositionLayers.Services;
using UnityEngine;

namespace Flummeri.Rendering
{
    /// <summary>
    /// The compositor layer a video plays on: a sphere around the viewer for
    /// 180°/360° video, a flat screen otherwise. It sits under the eye buffer,
    /// so anything Unity draws (the controls) shows over it wherever the eye
    /// buffer isn't transparent. Read <see cref="Surface"/> each frame: it
    /// becomes non-zero once the runtime has made the Android Surface, and
    /// changes if the runtime makes a new one (after switching apps).
    /// </summary>
    public sealed class VideoSurface : MonoBehaviour
    {
        /// <summary>How far away, and how wide, a flat video screen is (metres).</summary>
        public const float ScreenDistance = 3.5f;
        public const float ScreenWidth = 3.2f;

        // How far a 180°/360° picture can zoom out: to this fraction of its angle.
        private const float MinImmersiveSize = 0.5f;

        private CompositionLayer? _layer;
        private VideoLayerData? _data;
        private bool _immersive;
        private float _coverage;
        private double _ownAspect;

        /// <summary>
        /// Stereo video shown flat (both eyes see the left picture), so it looks
        /// further away than anything drawn in front of it, such as the controls.
        /// </summary>
        public bool Flattened
        {
            set
            {
                if (_data != null)
                {
                    _data.Flattened = value;
                }
            }
        }

        /// <summary>The android.view.Surface JNI reference, or zero until it exists.</summary>
        public IntPtr Surface { get; private set; }

        /// <summary>Whether this format can play on a surface layer (fisheye can't yet).</summary>
        public static bool Supports(VideoFormat format) => format.Projection != Projection.Fisheye;

        /// <summary>
        /// Makes the layer for a video, centred on <paramref name="front"/> (level) from the viewer's
        /// eye position. Pass the user's chosen front, not their gaze, so the film doesn't follow
        /// whichever poster they happened to be looking at. A flat film's screen takes the
        /// <paramref name="view"/>'s shape; the rest of the view can change later with <see cref="Show"/>.
        /// </summary>
        public static VideoSurface Create(VideoFormat format, int frameWidth, int frameHeight, Vector3 eye, Vector3 front, ViewSettings view)
        {
            if (!Supports(format))
            {
                throw new NotSupportedException($"No surface layer for {format.Projection} video yet.");
            }

            var eyes = StereoFrame.For(format, frameWidth, frameHeight);
            var host = new GameObject("Video layer");
            host.SetActive(false);
            var surface = host.AddComponent<VideoSurface>();
            surface._immersive = format.Projection == Projection.Equirectangular;
            surface._coverage = Mathf.Deg2Rad * format.CoverageDegrees;
            surface._ownAspect = eyes.DisplayAspect;
            surface.Shape = surface._immersive ? ScreenShape.Flat : view.Shape;
            VideoLayerData data = surface._immersive
                ? new VideoSphereLayerData()
                : surface.Shape == ScreenShape.Curved
                    ? new VideoCurvedScreenLayerData { Radius = ScreenDistance }
                    : new VideoScreenLayerData();

            Debug.Log($"[FLUMMERI] Video layer {data.GetType().Name}: frame {frameWidth}x{frameHeight}, {format}, " +
                $"left {eyes.Left}, right {eyes.Right}, aspect {eyes.DisplayAspect:0.###}");
            data.FrameWidth = frameWidth;
            data.FrameHeight = frameHeight;
            data.Eyes = eyes;
            surface._data = data;
            surface.Show(view);
            surface.Place(eye, front);
            ScreenWindow.Attach(surface);

            surface._layer = host.AddComponent<CompositionLayer>();
            surface._layer.ChangeLayerDataType(data);
            // Below the eye buffer (negative order), so the controls draw over the video.
            // Left to itself the first layer takes the free order 0, which is on top of everything.
            surface._layer.Order = CompositionLayerManager.GetFirstUnusedLayer(false);
            host.SetActive(true);
            Debug.Log($"[FLUMMERI] Video layer order {surface._layer.Order}");
            return surface;
        }

        /// <summary>Centres the video on <paramref name="front"/> from <paramref name="eye"/>, e.g. again after a recentre.</summary>
        public void Place(Vector3 eye, Vector3 front)
        {
            var forward = Vector3.ProjectOnPlane(front, Vector3.up);
            forward = forward.sqrMagnitude < 0.0001f ? Vector3.forward : forward.normalized;
            Aim(eye, Quaternion.LookRotation(forward, Vector3.up));
        }

        /// <summary>Which way the picture's centre faces from the viewer.</summary>
        public Quaternion Facing => transform.rotation;

        /// <summary>Where the layer is and which way it faces (a curved screen's or sphere's centre).</summary>
        public Pose Pose
        {
            get => new Pose(transform.position, transform.rotation);
            set => transform.SetPositionAndRotation(value.position, value.rotation);
        }

        /// <summary>The middle of a screen's picture (on a curved screen, the arc's middle, not its axis).</summary>
        public Vector3 ScreenCentre => _data is VideoCurvedScreenLayerData curved
            ? transform.position + transform.rotation * Vector3.forward * curved.Radius
            : transform.position;

        /// <summary>A screen's picture width and height (m, along a curved screen's arc); zero for a sphere.</summary>
        public Vector2 ScreenSize => _data switch
        {
            VideoScreenLayerData flat => new Vector2(flat.Width, flat.Height),
            VideoCurvedScreenLayerData curved => new Vector2(
                curved.CentralAngle * curved.Radius, curved.CentralAngle * curved.Radius / curved.AspectRatio),
            _ => Vector2.zero,
        };

        /// <summary>Moves a screen's middle to <paramref name="centre"/>, turned upright to face <paramref name="eye"/>.</summary>
        public void MoveScreen(Vector3 centre, Vector3 eye)
        {
            var toward = centre - eye;
            if (toward.sqrMagnitude < 0.0001f)
            {
                return;
            }

            var facing = Quaternion.LookRotation(toward, Vector3.up);
            var position = _data is VideoCurvedScreenLayerData curved ? centre - facing * Vector3.forward * curved.Radius : centre;
            transform.SetPositionAndRotation(position, facing);
        }

        /// <summary>
        /// Where <paramref name="ray"/> meets the picture, if it does: anywhere for a
        /// 180°/360° sphere, which surrounds the viewer; on the screen otherwise.
        /// </summary>
        public bool TryHit(Ray ray, out Vector3 point)
        {
            point = default;
            switch (_data)
            {
                case VideoSphereLayerData:
                    point = ray.origin + ray.direction * ScreenDistance;
                    return true;
                case VideoScreenLayerData flat:
                {
                    var plane = new Plane(transform.forward, transform.position);
                    if (!plane.Raycast(ray, out var distance))
                    {
                        return false;
                    }

                    point = ray.GetPoint(distance);
                    var local = transform.InverseTransformPoint(point);
                    return Mathf.Abs(local.x) <= flat.Width / 2f && Mathf.Abs(local.y) <= flat.Height / 2f;
                }
                case VideoCurvedScreenLayerData curved:
                    return TryHitCylinder(ray, curved, out point);
                default:
                    return false;
            }
        }

        // The cylinder's axis is the layer's up through its position; the screen is the
        // arc of CentralAngle facing forward, as tall as its width over its aspect.
        private bool TryHitCylinder(Ray ray, VideoCurvedScreenLayerData curved, out Vector3 point)
        {
            point = default;
            var origin = transform.InverseTransformPoint(ray.origin);
            var direction = transform.InverseTransformDirection(ray.direction);
            var a = direction.x * direction.x + direction.z * direction.z;
            var b = 2f * (origin.x * direction.x + origin.z * direction.z);
            var c = origin.x * origin.x + origin.z * origin.z - curved.Radius * curved.Radius;
            var discriminant = b * b - 4f * a * c;
            if (a < 1e-6f || discriminant < 0f)
            {
                return false;
            }

            // The far side: the viewer is normally inside the cylinder.
            var distance = (-b + Mathf.Sqrt(discriminant)) / (2f * a);
            if (distance <= 0f)
            {
                return false;
            }

            var local = origin + direction * distance;
            var angle = Mathf.Atan2(local.x, local.z);
            var height = curved.CentralAngle * curved.Radius / curved.AspectRatio;
            point = transform.TransformPoint(local);
            return Mathf.Abs(angle) <= curved.CentralAngle / 2f && Mathf.Abs(local.y) <= height / 2f;
        }

        /// <summary>
        /// Turns the picture to <paramref name="facing"/> around <paramref name="eye"/>: the sphere
        /// rotates in place; a flat screen moves round the viewer at its distance, facing them.
        /// </summary>
        public void Aim(Vector3 eye, Quaternion facing)
        {
            // Spheres and cylinders are centred on the viewer; a flat screen stands out in front.
            var centred = _immersive || Shape == ScreenShape.Curved;
            var position = centred ? eye : eye + facing * Vector3.forward * ScreenDistance;
            transform.SetPositionAndRotation(position, facing);
        }

        /// <summary>Whether this is a 180°/360° picture round the viewer rather than a screen.</summary>
        public bool Immersive => _immersive;

        /// <summary>A flat film's screen shape; changing it needs a new layer (<see cref="Create"/>).</summary>
        public ScreenShape Shape { get; private set; }

        /// <summary>
        /// The size range this picture allows: a screen can grow and shrink; a sphere
        /// can only zoom out, since its picture already fills its whole angle.
        /// </summary>
        public float LimitSize(float size) =>
            _immersive ? Mathf.Clamp(size, MinImmersiveSize, 1f) : Mathf.Clamp(size, ViewSettings.MinSize, ViewSettings.MaxSize);

        /// <summary>Applies size, aspect and colour; they take effect from the next frame.</summary>
        public void Show(ViewSettings view)
        {
            var size = LimitSize(view.Size);
            var aspect = (float)ViewSettings.AspectOf(view.Aspect, _ownAspect);
            var width = ScreenWidth * size;
            switch (_data)
            {
                case VideoSphereLayerData sphere:
                    sphere.CentralHorizontalAngle = _coverage * size;
                    sphere.UpperVerticalAngle = Mathf.PI / 2f * size;
                    sphere.LowerVerticalAngle = -Mathf.PI / 2f * size;
                    break;
                case VideoCurvedScreenLayerData curved:
                    curved.CentralAngle = width / curved.Radius;
                    curved.AspectRatio = aspect;
                    break;
                case VideoScreenLayerData flat:
                    flat.Width = width;
                    flat.Height = width / aspect;
                    break;
            }

            if (_data != null)
            {
                _data.Colour = view.Picture.ToTransform();
            }
        }

        // Read every frame, not just until there is one: the runtime makes the layer a new
        // surface when the app comes back from another app, and retires the old one.
        private void Update()
        {
            if (_layer == null)
            {
                return;
            }

            Surface = CompositionLayerManager.TryGetLayerId(_layer, out var id) ? VideoLayers.SurfaceFor(id) : IntPtr.Zero;
        }
    }
}
