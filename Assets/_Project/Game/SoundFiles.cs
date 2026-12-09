using System.IO;
using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Reads a wav file into a clip, so real recordings can replace the written ones without a
    /// line of code. Drop a file into StreamingAssets/sounds and it wins over the synthetic one.
    ///
    /// Only plain PCM wav, 8, 16, 24 or 32 bit, which is what every free sound library and
    /// every editor exports. Anything else is refused with a note instead of a crash.
    /// </summary>
    public static class SoundFiles
    {
        public static string Folder => Path.Combine(Application.streamingAssetsPath, "sounds");

        /// <summary>The file for this name, or null when there is none.</summary>
        public static AudioClip Load(string name)
        {
            string path = Path.Combine(Folder, name + ".wav");
            if (!File.Exists(path)) return null;

            try
            {
                return Parse(name, File.ReadAllBytes(path));
            }
            catch (System.Exception problem)
            {
                Debug.LogWarning("[Ton] " + name + ".wav lässt sich nicht lesen: " + problem.Message);
                return null;
            }
        }

        static AudioClip Parse(string name, byte[] bytes)
        {
            if (bytes.Length < 44) throw new InvalidDataException("zu kurz für eine wav Datei");
            if (Tag(bytes, 0) != "RIFF" || Tag(bytes, 8) != "WAVE") throw new InvalidDataException("kein RIFF WAVE");

            int format = 0;
            int channels = 1;
            int rate = 44100;
            int bits = 16;
            int dataAt = -1;
            int dataLength = 0;

            int at = 12;
            while (at + 8 <= bytes.Length)
            {
                string tag = Tag(bytes, at);
                int size = Int(bytes, at + 4);
                int body = at + 8;

                if (tag == "fmt ")
                {
                    format = Short(bytes, body);
                    channels = Short(bytes, body + 2);
                    rate = Int(bytes, body + 4);
                    bits = Short(bytes, body + 14);
                }
                else if (tag == "data")
                {
                    dataAt = body;
                    dataLength = Mathf.Min(size, bytes.Length - body);
                }

                at = body + size + (size % 2);
            }

            if (dataAt < 0) throw new InvalidDataException("kein data Block");
            if (format != 1 && format != 3) throw new InvalidDataException("nur unkomprimiertes PCM");
            if (channels < 1) channels = 1;

            int stride = bits / 8;
            if (stride < 1) throw new InvalidDataException("Bittiefe " + bits + " geht nicht");

            int count = dataLength / stride;
            var samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                int o = dataAt + i * stride;
                switch (bits)
                {
                    case 8: samples[i] = (bytes[o] - 128) / 128f; break;
                    case 16: samples[i] = (short)(bytes[o] | (bytes[o + 1] << 8)) / 32768f; break;
                    case 24:
                        int raw = bytes[o] | (bytes[o + 1] << 8) | (bytes[o + 2] << 16);
                        if ((raw & 0x800000) != 0) raw |= unchecked((int)0xFF000000);
                        samples[i] = raw / 8388608f;
                        break;
                    case 32:
                        samples[i] = format == 3
                            ? System.BitConverter.ToSingle(bytes, o)
                            : Int(bytes, o) / 2147483648f;
                        break;
                    default: throw new InvalidDataException("Bittiefe " + bits + " geht nicht");
                }
            }

            var clip = AudioClip.Create(name, count / channels, channels, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static string Tag(byte[] bytes, int at) =>
            "" + (char)bytes[at] + (char)bytes[at + 1] + (char)bytes[at + 2] + (char)bytes[at + 3];

        static int Int(byte[] b, int at) => b[at] | (b[at + 1] << 8) | (b[at + 2] << 16) | (b[at + 3] << 24);
        static int Short(byte[] b, int at) => b[at] | (b[at + 1] << 8);
    }
}
