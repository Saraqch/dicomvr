using System;
using System.Collections.Generic;
using DicomVR.Core.Domain.Volume;

namespace DicomVR.Core.Domain.Segmentation
{
    /// <summary>Voxels that belong to a structure, obtained by an HU threshold and 6-connectivity.</summary>
    public sealed class VoxelMask
    {
        private readonly bool[] _inside;

        private VoxelMask(VolumeGeometry geometry, bool[] inside)
        {
            Geometry = geometry;
            _inside = inside;
            foreach (var v in inside)
            {
                if (v)
                {
                    Count++;
                }
            }
        }

        public VolumeGeometry Geometry { get; }

        public long Count { get; }

        public double VolumeMm3 => Count * Geometry.ColumnSpacing * Geometry.RowSpacing * Geometry.SliceSpacing;

        public bool this[int index] => _inside[index];

        public static VoxelMask Threshold(HounsfieldVolume volume, int minimum, int maximum)
        {
            if (minimum > maximum)
            {
                throw new ArgumentException("The minimum threshold must not exceed the maximum.");
            }

            var voxels = volume.Voxels;
            var inside = new bool[voxels.Length];
            for (var n = 0; n < voxels.Length; n++)
            {
                inside[n] = voxels[n] >= minimum && voxels[n] <= maximum;
            }

            return new VoxelMask(volume.Geometry, inside);
        }

        /// <summary>Keeps only the region that contains the seed voxel; empty when the seed is outside.</summary>
        public VoxelMask ConnectedTo(VoxelCoordinate seed)
        {
            var g = Geometry;
            var kept = new bool[_inside.Length];
            if (g.Contains(seed))
            {
                var index = ((int)System.Math.Round(seed.Slice) * g.Rows + (int)System.Math.Round(seed.Row)) * g.Columns
                            + (int)System.Math.Round(seed.Column);
                if (_inside[index])
                {
                    Fill(index, kept);
                }
            }

            return new VoxelMask(g, kept);
        }

        /// <summary>Keeps only the region with the most voxels.</summary>
        public VoxelMask LargestRegion()
        {
            var visited = new bool[_inside.Length];
            long best = 0;
            var bestSeed = -1;
            for (var n = 0; n < _inside.Length; n++)
            {
                if (_inside[n] && !visited[n])
                {
                    var size = Fill(n, visited);
                    if (size > best)
                    {
                        best = size;
                        bestSeed = n;
                    }
                }
            }

            var kept = new bool[_inside.Length];
            if (bestSeed >= 0)
            {
                Fill(bestSeed, kept);
            }

            return new VoxelMask(Geometry, kept);
        }

        private long Fill(int seed, bool[] visited)
        {
            int w = Geometry.Columns, h = Geometry.Rows, d = Geometry.Slices;
            var pending = new Stack<int>();
            pending.Push(seed);
            visited[seed] = true;
            long size = 0;
            while (pending.Count > 0)
            {
                var n = pending.Pop();
                size++;
                var j = n % w;
                var i = n / w % h;
                var k = n / (w * h);
                Visit(j > 0, n - 1);
                Visit(j < w - 1, n + 1);
                Visit(i > 0, n - w);
                Visit(i < h - 1, n + w);
                Visit(k > 0, n - w * h);
                Visit(k < d - 1, n + w * h);
            }

            return size;

            void Visit(bool exists, int n)
            {
                if (exists && _inside[n] && !visited[n])
                {
                    visited[n] = true;
                    pending.Push(n);
                }
            }
        }
    }
}
