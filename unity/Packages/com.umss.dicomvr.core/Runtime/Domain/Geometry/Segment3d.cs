using DicomVR.Core.Domain.Math;

namespace DicomVR.Core.Domain.Geometry
{
    /// <summary>Distances between points and segments, in the units of the points.</summary>
    public static class Segment3d
    {
        private const double Epsilon = 1e-12;

        public static double DistanceToPoint(Vector3d a, Vector3d b, Vector3d p)
        {
            var d = b - a;
            var squared = Vector3d.Dot(d, d);
            var t = squared < Epsilon ? 0 : Clamp01(Vector3d.Dot(p - a, d) / squared);
            return Vector3d.Distance(p, a + d * t);
        }

        /// <summary>Shortest distance between the segments p1-q1 and p2-q2.</summary>
        public static double Distance(Vector3d p1, Vector3d q1, Vector3d p2, Vector3d q2)
        {
            var d1 = q1 - p1;
            var d2 = q2 - p2;
            var r = p1 - p2;
            var a = Vector3d.Dot(d1, d1);
            var e = Vector3d.Dot(d2, d2);
            var f = Vector3d.Dot(d2, r);
            if (a < Epsilon)
            {
                return DistanceToPoint(p2, q2, p1);
            }

            if (e < Epsilon)
            {
                return DistanceToPoint(p1, q1, p2);
            }

            var c = Vector3d.Dot(d1, r);
            var b = Vector3d.Dot(d1, d2);
            var denominator = a * e - b * b;
            var s = denominator > Epsilon ? Clamp01((b * f - c * e) / denominator) : 0;
            var t = (b * s + f) / e;
            if (t < 0)
            {
                t = 0;
                s = Clamp01(-c / a);
            }
            else if (t > 1)
            {
                t = 1;
                s = Clamp01((b - c) / a);
            }

            return Vector3d.Distance(p1 + d1 * s, p2 + d2 * t);
        }

        private static double Clamp01(double value) => value < 0 ? 0 : value > 1 ? 1 : value;
    }
}
