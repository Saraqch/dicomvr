using System;

namespace DicomVR.Core.Domain.Math
{
    /// <summary>Unit quaternion for orientations without gimbal lock, with SLERP interpolation.</summary>
    public readonly struct Quaterniond
    {
        public readonly double W;
        public readonly double X;
        public readonly double Y;
        public readonly double Z;

        public Quaterniond(double w, double x, double y, double z)
        {
            W = w;
            X = x;
            Y = y;
            Z = z;
        }

        public static Quaterniond Identity => new Quaterniond(1, 0, 0, 0);

        public double Norm => System.Math.Sqrt(Dot(this, this));

        public Quaterniond Conjugate => new Quaterniond(W, -X, -Y, -Z);

        public static Quaterniond FromAxisAngle(Vector3d axis, double radians)
        {
            var u = axis.Normalized();
            var s = System.Math.Sin(radians / 2);
            return new Quaterniond(System.Math.Cos(radians / 2), u.X * s, u.Y * s, u.Z * s);
        }

        public static double Dot(Quaterniond a, Quaterniond b) => a.W * b.W + a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        /// <summary>Hamilton product: the rotation b followed by the rotation a.</summary>
        public static Quaterniond operator *(Quaterniond a, Quaterniond b) =>
            new Quaterniond(
                a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z,
                a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y,
                a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
                a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W);

        public Quaterniond Normalized()
        {
            var n = Norm;
            if (n < 1e-12)
            {
                throw new InvalidOperationException("Cannot normalize a zero quaternion.");
            }

            return new Quaterniond(W / n, X / n, Y / n, Z / n);
        }

        /// <summary>v' = q · v · q*.</summary>
        public Vector3d Rotate(Vector3d v)
        {
            var r = this * new Quaterniond(0, v.X, v.Y, v.Z) * Conjugate;
            return new Vector3d(r.X, r.Y, r.Z);
        }

        /// <summary>Spherical interpolation along the shortest arc.</summary>
        public static Quaterniond Slerp(Quaterniond a, Quaterniond b, double t)
        {
            var dot = Dot(a, b);
            if (dot < 0)
            {
                b = new Quaterniond(-b.W, -b.X, -b.Y, -b.Z);
                dot = -dot;
            }

            double wa;
            double wb;
            if (dot > 0.9995)
            {
                wa = 1 - t;
                wb = t;
            }
            else
            {
                var angle = System.Math.Acos(dot);
                var sin = System.Math.Sin(angle);
                wa = System.Math.Sin((1 - t) * angle) / sin;
                wb = System.Math.Sin(t * angle) / sin;
            }

            return new Quaterniond(
                wa * a.W + wb * b.W, wa * a.X + wb * b.X, wa * a.Y + wb * b.Y, wa * a.Z + wb * b.Z).Normalized();
        }
    }
}
