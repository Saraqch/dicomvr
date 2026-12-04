using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DicomVR.Core.Application.Ports;
using DicomVR.Core.Domain.Math;

namespace DicomVR.Core.Dicom
{
    /// <summary>
    /// Writes a single-frame CT image as DICOM Part 10. Used to generate synthetic phantoms
    /// (no patient data in the repository) and test fixtures.
    /// </summary>
    public sealed class DicomPart10Writer
    {
        private const string CtImageStorage = "1.2.840.10008.5.1.4.1.1.2";
        private const string ImplementationClassUid = "2.25.92148063247410388131457021364920153317";

        private readonly SortedDictionary<uint, Element> _extra = new SortedDictionary<uint, Element>();

        public bool ImplicitVr { get; set; }

        /// <summary>Adds an extra element (e.g. a sequence or a patient name in tests).</summary>
        public DicomPart10Writer With(uint tag, string vr, byte[] value)
        {
            _extra[tag] = new Element(vr, value);
            return this;
        }

        public DicomPart10Writer WithText(uint tag, string vr, string value) =>
            With(tag, vr, Pad(Encoding.ASCII.GetBytes(value), vr == "UI" ? (byte)0 : (byte)' '));

        public byte[] Write(DicomSlice slice)
        {
            if (slice == null || !slice.HasPixels || slice.ImagePosition == null)
            {
                throw new ArgumentException("The slice needs pixels and a position.", nameof(slice));
            }

            var sopInstance = $"{slice.SeriesInstanceUid}.{slice.InstanceNumber + 1}";
            var dataset = new SortedDictionary<uint, Element>(_extra)
            {
                [0x00080016] = Str("UI", CtImageStorage),
                [0x00080018] = Str("UI", sopInstance),
                [0x00080060] = Str("CS", slice.Modality),
                [0x0008103E] = Str("LO", slice.SeriesDescription),
                [0x00180050] = Str("DS", Ds(slice.SliceThickness)),
                [0x0020000D] = Str("UI", slice.StudyInstanceUid),
                [0x0020000E] = Str("UI", slice.SeriesInstanceUid),
                [0x00200013] = Str("IS", slice.InstanceNumber.ToString(CultureInfo.InvariantCulture)),
                [0x00200032] = Str("DS", Ds(slice.ImagePosition.Value)),
                [0x00200037] = Str("DS", Ds(slice.RowDirection) + "\\" + Ds(slice.ColumnDirection)),
                [0x00280002] = Us(1),
                [0x00280004] = Str("CS", "MONOCHROME2"),
                [0x00280010] = Us(slice.Rows),
                [0x00280011] = Us(slice.Columns),
                [0x00280030] = Str("DS", Ds(slice.RowSpacing) + "\\" + Ds(slice.ColumnSpacing)),
                [0x00280100] = Us(16),
                [0x00280101] = Us(slice.BitsStored),
                [0x00280102] = Us(slice.BitsStored - 1),
                [0x00280103] = Us(slice.PixelIsSigned ? 1 : 0),
                [0x00281052] = Str("DS", Ds(slice.Rescale.Intercept)),
                [0x00281053] = Str("DS", Ds(slice.Rescale.Slope)),
                [0x7FE00010] = new Element("OW", Pixels(slice.RawPixels)),
            };
            if (slice.StudyYear.HasValue)
            {
                dataset[0x00080020] = Str("DA", slice.StudyYear.Value.ToString("0000", CultureInfo.InvariantCulture) + "0101");
            }

            using (var output = new MemoryStream())
            using (var writer = new BinaryWriter(output))
            {
                writer.Write(new byte[128]);
                writer.Write(Encoding.ASCII.GetBytes("DICM"));
                WriteMeta(writer, sopInstance);
                foreach (var pair in dataset)
                {
                    WriteElement(writer, pair.Key, pair.Value, !ImplicitVr);
                }

                writer.Flush();
                return output.ToArray();
            }
        }

        /// <summary>Encodes an undefined-length sequence with one undefined-length item holding a UI element.</summary>
        public static byte[] UndefinedLengthSequenceWithOneItem(uint innerTag, string innerUid, bool explicitVr)
        {
            using (var output = new MemoryStream())
            using (var writer = new BinaryWriter(output))
            {
                WriteTag(writer, 0xFFFEE000);
                writer.Write(uint.MaxValue);
                WriteElement(writer, innerTag, Str("UI", innerUid), explicitVr);
                WriteTag(writer, 0xFFFEE00D);
                writer.Write(0u);
                WriteTag(writer, 0xFFFEE0DD);
                writer.Write(0u);
                writer.Flush();
                return output.ToArray();
            }
        }

        private void WriteMeta(BinaryWriter writer, string sopInstance)
        {
            var transferSyntax = ImplicitVr ? "1.2.840.10008.1.2" : "1.2.840.10008.1.2.1";
            var meta = new SortedDictionary<uint, Element>
            {
                [0x00020001] = new Element("OB", new byte[] { 0, 1 }),
                [0x00020002] = Str("UI", CtImageStorage),
                [0x00020003] = Str("UI", sopInstance),
                [0x00020010] = Str("UI", transferSyntax),
                [0x00020012] = Str("UI", ImplementationClassUid),
            };

            using (var body = new MemoryStream())
            using (var bodyWriter = new BinaryWriter(body))
            {
                foreach (var pair in meta)
                {
                    WriteElement(bodyWriter, pair.Key, pair.Value, explicitVr: true);
                }

                bodyWriter.Flush();
                var groupLength = new byte[4];
                BitConverter.GetBytes((uint)body.Length).CopyTo(groupLength, 0);
                WriteElement(writer, 0x00020000, new Element("UL", groupLength), explicitVr: true);
                writer.Write(body.ToArray());
            }
        }

        private static void WriteElement(BinaryWriter writer, uint tag, Element element, bool explicitVr)
        {
            WriteTag(writer, tag);
            var undefined = element.Vr == "SQ" && element.UndefinedLength;
            var length = undefined ? uint.MaxValue : (uint)element.Value.Length;
            if (!explicitVr)
            {
                writer.Write(length);
            }
            else
            {
                writer.Write(Encoding.ASCII.GetBytes(element.Vr));
                if (DicomTags.HasLongLength(element.Vr))
                {
                    writer.Write((ushort)0);
                    writer.Write(length);
                }
                else
                {
                    writer.Write((ushort)length);
                }
            }

            writer.Write(element.Value);
        }

        private static void WriteTag(BinaryWriter writer, uint tag)
        {
            writer.Write((ushort)(tag >> 16));
            writer.Write((ushort)(tag & 0xFFFF));
        }

        private static Element Str(string vr, string value) =>
            new Element(vr, Pad(Encoding.ASCII.GetBytes(value ?? string.Empty), vr == "UI" ? (byte)0 : (byte)' '));

        private static Element Us(int value) => new Element("US", BitConverter.GetBytes((ushort)value));

        private static byte[] Pad(byte[] bytes, byte padding)
        {
            if (bytes.Length % 2 == 0)
            {
                return bytes;
            }

            var padded = new byte[bytes.Length + 1];
            bytes.CopyTo(padded, 0);
            padded[bytes.Length] = padding;
            return padded;
        }

        private static byte[] Pixels(ushort[] pixels)
        {
            var bytes = new byte[pixels.Length * 2];
            for (var n = 0; n < pixels.Length; n++)
            {
                bytes[2 * n] = (byte)(pixels[n] & 0xFF);
                bytes[2 * n + 1] = (byte)(pixels[n] >> 8);
            }

            return bytes;
        }

        private static string Ds(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

        private static string Ds(Vector3d v) => Ds(v.X) + "\\" + Ds(v.Y) + "\\" + Ds(v.Z);

        private sealed class Element
        {
            public Element(string vr, byte[] value)
            {
                Vr = vr;
                Value = value;
                UndefinedLength = vr == "SQ";
            }

            public string Vr { get; }
            public byte[] Value { get; }
            public bool UndefinedLength { get; }
        }
    }
}
