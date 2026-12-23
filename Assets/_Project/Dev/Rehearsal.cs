using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Game;
using WoodWorkshop.Net;

namespace WoodWorkshop.Dev
{
    /// <summary>
    /// Runs the game from a list of console lines, for a check nobody has to sit in front of:
    ///
    ///   WoodWorkshop.exe -batchmode -nographics -wwScript host.txt -logFile host.log
    ///
    /// "wait 3" waits, "quit" ends it, "tour" plays the first minutes as a guest, "picture"
    /// writes down what this computer thinks the workshop looks like. Two of these on one
    /// computer are a host and a guest. Nothing is ever saved in such a run.
    /// </summary>
    public sealed class Rehearsal : MonoBehaviour
    {
        const string Word = "-wwScript";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var words = System.Environment.GetCommandLineArgs();

            for (int i = 0; i < words.Length - 1; i++)
            {
                if (words[i] != Word || !File.Exists(words[i + 1])) continue;

                var go = new GameObject("Rehearsal");
                DontDestroyOnLoad(go);
                go.AddComponent<Rehearsal>()._lines = File.ReadAllLines(words[i + 1]);
                return;
            }
        }

        string[] _lines;

        static CompanyState Company => GameRuntime.Instance.Company;

        static void Say(string line) => Debug.Log("[Rehearsal] " + line);

        IEnumerator Start()
        {
            // Without a picture nothing holds the frames back, and a guest would be asked
            // a thousand times a second where they stand.
            Application.targetFrameRate = 60;
            yield return new WaitForSeconds(1f);
            GameFlow.Begin();
            DebugConsole.Said = Say;

            foreach (var raw in _lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;

                var words = line.Split(' ');
                Say("> " + line);

                if (words[0] == "wait") yield return new WaitForSeconds(Seconds(words));
                else if (words[0] == "tour") yield return Tour();
                else if (words[0] == "picture") Say(Picture());
                else if (words[0] == "quit") Application.Quit();
                else DebugConsole.Instance.Execute(line);
            }
        }

        static float Seconds(string[] words)
        {
            float seconds;
            return words.Length > 1 && float.TryParse(words[1], NumberStyles.Float,
                                                      CultureInfo.InvariantCulture, out seconds) ? seconds : 1f;
        }

        /// <summary>The workshop in one line. The host and the guest have to say the same.</summary>
        public static string Picture()
        {
            var company = Company;
            var said = new StringBuilder();

            said.Append(company.CompanyName).Append(" money=").Append(company.Wallet.Balance.Cents);
            said.Append(" store=").Append(company.Store.TotalItems);
            said.Append(" machines=").Append(company.Factory.Count);
            said.Append(" belts=").Append(company.Conveyors.Count);
            said.Append(" hands=").Append(company.Hands.Count);
            said.Append(" upgrades=").Append(company.UnlockedUpgrades.Count);
            said.Append(" down=").Append(company.Trees.Count);

            said.Append(" ground=");
            foreach (var thing in company.Ground.All)
                said.Append(thing.Id).Append(':').Append(thing.Key).Append('*').Append(thing.Count).Append(' ');

            said.Append("trays=");
            foreach (var pair in company.Trays)
                if (pair.Value.TotalItems > 0) said.Append(pair.Key).Append(':').Append(pair.Value.TotalItems).Append(' ');

            said.Append("crew=");
            for (int seat = 0; seat < 10; seat++)
            {
                var who = company.Crew.At(seat);
                if (who != null)
                    said.Append(seat).Append(':').Append(who.Name).Append('(').Append(who.Pack.Items.TotalItems).Append(") ");
            }

            return said.ToString().TrimEnd();
        }

        // ---------------------------------------------------------------- the first minutes

        bool _ok;

        IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (!(_ok = done()) && Time.unscaledTime < end) yield return null;
        }

        void Told(string what) => Say((_ok ? "OK   " : "FAIL ") + what);

        /// <summary>Steps next to a thing and looks at it, on the side the yard is on.</summary>
        static void Stand(Vector3 at)
        {
            var player = Bootstrap.Player;
            var body = player.GetComponent<CharacterController>();

            var spot = at + new Vector3(0.3f, 0f, -1.1f);
            spot.y = 0.1f;

            body.enabled = false;
            player.transform.position = spot;
            body.enabled = true;
        }

        static int Has(string item)
        {
            int count = 0;
            var items = Company.Pack.Items;
            for (int i = 0; i < items.SlotCount; i++)
                if (!items.Slot(i).IsEmpty && items.Slot(i).Key.ItemId == item) count += items.Slot(i).Count;

            return count;
        }

        static void TakeInHand(string item)
        {
            var items = Company.Pack.Items;
            for (int i = 0; i < items.SlotCount; i++)
                if (!items.Slot(i).IsEmpty && items.Slot(i).Key.ItemId == item)
                {
                    Bootstrap.Player.Carry.Select(i);
                    return;
                }
        }

        IEnumerator Tour()
        {
            yield return Until(() => NetGame.IsGuest && Company.WorldSeed != 0, 15f);
            Told("came in");
            if (!_ok) yield break;

            yield return new WaitForSeconds(1f);

            CarryableItem log = null;
            foreach (var thing in FindObjectsByType<CarryableItem>(FindObjectsSortMode.None))
                if (thing.Key.ItemId == "log" && !string.IsNullOrEmpty(thing.NetId)) log = thing;

            _ok = log != null;
            Told("a log lies on the floor");
            if (!_ok) yield break;

            Stand(log.transform.position);
            yield return new WaitForSeconds(0.6f);
            NetGame.Ask(IntentKind.Use, log.NetId);
            yield return Until(() => Has("log") > 0, 3f);
            Told("picked the log up");

            yield return Saw();
            yield return Plane();
            yield return Turn();
            yield return Fell();

            int owned = Company.UnlockedUpgrades.Count;
            NetGame.Ask(IntentKind.Buy, "sharp_axe");
            yield return Until(() => Has("axe") > 0, 3f);
            Told("bought an axe with everybody's money, upgrades " + owned + " to " +
                 Company.UnlockedUpgrades.Count);
        }

        IEnumerator Saw()
        {
            var horse = NetThings.Find("sawhorse") as HandStation;
            _ok = horse != null;
            if (!_ok) { Told("no sawhorse"); yield break; }

            Stand(horse.transform.position);
            TakeInHand("log");
            yield return new WaitForSeconds(0.6f);

            Hands.Begin(horse);
            _ok = horse.Mine;
            Told("the sawhorse is ours in the same frame");

            int side = 1, pulls = 0, late = 0;
            float next = 0f;
            var tray = Company.Tray("sawhorse");

            yield return Until(() =>
            {
                if (Time.unscaledTime >= next && horse.Mine)
                {
                    next = Time.unscaledTime + 0.4f;
                    side = -side;
                    pulls++;

                    float before = horse.Progress;
                    horse.PullSide(side);
                    if (horse.Progress <= before) late++;
                }

                return tray.TotalItems > 0 || Has("billet") > 0;
            }, 40f);
            Told("sawed a log in " + pulls + " pulls, " + late + " of them without an answer");

            Hands.Quit();
            yield return Until(() => !horse.Working, 3f);
            Told("let go of the sawhorse");

            if (tray.TotalItems > 0) NetGame.Ask(IntentKind.Use, "sawhorse");
            yield return Until(() => Has("billet") > 0 && Company.Tray("sawhorse").TotalItems == 0, 3f);
            Told("took the billets out of the tray");
        }

        static Interactor Hands => FindFirstObjectByType<Interactor>();

        /// <summary>From the billet to the blank, on the beat.</summary>
        IEnumerator Plane()
        {
            var bench = NetThings.Find("bench") as HandStation;
            _ok = bench != null;
            if (!_ok) { Told("no workbench"); yield break; }

            Stand(bench.transform.position);
            TakeInHand("billet");
            yield return new WaitForSeconds(0.6f);

            Hands.Begin(bench);
            int hits = 0;

            yield return Until(() =>
            {
                if (bench.Mine && !bench.Stuck && bench.Bar.InBand) { bench.Beat(); hits++; }
                return Has("blank") > 0 || Company.Tray("bench").TotalItems > 0;
            }, 40f);
            Told("planed a blank with " + hits + " strokes");

            Hands.Quit();
            yield return Until(() => !bench.Working, 3f);
            if (Has("blank") == 0) NetGame.Ask(IntentKind.Use, "bench");
            yield return Until(() => Has("blank") > 0, 3f);
        }

        /// <summary>
        /// Turns a dowel as a guest. The same cuts on both sides have to end in the same wood,
        /// so the host is the one who says it is done and the verdict is a clean piece.
        /// </summary>
        IEnumerator Turn()
        {
            var bench = NetThings.Find("lathe") as Lathe;
            _ok = bench != null;
            if (!_ok) { Told("no lathe"); yield break; }

            Stand(bench.transform.position);
            TakeInHand("blank");
            yield return new WaitForSeconds(0.6f);

            NetGame.Ask(IntentKind.Use, "lathe");
            bench.Ahead(Bootstrap.Player);
            _ok = bench.Job != null;
            Told("the blank spins in the same frame");
            if (!_ok) yield break;

            bool right = true;
            float next = 0f;

            yield return Until(() =>
            {
                var job = bench.Job;
                if (job == null) return true;

                float top = 0f;
                for (int i = 0; i < job.Radius.Length; i++) top = Mathf.Max(top, job.Radius[i]);

                if (Time.unscaledTime >= next && top - job.Depth < 0.01f && job.Depth > job.Target + 0.02f)
                {
                    bench.Move(0f, 1);
                    next = Time.unscaledTime + 0.1f;
                }

                if (bench.Cursor > 1.1f) right = false;
                if (bench.Cursor < -0.1f) right = true;
                bench.Move((right ? 60f : -60f) * Time.deltaTime, 0);
                return false;
            }, 60f);
            Told("turned a dowel: " + Lathe.Verdict);

            yield return Until(() => Company.Pack.Items.TotalItems > 0, 3f);
        }

        IEnumerator Fell()
        {
            FellableTree tree = null;
            float near = float.MaxValue;

            foreach (var one in FindObjectsByType<FellableTree>(FindObjectsSortMode.None))
            {
                float far = one.transform.position.sqrMagnitude;
                if (far < near) { near = far; tree = one; }
            }

            _ok = tree != null;
            if (!_ok) { Told("no tree"); yield break; }

            int down = Company.Trees.Count, swings = 0, lying = Company.Ground.Count;
            Stand(tree.transform.position);
            yield return new WaitForSeconds(0.8f);

            yield return Until(() =>
            {
                if (Company.Trees.Count > down) return true;
                if (tree == null) return false;

                if (tree.Started && !tree.Bar.InBand) return false;

                float stood = tree.Health;
                tree.Interact(Bootstrap.Player);
                if (tree.Health < stood) swings++;
                return false;
            }, 90f);
            Told("felled a tree with " + swings + " swings");

            yield return Until(() => Company.Ground.Count > lying, 12f);
            Told("the logs lie there");
        }
    }
}
