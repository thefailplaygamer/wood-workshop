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
            _name = string.IsNullOrEmpty(name) ? "Geselle" : name;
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

        /// <summary>Asks the host for something. It happens when the host says so, not before.</summary>
        public void Want(NetIntent intent)
        {
            if (_wanted.Count < 32) _wanted.Add(intent);
        }

        public void Want(IntentKind kind, string target = null, int a = 0, int b = 0) =>
            Want(new NetIntent(kind, target, a, b));

        public void Update(double deltaTime)
        {
            if (_transport == null) return;

            NetEvent what;
            while (_transport != null && _transport.Poll(out what)) Handle(what);
            if (_transport == null) return;

            Quiet += deltaTime;
            if (!Seated) return;

            _since += deltaTime;
            if (_since < Protocol.SendInterval) return;
            _since = 0.0;

            SendFrame();
            SendWants();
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
                    Lost(what.Note ?? "Verbindung weg");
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
                    _world.ReadWorld(reader);
                    _world.Seated(Me, CompanyName);
                    break;

                case ToGuest.Refused:
                    Lost(Why((Refusal)reader.Byte()));
                    break;

                case ToGuest.Snapshot:
                    Tick = reader.Int();
                    int count = reader.Byte();
                    _frames.Clear();
                    for (int i = 0; i < count; i++) _frames.Add(PlayerFrame.Read(reader));
                    if (reader.Bool()) _world.ReadWorld(reader);
                    _world.ShowOthers(_frames, Me);
                    break;

                case ToGuest.Chat:
                    _world.Told(reader.Text());
                    break;

                case ToGuest.Closed:
                    Lost(reader.Text());
                    break;
            }
        }

        void SendFrame()
        {
            var frame = _world.MyFrame();
            frame.Id = Me;

            _out.Reset();
            _out.Byte((byte)ToHost.Frame);
            frame.Write(_out);
            _transport.Send(0, _out.ToArray());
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
            Me = -1;
            if (_world != null) _world.Dropped(why);
            if (_transport != null) _transport.Leave();
            _transport = null;
        }

        static string Why(Refusal no)
        {
            switch (no)
            {
                case Refusal.WrongVersion: return "Andere Spielversion";
                case Refusal.WrongContent: return "Andere Inhaltsdateien";
                case Refusal.Full: return "Werkstatt ist voll";
                case Refusal.Closing: return "Der Host schließt gerade";
                default: return "Abgelehnt";
            }
        }
    }
}
