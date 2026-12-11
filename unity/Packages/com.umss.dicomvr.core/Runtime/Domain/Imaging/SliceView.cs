using System;
using DicomVR.Core.Domain.Volume;

namespace DicomVR.Core.Domain.Imaging
{
    public enum SliceAxis
    {
        Axial,
        Coronal,
        Sagittal,
    }

    /// <summary>
    /// Multiplanar reformatting: relates the pixels of an axial, coronal or sagittal image with voxels.
    /// Image rows grow downwards; coronal and sagittal images show the head at the top.
    /// </summary>
    public sealed class SliceView
    {
        private readonly VolumeGeometry _geometry;

        public SliceView(VolumeGeometry geometry, SliceAxis axis)
        {
            _geometry = geometry ?? throw new ArgumentNullException(nameof(geometry));
            Axis = axis;
        }

        public SliceAxis Axis { get; }

        public int Width => Axis == SliceAxis.Sagittal ? _geometry.Rows : _geometry.Columns;

        public int Height => Axis == SliceAxis.Axial ? _geometry.Rows : _geometry.Slices;

        public int SliceCount => Axis == SliceAxis.Axial ? _geometry.Slices
            : Axis == SliceAxis.Coronal ? _geometry.Rows : _geometry.Columns;

        public double WidthMm => Axis == SliceAxis.Sagittal
            ? _geometry.Rows * _geometry.RowSpacing : _geometry.Columns * _geometry.ColumnSpacing;

        public double HeightMm => Axis == SliceAxis.Axial
            ? _geometry.Rows * _geometry.RowSpacing : _geometry.Slices * _geometry.SliceSpacing;

        /// <summary>Height / width on screen, so anisotropic voxels do not look stretched.</summary>
        public double Aspect => HeightMm / WidthMm;

        public int ClampSlice(int slice) => slice < 0 ? 0 : slice >= SliceCount ? SliceCount - 1 : slice;

        public VoxelCoordinate VoxelAt(int x, int y, int slice)
        {
            switch (Axis)
            {
                case SliceAxis.Axial:
                    return new VoxelCoordinate(y, x, slice);
                case SliceAxis.Coronal:
                    return new VoxelCoordinate(slice, x, _geometry.Slices - 1 - y);
                default:
                    return new VoxelCoordinate(x, slice, _geometry.Slices - 1 - y);
            }
        }

        /// <summary>Pixel and slice of this view where a voxel is seen.</summary>
        public void Locate(VoxelCoordinate v, out double x, out double y, out int slice)
        {
            switch (Axis)
            {
                case SliceAxis.Axial:
                    x = v.Column;
                    y = v.Row;
                    slice = ClampSlice((int)System.Math.Round(v.Slice));
                    break;
                case SliceAxis.Coronal:
                    x = v.Column;
                    y = _geometry.Slices - 1 - v.Slice;
                    slice = ClampSlice((int)System.Math.Round(v.Row));
                    break;
                default:
                    x = v.Row;
                    y = _geometry.Slices - 1 - v.Slice;
                    slice = ClampSlice((int)System.Math.Round(v.Column));
                    break;
            }
        }

        /// <summary>Copies the HU values of one slice, row by row.</summary>
        public void Extract(HounsfieldVolume volume, int slice, short[] target)
        {
            if (target.Length != Width * Height)
            {
                throw new ArgumentException("The target must have Width × Height values.", nameof(target));
            }

            slice = ClampSlice(slice);
            var voxels = volume.Voxels;
            int w = _geometry.Columns, h = _geometry.Rows, d = _geometry.Slices;
            int start, stepX, stepY;
            switch (Axis)
            {
                case SliceAxis.Axial:
                    start = slice * h * w;
                    stepX = 1;
                    stepY = w;
                    break;
                case SliceAxis.Coronal:
                    start = ((d - 1) * h + slice) * w;
                    stepX = 1;
                    stepY = -h * w;
                    break;
                default:
                    start = (d - 1) * h * w + slice;
                    stepX = w;
                    stepY = -h * w;
                    break;
            }

            var n = 0;
            for (var y = 0; y < Height; y++)
            {
                var index = start + y * stepY;
                for (var x = 0; x < Width; x++, index += stepX)
                {
                    target[n++] = voxels[index];
                }
            }
        }
    }
}
