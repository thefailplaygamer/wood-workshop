namespace WoodWorkshop.Net
{
    /// <summary>
    /// What travels between host and guest. The host owns the workshop, a guest owns nothing but
    /// where it stands and what it would like to do.
    /// </summary>
    public static class Protocol
    {
        /// <summary>
        /// Goes up whenever the meaning of a message changes. Two versions that differ never
        /// talk, because a silent mismatch is a desync nobody can read.
        /// </summary>
        public const int Version = 5;

        public const int MaxPlayers = 10;

        /// <summary>How long a guest waits at the door before it gives up, in seconds.</summary>
        public const double DoorPatience = 25.0;

        /// <summary>How long either side listens to nothing before the other one counts as gone.</summary>
        public const double Silence = 15.0;

        /// <summary>Ten per second, the simulation tick. Nothing goes out between two ticks.</summary>
        public const float SendInterval = 0.1f;
    }

    public enum ToHost : byte
    {
        Hello = 1,
        /// <summary>Where the guest stands. Movement is the one thing a guest decides itself.</summary>
        Frame = 2,
        Intent = 3,
        Bye = 4,
        Ping = 5
    }

    public enum ToGuest : byte
    {
        Welcome = 1,
        Refused = 2,
        Snapshot = 3,
        Chat = 4,
        Pong = 5,
        Closed = 6
    }

    public enum Refusal : byte
    {
        None = 0,
        WrongVersion = 1,
        WrongContent = 2,
        Full = 3,
        Closing = 4
    }

    /// <summary>
    /// Everything a guest can ask for. The host decides whether it happens, so a guest that
    /// lies about its hands gets nothing out of it.
    /// </summary>
    public enum IntentKind : byte
    {
        None = 0,
        /// <summary>
        /// Press on whatever is in reach. Target names the thing. At a tree A is where the
        /// marker stood on the guest's own screen, in thousandths and one more, nought for none.
        /// </summary>
        Use = 1,
        HoldBegin = 2,
        HoldEnd = 3,
        /// <summary>
        /// Pick the slot in hand. A says which, B counts the picks, so the guest knows when the
        /// host has caught up with it.
        /// </summary>
        Select = 4,
        Drop = 5,
        /// <summary>Move something between pack, crate and stand. A and B are the slots.</summary>
        Shift = 6,
        Buy = 7,
        Sell = 8,
        /// <summary>
        /// One stroke at a station. A says which hand at the sawhorse, B where the marker stood
        /// at a bench, in thousandths and one more.
        /// </summary>
        Stroke = 9,
        /// <summary>A turn of the wheel at the lathe, A is the direction.</summary>
        Wheel = 10,
        /// <summary>Where the chisel sits along the piece, A is a thousandth.</summary>
        Guide = 11,
        /// <summary>Take a machine into your hands. Target names it.</summary>
        Haul = 12,
        /// <summary>
        /// Put the machine down. A holds the spot in centimetres, B the quarter turn. The host
        /// checks whether it may stand there, a guest only asks.
        /// </summary>
        Settle = 13,
        /// <summary>Service the machine that is named, so it runs again.</summary>
        Service = 14,
        /// <summary>Take the machine that is named away again, half the price comes back.</summary>
        Scrap = 15,
        /// <summary>
        /// A wrench to the section that is named: it turns round, or its tap goes on and off
        /// where it stands at a store.
        /// </summary>
        Wrench = 16,
        /// <summary>
        /// A sign where the guest stands. A is the spot in centimetres across, B along, and
        /// the host takes the floor from where that guest really is.
        /// </summary>
        Mark = 17
    }

    /// <summary>One thing a guest wants done. Four numbers cover everything so far.</summary>
    public struct NetIntent
    {
        public IntentKind Kind;
        /// <summary>What it applies to: a station name, an item id, an upgrade id.</summary>
        public string Target;
        public int A;
        public int B;

        public NetIntent(IntentKind kind, string target = null, int a = 0, int b = 0)
        {
            Kind = kind;
            Target = target;
            A = a;
            B = b;
        }

        public void Write(NetWriter writer)
        {
            writer.Byte((byte)Kind);
            writer.Text(Target);
            writer.Int(A);
            writer.Int(B);
        }

        public static NetIntent Read(NetReader reader)
        {
            var intent = new NetIntent();
            intent.Kind = (IntentKind)reader.Byte();
            intent.Target = reader.Text();
            intent.A = reader.Int();
            intent.B = reader.Int();
            return intent;
        }

        public override string ToString() =>
            Kind + (string.IsNullOrEmpty(Target) ? "" : " " + Target) + " " + A + " " + B;
    }

    /// <summary>Where somebody is and what they are doing with their body.</summary>
    public struct PlayerFrame
    {
        public int Id;
        public float X;
        public float Y;
        public float Z;
        public float Yaw;
        public float Pitch;
        /// <summary>What is in the hand, so everybody sees the trunk on the shoulder.</summary>
        public string HeldItem;
        public string HeldWood;
        public byte HeldQuality;
        public bool Working;

        public void Write(NetWriter writer)
        {
            writer.Byte((byte)Id);
            writer.Small(X);
            writer.Small(Y);
            writer.Small(Z);
            writer.Angle(Yaw);
            writer.Angle(Pitch);
            writer.Text(HeldItem);
            writer.Text(HeldWood);
            writer.Byte(HeldQuality);
            writer.Bool(Working);
        }

        public static PlayerFrame Read(NetReader reader)
        {
            var frame = new PlayerFrame();
            frame.Id = reader.Byte();
            frame.X = reader.Small();
            frame.Y = reader.Small();
            frame.Z = reader.Small();
            frame.Yaw = reader.Angle();
            frame.Pitch = reader.Angle();
            frame.HeldItem = reader.Text();
            frame.HeldWood = reader.Text();
            frame.HeldQuality = reader.Byte();
            frame.Working = reader.Bool();
            return frame;
        }
    }
}
