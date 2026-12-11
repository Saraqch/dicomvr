using System;
using DicomVR.Core.Domain.Geometry;

namespace DicomVR.Core.Domain.Planning
{
    /// <summary>Anatomical structure the needle must avoid.</summary>
    public sealed class CriticalStructure
    {
        public CriticalStructure(string name, int minimumHu, int maximumHu, TriangleMesh mesh)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            MinimumHu = minimumHu;
            MaximumHu = maximumHu;
            Mesh = mesh ?? throw new ArgumentNullException(nameof(mesh));
        }

        public string Name { get; set; }

        public int MinimumHu { get; }

        public int MaximumHu { get; }

        public TriangleMesh Mesh { get; }
    }
}
