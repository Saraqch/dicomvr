using System.Collections.Generic;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Planning;
using DicomVR.Core.Domain.Rendering;
using DicomVR.Core.Domain.Volume;
using DicomVR.Unity.App;
using UnityEngine;
using UnityEngine.Rendering;

namespace DicomVR.Unity.Rendering
{
    /// <summary>Three-dimensional model of the study: volume, structures, needle, measurement and markers.</summary>
    public sealed class VolumeScene : MonoBehaviour
    {
        private const int TransferWidth = 512;

        private readonly List<GameObject> _plan = new List<GameObject>();
        private readonly Dictionary<CriticalStructure, Mesh> _meshes = new Dictionary<CriticalStructure, Mesh>();
        private AppState _state;
        private GameObject _cube;
        private Material _material;
        private Texture2D _transfer;
        private Texture3D _occupancy;
        private bool _showVolume = true;

        /// <summary>Parent of everything that moves with the patient model.</summary>
        public Transform Model { get; private set; }

        public bool ShowVolume
        {
            get => _showVolume;
            set
            {
                _showVolume = value;
                if (_cube != null)
                {
                    _cube.SetActive(value);
                }
            }
        }

        public void Bind(AppState state)
        {
            _state = state;
            Model = new GameObject("Patient model").transform;
            Model.SetParent(transform, false);
            state.StudyChanged += BuildVolume;
            state.VolumeChanged += UpdateVolume;
            state.PlanChanged += BuildPlan;
        }

        public void ResetPose()
        {
            Model.localPosition = Vector3.zero;
            Model.localRotation = Quaternion.identity;
            Model.localScale = Vector3.one;
        }

        /// <summary>First visible point of the patient under a ray of the scene.</summary>
        public bool TryPick(Ray worldRay, out Vector3d pointMm)
        {
            pointMm = Vector3d.Zero;
            if (!_state.HasStudy)
            {
                return false;
            }

            var ray = new Ray(
                Model.InverseTransformPoint(worldRay.origin), Model.InverseTransformDirection(worldRay.direction));
            return VolumePicker.TryPick(
                _state.Volume, _state.Space.ToPatient(ray),
                hu => _state.Transfer.Sample(hu).Opacity > 0.01, _state.CutPlane(), out pointMm);
        }

        private void BuildVolume()
        {
            if (_cube == null)
            {
                _cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _cube.name = "Volume";
                Destroy(_cube.GetComponent<Collider>());
                _cube.transform.SetParent(Model, false);
                _material = new Material(Resources.Load<Shader>("VolumeRaycast"));
                var renderer = _cube.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = _material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                _transfer = new Texture2D(TransferWidth, 1, TextureFormat.RGBAHalf, false, true)
                {
                    wrapMode = TextureWrapMode.Clamp,
                };
                _material.SetTexture("_Transfer", _transfer);
            }

            ResetPose();
            var g = _state.Volume.Geometry;
            var size = new Vector3(
                (float)(g.Columns * g.ColumnSpacing), (float)(g.Slices * g.SliceSpacing), (float)(g.Rows * g.RowSpacing));
            _cube.transform.localScale = size * (float)PatientSpace.UnitsPerMm;
            _cube.transform.localRotation = Quaternion.LookRotation(
                PatientSpace.Direction(g.ColumnDirection), PatientSpace.Direction(g.SliceNormal));
            _cube.SetActive(_showVolume);

            if (_occupancy != null)
            {
                Destroy(_occupancy);
            }

            var tree = _state.Octree;
            _occupancy = new Texture3D(tree.LeavesX, tree.LeavesY, tree.LeavesZ, TextureFormat.R8, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            const float leaf = MinMaxOctree.LeafSize;
            _material.SetTexture("_Volume", _state.VolumeTexture);
            _material.SetTexture("_Occupancy", _occupancy);
            _material.SetVector("_Dims", new Vector4(g.Columns, g.Slices, g.Rows));
            _material.SetVector("_SizeMm", size);
            _material.SetVector("_Leaves", new Vector4(tree.LeavesX, tree.LeavesY, tree.LeavesZ));
            _material.SetVector("_LeafScale", new Vector4(
                g.Columns / (leaf * tree.LeavesX), g.Rows / (leaf * tree.LeavesY), g.Slices / (leaf * tree.LeavesZ)));
            _material.SetFloat("_StepVoxels", 0.7f);
            UpdateVolume();
            BuildPlan();
        }

        private void UpdateVolume()
        {
            if (_cube == null)
            {
                return;
            }

            var colors = new Color[TransferWidth];
            for (var n = 0; n < TransferWidth; n++)
            {
                var p = _state.Transfer.Sample(n * 4096.0 / (TransferWidth - 1) - VolumeTextureFactory.HounsfieldOffset);
                colors[n] = new Color((float)p.Red, (float)p.Green, (float)p.Blue, (float)p.Opacity);
            }

            _transfer.SetPixels(colors);
            _transfer.Apply(false);
            _occupancy.SetPixelData(_state.Octree.VisibleLeaves(_state.Transfer), 0);
            _occupancy.Apply(false);

            var plane = new Vector4(0, 1, 0, 10);
            var cut = _state.CutPlane();
            if (cut.HasValue)
            {
                var normal = PatientSpace.Direction(cut.Value.Normal);
                var point = _state.Space.ToModel(cut.Value.Normal * cut.Value.Offset);
                var local = _cube.transform.localRotation;
                var scale = _cube.transform.localScale;
                var n = Vector3.Scale(Quaternion.Inverse(local) * normal, scale);
                plane = new Vector4(n.x, n.y, n.z, Vector3.Dot(normal, point));
            }

            _material.SetVector("_CutPlane", plane);
        }

        private void BuildPlan()
        {
            foreach (var o in _plan)
            {
                Destroy(o);
            }

            _plan.Clear();
            if (!_state.HasStudy)
            {
                return;
            }

            foreach (var item in _state.Structures)
            {
                var o = new GameObject(item.Structure.Name, typeof(MeshFilter), typeof(MeshRenderer));
                o.GetComponent<MeshFilter>().sharedMesh = MeshOf(item.Structure);
                o.GetComponent<MeshRenderer>().sharedMaterial = Solid(item.Color);
                Add(o);
            }

            var needleColor = NeedleColor(_state.Report);
            if (_state.Needle != null)
            {
                AddCylinder(_state.Needle.Entry, _state.Needle.Target, 2.5, needleColor);
            }

            AddSphere(_state.Entry, needleColor);
            AddSphere(_state.Target, new Color(0.2f, 0.6f, 1f));
            var measure = new Color(1f, 0.85f, 0.2f);
            AddSphere(_state.MeasureA, measure);
            AddSphere(_state.MeasureB, measure);
            if (_state.MeasureA.HasValue && _state.MeasureB.HasValue)
            {
                AddCylinder(_state.MeasureA.Value, _state.MeasureB.Value, 1.5, measure);
            }
        }

        public static Color NeedleColor(TrajectoryReport report)
        {
            if (report == null || report.Status == TrajectoryStatus.NotVerified)
            {
                return new Color(0.75f, 0.75f, 0.78f);
            }

            return report.IsSafe ? new Color(0.16f, 0.72f, 0.36f) : new Color(0.93f, 0.2f, 0.18f);
        }

        public static Material Solid(Color color) =>
            new Material(Resources.Load<Shader>("Solid")) { color = color };

        private Mesh MeshOf(CriticalStructure structure)
        {
            if (_meshes.TryGetValue(structure, out var mesh))
            {
                return mesh;
            }

            var vertices = new Vector3[structure.Mesh.Vertices.Length];
            for (var n = 0; n < vertices.Length; n++)
            {
                vertices[n] = _state.Space.ToModel(structure.Mesh.Vertices[n]);
            }

            mesh = new Mesh { indexFormat = IndexFormat.UInt32, vertices = vertices, triangles = structure.Mesh.Indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _meshes.Add(structure, mesh);
            return mesh;
        }

        private void AddSphere(Vector3d? mm, Color color)
        {
            if (!mm.HasValue)
            {
                return;
            }

            var o = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            o.transform.localPosition = _state.Space.ToModel(mm.Value);
            o.transform.localScale = Vector3.one * (float)(7 * PatientSpace.UnitsPerMm);
            Paint(o, color);
        }

        private void AddCylinder(Vector3d from, Vector3d to, double diameterMm, Color color)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var a = _state.Space.ToModel(from);
            var b = _state.Space.ToModel(to);
            var width = (float)(diameterMm * PatientSpace.UnitsPerMm);
            o.transform.localPosition = (a + b) / 2;
            o.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            o.transform.localScale = new Vector3(width, Vector3.Distance(a, b) / 2, width);
            Paint(o, color);
        }

        private void Paint(GameObject o, Color color)
        {
            Destroy(o.GetComponent<Collider>());
            o.GetComponent<MeshRenderer>().sharedMaterial =
                new Material(Resources.Load<Shader>("Overlay")) { color = color };
            Add(o);
        }

        private void Add(GameObject o)
        {
            o.transform.SetParent(Model, false);
            _plan.Add(o);
        }
    }
}
