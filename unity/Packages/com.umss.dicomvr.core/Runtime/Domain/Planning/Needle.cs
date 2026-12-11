using System;
using DicomVR.Core.Domain.Math;

namespace DicomVR.Core.Domain.Planning
{
    /// <summary>Straight needle path from the skin entry to the target, in patient millimetres.</summary>
    public sealed class Needle
    {
        public Needle(Vector3d entry, Vector3d target)
        {
            if (Vector3d.Distance(entry, target) < 1e-6)
            {
                throw new ArgumentException("La entrada y el objetivo deben ser puntos distintos.");
            }

            Entry = entry;
            Target = target;
        }

        public Vector3d Entry { get; }

        public Vector3d Target { get; }

        public double LengthMm => Vector3d.Distance(Entry, Target);

        /// <summary>Angle between two needles, from 0 to 180 degrees.</summary>
        public double AngleDegrees(Needle other)
        {
            var cosine = Vector3d.Dot((Target - Entry).Normalized(), (other.Target - other.Entry).Normalized());
            return System.Math.Acos(System.Math.Max(-1, System.Math.Min(1, cosine))) * 180 / System.Math.PI;
        }
    }
}
