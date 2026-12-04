using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Features.LoadSeries;
using DicomVR.Core.Dicom;
using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Volume;
using DicomVR.Unity.Rendering;
using UnityEngine;

namespace DicomVR.Unity.Presentation
{
    /// <summary>
    /// Sprint 1 demo of epic E1 (driving adapter): choose a folder, load the series in a background task,
    /// show the anonymized metadata, browse axial slices and read voxel → millimetre → HU under the mouse.
    /// It also exposes the 3D texture that the volume renderer of epic E3 will consume.
    /// </summary>
    public sealed class StudyLoaderBehaviour : MonoBehaviour
    {
        [SerializeField]
        private string folder = string.Empty;

        private readonly List<string> _messages = new List<string>();
        private CancellationTokenSource _cancellation;
        private LoadSeriesResult _study;
        private Texture2D _sliceTexture;
        private WindowLevel _window = WindowLevel.SoftTissue;
        private int _slice;
        private float _progress;
        private bool _loading;
        private string _cursorInfo = string.Empty;

        public event Action<LoadSeriesResult, Texture3D> StudyLoaded;

        public Texture3D VolumeTexture { get; private set; }

        public LoadSeriesResult Study => _study;

        public async void Load(string path)
        {
            if (_loading)
            {
                return;
            }

            _loading = true;
            _progress = 0;
            _messages.Clear();
            _cancellation?.Cancel();
            _cancellation = new CancellationTokenSource();
            var token = _cancellation.Token;
            var progress = new Progress<double>(p => _progress = (float)p);

            try
            {
                var result = await Task.Run(
                    () => new LoadSeriesHandler(new FolderStudySource(path), new DicomPart10Reader()).Handle(progress, token),
                    token);
                if (this == null)
                {
                    return; // destroyed while loading
                }

                Show(result);
            }
            catch (InvalidStudyException e)
            {
                _messages.Add("No se pudo cargar el estudio: " + e.Message);
            }
            catch (OperationCanceledException)
            {
                _messages.Add("Carga cancelada.");
            }
            finally
            {
                _loading = false;
            }
        }

        private void Show(LoadSeriesResult result)
        {
            ReleaseTextures();
            _study = result;
            _messages.AddRange(result.Warnings);
            _slice = result.Volume.Geometry.Slices / 2;
            _sliceTexture = SliceImageFactory.CreateTarget(result.Volume);
            SliceImageFactory.Fill(_sliceTexture, result.Volume, _slice, _window);
            VolumeTexture = VolumeTextureFactory.Create(result.Volume);
            StudyLoaded?.Invoke(result, VolumeTexture);
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 360, Screen.height - 20), GUI.skin.box);
            GUILayout.Label("DicomVR - Sprint 1: carga de estudios DICOM");
            GUILayout.Label("Carpeta de la serie:");
            folder = GUILayout.TextField(folder);
            GUILayout.BeginHorizontal();
#if UNITY_EDITOR
            if (GUILayout.Button("Elegir...") && !_loading)
            {
                var chosen = UnityEditor.EditorUtility.OpenFolderPanel("Serie DICOM", folder, string.Empty);
                if (!string.IsNullOrEmpty(chosen))
                {
                    folder = chosen;
                }
            }
#endif
            GUI.enabled = !_loading;
            if (GUILayout.Button("Cargar"))
            {
                Load(folder);
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();

            if (_loading)
            {
                GUILayout.Label($"Cargando... {_progress * 100:0}%");
            }

            if (_study != null)
            {
                DrawMetadata();
                DrawWindowPresets();
                DrawSliceControls();
            }

            foreach (var message in _messages)
            {
                GUILayout.Label(message);
            }

            GUILayout.EndArea();

            if (_study != null)
            {
                DrawSlice();
            }
        }

        private void DrawMetadata()
        {
            var m = _study.Metadata;
            GUILayout.Label($"Estudio: {m.AnonymousStudyCode}  ({m.Modality}, {(m.StudyYear.HasValue ? m.StudyYear.Value.ToString() : "-")})");
            GUILayout.Label($"Serie: {m.SeriesDescription}");
            GUILayout.Label($"Tensor D×H×W: {m.Slices} × {m.Rows} × {m.Columns}");
            GUILayout.Label($"Vóxel (mm): {m.VoxelSizeMm}");
            GUILayout.Label($"HU: {m.MinHounsfield} .. {m.MaxHounsfield}");
        }

        private void DrawWindowPresets()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Pulmón"))
            {
                SetWindow(WindowLevel.Lung);
            }

            if (GUILayout.Button("Tejido blando"))
            {
                SetWindow(WindowLevel.SoftTissue);
            }

            if (GUILayout.Button("Hueso"))
            {
                SetWindow(WindowLevel.Bone);
            }

            GUILayout.EndHorizontal();
        }

        private void DrawSliceControls()
        {
            var slices = _study.Volume.Geometry.Slices;
            GUILayout.Label($"Corte axial k = {_slice} / {slices - 1}");
            var chosen = Mathf.RoundToInt(GUILayout.HorizontalSlider(_slice, 0, slices - 1));
            if (chosen != _slice)
            {
                _slice = chosen;
                SliceImageFactory.Fill(_sliceTexture, _study.Volume, _slice, _window);
            }

            GUILayout.Label(_cursorInfo);
        }

        private void DrawSlice()
        {
            var g = _study.Volume.Geometry;
            var side = Mathf.Min(Screen.width - 400, Screen.height - 20);
            var aspect = (float)(g.Rows * g.RowSpacing / (g.Columns * g.ColumnSpacing));
            var rect = new Rect(380, 10, side, side * aspect);
            if (rect.height > Screen.height - 20)
            {
                rect.height = Screen.height - 20;
                rect.width = rect.height / aspect;
            }

            GUI.DrawTexture(rect, _sliceTexture, ScaleMode.StretchToFill);

            var mouse = Event.current.mousePosition;
            if (!rect.Contains(mouse))
            {
                return;
            }

            // Viewport → voxel (topic 3.10), voxel → patient millimetres (topics 3.2 and 3.5).
            var row = (int)((mouse.y - rect.y) / rect.height * g.Rows);
            var column = (int)((mouse.x - rect.x) / rect.width * g.Columns);
            row = Mathf.Clamp(row, 0, g.Rows - 1);
            column = Mathf.Clamp(column, 0, g.Columns - 1);
            var mm = g.VoxelToPatient(new VoxelCoordinate(row, column, _slice));
            _cursorInfo = $"Vóxel (i={row}, j={column}, k={_slice}) → {mm} mm, HU = {_study.Volume[row, column, _slice]}";
        }

        private void SetWindow(WindowLevel window)
        {
            _window = window;
            SliceImageFactory.Fill(_sliceTexture, _study.Volume, _slice, _window);
        }

        private void OnDestroy()
        {
            _cancellation?.Cancel();
            ReleaseTextures();
        }

        private void ReleaseTextures()
        {
            if (_sliceTexture != null)
            {
                Destroy(_sliceTexture);
            }

            if (VolumeTexture != null)
            {
                Destroy(VolumeTexture);
            }

            _sliceTexture = null;
            VolumeTexture = null;
        }
    }
}
