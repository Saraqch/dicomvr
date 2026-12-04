using DicomVR.Core.Application.Common;

namespace DicomVR.Core.Dicom
{
    /// <summary>Little-endian reader over a byte array with bounds checks on every access.</summary>
    internal sealed class ByteCursor
    {
        private readonly byte[] _data;

        public ByteCursor(byte[] data, int position)
        {
            _data = data;
            Position = position;
        }

        public int Position { get; private set; }

        public int Remaining => _data.Length - Position;

        public bool CanRead(int count) => count >= 0 && Remaining >= count;

        public ushort ReadUInt16()
        {
            Require(2);
            var v = (ushort)(_data[Position] | (_data[Position + 1] << 8));
            Position += 2;
            return v;
        }

        public uint ReadUInt32()
        {
            Require(4);
            var v = (uint)(_data[Position] | (_data[Position + 1] << 8) | (_data[Position + 2] << 16) | (_data[Position + 3] << 24));
            Position += 4;
            return v;
        }

        public string ReadAscii(int count)
        {
            Require(count);
            var chars = new char[count];
            for (var i = 0; i < count; i++)
            {
                chars[i] = (char)_data[Position + i];
            }

            Position += count;
            return new string(chars);
        }

        public ushort PeekUInt16()
        {
            Require(2);
            return (ushort)(_data[Position] | (_data[Position + 1] << 8));
        }

        /// <summary>Returns the offset of the value and advances past it.</summary>
        public int Take(uint length)
        {
            if (length > int.MaxValue || !CanRead((int)length))
            {
                throw new InvalidStudyException("El archivo DICOM está truncado o declara una longitud inválida.");
            }

            var start = Position;
            Position += (int)length;
            return start;
        }

        public byte ByteAt(int offset) => _data[offset];

        private void Require(int count)
        {
            if (!CanRead(count))
            {
                throw new InvalidStudyException("El archivo DICOM está truncado.");
            }
        }
    }
}
