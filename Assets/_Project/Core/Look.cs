namespace WoodWorkshop.Core
{
    /// <summary>
    /// What somebody looks like. Nine small numbers, because it has to travel in a packet and
    /// sit in a save, and because a workshop full of people has to stay cheap.
    ///
    /// The look belongs to the person at the keyboard, not to the company, which is why it is
    /// written as one short line and kept with the other settings of that computer.
    /// </summary>
    public sealed class Look
    {
        /// <summary>Stocky, tall, slight, broad. Changes height and width, nothing else.</summary>
        public int Build;

        public int Skin;
        public int Hair;
        public int HairCut;
        public int Beard;

        public int Shirt;
        public int Trousers;

        /// <summary>What is worn over the shirt, from the cosmetics the firm has earned.</summary>
        public string Apron = "";

        /// <summary>What is on the head, same list.</summary>
        public string Hat = "";

        public static readonly int Builds = 4;
        public static readonly int Cuts = 4;
        public static readonly int Beards = 3;

        /// <summary>The colours to pick from, as hex, so content and code say the same thing.</summary>
        public static readonly string[] Skins =
            { "#F0C8A0", "#E0AC7E", "#C68642", "#8D5524", "#5C3317", "#FFE0BD" };

        public static readonly string[] Hairs =
            { "#2B1B12", "#6B4423", "#B08040", "#D9C28A", "#8E2B20", "#9A9A9A", "#2F4F6F" };

        public static readonly string[] Cloths =
            { "#3A5A7A", "#5A7A3A", "#7A3A3A", "#6A4A7A", "#C8B48A", "#3A3A42", "#A8623A", "#2F6F6A" };

        /// <summary>One short line, for the wire and for the preferences.</summary>
        public string Pack() =>
            Build + "," + Skin + "," + Hair + "," + HairCut + "," + Beard + "," +
            Shirt + "," + Trousers + "," + (Apron ?? "") + "," + (Hat ?? "");

        /// <summary>Reads one back. Anything broken gives the look everybody starts with.</summary>
        public static Look Unpack(string line)
        {
            var look = new Look();
            if (string.IsNullOrEmpty(line)) return look;

            var parts = line.Split(',');
            if (parts.Length < 7) return look;

            look.Build = Number(parts[0], Builds);
            look.Skin = Number(parts[1], Skins.Length);
            look.Hair = Number(parts[2], Hairs.Length);
            look.HairCut = Number(parts[3], Cuts);
            look.Beard = Number(parts[4], Beards);
            look.Shirt = Number(parts[5], Cloths.Length);
            look.Trousers = Number(parts[6], Cloths.Length);

            if (parts.Length > 7) look.Apron = parts[7];
            if (parts.Length > 8) look.Hat = parts[8];

            return look;
        }

        static int Number(string text, int many)
        {
            int value;
            if (!int.TryParse(text, out value)) return 0;

            if (value < 0) return 0;
            return value >= many ? many - 1 : value;
        }

        /// <summary>How tall this build stands, as a factor on the usual figure.</summary>
        public float Height
        {
            get
            {
                switch (Build)
                {
                    case 1: return 1.08f;
                    case 2: return 0.94f;
                    case 3: return 1.02f;
                    default: return 1f;
                }
            }
        }

        /// <summary>How wide, the same way.</summary>
        public float Width
        {
            get
            {
                switch (Build)
                {
                    case 1: return 0.94f;
                    case 2: return 0.92f;
                    case 3: return 1.16f;
                    default: return 1.05f;
                }
            }
        }

        public string SkinHex => Skins[Clamp(Skin, Skins.Length)];
        public string HairHex => Hairs[Clamp(Hair, Hairs.Length)];
        public string ShirtHex => Cloths[Clamp(Shirt, Cloths.Length)];
        public string TrousersHex => Cloths[Clamp(Trousers, Cloths.Length)];

        static int Clamp(int value, int many) => value < 0 ? 0 : value >= many ? many - 1 : value;

        public Look Copy() => Unpack(Pack());
    }
}
