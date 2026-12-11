using System;
using DicomVR.Core.Domain.Math;
using DicomVR.Unity.Rendering;
using UnityEngine;
using UnityEngine.UIElements;

namespace DicomVR.Unity.Ui
{
    /// <summary>Part of the window where the 3D scene is seen through a camera.</summary>
    public sealed class ScenePane : VisualElement
    {
        private const float ClickTolerance = 4;

        private readonly OrbitCamera _orbit;
        private readonly VolumeScene _scene;
        private Vector2 _down;
        private bool _dragged;

        public ScenePane(Kit kit, OrbitCamera orbit, VolumeScene scene, string title)
        {
            _orbit = orbit;
            _scene = scene;
            style.flexGrow = 1;
            style.flexBasis = 0;
            Kit.Frame(this, Color.clear, kit.Theme.Border);
            style.borderTopLeftRadius = style.borderTopRightRadius = 0;
            style.borderBottomLeftRadius = style.borderBottomRightRadius = 0;
            var label = kit.Text(title, 15, kit.Theme.Text, true);
            label.style.position = Position.Absolute;
            label.style.left = 10;
            label.style.top = 6;
            Add(label);
            orbit.Camera.backgroundColor = kit.Theme.Scene;

            RegisterCallback<AttachToPanelEvent>(_ => orbit.Camera.enabled = true);
            RegisterCallback<DetachFromPanelEvent>(_ => orbit.Camera.enabled = false);
            schedule.Execute(() => Place(orbit.Camera, this)).Every(15);
            RegisterCallback<GeometryChangedEvent>(_ => Place(orbit.Camera, this));
            RegisterCallback<PointerDownEvent>(OnDown);
            RegisterCallback<PointerMoveEvent>(OnMove);
            RegisterCallback<PointerUpEvent>(OnUp);
            RegisterCallback<WheelEvent>(e => orbit.Zoom(e.delta.y > 0 ? 1 : -1));
        }

        /// <summary>Visible point of the patient that the user clicked.</summary>
        public event Action<Vector3d> Picked = delegate { };

        /// <summary>Makes a camera draw only inside an element.</summary>
        public static void Place(Camera camera, VisualElement element)
        {
            if (element.panel == null)
            {
                return;
            }

            var all = element.panel.visualTree.layout;
            var r = element.worldBound;
            if (all.width > 0 && r.width > 0)
            {
                camera.rect = new Rect(
                    r.x / all.width, 1 - (r.yMax / all.height), r.width / all.width, r.height / all.height);
            }
        }

        private void OnDown(PointerDownEvent e)
        {
            this.CapturePointer(e.pointerId);
            _down = e.localPosition;
            _dragged = false;
        }

        private void OnMove(PointerMoveEvent e)
        {
            if (!this.HasPointerCapture(e.pointerId))
            {
                return;
            }

            _dragged |= Vector2.Distance(_down, e.localPosition) > ClickTolerance;
            if (_dragged)
            {
                _orbit.Rotate(e.deltaPosition);
            }
        }

        private void OnUp(PointerUpEvent e)
        {
            this.ReleasePointer(e.pointerId);
            if (_dragged)
            {
                return;
            }

            var ray = _orbit.Camera.ViewportPointToRay(
                new Vector3(e.localPosition.x / layout.width, 1 - (e.localPosition.y / layout.height)));
            if (_scene.TryPick(ray, out var point))
            {
                Picked(point);
            }
        }
    }
}
