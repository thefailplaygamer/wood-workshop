using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;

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

        sealed class Peer
        {
            public int Id;
            public TcpClient Socket;
            public NetworkStream Stream;
            public Thread Reader;
            public readonly object SendLock = new object();
            public volatile bool Gone;
        }

        readonly ConcurrentQueue<NetEvent> _events = new ConcurrentQueue<NetEvent>();
        readonly Dictionary<int, Peer> _peers = new Dictionary<int, Peer>();
        readonly object _peerLock = new object();

        TcpListener _listener;
        Thread _accepting;
        Peer _host;
        volatile bool _stop;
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
                _listener = new TcpListener(IPAddress.Any, DefaultPort);
                _listener.Start();
                JoinInfo = Address() + ":" + DefaultPort;
            }
            catch (Exception trouble)
            {
                Fail("Port " + DefaultPort + " ist belegt: " + trouble.Message);
                return;
            }

            _accepting = new Thread(Accept) { IsBackground = true, Name = "Werkstatt Tür" };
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
            int port = DefaultPort;
            int colon = joinInfo != null ? joinInfo.LastIndexOf(':') : -1;
            if (colon > 0)
            {
                address = joinInfo.Substring(0, colon);
                int.TryParse(joinInfo.Substring(colon + 1), out port);
            }

            // Connecting can hang on a dead address, so it never happens on the game's thread.
            var dial = new Thread(() => Dial(address, port)) { IsBackground = true, Name = "Anklopfen" };
            dial.Start();
        }

        void Dial(string address, int port)
        {
            try
            {
                var socket = new TcpClient();
                var result = socket.BeginConnect(address, port, null, null);
                if (!result.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(5)) || !socket.Connected)
                {
                    socket.Close();
                    Fail("Keine Antwort von " + address + ":" + port);
                    return;
                }

                socket.EndConnect(result);
                socket.NoDelay = true;

                _host = new Peer { Id = 0, Socket = socket, Stream = socket.GetStream() };
                _host.Reader = new Thread(() => ReadFrom(_host)) { IsBackground = true, Name = "Host hören" };
                _host.Reader.Start();

                Become(LobbyState.Connected);
                _events.Enqueue(new NetEvent { Kind = NetEventKind.Connected, Peer = 0 });
            }
            catch (Exception trouble)
            {
                Fail(trouble.Message);
            }
        }

        void Accept()
        {
            while (!_stop)
            {
                try
                {
                    var socket = _listener.AcceptTcpClient();
                    socket.NoDelay = true;

                    var peer = new Peer { Id = _next++, Socket = socket, Stream = socket.GetStream() };
                    lock (_peerLock) _peers[peer.Id] = peer;

                    peer.Reader = new Thread(() => ReadFrom(peer)) { IsBackground = true, Name = "Gast hören" };
                    peer.Reader.Start();

                    _events.Enqueue(new NetEvent { Kind = NetEventKind.Connected, Peer = peer.Id });
                }
                catch
                {
                    if (!_stop) Thread.Sleep(20);
                    return;
                }
            }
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
                    if (length <= 0 || length > 1 << 20) break;

                    var body = new byte[length];
                    if (!Fill(peer.Stream, body, length)) break;

                    _events.Enqueue(new NetEvent { Kind = NetEventKind.Data, Peer = peer.Id, Data = body });
                }
                catch
                {
                    break;
                }
            }

            peer.Gone = true;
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

        public void Send(int peer, byte[] data)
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
            if (peer == null || peer.Gone || data == null) return;

            var head = new byte[4];
            head[0] = (byte)data.Length;
            head[1] = (byte)(data.Length >> 8);
            head[2] = (byte)(data.Length >> 16);
            head[3] = (byte)(data.Length >> 24);

            try
            {
                lock (peer.SendLock)
                {
                    peer.Stream.Write(head, 0, 4);
                    peer.Stream.Write(data, 0, data.Length);
                    peer.Stream.Flush();
                }
            }
            catch
            {
                peer.Gone = true;
            }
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

        static void Close(Peer peer)
        {
            peer.Gone = true;
            try { if (peer.Stream != null) peer.Stream.Close(); } catch { }
            try { if (peer.Socket != null) peer.Socket.Close(); } catch { }
        }

        void Fail(string note)
        {
            Become(LobbyState.Failed);
            _events.Enqueue(new NetEvent { Kind = NetEventKind.Failed, Note = note });
        }

        /// <summary>The address a guest on the same network has to type in.</summary>
        public static string Address()
        {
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
