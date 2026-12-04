using System;
using System.Globalization;
using System.IO;
using DicomVR.Core.Application.Ports;
using DicomVR.Core.Dicom;
using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Math;

namespace DicomVR.Cli
{
    /// <summary>
    /// Synthetic thorax: body, two lungs, spine, aorta and a 15 mm "tumour" in the right lung.
    /// Usage: dicomvr phantom [outputFolder] [size] [slices]
    /// </summary>
    public static class Phantom
    {
        public static int Run(string[] args)
        {
            var output = args.Length > 0 ? args[0] : Path.Combine("data", "fantoma-torax");
            var size = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 256;
            var slices = args.Length > 2 ? int.Parse(args[2], CultureInfo.InvariantCulture) : 120;
            var pixel = 320.0 / size;   // 320 mm field of view
            const double sliceGap = 2.5;

            Directory.CreateDirectory(output);
            var writer = new DicomPart10Writer();
            var study = "2.25." + Guid.NewGuid().ToString("N").Substring(0, 24);
            var series = study + ".1";

            for (var k = 0; k < slices; k++)
            {
                var z = -slices * sliceGap / 2 + k * sliceGap;
                var pixels = new ushort[size * size];
                for (var i = 0; i < size; i++)
                {
                    for (var j = 0; j < size; j++)
                    {
                        var x = -160 + j * pixel;
                        var y = -160 + i * pixel;
                        pixels[i * size + j] = (ushort)(Hounsfield(x, y, z) + 1024);
                    }
                }

                var slice = new DicomSlice
                {
                    StudyInstanceUid = study,
                    SeriesInstanceUid = series,
                    Modality = "CT",
                    SeriesDescription = "Fantoma sintetico de torax",
                    StudyYear = DateTime.UtcNow.Year,
                    InstanceNumber = k + 1,
                    Rows = size,
                    Columns = size,
                    RowSpacing = pixel,
                    ColumnSpacing = pixel,
                    SliceThickness = sliceGap,
                    ImagePosition = new Vector3d(-160, -160, z),
                    RowDirection = Vector3d.UnitX,
                    ColumnDirection = Vector3d.UnitY,
                    Rescale = new RescaleFunction(1, -1024),
                    BitsStored = 12,
                    RawPixels = pixels,
                };
                File.WriteAllBytes(Path.Combine(output, $"CT{k + 1:0000}.dcm"), writer.Write(slice));
            }

            Console.WriteLine($"{slices} cortes de {size}x{size} escritos en {Path.GetFullPath(output)}");
            return 0;
        }

        private static int Hounsfield(double x, double y, double z)
        {
            if (Inside(x, y, z, new Vector3d(-60, 0, 0), 15))
            {
                return 60; // tumour (soft tissue) inside the right lung (patient right = -x in LPS)
            }

            if (Ellipse(x, y, 0, 60, 18, 18))
            {
                return 700; // spine (cortical bone)
            }

            if (Ellipse(x, y, 25, 30, 12, 12))
            {
                return 200; // aorta with contrast
            }

            if (Ellipse(x, y, -60, 0, 45, 70) || Ellipse(x, y, 60, 0, 45, 70))
            {
                return -800; // lungs
            }

            if (Ellipse(x, y, 0, 0, 140, 100))
            {
                return 40; // soft tissue of the body
            }

            return -1000; // air
        }

        private static bool Ellipse(double x, double y, double cx, double cy, double rx, double ry) =>
            ((x - cx) * (x - cx)) / (rx * rx) + ((y - cy) * (y - cy)) / (ry * ry) <= 1;

        private static bool Inside(double x, double y, double z, Vector3d centre, double radius) =>
            Vector3d.Distance(new Vector3d(x, y, z), centre) <= radius;
    }
}
