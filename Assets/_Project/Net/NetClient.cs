using System.Collections.Generic;

namespace WoodWorkshop.Net
{
    /// <summary>
    /// The guest end. Sends where it stands and what it would like to do, and otherwise believes
    /// everything the host says. Nothing here decides anything about the workshop.
    /// </summary>
    public sealed class NetClient
    {
        readonly List<NetIntent> _wanted = new List<NetIntent>();
        readonly List<PlayerFrame> _frames = new List<PlayerFrame>();
        readonly NetWriter _out = new NetWriter(512);

        ITransport _transport;
        IGuestWorld _world;
        string _name;
        double _since;

        /// <summary>
        /// What this player looks like, packed. Set before joining, because the host files it
        /// the moment somebody sits down and never asks again.
        /// </summary>
        public string Look;

        /// <summary>The number this computer goes by, made up once and kept.</summary>
        public string Key;

        public int Me { get; private set; } = -1;
        public bool Seated => Me >= 0;
        public bool Running => _transport != null;
        public int Tick { get; private set; }
        public string CompanyName { get; private set; }
        public string Trouble { get; private set; }
        /// <summary>Seconds since the last word from the host. Over five and we are alone.</summary>
        public double Quiet { get; private set; }

        public void Start(ITransport transport, IGuestWorld world, string name, string joinInfo)
        {
            _transport = transport;
            _world = world;
            _name = name ?? "";
            Quiet = 0.0;
            Me = -1;
            Trouble = null;

            if (transport.Kind != TransportKind.Loopback) transport.Join(joinInfo);
            if (transport.State == LobbyState.Connected) Hello();
        }

        public void Stop()
        {
            if (_transport == null) return;

            var bye = new NetWriter(2);
            bye.Byte((byte)ToHost.Bye);
            _transport.Send(0, bye.ToArray());

            _transport.Leave();
            _transport = null;
            Me = -1;
        }

        /// <summary>
        /// Asks the host for something. It happens when the host says so, not before. False when
        /// there is no room for it, which takes a player with more than ten hands.
        /// </summary>
        public bool Want(NetIntent intent)
        {
            if (_wanted.Count >= 250) return false;
            _wanted.Add(intent);
            return true;
        }

        public bool Want(IntentKind kind, string target = null, int a = 0, int b = 0) =>
            Want(new NetIntent(kind, target, a, b));

        public void Update(double deltaTime)
        {
            if (_transport == null) return;

            NetEvent what;
            while (_transport != null && _transport.Poll(out what)) Handle(what);
            if (_transport == null) return;

            Quiet += deltaTime;

            if (Quiet > (Seated ? Protocol.Silence : Protocol.DoorPatience))
            {
                Lost(Seated ? "net.silent" : "net.noanswer");
                return;
            }

            if (!Seated) return;

            // A wish goes out at once. Somebody is waiting for the answer to it.
            SendWants();

            _since += deltaTime;
            if (_since < Protocol.StepInterval) return;
            _since = 0.0;

            SendFrame();
        }

        void Handle(NetEvent what)
        {
            switch (what.Kind)
            {
                case NetEventKind.Connected:
                    Hello();
                    break;

                case NetEventKind.Failed:
                case NetEventKind.Disconnected:
                    Lost(what.Note ?? "net.lost");
                    break;

                case NetEventKind.Data:
                    Read(new NetReader(what.Data));
                    break;
            }
        }

        void Hello()
        {
            _out.Reset();
            _out.Byte((byte)ToHost.Hello);
            _out.Int(Protocol.Version);
            _out.Text(_world.ContentHash);
            _out.Text(_name);
            _out.Text(Key);
            _out.Text(Look ?? "");
            _transport.Send(0, _out.ToArray());
        }

        void Read(NetReader reader)
        {
            Quiet = 0.0;
            var kind = (ToGuest)reader.Byte();

            switch (kind)
            {
                case ToGuest.Welcome:
                    Me = reader.Byte();
                    CompanyName = reader.Text();
                    _world.Seated(Me, CompanyName);
                    Picture(reader.Bytes());
                    break;

                case ToGuest.Refused:
                    Lost(Why((Refusal)reader.Byte()));
                    break;

                case ToGuest.Snapshot:
                    // Nothing that is said before we have a seat is meant for us.
                    if (!Seated) break;

                    Tick = reader.Int();
                    var live = reader.Bytes();
                    Picture(reader.Bytes());
                    if (live.Length > 0) _world.ReadLive(new NetReader(live));
                    break;

                case ToGuest.Steps:
                    if (!Seated) break;

                    int count = reader.Byte();
                    _frames.Clear();
                    for (int i = 0; i < count; i++) _frames.Add(PlayerFrame.Read(reader));
                    _world.ShowOthers(_frames, Me);
                    break;

                case ToGuest.Chat:
                    _world.Told(reader.Line());
                    break;

                case ToGuest.Closed:
                    Lost(reader.Line());
                    break;
            }
        }

        void Picture(byte[] small)
        {
            if (small != null && small.Length > 0)
                _world.ReadWorld(new NetReader(Squeeze.Unpack(small)));
        }

        void SendFrame()
        {
            var frame = _world.MyFrame();
            frame.Id = Me;

            _out.Reset();
            _out.Byte((byte)ToHost.Frame);
            frame.Write(_out);
            _transport.Send(0, _out.ToArray(), false);
        }

        void SendWants()
        {
            if (_wanted.Count == 0) return;

            _out.Reset();
            _out.Byte((byte)ToHost.Intent);
            _out.Byte((byte)_wanted.Count);
            for (int i = 0; i < _wanted.Count; i++) _wanted[i].Write(_out);
            _transport.Send(0, _out.ToArray());
            _wanted.Clear();
        }

        void Lost(string why)
        {
            Trouble = why;

            // The wire first. Whoever hears about it may well start the next connection.
            var wire = _transport;
            _transport = null;
            if (wire != null) wire.Leave();

            if (_world != null) _world.Dropped(why);
            Me = -1;
        }

        static string Why(Refusal no)
        {
            switch (no)
            {
                case Refusal.WrongVersion: return "net.version";
                case Refusal.WrongContent: return "net.content";
                case Refusal.Full: return "net.full";
                case Refusal.Closing: return "net.closed";
                default: return "net.failed";
            }
        }
    }
}
