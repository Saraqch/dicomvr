using UnityEngine;
using UnityEngine.UIElements;

namespace DicomVR.Unity.Ui
{
    /// <summary>Immersive mode (HU-07, HU-08 and HU-15).</summary>
    public sealed class VirtualRealityScreen : Screen
    {
        private Label _point;

        protected override void Build()
        {
            var vr = App.Vr;
            vr.Enter();
            WhenClosed(vr.Leave);
            vr.SetBackground(Kit.Theme.Scene);
            var view = Kit.Box();
            view.style.flexGrow = 1;
            Main.Add(view);
            view.schedule.Execute(() => vr.Place(view)).Every(15);
            view.RegisterCallback<PointerMoveEvent>(e => vr.Pointer = Normalized(view, e.localPosition));
            view.RegisterCallback<PointerDownEvent>(e => vr.Press(e.button));
            view.RegisterCallback<PointerUpEvent>(e => vr.Release(e.button));
            view.RegisterCallback<WheelEvent>(e => vr.Scale(e.delta.y > 0 ? 0.92f : 1.08f));

            Side.Add(Kit.Section("REALIDAD VIRTUAL"));
            Side.Add(vr.HasHeadset
                ? Kit.Notice("Visor conectado", "Mire el volumen con el visor.", Kit.Theme.Success)
                : Kit.Notice("No se detectó un visor", "Se usa el simulador integrado.", Kit.Theme.Warning));
            if (!vr.HasHeadset)
            {
                Side.Add(Kit.Segments(new[] { "Una imagen", "Dos ojos" }, vr.Stereo ? 1 : 0, n => vr.Stereo = n == 1));
                Side.Add(Kit.Section("CONTROLES"));
                var keys = Kit.Card();
                keys.Add(Kit.Pair("Moverse", "W A S D"));
                keys.Add(Kit.Pair("Subir y bajar", "E Q"));
                keys.Add(Kit.Pair("Girar la cabeza", "Botón derecho"));
                keys.Add(Kit.Pair("Marcar un punto", "Clic izquierdo"));
                keys.Add(Kit.Pair("Agarrar el modelo", "Espacio"));
                keys.Add(Kit.Pair("Agrandar o achicar", "Rueda"));
                Side.Add(keys);
            }
            else
            {
                Side.Add(Kit.Section("CONTROLES"));
                var keys = Kit.Card();
                keys.Add(Kit.Pair("Marcar un punto", "Gatillo"));
                keys.Add(Kit.Pair("Agarrar el modelo", "Botón de agarre"));
                keys.Add(Kit.Pair("Cambiar el tamaño", "Agarre con las dos manos"));
                Side.Add(keys);
            }

            Side.Add(Kit.Section("PUNTO SEÑALADO"));
            _point = Kit.Text(string.Empty, 15);
            Side.Add(_point);
            var back = Kit.WideButton("Volver al escritorio", () => App.Window.Open(2), true);
            back.style.marginTop = 14;
            Side.Add(back);
        }

        public override void Update()
        {
            App.Vr.Focused = !(Side.panel?.focusController?.focusedElement is TextField);
            var text = App.Vr.Hit.HasValue ? Kit.Point(App.Vr.Hit.Value) + " mm" : "El rayo no toca el volumen.";
            if (State.MeasureA.HasValue && State.MeasureB.HasValue)
            {
                var d = DicomVR.Core.Domain.Math.Vector3d.Distance(State.MeasureA.Value, State.MeasureB.Value);
                text += $"\nDistancia marcada: {Kit.Number(d)} mm";
            }

            _point.text = text;
        }

        private static Vector2 Normalized(VisualElement e, Vector2 p) =>
            new Vector2(p.x / e.layout.width, 1 - (p.y / e.layout.height));
    }
}
