using DicomVR.Core.Domain.Imaging;
using UnityEngine.UIElements;

namespace DicomVR.Unity.Ui
{
    /// <summary>Three synchronized slices, the 3D view and the window level (HU-03 and HU-04).</summary>
    public sealed class MultiplanarScreen : Screen
    {
        protected override void Build()
        {
            var left = Column(Main);
            AddSlice(left, SliceAxis.Axial);
            AddSlice(left, SliceAxis.Sagittal);
            var right = Column(Main);
            AddSlice(right, SliceAxis.Coronal);
            AddScene(right);

            Side.Add(Kit.Section("VENTANEO"));
            var presets = new[] { WindowLevel.Lung, WindowLevel.SoftTissue, WindowLevel.Bone };
            var selected = System.Array.FindIndex(
                presets, p => p.Level == State.Window.Level && p.Width == State.Window.Width);
            SliderRow level = null;
            SliderRow width = null;
            Side.Add(Kit.Segments(new[] { "Pulmón", "Tejido", "Hueso" }, selected, n =>
            {
                State.SetWindow(presets[n].Level, presets[n].Width);
                level.Show(presets[n].Level);
                width.Show(presets[n].Width);
            }));
            level = Kit.Slider("Nivel", -1000, 2000, State.Window.Level, v => Kit.Number(v, 0) + " HU",
                v => State.SetWindow(v, State.Window.Width));
            width = Kit.Slider("Ancho", 1, 4000, State.Window.Width, v => Kit.Number(v, 0) + " HU",
                v => State.SetWindow(State.Window.Level, v));
            Side.Add(level);
            Side.Add(width);

            Side.Add(Kit.Section("PUNTO SELECCIONADO"));
            var point = Kit.Card();
            Side.Add(point);
            void ShowPoint()
            {
                point.Clear();
                point.Add(Kit.Pair("Posición en mm", Kit.Point(State.CursorMm)));
                point.Add(Kit.Pair("Valor", State.HounsfieldAt(State.CursorMm) + " HU"));
            }

            State.SlicesChanged += ShowPoint;
            WhenClosed(() => State.SlicesChanged -= ShowPoint);
            ShowPoint();
            Side.Add(Kit.Text("Haga clic en un corte para mover los otros dos. La rueda del ratón cambia de corte.", 14, Kit.Theme.Muted));
        }
    }
}
