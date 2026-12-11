using DicomVR.Core.Domain.Math;

namespace DicomVR.Core.Domain.Geometry
{
    /// <summary>Cutting plane n · p = d with a unit normal, in patient millimetres.</summary>
    public readonly struct Plane3d
    {
        public readonly Vector3d Normal;
        public readonly double Offset;

        public Plane3d(Vector3d normal, Vector3d point)
        {
            Normal = normal.Normalized();
            Offset = Vector3d.Dot(Normal, point);
        }

        /// <summary>Positive on the side the normal points to.</summary>
        public double SignedDistance(Vector3d p) => Vector3d.Dot(Normal, p) - Offset;

        public bool Hides(Vector3d p) => SignedDistance(p) > 0;
    }
}
