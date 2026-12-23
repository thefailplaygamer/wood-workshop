using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Saves;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Holds the loaded content and the company, and drives the fixed simulation step. Everything
    /// that needs game state asks this. There is exactly one per running game, on the host.
    /// </summary>
    public sealed class GameRuntime : MonoBehaviour
    {
        public static GameRuntime Instance { get; private set; }

        public ContentDatabase Content { get; private set; }
        public ContentLoadResult LoadResult { get; private set; }
        public CompanyState Company { get; private set; }

        public float AutosaveSeconds = 120f;
        /// <summary>Switched off by tests so a test run cannot overwrite a real save.</summary>
        public bool Persistence = true;
        float _sinceSave;

        public string ContentPath => Path.Combine(Application.streamingAssetsPath, "content");

        /// <summary>The save being played. One file in the save folder, named after it.</summary>
        public string Slot { get; private set; } = SaveSlots.FirstName;

        public string SavePath => SaveSlots.PathOf(Slot);

        public readonly List<string> Notes = new List<string>();

        void Awake()
        {
            Instance = this;

            if (UnderTest) WoodWorkshop.Net.TcpTransport.Port = WoodWorkshop.Net.TcpTransport.TestPort;

            // The settings first: they say which language the content is read in.
            Settings.Load();

            ReloadContent();

            // The core asks the world whether a spot has a roof. Said once here, because the
            // world is one and the company is swapped out on every load.
            Core.Production.Factory.Sheltered = WorldBuilder.Shelters;
            Core.Production.Factory.Lamplit = WorldBuilder.Lamplit;
            Core.Simulation.Walk.Solid = WorldBuilder.BlockWalls;

            Company = new CompanyState(Content, Money.FromEuro(0));

            // A test run starts in an empty workshop. It must neither depend on what the owner
            // of this machine saved last nor touch it.
            if (UnderTest)
            {
                Company.FirstLogs();
                Persistence = false;
                return;
            }

            Slot = Chosen();
            if (TryLoad()) return;

            // The first start on this computer. There is nothing to protect yet, so the name
            // is taken and the workshop belongs to it from the first log on.
            if (!HasSave)
            {
                Company.CompanyName = Slot;
                Company.FirstLogs();
                Owned = true;
                return;
            }

            // There is a file and it cannot be read. It stays where it is, and nothing that is
            // done from here on is ever written over it.
            Trouble = Lang.T("note.save.unreadable", Slot);
            Note(Trouble);
        }

        /// <summary>
        /// Whether nobody sits in front of this one: the test runner started it, or it plays
        /// from a list of lines. Neither may touch the saves of whoever owns this computer.
        /// </summary>
        public static bool UnderTest
        {
            get
            {
                foreach (var word in System.Environment.GetCommandLineArgs())
                    if (word == "-runTests" || word == "-wwScript") return true;

                return false;
            }
        }

        /// <summary>
        /// Whether the company in memory belongs to the slot. Only then may it be written. It
        /// does not after a save could not be read, and it does not while somebody works in
        /// another workshop, because then the company in memory is somebody else's.
        /// </summary>
        public bool Owned { get; private set; }

        /// <summary>What went wrong with the save, for the title to say. Empty when all is well.</summary>
        public string Trouble = "";

        void Update()
        {
            if (Company == null) return;

            int ticks = Company.Clock.Advance(Time.unscaledDeltaTime);
            if (ticks > 0) Simulate(ticks);

            if (!Persistence) return;

            _sinceSave += Time.unscaledDeltaTime;
            if (AutosaveSeconds > 0f && _sinceSave >= AutosaveSeconds)
            {
                _sinceSave = 0f;
                SaveAside();
            }
        }

        void OnApplicationQuit()
        {
            if (Persistence && Company != null) SaveNow();
        }

        /// <summary>
        /// Steps out of the own workshop, to work in somebody else's. The own one is written
        /// first and then put away: nothing that arrives from the host may end up in its file.
        /// </summary>
        public void Leave()
        {
            if (_home != null) return;
            if (Persistence) SaveNow();

            _home = Company;
            _homeOwned = Owned;
            _homeLeft = Now;

            Owned = false;
            Company = new CompanyState(Content, Money.FromEuro(0));
            _written = 0L;
        }

        CompanyState _home;
        bool _homeOwned;
        long _homeLeft;

        static long Now => (long)(System.DateTime.UtcNow -
            new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)).TotalSeconds;

        /// <summary>
        /// Back into the own workshop, exactly as it was left. The machines in it went on
        /// working like they do over night. Whoever calls this puts the world up again.
        /// </summary>
        public void Return()
        {
            if (_home == null) return;

            Company = _home;
            Owned = _homeOwned;
            _written = _homeLeft;
            _home = null;
            _sinceSave = 0f;
        }

        /// <summary>
        /// One fixed step of the factory. Whole ticks only, so a run at time scale 1000 ends up
        /// identical to one at normal speed.
        ///
        /// Only the host runs the workshop. A guest sees the result in the next picture, and
        /// that is what keeps two machines from producing twice.
        /// </summary>
        /// <summary>
        /// Runs ticks without waiting for the clock. The console and the tests use it, and it
        /// goes through the same code as a normal second, so a test cannot pass on a path that
        /// the game never takes.
        /// </summary>
        public void Advance(int ticks)
        {
            if (ticks > 0) Simulate(ticks);
        }

        void Simulate(int ticks)
        {
            if (NetGame.Away) return;

            Company.Factory.PowerSupply = Company.PowerSupply;

            // Machines first, then the belts, one tick at a time. The belts run on what the
            // machines left over, and that only works out if both see the same tick.
            for (int i = 0; i < ticks; i++)
            {
                Company.Hands.Step(Company, Content, 1);
                Company.Landings.Step(Company, Content, 1);
                Core.Economy.Shipping.Step(Company, Content, 1);
                Company.Factory.Step(Content, 1);
                Company.Conveyors.Step(Content, Company.Factory, Belts.Ends, 1);
            }

            Shoulders();
            Company.Marks.Step(Company.Clock);
            Company.Trees.Step(Company.Clock.Tick);

            // Both of these look at the clock themselves, so asking once per batch is enough.
            Company.Orders.Refresh(Company, Content);
            Company.Market.Refresh(Company.Clock);

            Company.Guide.Watch(Company);
            Company.Awards.Watch(Company, Content);
        }

        readonly List<CrewMember> _standing = new List<CrewMember>();
        readonly List<float> _standX = new List<float>();
        readonly List<float> _standZ = new List<float>();

        /// <summary>
        /// Who stands next to whom, told to the core once a batch. Where a body is belongs to
        /// the world, so the world is the one that says it, and the host says it for everybody.
        /// </summary>
        void Shoulders()
        {
            _standing.Clear();
            _standX.Clear();
            _standZ.Clear();

            var me = Company.Crew.Me;
            var player = Bootstrap.Player;

            if (me != null && player != null)
            {
                var at = player.transform.position;
                _standing.Add(me);
                _standX.Add(at.x);
                _standZ.Add(at.z);
            }

            var net = NetGame.Instance;
            if (net != null) net.Standing(_standing, _standX, _standZ);

            Company.Shoulders(_standing, _standX, _standZ);

            // Said once, when it happens. A number in the corner that changes by itself is
            // something nobody reads.
            bool helped = me != null && me.Helpers > 0;

            if (helped && !_wasHelped) Remark.Say(Lang.T("hand.together", Beside(me)));
            _wasHelped = helped;
        }

        bool _wasHelped;

        /// <summary>Who is standing closest, to be named in the line about it.</summary>
        string Beside(CrewMember me)
        {
            for (int i = 1; i < _standing.Count; i++)
                if (_standing[i] != null && Close(_standX[0], _standZ[0], _standX[i], _standZ[i]))
                    return _standing[i].Name;

            var hands = Company.Hands.All;

            for (int i = 0; i < hands.Count; i++)
                if (Close(_standX[0], _standZ[0], hands[i].X, hands[i].Z))
                    return hands[i].Name;

            return Lang.T("crew.somebody");
        }

        static bool Close(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx;
            float dz = az - bz;

            return dx * dx + dz * dz <= CompanyState.Reach * CompanyState.Reach;
        }

        /// <summary>Which languages lie in the content folder.</summary>
        public List<string> Tongues { get; private set; } = new List<string>();

        /// <summary>
        /// Switches the language without touching anything else. The numbers stay as they are,
        /// only the words change.
        /// </summary>
        public void Speak(string code)
        {
            ContentLoader.LoadWords(ContentPath, code, LoadResult);
        }

        public void ReloadContent()
        {
            LoadResult = ContentLoader.LoadDirectory(ContentPath);
            Content = LoadResult.Database;

            Tongues = ContentLoader.Languages(ContentPath);
            ContentLoader.LoadWords(ContentPath, Settings.Language, LoadResult);

            foreach (var issue in LoadResult.Issues)
            {
                if (issue.Level == IssueLevel.Error) UnityEngine.Debug.LogError("[Content] " + issue);
                else UnityEngine.Debug.LogWarning("[Content] " + issue);
            }

            Note($"[Content] {Content.Woods.Count} woods, {Content.Items.Count} items, " +
                 $"{Content.Recipes.Count} recipes, {Content.Machines.Count} machines, " +
                 $"{Content.Belts.Count} belts, {Lang.Count} words, " +
                 $"{LoadResult.Issues.Count} notes");
        }

        /// <summary>One file, one hand on it at a time.</summary>
        static readonly object _writing = new object();
        static volatile string _wentWrong;

        /// <summary>
        /// The save in between. What goes into it is put together here and now, squeezing and
        /// writing it happens on the side, because the disk takes long enough for everybody in
        /// the workshop to feel it.
        /// </summary>
        void SaveAside()
        {
            if (_wentWrong != null)
            {
                UnityEngine.Debug.LogError("[Save] fehlgeschlagen: " + _wentWrong);
                _wentWrong = null;
            }

            if (!Owned || NetGame.Away) return;

            string path = SavePath;
            var data = SaveMapper.ToSave(Company);

            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try { lock (_writing) SaveSystem.Save(path, data); }
                catch (System.Exception e) { _wentWrong = e.Message; }
            });

            Note(Lang.T("note.save.written", path));
        }

        public void SaveNow()
        {
            if (!Owned || NetGame.Away) return;

            try
            {
                lock (_writing) SaveSystem.Save(SavePath, SaveMapper.ToSave(Company));
                Note(Lang.T("note.save.written", SavePath));
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError("[Save] fehlgeschlagen: " + e.Message);
            }
        }

        /// <summary>Whether there is anything to carry on with.</summary>
        public bool HasSave => File.Exists(SavePath);

        /// <summary>
        /// Which save to open on start: the one played last if it is still there, otherwise the
        /// one worked on most recently, otherwise the name the game used before slots existed.
        /// </summary>
        static string Chosen()
        {
            string last = Settings.LastSlot;
            if (!string.IsNullOrEmpty(last) && SaveSlots.Exists(last)) return last;

            return SaveSlots.Newest() ?? SaveSlots.FirstName;
        }

        /// <summary>
        /// The open save was thrown away. The most recent of the others takes its place, and
        /// without one an empty workshop does.
        /// </summary>
        public void Forgotten()
        {
            Owned = false;
            Trouble = "";

            string next = SaveSlots.Newest();
            if (next != null && LoadSlot(next)) return;

            Company = new CompanyState(Content, Money.FromEuro(0));
            _written = 0L;

            if (next == null)
            {
                Slot = SaveSlots.FirstName;
                Company.CompanyName = Slot;
                Company.FirstLogs();
                Owned = true;
            }
            else
            {
                Trouble = Lang.T("note.save.unreadable", next);
            }
        }

        /// <summary>Switches to another save and reads it. False when it is not readable.</summary>
        public bool LoadSlot(string name)
        {
            string before = Slot;
            _sinceSave = 0f;

            Slot = SaveSlots.Clean(name);

            if (TryLoad())
            {
                Remember();
                return true;
            }

            // What was open stays open. Taking the name of the broken one along would write
            // the open workshop over it two minutes later.
            Note(Lang.T("note.save.unreadable", Slot));
            Slot = before;
            return false;
        }

        void Remember()
        {
            // A test run must not decide which save the player opens next.
            if (!Persistence) return;

            Settings.LastSlot = Slot;
            Settings.Save();
        }

        /// <summary>
        /// A new company in a save of its own. The name is made free first, so a new game can
        /// never land on top of one that is still being played, and the empty state is written
        /// at once so the slot exists before the first autosave.
        ///
        /// The world itself is rebuilt by the bootstrap, this only deals with the numbers.
        /// </summary>
        public string StartFresh(string wish)
        {
            Slot = SaveSlots.FreeName(wish);
            Remember();

            Company = new CompanyState(Content, Money.FromEuro(0));
            Company.CompanyName = Slot;
            Company.FirstLogs();
            _sinceSave = 0f;
            _written = 0L;
            Owned = true;
            Trouble = "";

            if (Persistence) SaveNow();
            Note(Lang.T("note.start", Slot, Company.Wallet.Balance));

            return Slot;
        }

        public bool TryLoad()
        {
            try
            {
                var notes = new List<string>();
                var data = SaveSystem.Open(SavePath, notes);
                if (data == null) return false;

                Company = SaveMapper.FromSave(data, Content);
                foreach (var n in notes) Note("[Save] " + n);
                Note(Lang.T("note.save.loaded", Company.Wallet.Balance));

                _written = data.WrittenAt;
                Owned = true;
                Trouble = "";
                return true;
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError("[Save] nicht lesbar: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// The shift that ran while nobody played. Fully automatic machines and transport keep
        /// going, hand work does not, and eight hours is as much as any night pays out.
        ///
        /// A save with no time written in it gets nothing, because a shift nobody waited for
        /// would be a present and not a result.
        ///
        /// Called once the hall stands. The belts ask the world what is at their ends, and a
        /// night that ran before there was a world threw every parcel on a floor that did not
        /// exist yet.
        /// </summary>
        public void Overnight()
        {
            long writtenAt = _written;
            _written = 0L;

            if (!Persistence || writtenAt <= 0L) return;

            double away = Now - writtenAt;

            if (away < 60.0) return;

            var shift = Core.Simulation.Shift.Run(Company, Content, away, Belts.Ends);
            if (!shift.Ran) return;

            Note(Lang.T("note.shift", (int)(shift.Seconds / 60.0), shift.Made));
        }

        /// <summary>When the loaded save was written, until the shift for it has been run.</summary>
        long _written;

        public void Note(string line)
        {
            Notes.Add(line);
            if (Notes.Count > 200) Notes.RemoveAt(0);
            UnityEngine.Debug.Log(line);
        }
    }
}
