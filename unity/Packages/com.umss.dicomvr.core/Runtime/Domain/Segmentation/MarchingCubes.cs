using System.Collections.Generic;
using DicomVR.Core.Domain.Geometry;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Volume;

namespace DicomVR.Core.Domain.Segmentation
{
    /// <summary>
    /// Marching cubes (Lorensen and Cline, 1987). The 256 cases are derived when the class loads: on each face
    /// of the cube, the surface joins the edge where the contour enters the structure with the edge where it
    /// leaves it; chaining those joints gives closed polygons that are split into triangles.
    /// </summary>
    public static class MarchingCubes
    {
        // Corner n has x = bit 0, y = bit 1, z = bit 2. Faces are listed counter-clockwise seen from outside.
        private static readonly int[][] Faces =
        {
            new[] { 0, 4, 6, 2 }, new[] { 1, 3, 7, 5 }, new[] { 0, 1, 5, 4 },
            new[] { 2, 6, 7, 3 }, new[] { 0, 2, 3, 1 }, new[] { 4, 5, 7, 6 },
        };

        // Each case: list of cube edges (low corner, high corner), three per triangle.
        private static readonly (int Low, int High)[][] Cases = BuildCases();

        /// <param name="step">Voxels per cube side; 2 halves the resolution of large structures.</param>
        public static TriangleMesh Extract(HounsfieldVolume volume, VoxelMask mask, int minimum, int maximum, int step = 1)
        {
            var g = volume.Geometry;
            var grid = new Grid(volume, mask, minimum, maximum);
            var vertices = new List<Vector3d>();
            var indices = new List<int>();
            var known = new Dictionary<long, int>();
            if (!grid.Bounds(out var lowJ, out var lowI, out var lowK, out var highJ, out var highI, out var highK))
            {
                return new TriangleMesh(new Vector3d[0], new int[0]);
            }

            var corner = new double[8];
            for (var k = lowK - step; k <= highK; k += step)
            {
                for (var i = lowI - step; i <= highI; i += step)
                {
                    for (var j = lowJ - step; j <= highJ; j += step)
                    {
                        var code = 0;
                        for (var n = 0; n < 8; n++)
                        {
                            corner[n] = grid.Value(j + (n & 1) * step, i + ((n >> 1) & 1) * step, k + (n >> 2) * step);
                            if (corner[n] > 0)
                            {
                                code |= 1 << n;
                            }
                        }

                        if (code == 0 || code == 255)
                        {
                            continue;
                        }

                        foreach (var (low, high) in Cases[code])
                        {
                            var key = EdgeKey(j, i, k, low, high, step, g);
                            if (!known.TryGetValue(key, out var index))
                            {
                                index = vertices.Count;
                                known.Add(key, index);
                                var t = corner[low] / (corner[low] - corner[high]);
                                t = System.Math.Max(0.02, System.Math.Min(0.98, t));
                                vertices.Add(g.VoxelToPatientMatrix.TransformPoint(new Vector3d(
                                    j + step * Mix(low & 1, high & 1, t),
                                    i + step * Mix((low >> 1) & 1, (high >> 1) & 1, t),
                                    k + step * Mix(low >> 2, high >> 2, t))));
                            }

                            indices.Add(index);
                        }
                    }
                }
            }

            return new TriangleMesh(vertices.ToArray(), indices.ToArray());
        }

        /// <summary>Moves each vertex towards the mean of its neighbours.</summary>
        public static TriangleMesh Smooth(TriangleMesh mesh, int iterations)
        {
            var current = (Vector3d[])mesh.Vertices.Clone();
            for (var pass = 0; pass < iterations; pass++)
            {
                var sum = new Vector3d[current.Length];
                var count = new int[current.Length];
                for (var n = 0; n < mesh.Indices.Length; n += 3)
                {
                    for (var c = 0; c < 3; c++)
                    {
                        var a = mesh.Indices[n + c];
                        var b = mesh.Indices[n + (c + 1) % 3];
                        sum[a] += current[b];
                        count[a]++;
                    }
                }

                var next = new Vector3d[current.Length];
                for (var n = 0; n < current.Length; n++)
                {
                    next[n] = count[n] == 0 ? current[n] : current[n] * 0.5 + sum[n] * (0.5 / count[n]);
                }

                current = next;
            }

            return new TriangleMesh(current, mesh.Indices);
        }

        private static double Mix(int a, int b, double t) => a + (b - a) * t;

        private static long EdgeKey(int j, int i, int k, int low, int high, int step, VolumeGeometry g)
        {
            var axis = high - low == 1 ? 0 : high - low == 2 ? 1 : 2;
            long x = j + (low & 1) * step + 2;
            long y = i + ((low >> 1) & 1) * step + 2;
            long z = k + (low >> 2) * step + 2;
            return ((z * (g.Rows + 8) + y) * (g.Columns + 8) + x) * 3 + axis;
        }

        private static (int Low, int High)[][] BuildCases()
        {
            var cases = new (int Low, int High)[256][];
            for (var code = 0; code < 256; code++)
            {
                var next = new Dictionary<(int, int), (int, int)>();
                foreach (var face in Faces)
                {
                    for (var n = 0; n < 4; n++)
                    {
                        if (IsInside(code, face[n]) || !IsInside(code, face[(n + 1) % 4]))
                        {
                            continue;
                        }

                        // The contour enters the structure between corners n and n + 1; find where it leaves.
                        var m = n + 1;
                        while (IsInside(code, face[(m + 1) % 4]))
                        {
                            m++;
                        }

                        next[Edge(face[n], face[(n + 1) % 4])] = Edge(face[m % 4], face[(m + 1) % 4]);
                    }
                }

                var triangles = new List<(int, int)>();
                while (next.Count > 0)
                {
                    var polygon = new List<(int, int)>();
                    var keys = new List<(int, int)>(next.Keys);
                    var edge = keys[0];
                    while (next.TryGetValue(edge, out var following))
                    {
                        polygon.Add(edge);
                        next.Remove(edge);
                        edge = following;
                    }

                    for (var n = 2; n < polygon.Count; n++)
                    {
                        triangles.Add(polygon[0]);
                        triangles.Add(polygon[n - 1]);
                        triangles.Add(polygon[n]);
                    }
                }

                cases[code] = triangles.ToArray();
            }

            return cases;
        }

        private static bool IsInside(int code, int corner) => (code & (1 << corner)) != 0;

        private static (int, int) Edge(int a, int b) => a < b ? (a, b) : (b, a);

        private sealed class Grid
        {
            private readonly HounsfieldVolume _volume;
            private readonly VoxelMask _mask;
            private readonly int _minimum;
            private readonly int _maximum;

            public Grid(HounsfieldVolume volume, VoxelMask mask, int minimum, int maximum)
            {
                _volume = volume;
                _mask = mask;
                _minimum = minimum;
                _maximum = maximum;
            }

            /// <summary>Positive inside the structure; its size says how far the HU value is from the threshold.</summary>
            public double Value(int j, int i, int k)
            {
                var g = _volume.Geometry;
                if (j < 0 || i < 0 || k < 0 || j >= g.Columns || i >= g.Rows || k >= g.Slices)
                {
                    return -1;
                }

                var index = (k * g.Rows + i) * g.Columns + j;
                var hu = _volume.Voxels[index];
                var margin = System.Math.Min(hu - _minimum, _maximum - hu);
                if (_mask[index])
                {
                    return margin + 0.5;
                }

                return margin < 0 ? margin - 0.5 : -0.5;
            }

            public bool Bounds(out int lowJ, out int lowI, out int lowK, out int highJ, out int highI, out int highK)
            {
                var g = _volume.Geometry;
                lowJ = lowI = lowK = int.MaxValue;
                highJ = highI = highK = -1;
                var index = 0;
                for (var k = 0; k < g.Slices; k++)
                {
                    for (var i = 0; i < g.Rows; i++)
                    {
                        for (var j = 0; j < g.Columns; j++, index++)
                        {
                            if (!_mask[index])
                            {
                                continue;
                            }

                            lowJ = System.Math.Min(lowJ, j);
                            lowI = System.Math.Min(lowI, i);
                            lowK = System.Math.Min(lowK, k);
                            highJ = System.Math.Max(highJ, j);
                            highI = System.Math.Max(highI, i);
                            highK = System.Math.Max(highK, k);
                        }
                    }
                }

                return highK >= 0;
            }
        }
    }
}
