using DicomVR.Unity.App;
using UnityEngine;
using UnityEngine.UIElements;

namespace DicomVR.Unity.Ui
{
    /// <summary>Volume rendering, transfer function and cutting plane (HU-05, HU-06 and HU-14).</summary>
    public sealed class VolumeScreen : Screen
    {
        private Label _fps;
        private float _smooth = 1f / 60;

        protected override void Build()
        {
            AddScene(Main);
            Side.Add(Kit.Section("TEJIDO"));
            Side.Add(Kit.Segments(new[] { "Hueso", "Tejido", "Pulmón" }, State.TransferPreset, State.SetTransferPreset));
            Side.Add(Kit.Section("FUNCIÓN DE TRANSFERENCIA"));
            Side.Add(new TransferEditor(Kit, State));
            Side.Add(Kit.Text("Arrastre los puntos: a la derecha, más HU; hacia arriba, más opaco.", 13, Kit.Theme.Muted));

            Side.Add(Kit.Section("PLANO DE CORTE"));
            var extent = (float)State.Volume.Geometry.PhysicalSizeMm.Length / 2;
            VisualElement controls = Kit.Box();
            SliderRow tilt = null;
            Side.Add(Kit.Segments(new[] { "Sin corte", "Axial", "Libre" }, (int)State.Cut, n =>
            {
                State.SetCut((CutMode)n, State.CutPosition, State.CutAngle);
                Show();
            }));
            controls.Add(Kit.Slider("Posición", -extent, extent, State.CutPosition, v => Kit.Number(v) + " mm",
                v => State.SetCut(State.Cut, v, State.CutAngle)));
            tilt = Kit.Slider("Inclinación", -90, 90, State.CutAngle, v => Kit.Number(v, 0) + "°",
                v => State.SetCut(State.Cut, State.CutPosition, v));
            controls.Add(tilt);
            Side.Add(controls);
            void Show()
            {
                controls.style.display = State.Cut == CutMode.None ? DisplayStyle.None : DisplayStyle.Flex;
                tilt.style.display = State.Cut == CutMode.Free ? DisplayStyle.Flex : DisplayStyle.None;
            }

            Show();
            Side.Add(Kit.Section("VISTA"));
            Side.Add(Kit.WideButton("Centrar la vista", App.Orbit.ResetView));
            _fps = Kit.Text(string.Empty, 14, Kit.Theme.Muted);
            Side.Add(_fps);
        }

        public override void Update()
        {
            _smooth = Mathf.Lerp(_smooth, Time.unscaledDeltaTime, 0.05f);
            _fps.text = $"{Mathf.RoundToInt(1 / _smooth)} imágenes por segundo";
        }
    }
}
