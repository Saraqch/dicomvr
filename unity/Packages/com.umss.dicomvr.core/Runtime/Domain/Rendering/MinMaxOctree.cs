using System;
using System.Collections.Generic;
using DicomVR.Core.Domain.Volume;

namespace DicomVR.Core.Domain.Rendering
{
    /// <summary>
    /// Octree over the volume that stores the minimum and maximum HU of each block. The renderer skips the
    /// blocks that the transfer function makes fully transparent. Leaves have 8 voxels per side.
    /// </summary>
    public sealed class MinMaxOctree
    {
        public const int LeafSize = 8;

        private readonly List<Level> _levels = new List<Level>();

        public MinMaxOctree(HounsfieldVolume volume)
        {
            if (volume == null)
            {
                throw new ArgumentNullException(nameof(volume));
            }

            _levels.Add(BuildLeaves(volume));
            while (_levels[_levels.Count - 1].Count > 1)
            {
                _levels.Add(BuildParents(_levels[_levels.Count - 1]));
            }
        }

        public int LeavesX => _levels[0].X;
        public int LeavesY => _levels[0].Y;
        public int LeavesZ => _levels[0].Z;
        public int Depth => _levels.Count;

        public short RootMinimum => _levels[_levels.Count - 1].Min[0];
        public short RootMaximum => _levels[_levels.Count - 1].Max[0];

        /// <summary>One byte per leaf: 255 when it must be drawn, 0 when it can be skipped.</summary>
        public byte[] VisibleLeaves(TransferFunction function)
        {
            var visible = new byte[_levels[0].Count];
            Visit(_levels.Count - 1, 0, 0, 0, function, visible);
            return visible;
        }

        private void Visit(int depth, int x, int y, int z, TransferFunction function, byte[] visible)
        {
            var level = _levels[depth];
            if (x >= level.X || y >= level.Y || z >= level.Z)
            {
                return;
            }

            var n = level.Index(x, y, z);
            if (!function.IsVisible(level.Min[n], level.Max[n]))
            {
                return; // the whole branch is transparent
            }

            if (depth == 0)
            {
                visible[n] = 255;
                return;
            }

            for (var child = 0; child < 8; child++)
            {
                Visit(depth - 1, 2 * x + (child & 1), 2 * y + ((child >> 1) & 1), 2 * z + (child >> 2), function, visible);
            }
        }

        private static Level BuildLeaves(HounsfieldVolume volume)
        {
            var g = volume.Geometry;
            var level = new Level(Blocks(g.Columns), Blocks(g.Rows), Blocks(g.Slices));
            for (var z = 0; z < level.Z; z++)
            {
                for (var y = 0; y < level.Y; y++)
                {
                    for (var x = 0; x < level.X; x++)
                    {
                        Scan(volume, x, y, z, out var min, out var max);
                        var n = level.Index(x, y, z);
                        level.Min[n] = min;
                        level.Max[n] = max;
                    }
                }
            }

            return level;
        }

        // Includes one extra voxel per side because the GPU interpolates between neighbours.
        private static void Scan(HounsfieldVolume volume, int x, int y, int z, out short min, out short max)
        {
            var g = volume.Geometry;
            var voxels = volume.Voxels;
            min = short.MaxValue;
            max = short.MinValue;
            var j0 = System.Math.Max(0, x * LeafSize - 1);
            var j1 = System.Math.Min(g.Columns - 1, (x + 1) * LeafSize);
            var i0 = System.Math.Max(0, y * LeafSize - 1);
            var i1 = System.Math.Min(g.Rows - 1, (y + 1) * LeafSize);
            var k0 = System.Math.Max(0, z * LeafSize - 1);
            var k1 = System.Math.Min(g.Slices - 1, (z + 1) * LeafSize);
            for (var k = k0; k <= k1; k++)
            {
                for (var i = i0; i <= i1; i++)
                {
                    var line = (k * g.Rows + i) * g.Columns;
                    for (var j = j0; j <= j1; j++)
                    {
                        var v = voxels[line + j];
                        if (v < min)
                        {
                            min = v;
                        }

                        if (v > max)
                        {
                            max = v;
                        }
                    }
                }
            }
        }

        private static Level BuildParents(Level children)
        {
            var level = new Level((children.X + 1) / 2, (children.Y + 1) / 2, (children.Z + 1) / 2);
            for (var n = 0; n < level.Count; n++)
            {
                level.Min[n] = short.MaxValue;
                level.Max[n] = short.MinValue;
            }

            for (var z = 0; z < children.Z; z++)
            {
                for (var y = 0; y < children.Y; y++)
                {
                    for (var x = 0; x < children.X; x++)
                    {
                        var c = children.Index(x, y, z);
                        var n = level.Index(x / 2, y / 2, z / 2);
                        level.Min[n] = System.Math.Min(level.Min[n], children.Min[c]);
                        level.Max[n] = System.Math.Max(level.Max[n], children.Max[c]);
                    }
                }
            }

            return level;
        }

        private static int Blocks(int voxels) => (voxels + LeafSize - 1) / LeafSize;

        private sealed class Level
        {
            public readonly int X;
            public readonly int Y;
            public readonly int Z;
            public readonly short[] Min;
            public readonly short[] Max;

            public Level(int x, int y, int z)
            {
                X = x;
                Y = y;
                Z = z;
                Min = new short[x * y * z];
                Max = new short[x * y * z];
            }

            public int Count => Min.Length;

            public int Index(int x, int y, int z) => (z * Y + y) * X + x;
        }
    }
}
