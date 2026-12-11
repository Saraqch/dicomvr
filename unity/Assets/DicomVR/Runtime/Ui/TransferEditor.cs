using DicomVR.Unity.App;
using UnityEngine;
using UnityEngine.UIElements;

namespace DicomVR.Unity.Ui
{
    /// <summary>Curve of the transfer function: horizontal axis in HU, vertical axis in opacity (HU-14).</summary>
    public sealed class TransferEditor : VisualElement
    {
        private const float Low = -1024;
        private const float High = 1500;
        private const float GrabRadius = 14;

        private readonly AppState _state;
        private readonly Theme _theme;
        private int _active = -1;

        public TransferEditor(Kit kit, AppState state)
        {
            _state = state;
            _theme = kit.Theme;
            style.height = 170;
            style.marginBottom = 6;
            style.flexShrink = 0;
            Kit.Frame(this, kit.Theme.Field, kit.Theme.Border);
            generateVisualContent += Draw;
            RegisterCallback<PointerDownEvent>(OnDown);
            RegisterCallback<PointerMoveEvent>(OnMove);
            RegisterCallback<PointerUpEvent>(e =>
            {
                _active = -1;
                this.ReleasePointer(e.pointerId);
            });
            RegisterCallback<AttachToPanelEvent>(_ => state.VolumeChanged += MarkDirtyRepaint);
            RegisterCallback<DetachFromPanelEvent>(_ => state.VolumeChanged -= MarkDirtyRepaint);
        }

        private void OnDown(PointerDownEvent e)
        {
            var best = GrabRadius;
            for (var n = 0; n < _state.Transfer.Points.Count; n++)
            {
                var d = Vector2.Distance(PointAt(n), e.localPosition);
                if (d < best)
                {
                    best = d;
                    _active = n;
                }
            }

            this.CapturePointer(e.pointerId);
        }

        private void OnMove(PointerMoveEvent e)
        {
            if (_active < 0)
            {
                return;
            }

            var hu = Mathf.Lerp(Low, High, e.localPosition.x / contentRect.width);
            var opacity = 1 - ((e.localPosition.y - 8) / (contentRect.height - 16));
            _state.MoveTransferPoint(_active, hu, opacity);
        }

        private Vector2 PointAt(int n)
        {
            var p = _state.Transfer.Points[n];
            return new Vector2(
                Mathf.InverseLerp(Low, High, (float)p.Hounsfield) * contentRect.width,
                8 + ((1 - (float)p.Opacity) * (contentRect.height - 16)));
        }

        private void Draw(MeshGenerationContext context)
        {
            var p = context.painter2D;
            var points = _state.Transfer.Points;
            for (var n = 1; n < points.Count; n++)
            {
                var a = PointAt(n - 1);
                var b = PointAt(n);
                var c = points[n];
                p.fillColor = new Color((float)c.Red, (float)c.Green, (float)c.Blue, 0.55f);
                p.BeginPath();
                p.MoveTo(new Vector2(a.x, contentRect.height));
                p.LineTo(a);
                p.LineTo(b);
                p.LineTo(new Vector2(b.x, contentRect.height));
                p.ClosePath();
                p.Fill();
                p.strokeColor = _theme.Accent;
                p.lineWidth = 2;
                p.BeginPath();
                p.MoveTo(a);
                p.LineTo(b);
                p.Stroke();
            }

            for (var n = 0; n < points.Count; n++)
            {
                p.fillColor = _theme.Text;
                p.BeginPath();
                p.Arc(PointAt(n), 5, 0, 360);
                p.Fill();
            }
        }
    }
}
