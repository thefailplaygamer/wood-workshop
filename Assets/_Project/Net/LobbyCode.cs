using System;
using System.Text;

namespace WoodWorkshop.Net
{
    /// <summary>
    /// Short codes instead of addresses. Nobody reads an IP address to a friend without getting
    /// a digit wrong, and a lobby code is the one thing that has to survive being read out over
    /// a headset.
    ///
    /// The alphabet leaves out the letters that look like digits, so there is no way to confuse
    /// a zero with an O or a one with an I.
    /// </summary>
    public static class LobbyCode
    {
        const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

        /// <summary>A code for a direct join: four bytes of address and the port, ten letters.</summary>
        public static string ForAddress(string address, int port)
        {
            var bytes = Parse(address);
            if (bytes == null) return null;

            long value = 0;
            for (int i = 0; i < 4; i++) value = (value << 8) | bytes[i];
            value = (value << 16) | (uint)(port & 0xFFFF);

            // Most significant letter first, so two codes sort the way the addresses do.
            var text = new StringBuilder(11);
            for (int i = 9; i >= 0; i--)
                text.Append(Alphabet[(int)((value >> (i * 5)) & 31)]);

            text.Insert(5, '-');
            return text.ToString();
        }

        /// <summary>Back to address and port. False when the code is not one of ours.</summary>
        public static bool ToAddress(string code, out string address, out int port)
        {
            address = null;
            port = 0;

            string clean = Clean(code);
            if (clean == null || clean.Length != 10) return false;

            long value = 0;
            for (int i = 0; i < 10; i++)
            {
                int digit = Alphabet.IndexOf(clean[i]);
                if (digit < 0) return false;
                value = (value << 5) | (uint)digit;
            }

            port = (int)(value & 0xFFFF);
            long ip = value >> 16;
            address = ((ip >> 24) & 255) + "." + ((ip >> 16) & 255) + "." +
                      ((ip >> 8) & 255) + "." + (ip & 255);
            return true;
        }

        /// <summary>A code for a Steam lobby, eight letters, no meaning behind them.</summary>
        public static string Random(Random dice)
        {
            var text = new StringBuilder(9);
            for (int i = 0; i < 8; i++) text.Append(Alphabet[dice.Next(Alphabet.Length)]);
            text.Insert(4, '-');
            return text.ToString();
        }

        /// <summary>Upper case, without dashes and spaces. Null when there is nothing left.</summary>
        public static string Clean(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;

            var text = new StringBuilder(code.Length);
            for (int i = 0; i < code.Length; i++)
            {
                char c = char.ToUpperInvariant(code[i]);
                if (c == '-' || c == ' ' || c == '.') continue;

                // People type the letters that are missing from the alphabet anyway.
                if (c == '0') c = 'O';
                if (c == '1') c = 'I';
                text.Append(c);
            }

            return text.Length == 0 ? null : text.ToString();
        }

        /// <summary>True when this looks like a code and not like an address.</summary>
        public static bool LooksLikeCode(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (text.IndexOf(':') >= 0 || text.IndexOf('.') >= 0) return false;

            string clean = Clean(text);
            if (clean == null) return false;

            // An address has dots and digits, a code has neither after cleaning.
            for (int i = 0; i < clean.Length; i++)
                if (Alphabet.IndexOf(clean[i]) < 0) return false;

            return clean.Length == 8 || clean.Length == 10;
        }

        static byte[] Parse(string address)
        {
            if (string.IsNullOrEmpty(address)) return null;

            var parts = address.Split('.');
            if (parts.Length != 4) return null;

            var bytes = new byte[4];
            for (int i = 0; i < 4; i++)
            {
                int value;
                if (!int.TryParse(parts[i], out value) || value < 0 || value > 255) return null;
                bytes[i] = (byte)value;
            }

            return bytes;
        }
    }
}
