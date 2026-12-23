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

            NetGame.Ask(IntentKind.HoldBegin, "sawhorse");
            yield return Until(() => horse.Mine, 3f);
            Told("the sawhorse is ours");

            int side = 1, pulls = 0;
            float next = 0f;
            var tray = Company.Tray("sawhorse");

            yield return Until(() =>
            {
                if (Time.unscaledTime >= next && horse.Mine)
                {
                    next = Time.unscaledTime + 0.4f;
                    side = -side;
                    pulls++;
                    NetGame.Ask(IntentKind.Stroke, "sawhorse", side,
                                1 + Mathf.RoundToInt(Mathf.Min(horse.Since(), 9f) * 1000f));
                }

                return tray.TotalItems > 0 || Has("billet") > 0;
            }, 40f);
            Told("sawed a log in " + pulls + " pulls");

            NetGame.Ask(IntentKind.HoldEnd, "sawhorse");
            yield return Until(() => !horse.Working, 3f);
            Told("let go of the sawhorse");

            if (tray.TotalItems > 0) NetGame.Ask(IntentKind.Use, "sawhorse");
            yield return Until(() => Has("billet") > 0 && Company.Tray("sawhorse").TotalItems == 0, 3f);
            Told("took the billets out of the tray");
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

            string id = tree.NetId;
            int down = Company.Trees.Count, swings = 0, lying = Company.Ground.Count;
            Stand(tree.transform.position);
            yield return new WaitForSeconds(0.8f);

            yield return Until(() =>
            {
                if (Company.Trees.Count > down) return true;
                if (tree == null) return false;


                bool sweet = !tree.Started || tree.Bar.InBand;
                if (!sweet) return false;

                int seen = tree.Swung();
                if (seen >= 0) { NetGame.Ask(IntentKind.Use, id, seen); swings++; }
                return false;
            }, 90f);
            Told("felled a tree with " + swings + " swings");

            yield return Until(() => Company.Ground.Count > lying, 12f);
            Told("the logs lie there");
        }
    }
}
