using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace WoodWorkshop.Net
{
    /// <summary>
    /// Host and guests in one process. Carries the tests, and in the game it carries
    /// `net fakeclients`, which is how a crew of six gets tried out without six computers.
    ///
    /// Lag and loss are built in, because a connection that never hurts proves nothing.
    /// </summary>
    public sealed class LoopbackTransport : ITransport
    {
        /// <summary>Everything in flight, shared by the two ends of one wire.</summary>
        sealed class Wire
        {
            public readonly Queue<Parcel> ToHost = new Queue<Parcel>();
            public readonly Queue<Parcel> ToGuest = new Queue<Parcel>();
        }

        struct Parcel
        {
            public byte[] Data;
            public double Due;
        }

        static readonly Stopwatch _clock = Stopwatch.StartNew();

        readonly Dictionary<int, Wire> _wires = new Dictionary<int, Wire>();
        readonly Queue<NetEvent> _events = new Queue<NetEvent>();
        readonly Random _dice = new Random(4711);

        LoopbackTransport _host;
        int _peer;
        int _next = 1;
        int _room = Protocol.MaxPlayers;

        /// <summary>One way delay in seconds, set by `net lag`.</summary>
        public double Lag;
        /// <summary>Share of the messages that may get lost and do, zero to one.</summary>
        public double Loss;

        public TransportKind Kind => TransportKind.Loopback;
        public LobbyState State { get; private set; } = LobbyState.Idle;
        public string JoinInfo => "loopback";
        public bool IsAvailable => true;
        public bool IsHost { get; private set; }

        public event Action<LobbyState> StateChanged;

        void Become(LobbyState state)
        {
            if (State == state) return;
            State = state;
            var handler = StateChanged;
            if (handler != null) handler(state);
        }

        public void Host(int maxPlayers)
        {
            IsHost = true;
            _room = maxPlayers;
            Become(LobbyState.Hosting);
        }

        public void Join(string joinInfo)
        {
            throw new NotSupportedException("Ein Loopback-Gast entsteht über JoinLocal.");
        }

        /// <summary>Opens a guest on this host. The guest is driven by the caller, like any other.</summary>
        public LoopbackTransport JoinLocal()
        {
            if (!IsHost) throw new InvalidOperationException("Niemand hostet.");

            if (_wires.Count >= _room)
            {
                var full = new LoopbackTransport();
                full.Become(LobbyState.Failed);
                return full;
            }

            var guest = new LoopbackTransport();
            guest._host = this;
            guest._peer = _next++;
            guest.IsHost = false;

            var wire = new Wire();
            _wires[guest._peer] = wire;
            guest._wires[0] = wire;

            guest.Become(LobbyState.Connected);
            _events.Enqueue(new NetEvent { Kind = NetEventKind.Connected, Peer = guest._peer });
            return guest;
        }

        public void Leave()
        {
            if (!IsHost && _host != null)
            {
                _host._events.Enqueue(new NetEvent { Kind = NetEventKind.Disconnected, Peer = _peer });
                _host._wires.Remove(_peer);
                _host = null;
            }
            else if (IsHost)
            {
                foreach (var peer in new List<int>(_wires.Keys))
                    _events.Enqueue(new NetEvent { Kind = NetEventKind.Disconnected, Peer = peer });
                _wires.Clear();
            }

            Become(LobbyState.Idle);
        }

        public void Send(int peer, byte[] data, bool surely = true)
        {
            Wire wire;
            if (!_wires.TryGetValue(IsHost ? peer : 0, out wire)) return;
            if (!surely && Loss > 0.0 && _dice.NextDouble() < Loss) return;

            var parcel = new Parcel { Data = data, Due = Now + Lag };
            if (IsHost) wire.ToGuest.Enqueue(parcel);
            else wire.ToHost.Enqueue(parcel);
        }

        public void Broadcast(byte[] data)
        {
            if (!IsHost)
            {
                Send(0, data);
                return;
            }

            foreach (var peer in _wires.Keys) Send(peer, data);
        }

        public bool Poll(out NetEvent what)
        {
            if (_events.Count > 0)
            {
                what = _events.Dequeue();
                return true;
            }

            foreach (var pair in _wires)
            {
                var queue = IsHost ? pair.Value.ToHost : pair.Value.ToGuest;
                if (queue.Count == 0) continue;
                if (queue.Peek().Due > Now) continue;

                what = new NetEvent
                {
                    Kind = NetEventKind.Data,
                    Peer = IsHost ? pair.Key : 0,
                    Data = queue.Dequeue().Data
                };
                return true;
            }

            what = default(NetEvent);
            return false;
        }

        static double Now => _clock.Elapsed.TotalSeconds;

        public void Dispose() => Leave();
    }
}
