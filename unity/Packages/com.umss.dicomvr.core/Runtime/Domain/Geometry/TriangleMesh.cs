using System;
using System.Collections.Generic;
using DicomVR.Core.Domain.Math;

namespace DicomVR.Core.Domain.Geometry
{
    /// <summary>Indexed triangle mesh in patient millimetres.</summary>
    public sealed class TriangleMesh
    {
        public TriangleMesh(Vector3d[] vertices, int[] indices)
        {
            Vertices = vertices ?? throw new ArgumentNullException(nameof(vertices));
            Indices = indices ?? throw new ArgumentNullException(nameof(indices));
        }

        public Vector3d[] Vertices { get; }

        public int[] Indices { get; }

        public int TriangleCount => Indices.Length / 3;

        public Triangle3d Triangle(int n) =>
            new Triangle3d(Vertices[Indices[3 * n]], Vertices[Indices[3 * n + 1]], Vertices[Indices[3 * n + 2]]);

        /// <summary>Signed volume by the divergence theorem; positive when the faces look outwards.</summary>
        public double SignedVolume()
        {
            double sum = 0;
            for (var n = 0; n < TriangleCount; n++)
            {
                var t = Triangle(n);
                sum += Vector3d.Dot(t.A, Vector3d.Cross(t.B, t.C)) / 6.0;
            }

            return sum;
        }

        /// <summary>Shortest distance from a segment to the surface; zero when it crosses it.</summary>
        public double DistanceToSegment(Vector3d from, Vector3d to)
        {
            var best = double.PositiveInfinity;
            for (var n = 0; n < TriangleCount; n++)
            {
                var t = Triangle(n);
                var centre = (t.A + t.B + t.C) * (1.0 / 3.0);
                var radius = System.Math.Max(
                    Vector3d.Distance(centre, t.A),
                    System.Math.Max(Vector3d.Distance(centre, t.B), Vector3d.Distance(centre, t.C)));
                if (Segment3d.DistanceToPoint(from, to, centre) - radius >= best)
                {
                    continue;
                }

                best = System.Math.Min(best, t.DistanceToSegment(from, to));
                if (best <= 0)
                {
                    return 0;
                }
            }

            return best;
        }

        /// <summary>Point in a closed mesh: an odd number of faces along any ray.</summary>
        public bool Contains(Vector3d p)
        {
            var direction = new Vector3d(0.5773, 0.5789, 0.5757);
            var hits = new List<double>();
            for (var n = 0; n < TriangleCount; n++)
            {
                if (Triangle(n).Intersects(p, direction, out var t) && !hits.Exists(h => System.Math.Abs(h - t) < 1e-7))
                {
                    hits.Add(t);
                }
            }

            return hits.Count % 2 == 1;
        }
    }
}
