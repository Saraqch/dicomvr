using System;
using System.Collections.Generic;
using System.Linq;
using DicomVR.Core.Application.Features.LoadSeries;
using DicomVR.Core.Domain.Geometry;
using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Planning;
using DicomVR.Core.Domain.Rendering;
using DicomVR.Core.Domain.Volume;
using DicomVR.Unity.Rendering;
using UnityEngine;
using TransferFunction = DicomVR.Core.Domain.Rendering.TransferFunction;

namespace DicomVR.Unity.App
{
    public enum CutMode
    {
        None,
        Axial,
        Free,
    }

    /// <summary>Structure with the colour used to draw it.</summary>
    public sealed class StructureItem
    {
        public CriticalStructure Structure;
        public Color Color;
    }

    /// <summary>What the user loaded and planned. Screens read it and change it through its methods.</summary>
    public sealed class AppState
    {
        private static readonly Color[] Palette =
        {
            new Color(0.93f, 0.33f, 0.31f), new Color(0.95f, 0.70f, 0.22f), new Color(0.26f, 0.62f, 0.95f),
            new Color(0.40f, 0.74f, 0.42f), new Color(0.67f, 0.45f, 0.86f),
        };

        public event Action StudyChanged = delegate { };
        public event Action SlicesChanged = delegate { };
        public event Action VolumeChanged = delegate { };
        public event Action PlanChanged = delegate { };

        public LoadSeriesResult Study { get; private set; }
        public double LoadSeconds { get; private set; }
        public Texture3D VolumeTexture { get; private set; }
        public MinMaxOctree Octree { get; private set; }
        public PatientSpace Space { get; private set; }

        public WindowLevel Window { get; private set; } = WindowLevel.SoftTissue;
        public VoxelCoordinate Cursor { get; private set; }

        public TransferFunction Transfer { get; private set; } = TransferFunction.SoftTissue();
        public int TransferPreset { get; private set; } = 1;

        public CutMode Cut { get; private set; }
        public double CutPosition { get; private set; }
        public double CutAngle { get; private set; } = 30;

        public List<StructureItem> Structures { get; } = new List<StructureItem>();
        public Vector3d? Entry { get; private set; }
        public Vector3d? Target { get; private set; }
        public Needle Needle { get; private set; }
        public TrajectoryReport Report { get; private set; }
        public Vector3d? MeasureA { get; private set; }
        public Vector3d? MeasureB { get; private set; }

        public bool HasStudy => Study != null;

        public HounsfieldVolume Volume => Study?.Volume;

        public Vector3d CursorMm => Volume.Geometry.VoxelToPatient(Cursor);

        public void SetStudy(LoadSeriesResult study, double seconds)
        {
            if (VolumeTexture != null)
            {
                UnityEngine.Object.Destroy(VolumeTexture);
            }

            Study = study;
            LoadSeconds = seconds;
            var g = study.Volume.Geometry;
            VolumeTexture = VolumeTextureFactory.Create(study.Volume);
            Octree = new MinMaxOctree(study.Volume);
            Space = new PatientSpace(g);
            Cursor = new VoxelCoordinate(g.Rows / 2, g.Columns / 2, g.Slices / 2);
            Cut = CutMode.None;
            CutPosition = 0;
            Structures.Clear();
            Entry = Target = MeasureA = MeasureB = null;
            Needle = null;
            Report = null;
            StudyChanged();
        }

        public void SetWindow(double level, double width)
        {
            Window = new WindowLevel(level, Math.Max(1, width));
            SlicesChanged();
        }

        public void SetCursor(VoxelCoordinate v)
        {
            var g = Volume.Geometry;
            Cursor = new VoxelCoordinate(
                Clamp(v.Row, g.Rows), Clamp(v.Column, g.Columns), Clamp(v.Slice, g.Slices));
            SlicesChanged();
        }

        public int HounsfieldAt(Vector3d mm)
        {
            var v = Volume.Geometry.PatientToVoxel(mm);
            var g = Volume.Geometry;
            return Volume[(int)Clamp(v.Row, g.Rows), (int)Clamp(v.Column, g.Columns), (int)Clamp(v.Slice, g.Slices)];
        }

        public void SetTransferPreset(int preset)
        {
            TransferPreset = preset;
            Transfer = preset == 0 ? TransferFunction.Bone()
                : preset == 1 ? TransferFunction.SoftTissue() : TransferFunction.Lung();
            VolumeChanged();
        }

        public void MoveTransferPoint(int index, double hu, double opacity)
        {
            Transfer.MovePoint(index, hu, opacity);
            VolumeChanged();
        }

        public void SetCut(CutMode mode, double position, double angle)
        {
            Cut = mode;
            CutPosition = position;
            CutAngle = angle;
            VolumeChanged();
        }

        /// <summary>Cutting plane in patient millimetres, or null when there is no cut.</summary>
        public Plane3d? CutPlane()
        {
            if (Cut == CutMode.None || !HasStudy)
            {
                return null;
            }

            var normal = Vector3d.UnitZ;
            if (Cut == CutMode.Free)
            {
                var tilt = Quaterniond.FromAxisAngle(Vector3d.UnitX, CutAngle * Math.PI / 180);
                normal = tilt.Rotate(Vector3d.UnitZ);
            }

            return new Plane3d(normal, Space.ToPatient(Vector3.zero) + normal * CutPosition);
        }

        public void AddStructure(CriticalStructure structure)
        {
            Structures.RemoveAll(s => s.Structure.Name == structure.Name);
            var color = Palette.FirstOrDefault(c => Structures.All(s => s.Color != c));
            Structures.Add(new StructureItem { Structure = structure, Color = color == default ? Palette[0] : color });
            Verify();
        }

        public void RemoveStructure(StructureItem item)
        {
            Structures.Remove(item);
            Verify();
        }

        /// <exception cref="ArgumentException">The entry and the target are the same point.</exception>
        public void SetEntry(Vector3d mm) => SetNeedle(mm, Target);

        /// <exception cref="ArgumentException">The entry and the target are the same point.</exception>
        public void SetTarget(Vector3d mm) => SetNeedle(Entry, mm);

        /// <summary>Adds a point of the measurement; a third point starts a new one.</summary>
        public void Measure(Vector3d mm)
        {
            if (MeasureA == null || MeasureB != null)
            {
                MeasureA = mm;
                MeasureB = null;
            }
            else
            {
                MeasureB = mm;
            }

            PlanChanged();
        }

        public void SetMeasurement(Vector3d? a, Vector3d? b)
        {
            MeasureA = a;
            MeasureB = b;
            PlanChanged();
        }

        public void SetNeedle(Vector3d? entry, Vector3d? target)
        {
            var needle = entry.HasValue && target.HasValue ? new Needle(entry.Value, target.Value) : null;
            Entry = entry;
            Target = target;
            Needle = needle;
            Verify();
        }

        private void Verify()
        {
            Report = Needle == null ? null : TrajectoryVerifier.Verify(Needle, Structures.Select(s => s.Structure));
            PlanChanged();
        }

        private static double Clamp(double value, int count) => Math.Max(0, Math.Min(count - 1, Math.Round(value)));
    }
}
