using System;

namespace DicomVR.Core.Domain.Math
{
    /// <summary>
    /// Immutable 4x4 matrix in row-major order for homogeneous coordinates (topics 3.4 and 3.5).
    /// Points are column vectors: p' = M * (x, y, z, 1).
    /// </summary>
    public sealed class Matrix4x4d
    {
        private const double SingularTolerance = 1e-12;
        private readonly double[] _m;

        private Matrix4x4d(double[] values)
        {
            _m = values;
        }

        public static Matrix4x4d Identity => FromRowMajor(
            1, 0, 0, 0,
            0, 1, 0, 0,
            0, 0, 1, 0,
            0, 0, 0, 1);

        public static Matrix4x4d FromRowMajor(params double[] values)
        {
            if (values == null || values.Length != 16)
            {
                throw new ArgumentException("A 4x4 matrix needs exactly 16 values.", nameof(values));
            }

            return new Matrix4x4d((double[])values.Clone());
        }

        /// <summary>Builds an affine matrix whose columns are the three axes and the translation.</summary>
        public static Matrix4x4d FromColumns(Vector3d xAxis, Vector3d yAxis, Vector3d zAxis, Vector3d translation) =>
            FromRowMajor(
                xAxis.X, yAxis.X, zAxis.X, translation.X,
                xAxis.Y, yAxis.Y, zAxis.Y, translation.Y,
                xAxis.Z, yAxis.Z, zAxis.Z, translation.Z,
                0, 0, 0, 1);

        public double this[int row, int column]
        {
            get
            {
                if (row < 0 || row > 3 || column < 0 || column > 3)
                {
                    throw new ArgumentOutOfRangeException(nameof(row), "Row and column must be in 0..3.");
                }

                return _m[row * 4 + column];
            }
        }

        public Vector3d TransformPoint(Vector3d p)
        {
            var x = _m[0] * p.X + _m[1] * p.Y + _m[2] * p.Z + _m[3];
            var y = _m[4] * p.X + _m[5] * p.Y + _m[6] * p.Z + _m[7];
            var z = _m[8] * p.X + _m[9] * p.Y + _m[10] * p.Z + _m[11];
            var w = _m[12] * p.X + _m[13] * p.Y + _m[14] * p.Z + _m[15];
            if (System.Math.Abs(w) < SingularTolerance)
            {
                throw new InvalidOperationException("Homogeneous coordinate w is zero; the point is at infinity.");
            }

            return w == 1.0 ? new Vector3d(x, y, z) : new Vector3d(x / w, y / w, z / w);
        }

        /// <summary>Transforms a direction (w = 0): the translation is ignored.</summary>
        public Vector3d TransformDirection(Vector3d d) =>
            new Vector3d(
                _m[0] * d.X + _m[1] * d.Y + _m[2] * d.Z,
                _m[4] * d.X + _m[5] * d.Y + _m[6] * d.Z,
                _m[8] * d.X + _m[9] * d.Y + _m[10] * d.Z);

        public static Matrix4x4d operator *(Matrix4x4d a, Matrix4x4d b)
        {
            var r = new double[16];
            for (var row = 0; row < 4; row++)
            {
                for (var col = 0; col < 4; col++)
                {
                    double sum = 0;
                    for (var k = 0; k < 4; k++)
                    {
                        sum += a._m[row * 4 + k] * b._m[k * 4 + col];
                    }

                    r[row * 4 + col] = sum;
                }
            }

            return new Matrix4x4d(r);
        }

        /// <summary>General inverse by Gauss-Jordan elimination with partial pivoting.</summary>
        public Matrix4x4d Inverse()
        {
            var a = (double[])_m.Clone();
            var inv = (double[])Identity._m.Clone();

            for (var col = 0; col < 4; col++)
            {
                var pivot = col;
                for (var row = col + 1; row < 4; row++)
                {
                    if (System.Math.Abs(a[row * 4 + col]) > System.Math.Abs(a[pivot * 4 + col]))
                    {
                        pivot = row;
                    }
                }

                if (System.Math.Abs(a[pivot * 4 + col]) < SingularTolerance)
                {
                    throw new InvalidOperationException("The matrix is singular and has no inverse.");
                }

                SwapRows(a, col, pivot);
                SwapRows(inv, col, pivot);

                var diagonal = a[col * 4 + col];
                for (var k = 0; k < 4; k++)
                {
                    a[col * 4 + k] /= diagonal;
                    inv[col * 4 + k] /= diagonal;
                }

                for (var row = 0; row < 4; row++)
                {
                    if (row == col)
                    {
                        continue;
                    }

                    var factor = a[row * 4 + col];
                    for (var k = 0; k < 4; k++)
                    {
                        a[row * 4 + k] -= factor * a[col * 4 + k];
                        inv[row * 4 + k] -= factor * inv[col * 4 + k];
                    }
                }
            }

            return new Matrix4x4d(inv);
        }

        public bool ApproximatelyEquals(Matrix4x4d other, double tolerance)
        {
            for (var i = 0; i < 16; i++)
            {
                if (System.Math.Abs(_m[i] - other._m[i]) > tolerance)
                {
                    return false;
                }
            }

            return true;
        }

        public double[] ToRowMajorArray() => (double[])_m.Clone();

        private static void SwapRows(double[] m, int r1, int r2)
        {
            if (r1 == r2)
            {
                return;
            }

            for (var k = 0; k < 4; k++)
            {
                var tmp = m[r1 * 4 + k];
                m[r1 * 4 + k] = m[r2 * 4 + k];
                m[r2 * 4 + k] = tmp;
            }
        }
    }
}
