using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Ports;
using DicomVR.Core.Domain.Math;
using DicomVR.Core.Domain.Study;
using DicomVR.Core.Domain.Volume;

namespace DicomVR.Core.Application.Features.LoadSeries
{
    /// <summary>
    /// Use case "Cargar estudio DICOM" (CU-01, HU-01, HU-02, HU-17): reads every file of the source,
    /// keeps one CT series, sorts it along the slice normal and builds the HU tensor and its geometry.
    /// </summary>
    public sealed class LoadSeriesHandler
    {
        private const double OrientationTolerance = 1e-3;
        private const double DuplicateTolerance = 1e-3;

        private readonly IStudyFileSource _source;
        private readonly IDicomSliceReader _reader;
        private readonly LoadSeriesLimits _limits;

        public LoadSeriesHandler(IStudyFileSource source, IDicomSliceReader reader, LoadSeriesLimits limits = null)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
            _limits = limits ?? LoadSeriesLimits.Default;
        }

        public LoadSeriesResult Handle(IProgress<double> progress = null, CancellationToken cancellation = default)
        {
            var warnings = new List<string>();
            var slices = ReadAll(warnings, progress, cancellation);
            var series = ChooseSeries(slices, warnings);
            ValidateConsistency(series);

            var normal = Vector3d.Cross(series[0].RowDirection, series[0].ColumnDirection);
            var sorted = SortAlongNormal(series, normal, warnings);
            var spacing = MeasureSliceSpacing(sorted, normal);

            var first = sorted[0];
            var geometry = new VolumeGeometry(
                first.Columns, first.Rows, sorted.Count,
                first.ImagePosition.Value, first.RowDirection, first.ColumnDirection,
                first.ColumnSpacing, first.RowSpacing, spacing);

            if (geometry.VoxelCount > _limits.MaxVoxels)
            {
                throw new InvalidStudyException(
                    $"El volumen tiene {geometry.VoxelCount} vóxeles y supera el límite de {_limits.MaxVoxels}.");
            }

            var volume = new HounsfieldVolume(geometry, ToHounsfield(sorted, cancellation));
            var metadata = new SeriesMetadata(
                Pseudonym.ForStudy(first.StudyInstanceUid),
                first.Modality,
                first.SeriesDescription,
                first.StudyYear,
                geometry.Columns, geometry.Rows, geometry.Slices,
                new Vector3d(geometry.ColumnSpacing, geometry.RowSpacing, geometry.SliceSpacing),
                volume.MinValue, volume.MaxValue);

            progress?.Report(1.0);
            return new LoadSeriesResult(volume, metadata, warnings);
        }

        private List<DicomSlice> ReadAll(List<string> warnings, IProgress<double> progress, CancellationToken cancellation)
        {
            var files = _source.ListFiles();
            if (files.Count == 0)
            {
                throw new InvalidStudyException("La carpeta no contiene archivos.");
            }

            if (files.Count > _limits.MaxFiles)
            {
                throw new InvalidStudyException(
                    $"La carpeta tiene {files.Count} archivos; el máximo admitido es {_limits.MaxFiles}.");
            }

            var slices = new List<DicomSlice>(files.Count);
            for (var n = 0; n < files.Count; n++)
            {
                cancellation.ThrowIfCancellationRequested();
                var file = files[n];
                try
                {
                    using (var stream = _source.Open(file))
                    {
                        var slice = _reader.Read(stream);
                        if (!slice.HasPixels || slice.ImagePosition == null)
                        {
                            warnings.Add($"Se omitió {_source.DisplayName(file)}: no es una imagen con posición.");
                            continue;
                        }

                        slices.Add(slice);
                    }
                }
                catch (InvalidStudyException e)
                {
                    warnings.Add($"Se omitió {_source.DisplayName(file)}: {e.Message}");
                }

                progress?.Report(0.8 * (n + 1) / files.Count);
            }

            if (slices.Count == 0)
            {
                throw new InvalidStudyException("No se encontró ninguna imagen DICOM compatible en la carpeta.");
            }

            return slices;
        }

        private static List<DicomSlice> ChooseSeries(List<DicomSlice> slices, List<string> warnings)
        {
            var groups = slices.GroupBy(s => s.SeriesInstanceUid).OrderByDescending(g => g.Count()).ToList();
            if (groups.Count > 1)
            {
                var ignored = groups.Skip(1).Sum(g => g.Count());
                warnings.Add(
                    $"La carpeta contiene {groups.Count} series; se cargó la de {groups[0].Count()} cortes y se ignoraron {ignored} imágenes de otra serie.");
            }

            return groups[0].ToList();
        }

        private static void ValidateConsistency(List<DicomSlice> series)
        {
            var reference = series[0];
            if (Vector3d.Dot(reference.RowDirection, reference.ColumnDirection) > OrientationTolerance)
            {
                throw new InvalidStudyException("ImageOrientationPatient no es ortogonal.");
            }

            foreach (var s in series)
            {
                if (s.Rows != reference.Rows || s.Columns != reference.Columns)
                {
                    throw new InvalidStudyException("Los cortes de la serie no tienen el mismo tamaño.");
                }

                if (!s.RowDirection.ApproximatelyEquals(reference.RowDirection, OrientationTolerance) ||
                    !s.ColumnDirection.ApproximatelyEquals(reference.ColumnDirection, OrientationTolerance))
                {
                    throw new InvalidStudyException("Los cortes de la serie no tienen la misma orientación.");
                }

                if (System.Math.Abs(s.RowSpacing - reference.RowSpacing) > 1e-4 ||
                    System.Math.Abs(s.ColumnSpacing - reference.ColumnSpacing) > 1e-4)
                {
                    throw new InvalidStudyException("Los cortes de la serie no tienen el mismo tamaño de píxel.");
                }

                if (!(s.RowSpacing > 0) || !(s.ColumnSpacing > 0))
                {
                    throw new InvalidStudyException("PixelSpacing falta o no es positivo.");
                }
            }
        }

        private static List<DicomSlice> SortAlongNormal(List<DicomSlice> series, Vector3d normal, List<string> warnings)
        {
            var ordered = series
                .Select(s => new { Slice = s, Distance = Vector3d.Dot(s.ImagePosition.Value, normal) })
                .OrderBy(x => x.Distance)
                .ToList();

            var result = new List<DicomSlice> { ordered[0].Slice };
            var previous = ordered[0].Distance;
            var duplicates = 0;
            for (var n = 1; n < ordered.Count; n++)
            {
                if (ordered[n].Distance - previous < DuplicateTolerance)
                {
                    duplicates++;
                    continue;
                }

                result.Add(ordered[n].Slice);
                previous = ordered[n].Distance;
            }

            if (duplicates > 0)
            {
                warnings.Add($"Se descartaron {duplicates} cortes con posición repetida.");
            }

            return result;
        }

        private double MeasureSliceSpacing(List<DicomSlice> sorted, Vector3d normal)
        {
            if (sorted.Count == 1)
            {
                return sorted[0].SliceThickness > 0 ? sorted[0].SliceThickness : 1.0;
            }

            var gaps = new double[sorted.Count - 1];
            for (var n = 1; n < sorted.Count; n++)
            {
                gaps[n - 1] = Vector3d.Dot(sorted[n].ImagePosition.Value - sorted[n - 1].ImagePosition.Value, normal);
            }

            var mean = gaps.Average();
            if (gaps.Any(g => System.Math.Abs(g - mean) > _limits.SpacingTolerance * mean))
            {
                throw new InvalidStudyException(
                    "La distancia entre cortes no es uniforme; faltan cortes o la serie tiene espaciado variable.");
            }

            return mean;
        }

        private static short[] ToHounsfield(List<DicomSlice> sorted, CancellationToken cancellation)
        {
            var pixelsPerSlice = sorted[0].Rows * sorted[0].Columns;
            var voxels = new short[(long)pixelsPerSlice * sorted.Count];
            for (var k = 0; k < sorted.Count; k++)
            {
                cancellation.ThrowIfCancellationRequested();
                var slice = sorted[k];
                var offset = k * pixelsPerSlice;
                for (var p = 0; p < pixelsPerSlice; p++)
                {
                    voxels[offset + p] = slice.Rescale.ToHounsfield(slice.StoredValueAt(p));
                }
            }

            return voxels;
        }
    }
}
