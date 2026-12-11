using System;
using System.Collections.Generic;

namespace DicomVR.Core.Domain.Rendering
{
    /// <summary>Control point: HU value, colour (0..1) and opacity (0..1).</summary>
    public struct TransferPoint
    {
        public double Hounsfield;
        public double Opacity;
        public double Red;
        public double Green;
        public double Blue;

        public TransferPoint(double hounsfield, double opacity, double red, double green, double blue)
        {
            Hounsfield = hounsfield;
            Opacity = opacity;
            Red = red;
            Green = green;
            Blue = blue;
        }
    }

    /// <summary>Editable piecewise-linear function that gives each HU value a colour and an opacity.</summary>
    public sealed class TransferFunction
    {
        public const double MinimumGap = 5;

        private readonly TransferPoint[] _points;

        public TransferFunction(params TransferPoint[] points)
        {
            if (points == null || points.Length < 2)
            {
                throw new ArgumentException("A transfer function needs at least two points.", nameof(points));
            }

            for (var n = 1; n < points.Length; n++)
            {
                if (points[n].Hounsfield <= points[n - 1].Hounsfield)
                {
                    throw new ArgumentException("The points must be sorted by HU.", nameof(points));
                }
            }

            _points = (TransferPoint[])points.Clone();
        }

        public IReadOnlyList<TransferPoint> Points => _points;

        public static TransferFunction Bone() => new TransferFunction(
            new TransferPoint(-1024, 0, 0, 0, 0),
            new TransferPoint(130, 0, 0.55, 0.2, 0.15),
            new TransferPoint(260, 0.12, 0.8, 0.42, 0.3),
            new TransferPoint(450, 0.75, 0.95, 0.87, 0.74),
            new TransferPoint(3071, 0.95, 1, 1, 0.97));

        public static TransferFunction SoftTissue() => new TransferFunction(
            new TransferPoint(-1024, 0, 0, 0, 0),
            new TransferPoint(-60, 0, 0.6, 0.3, 0.22),
            new TransferPoint(45, 0.035, 0.82, 0.45, 0.36),
            new TransferPoint(220, 0.3, 0.9, 0.35, 0.28),
            new TransferPoint(600, 0.8, 0.97, 0.93, 0.85),
            new TransferPoint(3071, 0.95, 1, 1, 1));

        public static TransferFunction Lung() => new TransferFunction(
            new TransferPoint(-1024, 0, 0, 0, 0),
            new TransferPoint(-900, 0, 0.2, 0.35, 0.5),
            new TransferPoint(-780, 0.045, 0.45, 0.68, 0.9),
            new TransferPoint(-600, 0.02, 0.6, 0.75, 0.9),
            new TransferPoint(-300, 0, 0.7, 0.6, 0.55),
            new TransferPoint(400, 0, 0.9, 0.8, 0.7),
            new TransferPoint(700, 0.35, 0.95, 0.9, 0.8),
            new TransferPoint(3071, 0.6, 1, 1, 1));

        /// <summary>Moves a point; it stays between its neighbours and the opacity stays in 0..1.</summary>
        public void MovePoint(int index, double hounsfield, double opacity)
        {
            var low = index == 0 ? _points[0].Hounsfield : _points[index - 1].Hounsfield + MinimumGap;
            var high = index == _points.Length - 1 ? _points[index].Hounsfield : _points[index + 1].Hounsfield - MinimumGap;
            if (index == 0)
            {
                high = low;
            }
            else if (index == _points.Length - 1)
            {
                low = high;
            }

            var p = _points[index];
            p.Hounsfield = System.Math.Max(low, System.Math.Min(high, hounsfield));
            p.Opacity = System.Math.Max(0, System.Math.Min(1, opacity));
            _points[index] = p;
        }

        public TransferPoint Sample(double hounsfield)
        {
            if (hounsfield <= _points[0].Hounsfield)
            {
                return _points[0];
            }

            for (var n = 1; n < _points.Length; n++)
            {
                var b = _points[n];
                if (hounsfield > b.Hounsfield)
                {
                    continue;
                }

                var a = _points[n - 1];
                var t = (hounsfield - a.Hounsfield) / (b.Hounsfield - a.Hounsfield);
                return new TransferPoint(
                    hounsfield,
                    a.Opacity + (b.Opacity - a.Opacity) * t,
                    a.Red + (b.Red - a.Red) * t,
                    a.Green + (b.Green - a.Green) * t,
                    a.Blue + (b.Blue - a.Blue) * t);
            }

            return _points[_points.Length - 1];
        }

        /// <summary>True when some HU value in the range would be drawn.</summary>
        public bool IsVisible(double minimum, double maximum)
        {
            if (Sample(minimum).Opacity > 0 || Sample(maximum).Opacity > 0)
            {
                return true;
            }

            foreach (var p in _points)
            {
                if (p.Hounsfield > minimum && p.Hounsfield < maximum && p.Opacity > 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
