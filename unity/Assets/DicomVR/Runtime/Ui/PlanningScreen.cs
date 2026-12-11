using System;
using System.IO;
using DicomVR.Core.Application.Features.SurgicalPlan;
using DicomVR.Core.Application.Ports;
using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Planning;
using DicomVR.Unity.Persistence;
using UnityEngine;
using UnityEngine.UIElements;

namespace DicomVR.Unity.Ui
{
    /// <summary>Needle, measurement, alert and JSON plan (HU-09, HU-10, HU-11 and HU-13).</summary>
    public sealed class PlanningScreen : Screen
    {
        private readonly IPlanRepository _plans = new JsonPlanRepository();
        private int _tool;
        private VisualElement _result;
        private Button _export;

        protected override void Build()
        {
            var left = Column(Main);
            foreach (var axis in new[] { SliceAxis.Axial, SliceAxis.Coronal })
            {
                AddSlice(left, axis).Picked += Mark;
            }

            AddScene(Main).Picked += Mark;

            Side.Add(Kit.Section("MARCAR"));
            Side.Add(Kit.Segments(new[] { "Entrada", "Objetivo", "Medir" }, 0, n => _tool = n));
            Side.Add(Kit.Text("Elija qué marcar y haga clic en un corte o en el volumen.", 14, Kit.Theme.Muted));
            Side.Add(Kit.Section("TRAYECTORIA"));
            _result = Kit.Box();
            Side.Add(_result);
            _export = Kit.WideButton("Exportar plan JSON", Export, true);
            _export.style.marginTop = 6;
            Side.Add(_export);
            Side.Add(Kit.WideButton("Abrir plan", OpenPlan));
            State.PlanChanged += ShowResult;
            WhenClosed(() => State.PlanChanged -= ShowResult);
            ShowResult();
        }

        private void Mark(Vector3d point)
        {
            try
            {
                if (_tool == 0)
                {
                    State.SetEntry(point);
                }
                else if (_tool == 1)
                {
                    State.SetTarget(point);
                }
                else
                {
                    State.Measure(point);
                }
            }
            catch (ArgumentException e)
            {
                App.Window.ShowError(e.Message);
            }
        }

        private void ShowResult()
        {
            _result.Clear();
            _export.SetEnabled(State.Needle != null);
            ShowAlert();
            var data = Kit.Card();
            data.Add(Kit.Pair("Entrada", State.Entry.HasValue ? Kit.Point(State.Entry.Value) : "Sin marcar"));
            data.Add(Kit.Pair("Objetivo", State.Target.HasValue ? Kit.Point(State.Target.Value) : "Sin marcar"));
            if (State.Needle != null)
            {
                data.Add(Kit.Pair("Longitud", Kit.Number(State.Needle.LengthMm) + " mm"));
                foreach (var check in State.Report.Checks)
                {
                    data.Add(Kit.Pair("Distancia a " + check.Structure.Name, Kit.Number(check.DistanceMm) + " mm"));
                }
            }

            _result.Add(data);
            if (State.MeasureA.HasValue)
            {
                _result.Add(Kit.Section("MEDICIÓN"));
                var card = Kit.Card();
                card.Add(Kit.Pair("Distancia", State.MeasureB.HasValue
                    ? Kit.Number(Vector3d.Distance(State.MeasureA.Value, State.MeasureB.Value)) + " mm"
                    : "Marque el segundo punto"));
                _result.Add(card);
            }
        }

        private void ShowAlert()
        {
            if (State.Report == null)
            {
                return;
            }

            var margin = Kit.Number(TrajectoryVerifier.DefaultMarginMm, 0);
            switch (State.Report.Status)
            {
                case TrajectoryStatus.NotVerified:
                    _result.Add(Kit.Notice("Sin verificar", "Primero separe una estructura crítica en Segmentación.", Kit.Theme.Warning));
                    return;
                case TrajectoryStatus.Safe:
                    _result.Add(Kit.Notice("Trayectoria segura", $"La aguja pasa a {margin} mm o más de las estructuras.", Kit.Theme.Success));
                    return;
                default:
                    var worst = State.Report.Checks[0];
                    var text = worst.Status == TrajectoryStatus.Crosses
                        ? $"La aguja cruza {worst.Structure.Name}."
                        : $"La aguja pasa a {Kit.Number(worst.DistanceMm)} mm de {worst.Structure.Name}. El mínimo es {margin} mm.";
                    _result.Add(Kit.Notice("Alerta", text, Kit.Theme.Danger));
                    return;
            }
        }

        private void Export()
        {
            var path = WindowsDialogs.ChoosePlanToSave("plan-" + State.Study.Metadata.AnonymousStudyCode + ".json");
            if (path != null)
            {
                SaveTo(path);
            }
        }

        public void SaveTo(string path)
        {
            (Vector3d, Vector3d)? measure = State.MeasureB.HasValue
                ? (State.MeasureA.Value, State.MeasureB.Value) : ((Vector3d, Vector3d)?)null;
            try
            {
                var plan = SurgicalPlanDocument.Create(
                    Path.GetFileNameWithoutExtension(path), DateTime.UtcNow, State.Study.Metadata,
                    TrajectoryVerifier.DefaultMarginMm, State.Needle, State.Report, measure);
                _plans.Save(plan, path);
                App.Window.ShowMessage("Plan guardado en " + path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                App.Window.ShowError("No se pudo guardar el plan en esa carpeta.");
            }
        }

        private void OpenPlan()
        {
            var path = WindowsDialogs.ChoosePlanToOpen();
            if (path == null)
            {
                return;
            }

            try
            {
                var plan = _plans.Load(path);
                var needle = plan.trayectorias[0];
                State.SetNeedle(needle.entrada_mm.ToVector(), needle.objetivo_mm.ToVector());
                if (plan.mediciones.Count > 0)
                {
                    State.SetMeasurement(plan.mediciones[0].punto_a_mm.ToVector(), plan.mediciones[0].punto_b_mm.ToVector());
                }

                App.Window.ShowMessage(plan.estudio.codigo_estudio_anonimo == State.Study.Metadata.AnonymousStudyCode
                    ? "Plan abierto." : "Plan abierto. Atención: se creó con otro estudio.");
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is ArgumentException || e is NullReferenceException)
            {
                App.Window.ShowError("El archivo no es un plan válido de DicomVR.");
            }
        }
    }
}
