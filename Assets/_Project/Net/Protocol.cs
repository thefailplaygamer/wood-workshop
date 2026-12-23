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
        public const int Version = 7;

        public const int MaxPlayers = 10;

        /// <summary>How long a guest waits at the door before it gives up, in seconds.</summary>
        public const double DoorPatience = 25.0;

        /// <summary>How long either side listens to nothing before the other one counts as gone.</summary>
        public const double Silence = 15.0;

        /// <summary>Ten per second, the simulation tick. Nothing goes out between two ticks.</summary>
        public const float SendInterval = 0.1f;

        /// <summary>
        /// Where everybody stands goes out twice as often and on its own, without waiting for
        /// anything. A step that got lost is replaced by the next one.
        /// </summary>
        public const float StepInterval = 0.05f;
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
        Closed = 6,
        /// <summary>Where everybody stands. May get lost, the next one is on its way.</summary>
        Steps = 7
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
        /// Press on whatever is in reach. Target names the thing. At a tree A is how far beside
        /// the green the guest's marker stood, see <see cref="Aim"/>, nought for no marker yet.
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
        /// One stroke at a station. A says for which piece since the work began, with the hand
        /// at the sawhorse as its sign. B is how far beside the green the marker stood, see
        /// <see cref="Aim"/>, or at the sawhorse the time since the last pull in thousandths
        /// and one more.
        /// </summary>
        Stroke = 9,
        /// <summary>A turn of the wheel at the lathe, A is the direction.</summary>
        Wheel = 10,
        /// <summary>
        /// One cut at the lathe. A is where the chisel sits along the piece, B how far it
        /// travelled, both in hundred thousandths. The guest cuts the same piece with the same
        /// two numbers, so both end up with the same wood.
        /// </summary>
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

    /// <summary>
    /// How a stroke travels: how far beside the green the marker stood on the screen of
    /// whoever pressed. Where the green sat does not matter then, it jumps after every hit and
    /// jumps somewhere else on every computer.
    /// </summary>
    public static class Aim
    {
        const float Fine = 100000f;

        /// <summary>Always above nought, because nought says there was no marker.</summary>
        public static int Pack(float beside) => 1 + (int)((beside + 1f) * Fine + 0.5f);

        public static float Unpack(int packed) => (packed - 1) / Fine - 1f;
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
        /// <summary>
        /// When this was, in milliseconds on the clock of whoever it is about. The others move
        /// the body along these and not along the moments the messages happened to come in.
        /// </summary>
        public int Stamp;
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
        /// <summary>Counts the swings at a tree, so the arm goes on every screen.</summary>
        public byte Swings;

        public void Write(NetWriter writer)
        {
            writer.Byte((byte)Id);
            writer.Int(Stamp);
            writer.Small(X);
            writer.Small(Y);
            writer.Small(Z);
            writer.Angle(Yaw);
            writer.Angle(Pitch);
            writer.Text(HeldItem);
            writer.Text(HeldWood);
            writer.Byte(HeldQuality);
            writer.Bool(Working);
            writer.Byte(Swings);
        }

        public static PlayerFrame Read(NetReader reader)
        {
            var frame = new PlayerFrame();
            frame.Id = reader.Byte();
            frame.Stamp = reader.Int();
            frame.X = reader.Small();
            frame.Y = reader.Small();
            frame.Z = reader.Small();
            frame.Yaw = reader.Angle();
            frame.Pitch = reader.Angle();
            frame.HeldItem = reader.Text();
            frame.HeldWood = reader.Text();
            frame.HeldQuality = reader.Byte();
            frame.Working = reader.Bool();
            frame.Swings = reader.Byte();
            return frame;
        }
    }
}
