using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace WoodWorkshop.Net
{
    /// <summary>
    /// Writes a message into bytes. Small on purpose: a snapshot goes out ten times a second to
    /// every player, so every field is written in the shortest form that still reads back
    /// exactly, and nothing carries a field name.
    /// </summary>
    public sealed class NetWriter
    {
        byte[] _data;
        int _at;

        public NetWriter(int capacity = 256) => _data = new byte[capacity];

        public int Length => _at;

        public void Reset() => _at = 0;

        /// <summary>Whether exactly this is what has been written so far.</summary>
        public bool Is(byte[] other)
        {
            if (other == null || other.Length != _at) return false;
            for (int i = 0; i < _at; i++) if (_data[i] != other[i]) return false;
            return true;
        }

        void Room(int bytes)
        {
            if (_at + bytes <= _data.Length) return;
            int size = _data.Length;
            while (size < _at + bytes) size *= 2;
            Array.Resize(ref _data, size);
        }

        public void Byte(byte value)
        {
            Room(1);
            _data[_at++] = value;
        }

        public void Bool(bool value) => Byte(value ? (byte)1 : (byte)0);

        public void Short(short value)
        {
            Room(2);
            _data[_at++] = (byte)value;
            _data[_at++] = (byte)(value >> 8);
        }

        public void Int(int value)
        {
            Room(4);
            _data[_at++] = (byte)value;
            _data[_at++] = (byte)(value >> 8);
            _data[_at++] = (byte)(value >> 16);
            _data[_at++] = (byte)(value >> 24);
        }

        public void Long(long value)
        {
            Int((int)value);
            Int((int)(value >> 32));
        }

        public void Float(float value) => Int(BitConverter.ToInt32(BitConverter.GetBytes(value), 0));

        /// <summary>
        /// A position in centimetres. Nobody sees a centimetre at the other end of the room, and
        /// it halves what a player frame costs.
        /// </summary>
        public void Small(float value) => Short((short)Clamp(value * 100f, short.MinValue, short.MaxValue));

        /// <summary>An angle as one byte. Three degrees of error on a head nobody is measuring.</summary>
        public void Angle(float degrees)
        {
            float turned = degrees % 360f;
            if (turned < 0f) turned += 360f;
            Byte((byte)(turned / 360f * 255f));
        }

        public void Text(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                Byte(0);
                return;
            }

            // The length is one byte, and an umlaut takes two.
            if (value.Length > 120) value = value.Substring(0, 120);
            var bytes = Encoding.UTF8.GetBytes(value);
            while (bytes.Length > 255)
            {
                value = value.Substring(0, value.Length - 8);
                bytes = Encoding.UTF8.GetBytes(value);
            }

            Byte((byte)bytes.Length);
            Room(bytes.Length);
            Buffer.BlockCopy(bytes, 0, _data, _at, bytes.Length);
            _at += bytes.Length;
        }

        /// <summary>
        /// A whole sentence. The short text above is for names and ids, and a line that names
        /// a person, a machine and a price is longer than that.
        /// </summary>
        public void Line(string value)
        {
            var bytes = string.IsNullOrEmpty(value) ? new byte[0] : Encoding.UTF8.GetBytes(value);
            int length = bytes.Length > 2000 ? 2000 : bytes.Length;

            Short((short)length);
            Room(length);
            Buffer.BlockCopy(bytes, 0, _data, _at, length);
            _at += length;
        }

        public void Bytes(byte[] value)
        {
            Int(value == null ? 0 : value.Length);
            if (value == null || value.Length == 0) return;
            Room(value.Length);
            Buffer.BlockCopy(value, 0, _data, _at, value.Length);
            _at += value.Length;
        }

        /// <summary>Everything another writer holds, with its length in front.</summary>
        public void Bytes(NetWriter other)
        {
            Int(other._at);
            Room(other._at);
            Buffer.BlockCopy(other._data, 0, _data, _at, other._at);
            _at += other._at;
        }

        public byte[] ToArray()
        {
            var copy = new byte[_at];
            Buffer.BlockCopy(_data, 0, copy, 0, _at);
            return copy;
        }

        static float Clamp(float value, float low, float high) =>
            value < low ? low : (value > high ? high : value);
    }

    /// <summary>Reads back what <see cref="NetWriter"/> wrote, in the same order.</summary>
    public sealed class NetReader
    {
        readonly byte[] _data;
        int _at;

        public NetReader(byte[] data)
        {
            _data = data ?? new byte[0];
        }

        public bool AtEnd => _at >= _data.Length;
        public int Left => _data.Length - _at;

        public byte Byte() => _at < _data.Length ? _data[_at++] : (byte)0;

        public bool Bool() => Byte() != 0;

        public short Short() => (short)(Byte() | (Byte() << 8));

        public int Int() => Byte() | (Byte() << 8) | (Byte() << 16) | (Byte() << 24);

        public long Long()
        {
            long low = (uint)Int();
            long high = Int();
            return low | (high << 32);
        }

        public float Float() => BitConverter.ToSingle(BitConverter.GetBytes(Int()), 0);

        public float Small() => Short() / 100f;

        public float Angle() => Byte() / 255f * 360f;

        public string Text()
        {
            int length = Byte();
            if (length == 0) return null;
            if (_at + length > _data.Length) length = _data.Length - _at;
            string value = Encoding.UTF8.GetString(_data, _at, length);
            _at += length;
            return value;
        }

        public string Line()
        {
            int length = Short();
            if (length <= 0) return "";
            if (_at + length > _data.Length) length = _data.Length - _at;
            string value = Encoding.UTF8.GetString(_data, _at, length);
            _at += length;
            return value;
        }

        public byte[] Bytes()
        {
            int length = Int();
            if (length <= 0 || _at + length > _data.Length) return new byte[0];
            var copy = new byte[length];
            Buffer.BlockCopy(_data, _at, copy, 0, length);
            _at += length;
            return copy;
        }
    }

    /// <summary>
    /// Makes a picture of the workshop small. A works with three hundred belts says the same
    /// few words thousands of times, and squeezed it is a tenth of the size.
    /// </summary>
    public static class Squeeze
    {
        public static byte[] Pack(byte[] plain)
        {
            using (var into = new MemoryStream())
            {
                using (var press = new DeflateStream(into, CompressionLevel.Fastest, true))
                    press.Write(plain, 0, plain.Length);

                return into.ToArray();
            }
        }

        public static byte[] Unpack(byte[] small)
        {
            using (var from = new MemoryStream(small))
            using (var press = new DeflateStream(from, CompressionMode.Decompress))
            using (var into = new MemoryStream())
            {
                press.CopyTo(into);
                return into.ToArray();
            }
        }
    }
}
