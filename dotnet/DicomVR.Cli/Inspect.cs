using System;
using System.Diagnostics;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Features.LoadSeries;
using DicomVR.Core.Dicom;
using DicomVR.Core.Domain.Volume;

namespace DicomVR.Cli
{
    /// <summary>Runs the LoadSeries use case on a folder and prints anonymized metadata.</summary>
    public static class Inspect
    {
        public static int Run(string[] args)
        {
            if (args.Length < 1)
            {
                Console.Error.WriteLine("Indica la carpeta con la serie DICOM.");
                return 1;
            }

            try
            {
                var watch = Stopwatch.StartNew();
                var result = new LoadSeriesHandler(new FolderStudySource(args[0]), new DicomPart10Reader()).Handle();
                watch.Stop();

                var m = result.Metadata;
                var g = result.Volume.Geometry;
                Console.WriteLine($"Estudio        : {m.AnonymousStudyCode} ({m.Modality}, {m.StudyYear?.ToString() ?? "año desconocido"})");
                Console.WriteLine($"Serie          : {m.SeriesDescription}");
                Console.WriteLine($"Tensor (DxHxW) : {m.Slices} x {m.Rows} x {m.Columns}");
                Console.WriteLine($"Vóxel (mm)     : {m.VoxelSizeMm}");
                Console.WriteLine($"Rango HU       : {m.MinHounsfield} .. {m.MaxHounsfield}");
                Console.WriteLine($"Origen (mm)    : {g.Origin}");
                Console.WriteLine($"Normal         : {g.SliceNormal}");
                Console.WriteLine($"Último vóxel   : {g.VoxelToPatient(new VoxelCoordinate(g.Rows - 1, g.Columns - 1, g.Slices - 1))} mm");
                Console.WriteLine($"Tiempo de carga: {watch.Elapsed.TotalSeconds:0.00} s");
                foreach (var warning in result.Warnings)
                {
                    Console.WriteLine($"Aviso          : {warning}");
                }

                return 0;
            }
            catch (InvalidStudyException e)
            {
                Console.Error.WriteLine($"No se pudo cargar el estudio: {e.Message}");
                return 2;
            }
        }
    }
}
