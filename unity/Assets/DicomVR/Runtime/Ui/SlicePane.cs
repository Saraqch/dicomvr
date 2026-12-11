using System;
using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Volume;
using DicomVR.Unity.App;
using DicomVR.Unity.Rendering;
using UnityEngine;
using UnityEngine.UIElements;

namespace DicomVR.Unity.Ui
{
    /// <summary>One multiplanar view: image, synchronized cross and the plan drawn on top.</summary>
    public sealed class SlicePane : VisualElement
    {
        private readonly AppState _state;
        private readonly VisualElement _image = new VisualElement();
        private readonly VisualElement _overlay = new VisualElement();
        private readonly Label _footer;
        private readonly string _name;
        private SliceView _view;
        private Texture2D _texture;
        private short[] _hu;
        private Color32[] _pixels;
        private (int Min, int Max)? _mask;

        public SlicePane(Kit kit, AppState state, SliceAxis axis)
        {
            _state = state;
            Axis = axis;
            _name = axis == SliceAxis.Axial ? "Axial" : axis == SliceAxis.Coronal ? "Coronal" : "Sagital";
            Kit.Frame(this, Color.black, kit.Theme.Border);
            style.flexGrow = 1;
            style.flexBasis = 0;
            style.overflow = Overflow.Hidden;
            _image.style.position = Position.Absolute;
            Add(_image);
            _overlay.style.position = Position.Absolute;
            _overlay.style.left = _overlay.style.right = _overlay.style.top = _overlay.style.bottom = 0;
            _overlay.pickingMode = PickingMode.Ignore;
            _overlay.generateVisualContent += Draw;
            Add(_overlay);
            var title = kit.Text(_name, 15, Color.white, true);
            title.style.position = Position.Absolute;
            title.style.left = 10;
            title.style.top = 6;
            Add(title);
            _footer = kit.Text(string.Empty, 13, new Color(0.85f, 0.87f, 0.9f));
            _footer.style.position = Position.Absolute;
            _footer.style.left = 10;
            _footer.style.bottom = 5;
            Add(_footer);

            RegisterCallback<GeometryChangedEvent>(_ => Fit());
            RegisterCallback<PointerDownEvent>(OnDown);
            RegisterCallback<PointerMoveEvent>(OnMove);
            RegisterCallback<PointerUpEvent>(e => this.ReleasePointer(e.pointerId));
            RegisterCallback<WheelEvent>(OnWheel);
            RegisterCallback<AttachToPanelEvent>(_ => Listen(true));
            RegisterCallback<DetachFromPanelEvent>(_ => Listen(false));
        }

        public SliceAxis Axis { get; }

        /// <summary>Point of the patient that the user clicked.</summary>
        public event Action<Vector3d> Picked = delegate { };

        /// <summary>Point of the patient under the mouse.</summary>
        public event Action<Vector3d> Hovered = delegate { };

        /// <summary>Voxels with HU in this range are painted red.</summary>
        public void SetMask(int minimum, int maximum)
        {
            _mask = (minimum, maximum);
            Refresh();
        }

        private void Listen(bool on)
        {
            _state.StudyChanged -= Rebuild;
            _state.SlicesChanged -= Refresh;
            _state.PlanChanged -= _overlay.MarkDirtyRepaint;
            if (on)
            {
                _state.StudyChanged += Rebuild;
                _state.SlicesChanged += Refresh;
                _state.PlanChanged += _overlay.MarkDirtyRepaint;
                Rebuild();
            }
            else if (_texture != null)
            {
                UnityEngine.Object.Destroy(_texture);
                _texture = null;
            }
        }

        private void Rebuild()
        {
            if (!_state.HasStudy)
            {
                _footer.text = string.Empty;
                return;
            }

            _view = new SliceView(_state.Volume.Geometry, Axis);
            if (_texture != null)
            {
                UnityEngine.Object.Destroy(_texture);
            }

            _texture = new Texture2D(_view.Width, _view.Height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
            };
            _hu = new short[_view.Width * _view.Height];
            _pixels = new Color32[_hu.Length];
            _image.style.backgroundImage = Background.FromTexture2D(_texture);
            Fit();
            Refresh();
        }

        private void Refresh()
        {
            if (_texture == null)
            {
                return;
            }

            _view.Locate(_state.Cursor, out _, out _, out var slice);
            _view.Extract(_state.Volume, slice, _hu);
            SliceImageFactory.Fill(_texture, _hu, _pixels, _state.Window, _mask);
            _footer.text = $"Corte {slice + 1} / {_view.SliceCount}";
            _overlay.MarkDirtyRepaint();
        }

        private void Fit()
        {
            if (_view == null || float.IsNaN(resolvedStyle.width))
            {
                return;
            }

            var w = contentRect.width - 12;
            var h = contentRect.height - 12;
            var aspect = (float)_view.Aspect;
            var width = Mathf.Min(w, h / aspect);
            _image.style.width = width;
            _image.style.height = width * aspect;
            _image.style.left = (contentRect.width - width) / 2;
            _image.style.top = (contentRect.height - width * aspect) / 2;
            _overlay.MarkDirtyRepaint();
        }

        private void OnDown(PointerDownEvent e)
        {
            this.CapturePointer(e.pointerId);
            if (TryVoxel(e.localPosition, out var voxel))
            {
                _state.SetCursor(voxel);
                Picked(_state.Volume.Geometry.VoxelToPatient(voxel));
            }
        }

        private void OnMove(PointerMoveEvent e)
        {
            if (!TryVoxel(e.localPosition, out var voxel))
            {
                return;
            }

            Hovered(_state.Volume.Geometry.VoxelToPatient(voxel));
            if (this.HasPointerCapture(e.pointerId))
            {
                _state.SetCursor(voxel);
            }
        }

        private void OnWheel(WheelEvent e)
        {
            if (_view == null)
            {
                return;
            }

            _view.Locate(_state.Cursor, out var x, out var y, out var slice);
            slice = _view.ClampSlice(slice + (e.delta.y > 0 ? -1 : 1));
            _state.SetCursor(_view.VoxelAt((int)x, (int)y, slice));
            e.StopPropagation();
        }

        private bool TryVoxel(Vector2 local, out VoxelCoordinate voxel)
        {
            voxel = default;
            if (_view == null)
            {
                return false;
            }

            var r = _image.layout;
            var x = Mathf.FloorToInt((local.x - r.x) / r.width * _view.Width);
            var y = Mathf.FloorToInt((local.y - r.y) / r.height * _view.Height);
            if (x < 0 || y < 0 || x >= _view.Width || y >= _view.Height)
            {
                return false;
            }

            _view.Locate(_state.Cursor, out _, out _, out var slice);
            voxel = _view.VoxelAt(x, y, slice);
            return true;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (_view == null || !_state.HasStudy)
            {
                return;
            }

            var p = context.painter2D;
            var r = _image.layout;
            var c = ToLocal(_state.Cursor);
            p.lineWidth = 1;
            p.strokeColor = new Color(0.25f, 0.65f, 1f, 0.8f);
            Line(p, new Vector2(r.xMin, c.y), new Vector2(r.xMax, c.y));
            Line(p, new Vector2(c.x, r.yMin), new Vector2(c.x, r.yMax));

            if (_state.Entry.HasValue)
            {
                Dot(p, _state.Entry.Value, VolumeScene.NeedleColor(_state.Report));
            }

            if (_state.Target.HasValue)
            {
                Dot(p, _state.Target.Value, new Color(0.2f, 0.6f, 1f));
            }

            if (_state.Needle != null)
            {
                p.lineWidth = 3;
                p.strokeColor = VolumeScene.NeedleColor(_state.Report);
                Line(p, ToLocal(_state.Needle.Entry), ToLocal(_state.Needle.Target));
            }

            var yellow = new Color(1f, 0.85f, 0.2f);
            if (_state.MeasureA.HasValue)
            {
                Dot(p, _state.MeasureA.Value, yellow);
            }

            if (_state.MeasureB.HasValue)
            {
                Dot(p, _state.MeasureB.Value, yellow);
                p.lineWidth = 2;
                p.strokeColor = yellow;
                Line(p, ToLocal(_state.MeasureA.Value), ToLocal(_state.MeasureB.Value));
            }
        }

        private Vector2 ToLocal(Vector3d mm) => ToLocal(_state.Volume.Geometry.PatientToVoxel(mm));

        private Vector2 ToLocal(VoxelCoordinate v)
        {
            _view.Locate(v, out var x, out var y, out _);
            var r = _image.layout;
            return new Vector2(
                r.x + (float)((x + 0.5) / _view.Width) * r.width,
                r.y + (float)((y + 0.5) / _view.Height) * r.height);
        }

        private void Dot(Painter2D p, Vector3d mm, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(ToLocal(mm), 5, 0, 360);
            p.Fill();
        }

        private static void Line(Painter2D p, Vector2 a, Vector2 b)
        {
            p.BeginPath();
            p.MoveTo(a);
            p.LineTo(b);
            p.Stroke();
        }
    }
}
