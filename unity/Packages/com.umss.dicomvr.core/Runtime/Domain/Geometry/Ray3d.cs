using DicomVR.Core.Domain.Math;

namespace DicomVR.Core.Domain.Geometry
{
    /// <summary>Half-line P(t) = Origin + t · Direction, with a unit direction.</summary>
    public readonly struct Ray3d
    {
        public readonly Vector3d Origin;
        public readonly Vector3d Direction;

        public Ray3d(Vector3d origin, Vector3d direction)
        {
            Origin = origin;
            Direction = direction.Normalized();
        }

        public Vector3d At(double t) => Origin + Direction * t;
    }
}
