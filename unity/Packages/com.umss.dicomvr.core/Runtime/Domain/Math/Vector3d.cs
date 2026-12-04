using System;
using System.Globalization;

namespace DicomVR.Core.Domain.Math
{
    /// <summary>
    /// Immutable 3D vector in double precision (topic 3.3). Patient coordinates are millimetres.
    /// </summary>
    public readonly struct Vector3d : IEquatable<Vector3d>
    {
        public readonly double X;
        public readonly double Y;
        public readonly double Z;

        public Vector3d(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static Vector3d Zero => new Vector3d(0, 0, 0);
        public static Vector3d UnitX => new Vector3d(1, 0, 0);
        public static Vector3d UnitY => new Vector3d(0, 1, 0);
        public static Vector3d UnitZ => new Vector3d(0, 0, 1);

        public double Length => System.Math.Sqrt(Dot(this, this));

        public static Vector3d operator +(Vector3d a, Vector3d b) => new Vector3d(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vector3d operator -(Vector3d a, Vector3d b) => new Vector3d(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vector3d operator -(Vector3d a) => new Vector3d(-a.X, -a.Y, -a.Z);
        public static Vector3d operator *(Vector3d a, double s) => new Vector3d(a.X * s, a.Y * s, a.Z * s);
        public static Vector3d operator *(double s, Vector3d a) => a * s;

        public static double Dot(Vector3d a, Vector3d b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static Vector3d Cross(Vector3d a, Vector3d b) =>
            new Vector3d(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        public static double Distance(Vector3d a, Vector3d b) => (a - b).Length;

        public Vector3d Normalized()
        {
            var length = Length;
            if (length < 1e-12)
            {
                throw new InvalidOperationException("Cannot normalize a zero-length vector.");
            }

            return this * (1.0 / length);
        }

        public bool ApproximatelyEquals(Vector3d other, double tolerance) =>
            System.Math.Abs(X - other.X) <= tolerance &&
            System.Math.Abs(Y - other.Y) <= tolerance &&
            System.Math.Abs(Z - other.Z) <= tolerance;

        public bool Equals(Vector3d other) => X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z);
        public override bool Equals(object obj) => obj is Vector3d other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y, Z);

        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "({0:0.###}, {1:0.###}, {2:0.###})", X, Y, Z);
    }
}
