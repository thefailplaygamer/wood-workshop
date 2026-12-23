using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;
using WoodWorkshop.UI;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// The front door. Whether the title holds the player still, whether the way into the
    /// workshop gives the view back, and whether the two volume sliders do different things.
    /// </summary>
    public sealed class MenuTests
    {
        MenuSheet Menu => MenuSheet.Instance;

        float _volume, _tools, _signals;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            yield return null;
            yield return null;

            Assert.IsNotNull(Menu, "Kein Hauptmenue im Spiel");

            // Diese Tests drehen an der Firma, und der Spielstand auf der Platte gehoert
            // jemandem.
            var runtime = GameRuntime.Instance;
            if (runtime != null) runtime.Persistence = false;

            _volume = Sounds.Volume;
            _tools = Sounds.ToolVolume;
            _signals = Sounds.SignalVolume;
            _set = new[] { Settings.Volume, Settings.Tools, Settings.Signals };
        }

        float[] _set;

        [TearDown]
        public void Afterwards()
        {
            Sounds.Volume = _volume;
            Sounds.ToolVolume = _tools;
            Sounds.SignalVolume = _signals;

            // The settings as well, or the next world that is built is a silent one.
            Settings.Volume = _set[0];
            Settings.Tools = _set[1];
            Settings.Signals = _set[2];

            // Whatever a test opened, the next fixture wants the workshop.
            GameFlow.Begin();
        }

        [UnityTest]
        public IEnumerator DerTitelHaeltDenSpielerFest()
        {
            Menu.Show(MenuSheet.Page.Title);
            yield return null;

            Assert.IsTrue(MenuSheet.AtTitle, "Der Titel ist nicht oben");
            Assert.IsFalse(GameFlow.Started, "Das Spiel laeuft schon");
            Assert.AreEqual(InputGate.State.Menu, InputGate.Mode, "Der Spieler kann losrennen");

            var camera = Camera.main;
            Assert.IsNotNull(camera, "Keine Kamera");
            Assert.IsNull(camera.transform.parent, "Die Kamera haengt noch am Kopf");
        }

        [UnityTest]
        public IEnumerator AufsperrenGibtDieWerkstattFrei()
        {
            Menu.Show(MenuSheet.Page.Title);
            yield return null;

            GameFlow.Begin();
            yield return null;

            Assert.IsTrue(GameFlow.Started);
            Assert.IsFalse(MenuSheet.Blocking, "Das Menue klebt am Bildschirm");
            Assert.AreEqual(InputGate.State.Play, InputGate.Mode, "Der Spieler bleibt eingesperrt");

            var camera = Camera.main;
            Assert.IsNotNull(camera.transform.parent, "Die Kamera kommt nicht zurueck");
            Assert.AreEqual(Vector3.zero, camera.transform.localPosition, "Die Kamera sitzt schief");
        }

        /// <summary>
        /// Escape in the middle of the work opens the break, not the title, and the view stays
        /// where it is. Pressing a key is not something a test can do, so the page is asked for
        /// the same way the key asks for it.
        /// </summary>
        [UnityTest]
        public IEnumerator DiePauseLaesstDieWerkstattStehen()
        {
            GameFlow.Begin();
            yield return null;

            var home = Camera.main.transform.parent;
            Menu.Show(MenuSheet.Page.Pause);
            yield return null;

            Assert.IsTrue(MenuSheet.Blocking, "Die Pause ist nicht da");
            Assert.IsFalse(MenuSheet.AtTitle, "Die Pause haelt sich fuer den Titel");
            Assert.IsTrue(GameFlow.Started, "Die Pause wirft einen aus dem Spiel");
            Assert.AreSame(home, Camera.main.transform.parent, "Die Pause nimmt die Kamera mit");
        }

        /// <summary>
        /// A new game empties the company and puts a whole workshop back up. The player has to
        /// come out of it attached to the new company, otherwise the first log picked up lands
        /// in a backpack that nobody owns any more.
        /// </summary>
        [UnityTest]
        public IEnumerator EinNeuesSpielRaeumtDieWerkstattAus()
        {
            GameFlow.Begin();
            yield return null;

            var runtime = GameRuntime.Instance;
            runtime.Persistence = false;

            runtime.Company.Wallet.Earn(Money.FromEuro(42.0));
            runtime.Company.Pack.Items.AddAt(0, new ItemKey("log", "spruce"), 1);
            runtime.Company.DowelsMade = 7;
            runtime.Company.UnlockedUpgrades.Add("sharp_axe");

            var before = Bootstrap.Player;
            var company = runtime.Company;

            Menu.StartOver();
            yield return null;

            Assert.AreNotSame(company, runtime.Company, "Die alte Firma rechnet weiter");
            Assert.AreEqual(0L, runtime.Company.Wallet.Balance.Cents, "Das Geld ist noch da");
            Assert.AreEqual(0, runtime.Company.Pack.Items.TotalItems, "Der Rucksack ist noch voll");
            Assert.AreEqual(0, runtime.Company.Store.TotalItems, "Das Lager ist noch voll");
            Assert.AreEqual(0, runtime.Company.DowelsMade, "Die Statistik laeuft weiter");
            Assert.AreEqual(0, runtime.Company.UnlockedUpgrades.Count, "Die Axt ist noch gekauft");

            Assert.AreNotSame(before, Bootstrap.Player, "Der alte Spieler steht noch da");
            Assert.AreSame(runtime.Company.Crew.Me, Bootstrap.Player.Carry.Member,
                           "Der Spieler traegt fuer die alte Firma");

            Assert.Greater(Object.FindObjectsByType<FellableTree>(FindObjectsSortMode.None).Length, 0,
                           "Kein Baum im neuen Wald");
            Assert.IsNotNull(Object.FindFirstObjectByType<Lathe>(), "Keine Drechselbank");

            Assert.IsNotNull(Camera.main, "Die Kamera ist mit abgerissen");
            Assert.IsNotNull(Camera.main.transform.parent, "Die Kamera liegt auf dem Boden");

            Assert.IsFalse(MenuSheet.Blocking, "Das Menue steht noch im Weg");
            Assert.AreEqual(InputGate.State.Play, InputGate.Mode, "Der Spieler kann nicht los");
        }

        [Test]
        public void WerkzeugeUndHinweistoeneGehenGetrennt()
        {
            var saw = AudioClip.Create("chop", 16, 1, 44100, false);
            var till = AudioClip.Create("coin", 16, 1, 44100, false);

            Settings.Volume = 0.8f;
            Settings.Tools = 0f;
            Settings.Signals = 1f;
            Settings.Apply();

            Assert.AreEqual(0f, Sounds.LevelOf(saw), 0.0001f, "Die Saege ist noch zu hoeren");
            Assert.AreEqual(0.8f, Sounds.LevelOf(till), 0.0001f, "Die Kasse ist mit verstummt");

            Settings.Volume = 0f;
            Settings.Apply();
            Assert.AreEqual(0f, Sounds.LevelOf(till), 0.0001f, "Gesamt aus ist nicht aus");
        }

        [Test]
        public void EinNameBleibtEinName()
        {
            // The name without a name comes out of the table, so it is a name in every language.
            string plain = WoodWorkshop.Core.Lang.T("settings.name.default");

            Assert.AreEqual(plain, Settings.CleanName(null));
            Assert.AreEqual(plain, Settings.CleanName("   "));
            Assert.AreNotEqual("settings.name.default", plain, "Das Wort fehlt in der Tabelle");
            Assert.AreEqual("Jonas", Settings.CleanName(" Jonas "));
            Assert.AreEqual(16, Settings.CleanName(new string('a', 40)).Length,
                            "Ein Namensschild ist nicht beliebig breit");
        }

        /// <summary>
        /// The book. It has to show the numbers and every award, earned or not, or the page is
        /// a heading with nothing under it.
        /// </summary>
        [UnityTest]
        public IEnumerator DasBuchZeigtZahlenUndErfolge()
        {
            GameFlow.Begin();
            yield return null;

            var runtime = GameRuntime.Instance;
            Assert.IsNotNull(runtime, "Kein GameRuntime");
            Assert.IsNotNull(runtime.Company, "Keine Firma");

            runtime.Company.DowelsMade = 1;
            runtime.Company.Awards.Watch(runtime.Company, runtime.Content);
            Assert.IsTrue(runtime.Company.Awards.Has("first_dowel"), "Der erste Duebel zaehlt nicht");

            Menu.Show(MenuSheet.Page.Book);
            yield return null;

            var words = new System.Collections.Generic.List<string>();

            foreach (var label in Menu.Root.Query<Label>().ToList())
                if (!string.IsNullOrEmpty(label.text)) words.Add(label.text);

            string all = string.Join(" | ", words);

            Assert.IsTrue(all.Contains(Lang.T("book.numbers")), "Die Zahlen fehlen: " + all);
            Assert.IsTrue(all.Contains(Lang.T("score.dowels")), "Die Duebel fehlen");
            Assert.IsTrue(all.Contains(Lang.T("award.first_dowel")), "Der Erfolg steht nicht im Buch");
            Assert.IsTrue(all.Contains(Lang.T("award.dowels_500")),
                          "Ein Erfolg, der noch aussteht, fehlt ganz");
            Assert.IsTrue(all.Contains(Lang.T("book.earned")), "Nichts ist als geschafft markiert");

            Menu.Show(MenuSheet.Page.None);
            yield return null;
        }

        /// <summary>
        /// The line in the picture when an award falls. It is the only place the player hears
        /// about it while playing, so it has to come up on its own and go again by itself.
        /// </summary>
        [UnityTest]
        public IEnumerator EinErfolgStehtKurzImBild()
        {
            GameFlow.Begin();
            Menu.Show(MenuSheet.Page.None);
            yield return null;

            var runtime = GameRuntime.Instance;
            Assert.IsNotNull(runtime, "Kein GameRuntime");

            // Verschnitt zaehlt nur ein einziger Erfolg, also faellt genau einer und nicht
            // gleich eine Reihe. Was vor diesem Test gefallen ist, steht vielleicht noch im
            // Bild, und eine Meldung haelt ein paar Sekunden, also wird gewartet.
            var awards = runtime.Company.Awards;
            awards.Watch(runtime.Company, runtime.Content);
            while (awards.Take() != null) { }

            runtime.Company.Accidents = 200;
            awards.Watch(runtime.Company, runtime.Content);

            Assert.IsTrue(awards.Has("spoiled_200"), "Der Verschnitt zaehlt nicht");

            string line = Lang.T("award.spoiled_200");
            float until = Time.time + 14f;

            while (Time.time < until && !OnScreen(line)) yield return null;

            Assert.IsTrue(OnScreen(line), "Der Erfolg steht nicht im Bild");
            Assert.IsTrue(OnScreen(Lang.T("hud.award")), "Es steht da ohne Ueberschrift");
        }

        /// <summary>Whether this text stands anywhere on the screen right now.</summary>
        static bool OnScreen(string text)
        {
            var root = Ui.Instance != null ? Ui.Instance.Root : null;
            if (root == null || string.IsNullOrEmpty(text)) return false;

            foreach (var label in root.Query<Label>().ToList())
            {
                if (label.text != text) continue;

                for (VisualElement at = label; at != null; at = at.parent)
                    if (at.resolvedStyle.display == DisplayStyle.None) return false;

                return true;
            }

            return false;
        }
    }
}
