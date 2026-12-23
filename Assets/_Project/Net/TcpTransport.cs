using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using WoodWorkshop.Core;

namespace WoodWorkshop.Net
{
    /// <summary>
    /// Address and port over plain sockets. This is the one that carries a LAN game and every
    /// test between two real processes, and it needs nothing installed.
    ///
    /// Each connection gets a thread that does nothing but read, and everything it reads lands
    /// in a queue. The game pulls from that queue on its own thread, so no game code ever runs
    /// anywhere but the main thread.
    /// </summary>
    public sealed class TcpTransport : ITransport
    {
        public const int DefaultPort = 27815;

        /// <summary>
        /// The port this copy of the game opens and knocks at. A test run takes another one, so
        /// it can never walk into the workshop somebody is really playing in on this computer.
        /// </summary>
        public static int Port = DefaultPort;

        public const int TestPort = 27935;

        sealed class Peer
        {
            public int Id;
            public TcpClient Socket;
            public NetworkStream Stream;
            public Thread Reader;
            public Thread Sender;
            public readonly BlockingCollection<byte[]> Out = new BlockingCollection<byte[]>();
            public long Waiting;
            public volatile bool Gone;
        }

        readonly ConcurrentQueue<NetEvent> _events = new ConcurrentQueue<NetEvent>();
        readonly Dictionary<int, Peer> _peers = new Dictionary<int, Peer>();
        readonly object _peerLock = new object();

        TcpListener _listener;
        Thread _accepting;
        Peer _host;
        volatile bool _stop;

        /// <summary>
        /// Goes up with every new attempt. A knock that is answered after somebody gave up and
        /// went elsewhere must not open the old door.
        /// </summary>
        int _attempt;

        /// <summary>More than this waiting for one person means they stopped listening.</summary>
        const long TooMuch = 16L << 20;
        int _next = 1;

        public TransportKind Kind => TransportKind.Direct;
        public LobbyState State { get; private set; } = LobbyState.Idle;
        public string JoinInfo { get; private set; }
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
            Leave();
            _stop = false;
            IsHost = true;
            Become(LobbyState.Starting);

            try
            {
                _listener = new TcpListener(IPAddress.Any, Port);
                _listener.Start();
                JoinInfo = Address() + ":" + Port;
            }
            catch (Exception trouble)
            {
                Fail(Lang.Pack("net.port", Port, trouble.Message));
                return;
            }

            _accepting = new Thread(Accept) { IsBackground = true, Name = "Door" };
            _accepting.Start();
            Become(LobbyState.Hosting);
        }

        public void Join(string joinInfo)
        {
            Leave();
            _stop = false;
            IsHost = false;
            Become(LobbyState.Connecting);
            JoinInfo = joinInfo;

            string address = joinInfo;
            int port = Port;
            int colon = joinInfo != null ? joinInfo.LastIndexOf(':') : -1;
            if (colon > 0)
            {
                address = joinInfo.Substring(0, colon);
                int.TryParse(joinInfo.Substring(colon + 1), out port);
            }

            int attempt = ++_attempt;

            // Connecting can hang on a dead address, so it never happens on the game's thread.
            var dial = new Thread(() => Dial(address, port, attempt)) { IsBackground = true, Name = "Knocking" };
            dial.Start();
        }

        void Dial(string address, int port, int attempt)
        {
            try
            {
                var socket = new TcpClient();
                var result = socket.BeginConnect(address, port, null, null);
                if (!result.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(5)) || !socket.Connected)
                {
                    socket.Close();
                    if (attempt == _attempt) Fail(Lang.Pack("net.noanswer.at", address + ":" + port));
                    return;
                }

                socket.EndConnect(result);

                if (attempt != _attempt)
                {
                    socket.Close();
                    return;
                }

                _host = Meet(0, socket);

                Become(LobbyState.Connected);
                _events.Enqueue(new NetEvent { Kind = NetEventKind.Connected, Peer = 0 });
            }
            catch (Exception trouble)
            {
                if (attempt == _attempt)
                    Fail(Lang.Pack("net.noanswer.why", address + ":" + port, trouble.Message));
            }
        }

        void Accept()
        {
            while (!_stop)
            {
                try
                {
                    var socket = _listener.AcceptTcpClient();

                    var peer = Meet(_next++, socket);
                    lock (_peerLock) _peers[peer.Id] = peer;

                    _events.Enqueue(new NetEvent { Kind = NetEventKind.Connected, Peer = peer.Id });
                }
                catch
                {
                    // One caller who hung up halfway must not shut the door for the rest.
                    if (_stop) return;
                    Thread.Sleep(20);
                }
            }
        }

        /// <summary>
        /// Somebody on the line: one thread that listens and one that talks. Talking has its
        /// own, because a guest with a slow line would otherwise stop the host's whole game
        /// for as long as his packet takes.
        /// </summary>
        Peer Meet(int id, TcpClient socket)
        {
            socket.NoDelay = true;
            socket.SendTimeout = 8000;

            var peer = new Peer { Id = id, Socket = socket, Stream = socket.GetStream() };

            peer.Reader = new Thread(() => ReadFrom(peer)) { IsBackground = true, Name = "Listening " + id };
            peer.Sender = new Thread(() => TalkTo(peer)) { IsBackground = true, Name = "Talking " + id };
            peer.Reader.Start();
            peer.Sender.Start();

            return peer;
        }

        static void TalkTo(Peer peer)
        {
            var head = new byte[4];

            try
            {
                foreach (var data in peer.Out.GetConsumingEnumerable())
                {
                    Interlocked.Add(ref peer.Waiting, -data.Length);

                    head[0] = (byte)data.Length;
                    head[1] = (byte)(data.Length >> 8);
                    head[2] = (byte)(data.Length >> 16);
                    head[3] = (byte)(data.Length >> 24);

                    peer.Stream.Write(head, 0, 4);
                    peer.Stream.Write(data, 0, data.Length);
                }
            }
            catch
            {
                // The line is dead. Closing it wakes the listener, and that one reports it.
            }

            Hang(peer);
        }

        static void Hang(Peer peer)
        {
            peer.Gone = true;
            try { peer.Stream.Close(); } catch { }
            try { peer.Socket.Close(); } catch { }
        }

        void ReadFrom(Peer peer)
        {
            var head = new byte[4];

            while (!_stop && !peer.Gone)
            {
                try
                {
                    if (!Fill(peer.Stream, head, 4)) break;

                    int length = head[0] | (head[1] << 8) | (head[2] << 16) | (head[3] << 24);
                    if (length <= 0 || length > 1 << 24) break;

                    var body = new byte[length];
                    if (!Fill(peer.Stream, body, length)) break;

                    _events.Enqueue(new NetEvent { Kind = NetEventKind.Data, Peer = peer.Id, Data = body });
                }
                catch
                {
                    break;
                }
            }

            bool ours = peer.Gone;
            peer.Gone = true;

            // Nobody is told about a line we cut ourselves.
            if (!ours || IsHost)
                _events.Enqueue(new NetEvent { Kind = NetEventKind.Disconnected, Peer = peer.Id });
        }

        static bool Fill(NetworkStream stream, byte[] into, int count)
        {
            int got = 0;
            while (got < count)
            {
                int step = stream.Read(into, got, count - got);
                if (step <= 0) return false;
                got += step;
            }
            return true;
        }

        public void Send(int peer, byte[] data, bool surely = true)
        {
            Peer target = _host;
            if (IsHost)
            {
                lock (_peerLock) _peers.TryGetValue(peer, out target);
            }

            Write(target, data);
        }

        public void Broadcast(byte[] data)
        {
            if (!IsHost)
            {
                Write(_host, data);
                return;
            }

            List<Peer> all;
            lock (_peerLock) all = new List<Peer>(_peers.Values);
            for (int i = 0; i < all.Count; i++) Write(all[i], data);
        }

        void Write(Peer peer, byte[] data)
        {
            if (peer == null || peer.Gone || data == null || data.Length == 0) return;

            if (Interlocked.Add(ref peer.Waiting, data.Length) > TooMuch)
            {
                try { peer.Socket.Close(); } catch { }
                return;
            }

            try { peer.Out.Add(data); }
            catch (InvalidOperationException) { }
        }

        public bool Poll(out NetEvent what)
        {
            if (_events.TryDequeue(out what))
            {
                if (what.Kind == NetEventKind.Disconnected) Forget(what.Peer);
                return true;
            }

            what = default(NetEvent);
            return false;
        }

        void Forget(int id)
        {
            lock (_peerLock)
            {
                Peer peer;
                if (_peers.TryGetValue(id, out peer))
                {
                    Close(peer);
                    _peers.Remove(id);
                }
            }
        }

        public void Leave()
        {
            _stop = true;
            _attempt++;

            if (_listener != null)
            {
                try { _listener.Stop(); } catch { }
                _listener = null;
            }

            lock (_peerLock)
            {
                foreach (var peer in _peers.Values) Close(peer);
                _peers.Clear();
            }

            if (_host != null)
            {
                Close(_host);
                _host = null;
            }

            IsHost = false;
            Become(LobbyState.Idle);
        }

        /// <summary>
        /// Says what is still to be said and hangs up. The goodbye is the last thing in the
        /// queue, and a line cut before it is out leaves the others guessing.
        /// </summary>
        static void Close(Peer peer)
        {
            peer.Gone = true;
            try { peer.Out.CompleteAdding(); } catch { }

            if (peer.Sender == null || !peer.Sender.Join(400)) Hang(peer);
        }

        void Fail(string note)
        {
            Become(LobbyState.Failed);
            _events.Enqueue(new NetEvent { Kind = NetEventKind.Failed, Note = note });
        }

        /// <summary>The address a guest on the same network has to type in.</summary>
        public static string Address()
        {
            // The machine is asked which of its addresses it would use to get out. Nothing is
            // sent for that, and it does not name the card of some virtual machine.
            try
            {
                using (var probe = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
                {
                    probe.Connect("10.255.255.255", 1);
                    var own = probe.LocalEndPoint as IPEndPoint;
                    if (own != null && !IPAddress.IsLoopback(own.Address) &&
                        !own.Address.Equals(IPAddress.Any)) return own.Address.ToString();
                }
            }
            catch { }

            try
            {
                foreach (var ip in Dns.GetHostAddresses(Dns.GetHostName()))
                    if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                        return ip.ToString();
            }
            catch { }

            return "127.0.0.1";
        }

        public void Dispose() => Leave();
    }
}
