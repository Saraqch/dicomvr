using DicomVR.Core.Domain.Math;

namespace DicomVR.Core.Domain.Geometry
{
    /// <summary>Triangle with Möller-Trumbore intersection and exact distance to a segment.</summary>
    public readonly struct Triangle3d
    {
        private const double Epsilon = 1e-9;

        public readonly Vector3d A;
        public readonly Vector3d B;
        public readonly Vector3d C;

        public Triangle3d(Vector3d a, Vector3d b, Vector3d c)
        {
            A = a;
            B = b;
            C = c;
        }

        /// <summary>Möller-Trumbore. Direction does not need to be normalized; t is measured in its units.</summary>
        public bool Intersects(Vector3d origin, Vector3d direction, out double t)
        {
            t = 0;
            var e1 = B - A;
            var e2 = C - A;
            var p = Vector3d.Cross(direction, e2);
            var det = Vector3d.Dot(e1, p);
            if (System.Math.Abs(det) < Epsilon)
            {
                return false;
            }

            var inverse = 1.0 / det;
            var s = origin - A;
            var u = Vector3d.Dot(s, p) * inverse;
            if (u < -Epsilon || u > 1 + Epsilon)
            {
                return false;
            }

            var q = Vector3d.Cross(s, e1);
            var v = Vector3d.Dot(direction, q) * inverse;
            if (v < -Epsilon || u + v > 1 + Epsilon)
            {
                return false;
            }

            t = Vector3d.Dot(e2, q) * inverse;
            return t >= 0;
        }

        public double DistanceToPoint(Vector3d p)
        {
            var normal = Vector3d.Cross(B - A, C - A);
            var length = normal.Length;
            if (length > Epsilon)
            {
                var unit = normal * (1.0 / length);
                var height = Vector3d.Dot(p - A, unit);
                var foot = p - unit * height;
                if (SameSide(A, B, foot, unit) && SameSide(B, C, foot, unit) && SameSide(C, A, foot, unit))
                {
                    return System.Math.Abs(height);
                }
            }

            return System.Math.Min(
                Segment3d.DistanceToPoint(A, B, p),
                System.Math.Min(Segment3d.DistanceToPoint(B, C, p), Segment3d.DistanceToPoint(C, A, p)));
        }

        public double DistanceToSegment(Vector3d from, Vector3d to)
        {
            if (Intersects(from, to - from, out var t) && t <= 1)
            {
                return 0;
            }

            var best = System.Math.Min(DistanceToPoint(from), DistanceToPoint(to));
            best = System.Math.Min(best, Segment3d.Distance(from, to, A, B));
            best = System.Math.Min(best, Segment3d.Distance(from, to, B, C));
            return System.Math.Min(best, Segment3d.Distance(from, to, C, A));
        }

        private static bool SameSide(Vector3d from, Vector3d to, Vector3d p, Vector3d normal) =>
            Vector3d.Dot(Vector3d.Cross(to - from, p - from), normal) >= 0;
    }
}
