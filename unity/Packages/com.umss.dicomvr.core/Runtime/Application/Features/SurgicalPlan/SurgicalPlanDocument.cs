using System;
using System.Collections.Generic;
using System.Globalization;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Planning;
using DicomVR.Core.Domain.Study;

namespace DicomVR.Core.Application.Features.SurgicalPlan
{
    /// <summary>
    /// Plan as it is written in the JSON file. Field names are part of the file format, so they stay in Spanish.
    /// It has no personal data: the study is identified by its pseudonym.
    /// </summary>
    [Serializable]
    public sealed class SurgicalPlanDocument
    {
        public string id;
        public string nombre;
        public string fecha_creacion;
        public int version_formato = 1;
        public StudyReference estudio = new StudyReference();
        public List<StructureEntry> estructuras = new List<StructureEntry>();
        public List<TrajectoryEntry> trayectorias = new List<TrajectoryEntry>();
        public List<MeasurementEntry> mediciones = new List<MeasurementEntry>();

        public static SurgicalPlanDocument Create(
            string name, DateTime createdUtc, SeriesMetadata study, double marginMm,
            Needle needle, TrajectoryReport report, (Vector3d A, Vector3d B)? measurement)
        {
            if (needle == null)
            {
                throw new ArgumentNullException(nameof(needle));
            }

            var plan = new SurgicalPlanDocument
            {
                id = Guid.NewGuid().ToString("N"),
                nombre = name,
                fecha_creacion = createdUtc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                estudio = new StudyReference
                {
                    codigo_estudio_anonimo = study.AnonymousStudyCode,
                    modalidad = study.Modality,
                    anio = study.StudyYear ?? 0,
                    filas = study.Rows,
                    columnas = study.Columns,
                    cortes = study.Slices,
                },
            };
            foreach (var check in report.Checks)
            {
                plan.estructuras.Add(new StructureEntry
                {
                    nombre = check.Structure.Name,
                    hu_min = check.Structure.MinimumHu,
                    hu_max = check.Structure.MaximumHu,
                    margen_mm = marginMm,
                    distancia_mm = Round(check.DistanceMm),
                });
            }

            plan.trayectorias.Add(new TrajectoryEntry
            {
                entrada_mm = new PointEntry(needle.Entry),
                objetivo_mm = new PointEntry(needle.Target),
                longitud_mm = Round(needle.LengthMm),
                verificada = report.Status != TrajectoryStatus.NotVerified,
                es_segura = report.IsSafe,
                distancia_minima_mm = report.Checks.Count > 0 ? Round(report.Checks[0].DistanceMm) : -1,
            });
            if (measurement.HasValue)
            {
                var (a, b) = measurement.Value;
                plan.mediciones.Add(new MeasurementEntry
                {
                    punto_a_mm = new PointEntry(a),
                    punto_b_mm = new PointEntry(b),
                    distancia_mm = Round(Vector3d.Distance(a, b)),
                });
            }

            return plan;
        }

        private static double Round(double value) => System.Math.Round(value, 3);
    }

    [Serializable]
    public sealed class StudyReference
    {
        public string codigo_estudio_anonimo;
        public string modalidad;
        public int anio;
        public int filas;
        public int columnas;
        public int cortes;
    }

    [Serializable]
    public sealed class StructureEntry
    {
        public string nombre;
        public int hu_min;
        public int hu_max;
        public double margen_mm;
        public double distancia_mm;
    }

    [Serializable]
    public sealed class TrajectoryEntry
    {
        public PointEntry entrada_mm;
        public PointEntry objetivo_mm;
        public double longitud_mm;
        public double distancia_minima_mm;
        public bool verificada;
        public bool es_segura;
    }

    [Serializable]
    public sealed class MeasurementEntry
    {
        public PointEntry punto_a_mm;
        public PointEntry punto_b_mm;
        public double distancia_mm;
    }

    [Serializable]
    public sealed class PointEntry
    {
        public double x;
        public double y;
        public double z;

        public PointEntry()
        {
        }

        public PointEntry(Vector3d p)
        {
            x = System.Math.Round(p.X, 3);
            y = System.Math.Round(p.Y, 3);
            z = System.Math.Round(p.Z, 3);
        }

        public Vector3d ToVector() => new Vector3d(x, y, z);
    }
}
