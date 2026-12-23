using System;
using System.Collections.Generic;

namespace WoodWorkshop.Net
{
    /// <summary>
    /// Runs the lobby. Takes in guests, applies what they ask for, and sends the workshop back
    /// out: what changed ten times a second, where everybody stands twenty times. The host is player zero and never waits for anybody.
    /// </summary>
    public sealed class NetHost
    {
        public sealed class Guest
        {
            public int Id;
            public int Peer;
            public string Name;
            public string Look;
            public bool Seated;
            public double Quiet;
            public string Key;
        }

        readonly Dictionary<int, Guest> _byPeer = new Dictionary<int, Guest>();
        readonly List<PlayerFrame> _frames = new List<PlayerFrame>();
        readonly NetWriter _out = new NetWriter(1024);

        ITransport _transport;
        IHostWorld _world;
        double _since;
        double _stepped;
        int _nextId = 1;

        public int Tick { get; private set; }
        public bool Running => _transport != null;
        public int CrewCount => _byPeer.Count + 1;
        public IEnumerable<Guest> Guests => _byPeer.Values;
        /// <summary>Why the doors are shut again, packed. Null while all is well.</summary>
        public string Trouble { get; private set; }

        /// <summary>Counts what went out, so `net status` can show it.</summary>
        public int SentMessages { get; private set; }

        public void Start(ITransport transport, IHostWorld world, int maxPlayers = Protocol.MaxPlayers)
        {
            _transport = transport;
            _world = world;
            _byPeer.Clear();
            _nextId = 1;
            Trouble = null;
            transport.Host(maxPlayers);
        }

        public void Stop()
        {
            if (_transport == null) return;

            var bye = new NetWriter(4);
            bye.Byte((byte)ToGuest.Closed);
            bye.Line("net.closed");
            _transport.Broadcast(bye.ToArray());

            _transport.Leave();
            _transport = null;
            _byPeer.Clear();
        }

        /// <summary>A line to one person, not to the room.</summary>
        public void Say(int player, string line)
        {
            if (_transport == null || string.IsNullOrEmpty(line)) return;

            foreach (var guest in _byPeer.Values)
            {
                if (guest.Id != player) continue;

                var note = new NetWriter(64);
                note.Byte((byte)ToGuest.Chat);
                note.Line(line);
                _transport.Send(guest.Peer, note.ToArray());
                SentMessages++;
                return;
            }
        }

        public void Update(double deltaTime)
        {
            if (_transport == null) return;

            NetEvent what;
            while (_transport.Poll(out what)) Handle(what);

            Lost(deltaTime);

            _stepped += deltaTime;
            if (_stepped >= Protocol.StepInterval)
            {
                _stepped = 0.0;
                Steps();
            }

            _since += deltaTime;
            if (_since < Protocol.SendInterval) return;
            _since = 0.0;
            Tick++;
            Broadcast();
        }

        /// <summary>
        /// Whoever says nothing for a while is gone, whatever the wire claims. A pulled plug
        /// never sends a goodbye, and the bench they stood at should not stay taken.
        /// </summary>
        void Lost(double deltaTime)
        {
            int gone = -1;

            foreach (var pair in _byPeer)
            {
                pair.Value.Quiet += deltaTime;
                if (pair.Value.Quiet > Protocol.Silence) gone = pair.Key;
            }

            if (gone >= 0) Drop(gone);
        }

        void Handle(NetEvent what)
        {
            switch (what.Kind)
            {
                case NetEventKind.Failed:
                    Trouble = what.Note ?? "net.failed";
                    break;

                case NetEventKind.Connected:
                    // Nothing yet. A peer counts as crew once it says hello.
                    break;

                case NetEventKind.Disconnected:
                    Drop(what.Peer);
                    break;

                case NetEventKind.Data:
                    Read(what.Peer, new NetReader(what.Data));
                    break;
            }
        }

        void Drop(int peer)
        {
            Guest guest;
            if (!_byPeer.TryGetValue(peer, out guest)) return;
            _byPeer.Remove(peer);
            if (guest.Seated) _world.Forget(guest.Id);
        }

        void Read(int peer, NetReader reader)
        {
            var kind = (ToHost)reader.Byte();
            Guest guest;
            _byPeer.TryGetValue(peer, out guest);

            if (kind == ToHost.Hello)
            {
                Seat(peer, reader);
                return;
            }

            if (guest == null || !guest.Seated) return;
            guest.Quiet = 0.0;

            switch (kind)
            {
                case ToHost.Frame:
                    var frame = PlayerFrame.Read(reader);
                    frame.Id = guest.Id;
                    _world.Place(guest.Id, frame);
                    break;

                case ToHost.Intent:
                    int count = reader.Byte();
                    for (int i = 0; i < count; i++)
                        _world.Apply(guest.Id, NetIntent.Read(reader));
                    break;

                case ToHost.Bye:
                    Drop(peer);
                    break;

                case ToHost.Ping:
                    _out.Reset();
                    _out.Byte((byte)ToGuest.Pong);
                    _out.Long(reader.Long());
                    _transport.Send(peer, _out.ToArray());
                    break;
            }
        }

        void Seat(int peer, NetReader reader)
        {
            int version = reader.Int();
            string hash = reader.Text();
            string name = reader.Text();
            string key = reader.Text();
            string look = reader.Text();

            // Asked twice, because the first answer got lost. The seat is the same one.
            Drop(peer);

            Refusal no = Refusal.None;
            if (version != Protocol.Version) no = Refusal.WrongVersion;
            else if (hash != _world.ContentHash) no = Refusal.WrongContent;
            else if (_byPeer.Count + 1 >= Protocol.MaxPlayers) no = Refusal.Full;

            if (no != Refusal.None)
            {
                _out.Reset();
                _out.Byte((byte)ToGuest.Refused);
                _out.Byte((byte)no);
                _transport.Send(peer, _out.ToArray());
                SentMessages++;
                return;
            }

            var guest = new Guest
            {
                Id = _nextId++,
                Peer = peer,
                Name = string.IsNullOrEmpty(name) ? "?" : name,
                Key = key,
                Look = look ?? "",
                Seated = true
            };
            _byPeer[peer] = guest;
            _world.Accept(guest.Id, guest.Key, guest.Name, guest.Look);

            _out.Reset();
            _out.Byte((byte)ToGuest.Welcome);
            _out.Byte((byte)guest.Id);
            _out.Text(_world.CompanyName);
            _out.Bytes(Picture(true));
            _transport.Send(peer, _out.ToArray());
            SentMessages++;
        }

        /// <summary>Where everybody stands, on a message of its own that nothing waits for.</summary>
        void Steps()
        {
            if (_byPeer.Count == 0) return;

            _frames.Clear();
            _world.CollectFrames(_frames);

            _out.Reset();
            _out.Byte((byte)ToGuest.Steps);
            _out.Byte((byte)_frames.Count);
            for (int i = 0; i < _frames.Count; i++) _frames[i].Write(_out);

            var data = _out.ToArray();
            foreach (var guest in _byPeer.Values)
                if (guest.Seated) _transport.Send(guest.Peer, data, false);
        }

        void Broadcast()
        {
            if (_byPeer.Count == 0) return;

            _rest -= Protocol.SendInterval;
            bool world = _rest <= 0.0 && _world.WorldChanged;

            _out.Reset();
            _out.Byte((byte)ToGuest.Snapshot);
            _out.Int(Tick);

            _live.Reset();
            _world.WriteLive(_live);
            _out.Bytes(_live.ToArray());

            // The workshop itself only goes out when it is due. Walking does not change it.
            _out.Bytes(world ? Picture(false) : null);

            // Only to whoever has a seat. Somebody still at the door has no use for it yet.
            var data = _out.ToArray();
            foreach (var guest in _byPeer.Values)
                if (guest.Seated) _transport.Send(guest.Peer, data);

            SentMessages++;
        }

        double _rest;

        readonly NetWriter _live = new NetWriter(512);
        readonly NetWriter _picture = new NetWriter(8192);

        byte[] Picture(bool all)
        {
            _picture.Reset();
            _world.WriteWorld(_picture, all);
            if (_picture.Length == 0) return null;

            // A small workshop is told ten times a second, a big works less often. That way
            // the line of the host carries both.
            var small = Squeeze.Pack(_picture.ToArray());
            if (!all) _rest = Math.Min(small.Length / 60000.0, 0.5);
            return small;
        }
    }
}
