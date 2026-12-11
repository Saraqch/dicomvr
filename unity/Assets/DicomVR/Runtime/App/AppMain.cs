using System;
using System.IO;
using System.Threading.Tasks;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Features.LoadSeries;
using DicomVR.Core.Dicom;
using DicomVR.Unity.Rendering;
using DicomVR.Unity.Ui;
using DicomVR.Unity.Vr;
using UnityEngine;

namespace DicomVR.Unity.App
{
    /// <summary>Starts the application and connects the state, the 3D scene and the interface.</summary>
    public sealed class AppMain : MonoBehaviour
    {
        private Task<LoadSeriesResult> _loading;
        private DateTime _loadStart;
        private volatile float _progress;

        public AppState State { get; } = new AppState();

        public VolumeScene Scene { get; private set; }

        public OrbitCamera Orbit { get; private set; }

        public VrMode Vr { get; private set; }

        public MainWindow Window { get; private set; }

        public bool IsLoading => _loading != null;

        public float Progress => _progress;

        /// <summary>Folder of the study that comes with the application.</summary>
        public static string ExampleFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Ejemplo"));

        public void LoadStudy(string folder)
        {
            if (IsLoading)
            {
                return;
            }

            _loadStart = DateTime.UtcNow;
            _progress = 0;
            _loading = Task.Run(() =>
            {
                try
                {
                    var handler = new LoadSeriesHandler(new FolderStudySource(folder), new DicomPart10Reader());
                    return handler.Handle(new ProgressSink(this));
                }
                catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
                {
                    throw new InvalidStudyException("No se pudo abrir la carpeta: " + folder);
                }
            });
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            new GameObject("DicomVR").AddComponent<AppMain>();
        }

        private void Awake()
        {
            Application.runInBackground = true;
            Scene = new GameObject("Volume scene").AddComponent<VolumeScene>();
            Scene.Bind(State);
            Orbit = OrbitCamera.Create();
            Vr = new GameObject("Virtual reality").AddComponent<VrMode>();
            Vr.Bind(State, Scene);
            Window = new GameObject("Window").AddComponent<MainWindow>();
            Window.Bind(this);
            var args = Environment.GetCommandLineArgs();
            var tour = Array.IndexOf(args, "-capturas");
            if (tour >= 0 && tour + 1 < args.Length)
            {
                gameObject.AddComponent<ScreenshotTour>().Run(this, args[tour + 1]);
            }
        }

        private void Update()
        {
            if (_loading == null || !_loading.IsCompleted)
            {
                return;
            }

            var task = _loading;
            _loading = null;
            if (task.IsFaulted)
            {
                var error = task.Exception.InnerException;
                Window.ShowError(error is InvalidStudyException ? error.Message : "Error al cargar: " + error.Message);
                return;
            }

            var seconds = (DateTime.UtcNow - _loadStart).TotalSeconds;
            State.SetStudy(task.Result, seconds);
            Window.ShowMessage($"Estudio cargado en {Kit.Number(seconds)} s.");
        }

        private sealed class ProgressSink : IProgress<double>
        {
            private readonly AppMain _owner;

            public ProgressSink(AppMain owner)
            {
                _owner = owner;
            }

            public void Report(double value) => _owner._progress = (float)value;
        }
    }
}
