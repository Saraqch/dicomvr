using System;
using System.Globalization;
using System.IO;
using DicomVR.Core.Application.Common;
using DicomVR.Core.Application.Ports;
using DicomVR.Core.Domain.Imaging;
using DicomVR.Core.Domain.Math;

namespace DicomVR.Core.Dicom
{
    /// <summary>
    /// Minimal DICOM Part 10 reader for uncompressed CT images (Explicit and Implicit VR Little Endian).
    /// <para>
    /// Security: every file is treated as hostile input. Reads are bounds-checked, sizes are capped,
    /// nesting depth is limited and only whitelisted technical tags are decoded. Patient identity
    /// attributes (name, ID, birth date) are skipped without being turned into strings.
    /// </para>
    /// </summary>
    public sealed class DicomPart10Reader : IDicomSliceReader
    {
        public const int MaxFileBytes = 64 * 1024 * 1024;
        private const int PreambleLength = 128;
        private const int MaxSequenceDepth = 16;
        private const int MaxImageSide = 4096;

        public DicomSlice Read(Stream stream)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            return Parse(ReadAllBytes(stream));
        }

        public DicomSlice Parse(byte[] data)
        {
            if (data == null || data.Length < PreambleLength + 4 ||
                data[128] != (byte)'D' || data[129] != (byte)'I' || data[130] != (byte)'C' || data[131] != (byte)'M')
            {
                throw new InvalidStudyException("no es un archivo DICOM Part 10.");
            }

            var cursor = new ByteCursor(data, PreambleLength + 4);
            var transferSyntax = ReadMetaInformation(cursor);
            bool explicitVr;
            if (transferSyntax == DicomTags.ExplicitVrLittleEndian)
            {
                explicitVr = true;
            }
            else if (transferSyntax == DicomTags.ImplicitVrLittleEndian)
            {
                explicitVr = false;
            }
            else
            {
                throw new InvalidStudyException(
                    $"la sintaxis de transferencia {transferSyntax} no está soportada (imagen comprimida o big endian).");
            }

            var state = new ParseState();
            ReadDataset(cursor, explicitVr, state);
            return state.ToSlice();
        }

        private static byte[] ReadAllBytes(Stream stream)
        {
            if (stream.CanSeek && stream.Length - stream.Position > MaxFileBytes)
            {
                throw new InvalidStudyException("el archivo supera el tamaño máximo admitido.");
            }

            using (var buffer = new MemoryStream())
            {
                var chunk = new byte[81920];
                int read;
                while ((read = stream.Read(chunk, 0, chunk.Length)) > 0)
                {
                    if (buffer.Length + read > MaxFileBytes)
                    {
                        throw new InvalidStudyException("el archivo supera el tamaño máximo admitido.");
                    }

                    buffer.Write(chunk, 0, read);
                }

                return buffer.ToArray();
            }
        }

        private static string ReadMetaInformation(ByteCursor cursor)
        {
            string transferSyntax = null;
            while (cursor.CanRead(2) && cursor.PeekUInt16() == 0x0002)
            {
                var header = ReadHeader(cursor, explicitVr: true);
                if (header.Length == uint.MaxValue)
                {
                    throw new InvalidStudyException("la cabecera de meta-información es inválida.");
                }

                var offset = cursor.Take(header.Length);
                if (header.Tag == DicomTags.TransferSyntaxUid)
                {
                    transferSyntax = Text(cursor, offset, header.Length);
                }
            }

            if (string.IsNullOrEmpty(transferSyntax))
            {
                throw new InvalidStudyException("falta la sintaxis de transferencia (0002,0010).");
            }

            return transferSyntax;
        }

        private static void ReadDataset(ByteCursor cursor, bool explicitVr, ParseState state)
        {
            while (cursor.CanRead(4) && !state.HasPixelData)
            {
                var header = ReadHeader(cursor, explicitVr);
                if (header.Length == uint.MaxValue)
                {
                    if (header.Tag == DicomTags.PixelData)
                    {
                        throw new InvalidStudyException("los píxeles están encapsulados (comprimidos); no está soportado.");
                    }

                    SkipUndefinedLengthSequence(cursor, explicitVr, 1);
                    continue;
                }

                var offset = cursor.Take(header.Length);
                state.Accept(cursor, header, offset);
            }
        }

        private static void SkipUndefinedLengthSequence(ByteCursor cursor, bool explicitVr, int depth)
        {
            if (depth > MaxSequenceDepth)
            {
                throw new InvalidStudyException("las secuencias anidadas superan la profundidad permitida.");
            }

            while (true)
            {
                var tag = ReadTag(cursor);
                var length = cursor.ReadUInt32();
                if (tag == DicomTags.SequenceDelimitation)
                {
                    return;
                }

                if (tag != DicomTags.Item)
                {
                    throw new InvalidStudyException("secuencia DICOM mal formada.");
                }

                if (length != uint.MaxValue)
                {
                    cursor.Take(length);
                    continue;
                }

                SkipUndefinedLengthItem(cursor, explicitVr, depth);
            }
        }

        private static void SkipUndefinedLengthItem(ByteCursor cursor, bool explicitVr, int depth)
        {
            while (true)
            {
                var header = ReadHeader(cursor, explicitVr);
                if (header.Tag == DicomTags.ItemDelimitation)
                {
                    return;
                }

                if (header.Length == uint.MaxValue)
                {
                    SkipUndefinedLengthSequence(cursor, explicitVr, depth + 1);
                }
                else
                {
                    cursor.Take(header.Length);
                }
            }
        }

        private static uint ReadTag(ByteCursor cursor)
        {
            var group = cursor.ReadUInt16();
            var element = cursor.ReadUInt16();
            return ((uint)group << 16) | element;
        }

        private static ElementHeader ReadHeader(ByteCursor cursor, bool explicitVr)
        {
            var tag = ReadTag(cursor);
            if ((tag >> 16) == 0xFFFE)
            {
                // Item and delimitation tags never carry a VR.
                return new ElementHeader(tag, null, cursor.ReadUInt32());
            }

            if (!explicitVr)
            {
                return new ElementHeader(tag, DicomTags.ImplicitVr(tag), cursor.ReadUInt32());
            }

            var vr = cursor.ReadAscii(2);
            if (DicomTags.HasLongLength(vr))
            {
                cursor.ReadUInt16(); // reserved
                return new ElementHeader(tag, vr, cursor.ReadUInt32());
            }

            return new ElementHeader(tag, vr, cursor.ReadUInt16());
        }

        private static string Text(ByteCursor cursor, int offset, uint length)
        {
            var chars = new char[length];
            for (var i = 0; i < length; i++)
            {
                var b = cursor.ByteAt(offset + i);
                chars[i] = b >= 0x20 && b < 0x7F ? (char)b : ' ';
            }

            return new string(chars).Trim(' ', '\0');
        }

        private readonly struct ElementHeader
        {
            public readonly uint Tag;
            public readonly string Vr;
            public readonly uint Length;

            public ElementHeader(uint tag, string vr, uint length)
            {
                Tag = tag;
                Vr = vr;
                Length = length;
            }
        }

        /// <summary>Collects only whitelisted attributes while the dataset is scanned.</summary>
        private sealed class ParseState
        {
            private readonly DicomSlice _slice = new DicomSlice();
            private int _bitsAllocated = 16;
            private int _samplesPerPixel = 1;
            private int _pixelOffset = -1;
            private uint _pixelLength;
            private ByteCursor _pixelCursor;
            private bool _hasOrientation;

            public bool HasPixelData => _pixelOffset >= 0;

            public void Accept(ByteCursor cursor, ElementHeader header, int offset)
            {
                switch (header.Tag)
                {
                    case DicomTags.StudyDate:
                        var date = Text(cursor, offset, header.Length);
                        if (date.Length >= 4 && int.TryParse(date.Substring(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var year))
                        {
                            _slice.StudyYear = year;
                        }

                        break;
                    case DicomTags.Modality:
                        _slice.Modality = Text(cursor, offset, header.Length);
                        break;
                    case DicomTags.SeriesDescription:
                        _slice.SeriesDescription = Text(cursor, offset, header.Length);
                        break;
                    case DicomTags.StudyInstanceUid:
                        _slice.StudyInstanceUid = Text(cursor, offset, header.Length);
                        break;
                    case DicomTags.SeriesInstanceUid:
                        _slice.SeriesInstanceUid = Text(cursor, offset, header.Length);
                        break;
                    case DicomTags.InstanceNumber:
                        _slice.InstanceNumber = (int)Decimals(cursor, offset, header.Length, 1)[0];
                        break;
                    case DicomTags.SliceThickness:
                        _slice.SliceThickness = Decimals(cursor, offset, header.Length, 1)[0];
                        break;
                    case DicomTags.ImagePositionPatient:
                        var p = Decimals(cursor, offset, header.Length, 3);
                        _slice.ImagePosition = new Vector3d(p[0], p[1], p[2]);
                        break;
                    case DicomTags.ImageOrientationPatient:
                        var o = Decimals(cursor, offset, header.Length, 6);
                        _slice.RowDirection = UnitOrThrow(new Vector3d(o[0], o[1], o[2]));
                        _slice.ColumnDirection = UnitOrThrow(new Vector3d(o[3], o[4], o[5]));
                        _hasOrientation = true;
                        break;
                    case DicomTags.PixelSpacing:
                        var s = Decimals(cursor, offset, header.Length, 2);
                        _slice.RowSpacing = s[0];
                        _slice.ColumnSpacing = s[1];
                        break;
                    case DicomTags.RescaleIntercept:
                        _slice.Rescale = new RescaleFunction(_slice.Rescale.Slope, Decimals(cursor, offset, header.Length, 1)[0]);
                        break;
                    case DicomTags.RescaleSlope:
                        _slice.Rescale = new RescaleFunction(Decimals(cursor, offset, header.Length, 1)[0], _slice.Rescale.Intercept);
                        break;
                    case DicomTags.SamplesPerPixel:
                        _samplesPerPixel = UShort(cursor, offset, header.Length);
                        break;
                    case DicomTags.Rows:
                        _slice.Rows = UShort(cursor, offset, header.Length);
                        break;
                    case DicomTags.Columns:
                        _slice.Columns = UShort(cursor, offset, header.Length);
                        break;
                    case DicomTags.BitsAllocated:
                        _bitsAllocated = UShort(cursor, offset, header.Length);
                        break;
                    case DicomTags.BitsStored:
                        _slice.BitsStored = UShort(cursor, offset, header.Length);
                        break;
                    case DicomTags.PixelRepresentation:
                        _slice.PixelIsSigned = UShort(cursor, offset, header.Length) == 1;
                        break;
                    case DicomTags.PixelData:
                        _pixelOffset = offset;
                        _pixelLength = header.Length;
                        _pixelCursor = cursor;
                        break;
                }
            }

            public DicomSlice ToSlice()
            {
                if (!HasPixelData)
                {
                    return _slice; // e.g. DICOMDIR or a structured report: no image
                }

                if (_samplesPerPixel != 1)
                {
                    throw new InvalidStudyException("solo se admiten imágenes en escala de grises.");
                }

                if (_bitsAllocated != 16)
                {
                    throw new InvalidStudyException($"BitsAllocated = {_bitsAllocated}; solo se admiten píxeles de 16 bits.");
                }

                if (_slice.BitsStored < 1 || _slice.BitsStored > 16)
                {
                    throw new InvalidStudyException("BitsStored es inválido.");
                }

                if (_slice.Rows <= 0 || _slice.Columns <= 0 || _slice.Rows > MaxImageSide || _slice.Columns > MaxImageSide)
                {
                    throw new InvalidStudyException("las dimensiones de la imagen son inválidas.");
                }

                if (!_hasOrientation)
                {
                    throw new InvalidStudyException("falta ImageOrientationPatient (0020,0037).");
                }

                var count = _slice.Rows * _slice.Columns;
                if (_pixelLength < (uint)count * 2)
                {
                    throw new InvalidStudyException("PixelData tiene menos bytes de los que indican Rows y Columns.");
                }

                var pixels = new ushort[count];
                for (var n = 0; n < count; n++)
                {
                    var at = _pixelOffset + 2 * n;
                    pixels[n] = (ushort)(_pixelCursor.ByteAt(at) | (_pixelCursor.ByteAt(at + 1) << 8));
                }

                _slice.RawPixels = pixels;
                return _slice;
            }

            private static ushort UShort(ByteCursor cursor, int offset, uint length)
            {
                if (length < 2)
                {
                    throw new InvalidStudyException("un atributo US tiene longitud inválida.");
                }

                return (ushort)(cursor.ByteAt(offset) | (cursor.ByteAt(offset + 1) << 8));
            }

            private static double[] Decimals(ByteCursor cursor, int offset, uint length, int expected)
            {
                var parts = Text(cursor, offset, length).Split('\\');
                if (parts.Length < expected)
                {
                    throw new InvalidStudyException("un atributo numérico tiene menos valores de los esperados.");
                }

                var values = new double[expected];
                for (var i = 0; i < expected; i++)
                {
                    if (!double.TryParse(parts[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]) ||
                        double.IsNaN(values[i]) || double.IsInfinity(values[i]))
                    {
                        throw new InvalidStudyException("un atributo numérico no se puede interpretar.");
                    }
                }

                return values;
            }

            private static Vector3d UnitOrThrow(Vector3d v)
            {
                if (System.Math.Abs(v.Length - 1) > 1e-2)
                {
                    throw new InvalidStudyException("ImageOrientationPatient no contiene vectores unitarios.");
                }

                return v.Normalized();
            }
        }
    }
}
