using System.Collections;
using System.IO;
using DicomVR.Core.Application.Features.SegmentStructure;
using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Volume;
using UnityEngine;

namespace DicomVR.Unity.App
{
    /// <summary>Opens the example study, visits every screen and saves the captures of the manual.</summary>
    public sealed class ScreenshotTour : MonoBehaviour
    {
        private AppMain _app;
        private string _folder;

        public void Run(AppMain app, string folder)
        {
            _app = app;
            _folder = folder;
            Directory.CreateDirectory(folder);
            StartCoroutine(Visit());
        }

        private IEnumerator Visit()
        {
            yield return new WaitForSeconds(2);
            var theme = PlayerPrefs.GetInt("dicomvr.light", 0) == 1;
            foreach (var light in new[] { false, true })
            {
                _app.Window.SetLight(light);
                var prefix = light ? "claro-" : "oscuro-";
                yield return Shot(prefix + "0-inicio");
                _app.LoadStudy(AppMain.ExampleFolder);
                while (_app.IsLoading)
                {
                    yield return null;
                }

                yield return null;
                var state = _app.State;
                if (!state.HasStudy)
                {
                    break;
                }

                yield return Shot(prefix + "1-estudio");
                _app.Window.Open(1);
                yield return Shot(prefix + "2-multiplanar");
                _app.Window.Open(2);
                yield return Shot(prefix + "3-volumen-tejido");
                state.SetTransferPreset(0);
                _app.Window.Open(2);
                yield return Shot(prefix + "3-volumen-hueso");
                state.SetTransferPreset(2);
                _app.Window.Open(2);
                yield return Shot(prefix + "3-volumen-pulmon");
                state.SetTransferPreset(1);
                state.SetCut(CutMode.Axial, 0, 30);
                _app.Window.Open(2);
                yield return Shot(prefix + "4-corte-axial");
                state.SetCut(CutMode.Free, 0, 45);
                _app.Window.Open(2);
                yield return Shot(prefix + "4-corte-libre");
                state.SetCut(CutMode.None, 0, 30);

                var g = state.Volume.Geometry;
                state.AddStructure(new SegmentStructureHandler().Handle(state.Volume, "Hueso", 250, 3000, null));
                _app.Window.Open(3);
                yield return Shot(prefix + "5-segmentacion");

                var target = g.VoxelToPatient(new VoxelCoordinate(g.Rows * 0.5, g.Columns * 0.3, g.Slices * 0.5));
                state.SetEntry(g.VoxelToPatient(new VoxelCoordinate(g.Rows * 0.1, g.Columns * 0.3, g.Slices * 0.5)));
                state.SetTarget(target);
                state.SetCursor(g.PatientToVoxel(target));
                state.SetMeasurement(target, target + new Vector3d(40, 30, 0));
                _app.Window.Open(4);
                yield return Shot(prefix + "6-planificacion");
                state.SetEntry(g.VoxelToPatient(new VoxelCoordinate(g.Rows * 0.5, g.Columns * 0.12, g.Slices * 0.5)));
                _app.Window.Open(4);
                yield return Shot(prefix + "6-planificacion-alerta");
                (_app.Window.CurrentScreen as Ui.PlanningScreen)?.SaveTo(Path.Combine(_folder, "plan.json"));
                state.SetMeasurement(null, null);
                _app.Window.Open(5);
                yield return Shot(prefix + "7-realidad-virtual");
                _app.Vr.Stereo = true;
                yield return Shot(prefix + "7-realidad-virtual-dos-ojos");
                _app.Vr.Stereo = false;
                _app.Window.Open(0);
            }

            _app.Window.SetLight(theme);
            yield return null;
            Application.Quit();
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForSeconds(2);
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, name + ".png"));
            yield return new WaitForSeconds(0.5f);
        }
    }
}
