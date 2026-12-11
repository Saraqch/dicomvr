using System.Threading.Tasks;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Features.SegmentStructure;
using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Planning;
using DicomVR.Core.Domain.Volume;
using UnityEngine;
using UnityEngine.UIElements;

namespace DicomVR.Unity.Ui
{
    /// <summary>Separates a critical structure with a HU threshold (HU-21).</summary>
    public sealed class SegmentationScreen : Screen
    {
        private int _minimum = 250;
        private int _maximum = 3000;
        private bool _atCursor;
        private Task<CriticalStructure> _working;
        private VisualElement _list;
        private Button _generate;

        protected override void Build()
        {
            var pane = AddSlice(Main, SliceAxis.Axial);
            AddScene(Main, "Estructuras");
            pane.SetMask(_minimum, _maximum);

            Side.Add(Kit.Section("UMBRAL"));
            SliderRow low = null;
            SliderRow high = null;
            TextField name = null;
            void Apply()
            {
                low.Show(_minimum);
                high.Show(_maximum);
                pane.SetMask(_minimum, _maximum);
            }

            Side.Add(Kit.Segments(new[] { "Hueso", "Vasos", "Pulmón" }, 0, n =>
            {
                _minimum = n == 0 ? 250 : n == 1 ? 130 : -950;
                _maximum = n == 0 ? 3000 : n == 1 ? 400 : -600;
                name.value = n == 0 ? "Hueso" : n == 1 ? "Aorta" : "Pulmón";
                Apply();
            }));
            low = Kit.Slider("Mínimo", -1024, 3071, _minimum, v => Kit.Number(v, 0) + " HU", v =>
            {
                _minimum = (int)v;
                _maximum = Mathf.Max(_minimum, _maximum);
                Apply();
            });
            high = Kit.Slider("Máximo", -1024, 3071, _maximum, v => Kit.Number(v, 0) + " HU", v =>
            {
                _maximum = (int)v;
                _minimum = Mathf.Min(_minimum, _maximum);
                Apply();
            });
            Side.Add(low);
            Side.Add(high);

            Side.Add(Kit.Section("REGIÓN"));
            Side.Add(Kit.Segments(new[] { "La más grande", "En el cursor" }, 0, n => _atCursor = n == 1));
            Side.Add(Kit.Section("NOMBRE"));
            name = Kit.Field("Hueso");
            Side.Add(name);
            _generate = Kit.WideButton("Generar malla", () => Generate(name.value), true);
            Side.Add(_generate);

            Side.Add(Kit.Section("ESTRUCTURAS CRÍTICAS"));
            _list = Kit.Box();
            Side.Add(_list);
            State.PlanChanged += ShowList;
            WhenClosed(() => State.PlanChanged -= ShowList);
            ShowList();
            App.Scene.ShowVolume = false;
            WhenClosed(() => App.Scene.ShowVolume = true);
        }

        public override void Update()
        {
            if (_working == null || !_working.IsCompleted)
            {
                return;
            }

            var task = _working;
            _working = null;
            _generate.text = "Generar malla";
            _generate.SetEnabled(true);
            if (task.IsFaulted)
            {
                var error = task.Exception.InnerException;
                App.Window.ShowError(error is InvalidStudyException ? error.Message : "No se pudo crear la malla.");
                return;
            }

            State.AddStructure(task.Result);
            App.Window.ShowMessage($"{task.Result.Name}: malla de {Kit.Number(task.Result.Mesh.TriangleCount, 0)} triángulos.");
        }

        private void Generate(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                App.Window.ShowError("Escriba el nombre de la estructura.");
                return;
            }

            var volume = State.Volume;
            int low = _minimum, high = _maximum;
            VoxelCoordinate? seed = _atCursor ? State.Cursor : (VoxelCoordinate?)null;
            _generate.text = "Generando…";
            _generate.SetEnabled(false);
            _working = Task.Run(() => new SegmentStructureHandler().Handle(volume, name.Trim(), low, high, seed));
        }

        private void ShowList()
        {
            _list.Clear();
            if (State.Structures.Count == 0)
            {
                _list.Add(Kit.Text("Todavía no hay estructuras.", 14, Kit.Theme.Muted));
            }

            foreach (var item in State.Structures)
            {
                var row = Kit.Row();
                row.style.alignItems = Align.Center;
                row.style.marginBottom = 6;
                var dot = Kit.Box();
                dot.style.width = dot.style.height = 16;
                dot.style.marginRight = 8;
                Kit.Frame(dot, item.Color, item.Color);
                row.Add(dot);
                var label = Kit.Text(item.Structure.Name, 15, null, true);
                label.style.flexGrow = 1;
                row.Add(label);
                var remove = Kit.WideButton("Quitar", () => State.RemoveStructure(item));
                remove.style.marginBottom = 0;
                remove.style.height = 28;
                row.Add(remove);
                _list.Add(row);
            }
        }
    }
}
