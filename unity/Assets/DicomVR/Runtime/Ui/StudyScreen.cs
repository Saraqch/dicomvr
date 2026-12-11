using System.IO;
using System.Linq;
using DicomVR.Core.Domain.Imaging;
using DicomVR.Unity.App;
using DicomVR.Unity.Persistence;
using UnityEngine;
using UnityEngine.UIElements;

namespace DicomVR.Unity.Ui
{
    /// <summary>Opens a study and shows its data (HU-01, HU-02 and HU-17).</summary>
    public sealed class StudyScreen : Screen
    {
        private static string _folder = string.Empty;

        private VisualElement _bar;
        private Label _percent;

        protected override void Build()
        {
            Side.Add(Kit.Section("CARPETA DICOM"));
            var field = Kit.Field(_folder);
            field.RegisterValueChangedCallback(e => _folder = e.newValue);
            Side.Add(field);
            var row = Kit.Row();
            var browse = Kit.Button("Examinar", () =>
            {
                var chosen = WindowsDialogs.ChooseFolder("Elija la carpeta de la tomografía");
                if (chosen != null)
                {
                    field.value = chosen;
                }
            });
            browse.style.marginRight = 8;
            row.Add(browse);
            row.Add(Kit.Button("Cargar", Load, true));
            Side.Add(row);
            if (Directory.Exists(AppMain.ExampleFolder))
            {
                Side.Add(Kit.WideButton("Abrir estudio de ejemplo", () =>
                {
                    field.value = AppMain.ExampleFolder;
                    _folder = AppMain.ExampleFolder;
                    Load();
                }));
            }

            _percent = Kit.Text(string.Empty, 14, Kit.Theme.Muted);
            Side.Add(_percent);
            var track = Kit.Box();
            track.style.height = 6;
            track.style.marginTop = 4;
            track.style.backgroundColor = Kit.Theme.Border;
            _bar = Kit.Box();
            _bar.style.height = 6;
            _bar.style.backgroundColor = Kit.Theme.Accent;
            track.Add(_bar);
            Side.Add(track);

            if (!State.HasStudy)
            {
                var welcome = Kit.Box();
                welcome.style.flexGrow = 1;
                welcome.style.alignItems = Align.Center;
                welcome.style.justifyContent = Justify.Center;
                welcome.Add(Kit.Text("Abra la carpeta de una tomografía", 26, null, true));
                var hint = Kit.Text("Presione Examinar para elegir la carpeta y después Cargar.", 16, Kit.Theme.Muted);
                hint.style.marginTop = 8;
                welcome.Add(hint);
                Main.Add(welcome);
                return;
            }

            var m = State.Study.Metadata;
            Side.Add(Kit.Section("DATOS DEL ESTUDIO"));
            var data = Kit.Card();
            data.Add(Kit.Pair("Código", m.AnonymousStudyCode));
            data.Add(Kit.Pair("Modalidad", m.Modality));
            data.Add(Kit.Pair("Año", m.StudyYear.HasValue ? m.StudyYear.Value.ToString() : "Sin dato"));
            data.Add(Kit.Pair("Cortes", m.Slices.ToString()));
            data.Add(Kit.Pair("Volumen", $"{m.Columns} × {m.Rows} × {m.Slices}"));
            data.Add(Kit.Pair("Vóxel", $"{Kit.Number(m.VoxelSizeMm.X, 2)} × {Kit.Number(m.VoxelSizeMm.Y, 2)} × {Kit.Number(m.VoxelSizeMm.Z, 2)} mm"));
            data.Add(Kit.Pair("Tiempo de carga", Kit.Number(State.LoadSeconds) + " s"));
            Side.Add(data);

            var warnings = State.Study.Warnings;
            if (warnings.Count > 0)
            {
                var omitted = warnings.Count(w => w.StartsWith("Se omitió"));
                Side.Add(Kit.Notice(
                    omitted > 0 ? $"Archivos omitidos: {omitted}" : "Aviso", warnings[0], Kit.Theme.Warning));
            }

            Side.Add(Kit.Section("PUNTO BAJO EL CURSOR"));
            var point = Kit.Card();
            Side.Add(point);
            var pane = AddSlice(Main, SliceAxis.Axial);
            void ShowPoint(DicomVR.Core.Domain.Math.Vector3d p)
            {
                point.Clear();
                point.Add(Kit.Pair("Posición en mm", Kit.Point(p)));
                point.Add(Kit.Pair("Valor", State.HounsfieldAt(p) + " HU"));
            }

            pane.Hovered += ShowPoint;
            ShowPoint(State.CursorMm);
        }

        public override void Update()
        {
            var loading = App.IsLoading;
            _bar.parent.style.display = loading ? DisplayStyle.Flex : DisplayStyle.None;
            _percent.text = loading ? $"Cargando {Mathf.RoundToInt(App.Progress * 100)} %" : string.Empty;
            _bar.style.width = Length.Percent(App.Progress * 100);
        }

        private void Load()
        {
            if (string.IsNullOrWhiteSpace(_folder) || !Directory.Exists(_folder.Trim().Trim('"')))
            {
                App.Window.ShowError("Elija una carpeta que exista.");
                return;
            }

            App.LoadStudy(_folder.Trim().Trim('"'));
        }
    }
}
