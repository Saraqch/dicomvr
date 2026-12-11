using System.Collections.Generic;
using System.Linq;

namespace DicomVR.Core.Domain.Planning
{
    public enum TrajectoryStatus
    {
        NotVerified,
        Safe,
        TooClose,
        Crosses,
    }

    /// <summary>Result of comparing the needle with one structure.</summary>
    public sealed class StructureCheck
    {
        public StructureCheck(CriticalStructure structure, double distanceMm, TrajectoryStatus status)
        {
            Structure = structure;
            DistanceMm = distanceMm;
            Status = status;
        }

        public CriticalStructure Structure { get; }

        public double DistanceMm { get; }

        public TrajectoryStatus Status { get; }
    }

    public sealed class TrajectoryReport
    {
        public TrajectoryReport(IReadOnlyList<StructureCheck> checks)
        {
            Checks = checks;
        }

        /// <summary>From the nearest structure to the farthest one.</summary>
        public IReadOnlyList<StructureCheck> Checks { get; }

        /// <summary>The worst status; without structures the needle cannot be verified.</summary>
        public TrajectoryStatus Status => Checks.Count == 0 ? TrajectoryStatus.NotVerified : Checks.Max(c => c.Status);

        public bool IsSafe => Status == TrajectoryStatus.Safe;
    }

    /// <summary>Checks that a needle keeps a safety margin from every critical structure.</summary>
    public static class TrajectoryVerifier
    {
        public const double DefaultMarginMm = 10;

        public static TrajectoryReport Verify(
            Needle needle, IEnumerable<CriticalStructure> structures, double marginMm = DefaultMarginMm)
        {
            var checks = structures.Select(s => Check(needle, s, marginMm)).OrderBy(c => c.DistanceMm).ToList();
            return new TrajectoryReport(checks);
        }

        private static StructureCheck Check(Needle needle, CriticalStructure structure, double marginMm)
        {
            var distance = structure.Mesh.DistanceToSegment(needle.Entry, needle.Target);
            if (distance > 0 && structure.Mesh.Contains(needle.Target))
            {
                distance = 0; // the whole needle is inside the structure
            }

            var status = distance <= 1e-9 ? TrajectoryStatus.Crosses
                : distance < marginMm ? TrajectoryStatus.TooClose : TrajectoryStatus.Safe;
            return new StructureCheck(structure, distance, status);
        }
    }
}
