using System;
using System.IO;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Features.LoadSeries;
using DicomVR.Core.Dicom;
using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Volume;

namespace DicomVR.Cli
{
    /// <summary>
    /// Loads a series and writes one axial slice as a greyscale PNG with a window preset.
    /// Lets the team show the Sprint 1 increment without opening Unity.
    /// </summary>
    public static class Snapshot
    {
        public static int Run(string[] args)
        {
            if (args.Length < 2)
            {
                Console.Error.WriteLine("Uso: dicomvr snapshot <carpetaDicom> <salida.png> [corte=medio] [pulmon|tejido|hueso]");
                return 1;
            }

            try
            {
                var result = new LoadSeriesHandler(new FolderStudySource(args[0]), new DicomPart10Reader()).Handle();
                var volume = result.Volume;
                var g = volume.Geometry;
                var slice = args.Length > 2 && args[2] != "medio" ? int.Parse(args[2]) : g.Slices / 2;
                if (slice < 0 || slice >= g.Slices)
                {
                    Console.Error.WriteLine($"El corte debe estar entre 0 y {g.Slices - 1}.");
                    return 1;
                }

                var window = ParsePreset(args.Length > 3 ? args[3] : "tejido");
                var pixels = new byte[g.Rows * g.Columns];
                for (var i = 0; i < g.Rows; i++)
                {
                    for (var j = 0; j < g.Columns; j++)
                    {
                        pixels[i * g.Columns + j] = window.ToGrey(volume[i, j, slice]);
                    }
                }

                File.WriteAllBytes(args[1], PngWriter.Greyscale(g.Columns, g.Rows, pixels));
                var center = g.VoxelToPatient(new VoxelCoordinate(g.Rows / 2, g.Columns / 2, slice));
                Console.WriteLine($"Corte axial {slice} de {g.Slices} guardado en {args[1]}");
                Console.WriteLine($"Ventana WL {window.Level} / WW {window.Width}; centro del corte en {center} mm");
                return 0;
            }
            catch (InvalidStudyException e)
            {
                Console.Error.WriteLine($"No se pudo cargar el estudio: {e.Message}");
                return 2;
            }
        }

        private static WindowLevel ParsePreset(string name)
        {
            switch (name)
            {
                case "pulmon":
                    return WindowLevel.Lung;
                case "hueso":
                    return WindowLevel.Bone;
                default:
                    return WindowLevel.SoftTissue;
            }
        }
    }
}
