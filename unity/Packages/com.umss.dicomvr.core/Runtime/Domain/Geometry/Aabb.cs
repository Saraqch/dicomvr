using System;
using DicomVR.Core.Domain.Math;

namespace DicomVR.Core.Domain.Geometry
{
    /// <summary>Axis-aligned box with the slab method for ray-box intersection.</summary>
    public readonly struct Aabb
    {
        public readonly Vector3d Min;
        public readonly Vector3d Max;

        public Aabb(Vector3d min, Vector3d max)
        {
            if (min.X > max.X || min.Y > max.Y || min.Z > max.Z)
            {
                throw new ArgumentException("The minimum corner must not exceed the maximum corner.");
            }

            Min = min;
            Max = max;
        }

        public bool Contains(Vector3d p) =>
            p.X >= Min.X && p.X <= Max.X && p.Y >= Min.Y && p.Y <= Max.Y && p.Z >= Min.Z && p.Z <= Max.Z;

        public bool Intersects(Ray3d ray, out double near, out double far)
        {
            near = 0;
            far = double.PositiveInfinity;
            return Slab(ray.Origin.X, ray.Direction.X, Min.X, Max.X, ref near, ref far) &&
                   Slab(ray.Origin.Y, ray.Direction.Y, Min.Y, Max.Y, ref near, ref far) &&
                   Slab(ray.Origin.Z, ray.Direction.Z, Min.Z, Max.Z, ref near, ref far);
        }

        private static bool Slab(double origin, double direction, double min, double max, ref double near, ref double far)
        {
            if (System.Math.Abs(direction) < 1e-12)
            {
                return origin >= min && origin <= max;
            }

            var t0 = (min - origin) / direction;
            var t1 = (max - origin) / direction;
            near = System.Math.Max(near, System.Math.Min(t0, t1));
            far = System.Math.Min(far, System.Math.Max(t0, t1));
            return near <= far;
        }
    }
}
