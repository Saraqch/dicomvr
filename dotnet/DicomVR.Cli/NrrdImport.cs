using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using DicomVR.Core.Application.Ports;
using DicomVR.Core.Dicom;
using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Math;

namespace DicomVR.Cli
{
    /// <summary>
    /// Converts a public CT in NRRD format (32-bit, gzip, axial, left-posterior-superior) to a DICOM series.
    /// Usage: dicomvr nrrd file.nrrd outputFolder
    /// </summary>
    public static class NrrdImport
    {
        public static int Run(string[] args)
        {
            using var file = new BufferedStream(File.OpenRead(args[0]));
            var header = ReadHeader(file);
            if (header["type"] != "int" || header["encoding"] != "gzip" || header["space"] != "left-posterior-superior")
            {
                Console.WriteLine("Formato NRRD no admitido.");
                return 1;
            }

            var sizes = header["sizes"].Split(' ').Select(int.Parse).ToArray();
            var axes = Numbers(header["space directions"]);
            var origin = Numbers(header["space origin"]);
            int w = sizes[0], h = sizes[1], d = sizes[2];
            Directory.CreateDirectory(args[1]);
            using var data = new BinaryReader(new GZipStream(file, CompressionMode.Decompress));
            var study = "2.25." + Guid.NewGuid().ToString("N").Substring(0, 8).Aggregate(0UL, (n, c) => (n * 31) + c);
            var writer = new DicomPart10Writer();
            for (var k = 0; k < d; k++)
            {
                var pixels = new ushort[w * h];
                for (var n = 0; n < pixels.Length; n++)
                {
                    pixels[n] = (ushort)Math.Clamp(data.ReadInt32() + 1024, 0, 4095);
                }

                var slice = new DicomSlice
                {
                    StudyInstanceUid = study,
                    SeriesInstanceUid = study + ".1",
                    Modality = "CT",
                    SeriesDescription = "Torax con contraste",
                    InstanceNumber = k + 1,
                    Rows = h,
                    Columns = w,
                    ColumnSpacing = axes[0],
                    RowSpacing = axes[4],
                    SliceThickness = axes[8],
                    ImagePosition = new Vector3d(origin[0], origin[1], origin[2] + (k * axes[8])),
                    RowDirection = Vector3d.UnitX,
                    ColumnDirection = Vector3d.UnitY,
                    Rescale = new RescaleFunction(1, -1024),
                    BitsStored = 12,
                    RawPixels = pixels,
                };
                File.WriteAllBytes(Path.Combine(args[1], $"CT{k + 1:0000}.dcm"), writer.Write(slice));
            }

            Console.WriteLine($"{d} cortes de {w}x{h} escritos en {Path.GetFullPath(args[1])}");
            return 0;
        }

        private static Dictionary<string, string> ReadHeader(Stream file)
        {
            var fields = new Dictionary<string, string>();
            while (true)
            {
                var line = new StringBuilder();
                int b;
                while ((b = file.ReadByte()) >= 0 && b != '\n')
                {
                    line.Append((char)b);
                }

                var text = line.ToString().TrimEnd('\r');
                if (text.Length == 0)
                {
                    return fields;
                }

                var colon = text.IndexOf(": ", StringComparison.Ordinal);
                if (colon > 0)
                {
                    fields[text.Substring(0, colon)] = text.Substring(colon + 2);
                }
            }
        }

        private static double[] Numbers(string text) =>
            text.Split(new[] { '(', ')', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray();
    }
}
