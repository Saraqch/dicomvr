using System;
using DicomVR.Core.Domain.Geometry;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Volume;

namespace DicomVR.Core.Domain.Rendering
{
    /// <summary>Finds the first visible voxel that a ray meets, to select points with the mouse or a controller.</summary>
    public static class VolumePicker
    {
        public static bool TryPick(
            HounsfieldVolume volume, Ray3d patientRay, Func<double, bool> isVisible, Plane3d? cut, out Vector3d pointMm)
        {
            pointMm = Vector3d.Zero;
            var g = volume.Geometry;
            var toVoxel = g.PatientToVoxelMatrix;
            var origin = toVoxel.TransformPoint(patientRay.Origin);
            var direction = toVoxel.TransformDirection(patientRay.Direction);
            var box = new Aabb(
                new Vector3d(-0.5, -0.5, -0.5),
                new Vector3d(g.Columns - 0.5, g.Rows - 0.5, g.Slices - 0.5));
            var scale = direction.Length;
            if (!box.Intersects(new Ray3d(origin, direction), out var near, out var far))
            {
                return false;
            }

            var step = 0.5 * System.Math.Min(g.ColumnSpacing, System.Math.Min(g.RowSpacing, g.SliceSpacing));
            for (var t = near / scale; t <= far / scale; t += step)
            {
                var p = patientRay.At(t);
                if (cut.HasValue && cut.Value.Hides(p))
                {
                    continue;
                }

                var v = origin + direction * t;
                var row = Clamp(v.Y, g.Rows);
                var column = Clamp(v.X, g.Columns);
                var slice = Clamp(v.Z, g.Slices);
                if (isVisible(volume[row, column, slice]))
                {
                    pointMm = p;
                    return true;
                }
            }

            return false;
        }

        private static int Clamp(double value, int count) =>
            System.Math.Max(0, System.Math.Min(count - 1, (int)System.Math.Round(value)));
    }
}
