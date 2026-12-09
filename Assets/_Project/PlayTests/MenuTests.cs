using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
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
        MainMenu Menu => Object.FindFirstObjectByType<MainMenu>();

        float _volume, _tools, _signals;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            yield return null;
            yield return null;

            Assert.IsNotNull(Menu, "Kein Hauptmenue im Spiel");

            _volume = Sounds.Volume;
            _tools = Sounds.ToolVolume;
            _signals = Sounds.SignalVolume;
        }

        [TearDown]
        public void Afterwards()
        {
            Sounds.Volume = _volume;
            Sounds.ToolVolume = _tools;
            Sounds.SignalVolume = _signals;

            // Whatever a test opened, the next fixture wants the workshop.
            GameFlow.Begin();
        }

        [UnityTest]
        public IEnumerator DerTitelHaeltDenSpielerFest()
        {
            Menu.Show(MainMenu.Page.Title);
            yield return null;

            Assert.IsTrue(MainMenu.AtTitle, "Der Titel ist nicht oben");
            Assert.IsFalse(GameFlow.Started, "Das Spiel laeuft schon");
            Assert.AreEqual(InputGate.State.Menu, InputGate.Mode, "Der Spieler kann losrennen");

            var camera = Camera.main;
            Assert.IsNotNull(camera, "Keine Kamera");
            Assert.IsNull(camera.transform.parent, "Die Kamera haengt noch am Kopf");
        }

        [UnityTest]
        public IEnumerator AufsperrenGibtDieWerkstattFrei()
        {
            Menu.Show(MainMenu.Page.Title);
            yield return null;

            GameFlow.Begin();
            yield return null;

            Assert.IsTrue(GameFlow.Started);
            Assert.IsFalse(MainMenu.Blocking, "Das Menue klebt am Bildschirm");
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
            Menu.Show(MainMenu.Page.Pause);
            yield return null;

            Assert.IsTrue(MainMenu.Blocking, "Die Pause ist nicht da");
            Assert.IsFalse(MainMenu.AtTitle, "Die Pause haelt sich fuer den Titel");
            Assert.IsTrue(GameFlow.Started, "Die Pause wirft einen aus dem Spiel");
            Assert.AreSame(home, Camera.main.transform.parent, "Die Pause nimmt die Kamera mit");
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
            Assert.AreEqual("Meister", Settings.CleanName(null));
            Assert.AreEqual("Meister", Settings.CleanName("   "));
            Assert.AreEqual("Jonas", Settings.CleanName(" Jonas "));
            Assert.AreEqual(16, Settings.CleanName(new string('a', 40)).Length,
                            "Ein Namensschild ist nicht beliebig breit");
        }
    }
}
