using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Saves;
using WoodWorkshop.Game;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// Several saves side by side. Writes real files, so every name starts with the same mark
    /// and the teardown sweeps them up again, bin included.
    /// </summary>
    public sealed class SlotTests
    {
        const string Mark = "ZZ Test";

        GameRuntime Runtime => GameRuntime.Instance;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            yield return null;
            yield return null;

            Assert.IsNotNull(Runtime, "Das Spiel ist nicht gestartet");
            Runtime.Persistence = false;
            GameFlow.Begin();

            Sweep();
        }

        [TearDown]
        public void Afterwards()
        {
            Sweep();
        }

        static void Sweep()
        {
            foreach (var folder in new[] { SaveSlots.Folder, SaveSlots.Bin })
            {
                if (!Directory.Exists(folder)) continue;

                foreach (var file in Directory.GetFiles(folder, Mark + "*"))
                {
                    try { File.Delete(file); }
                    catch { /* nothing to do about it in a test */ }
                }
            }
        }

        /// <summary>A save with a known balance, straight onto the disk.</summary>
        string Write(string name, double euro)
        {
            var company = new CompanyState(Runtime.Content, Money.FromEuro(euro));
            company.CompanyName = name;
            company.DowelsSold = 12;

            string full = Mark + " " + name;
            SaveSystem.Save(SaveSlots.PathOf(full), SaveMapper.ToSave(company));
            return full;
        }

        [Test]
        public void EinNameWirdZumDateinamen()
        {
            // A save without a name gets the one from the table.
            string plain = WoodWorkshop.Core.Lang.T("save.default");

            Assert.AreEqual(plain, SaveSlots.Clean(null));
            Assert.AreEqual(plain, SaveSlots.Clean("   "));
            Assert.AreNotEqual("save.default", plain, "Das Wort fehlt in der Tabelle");
            Assert.AreEqual("Hobelbank 2", SaveSlots.Clean(" Hobelbank 2 "));

            // Nothing that could point at another folder survives.
            Assert.AreEqual("etcpasswd", SaveSlots.Clean("../etc/passwd"));
            // The backslash spelled out, because every tool on the way here eats one.
            string windows = "C:" + (char)92 + "Daten" + (char)92 + "Spiel";
            Assert.AreEqual("CDatenSpiel", SaveSlots.Clean(windows));
            Assert.AreEqual(24, SaveSlots.Clean(new string('a', 60)).Length, "Dateinamen bleiben kurz");
        }

        [Test]
        public void ZweiSpielstaendeStehenNebeneinander()
        {
            string alpha = Write("Alpha", 12.5);
            string beta = Write("Beta", 3.0);

            var names = new List<string>();
            foreach (var slot in SaveSlots.List()) names.Add(slot.Name);

            Assert.Contains(alpha, names, "Der erste Stand fehlt in der Liste");
            Assert.Contains(beta, names, "Der zweite Stand fehlt in der Liste");

            var read = SaveSlots.Peek(alpha);
            Assert.IsTrue(read.Readable, "Der Stand ist nicht lesbar");
            Assert.AreEqual(1250L, read.Money.Cents, "Der Kontostand kommt falsch aus der Datei");
            Assert.AreEqual(12L, read.Dowels, "Die Zahlen stimmen nicht");
            Assert.AreEqual("Alpha", read.Company, "Der Firmenname steht nicht in der Liste");
        }

        [Test]
        public void EinNeuerStandNimmtKeinemAltenDenPlatzWeg()
        {
            string alpha = Write("Gamma", 1.0);

            Assert.AreEqual(alpha + " 2", SaveSlots.FreeName(alpha),
                            "Der Name waere auf einen vorhandenen Stand gefallen");
            Assert.AreEqual(alpha + " 2", SaveSlots.FreeName(alpha + " 2"),
                            "Ein freier Name wird unnoetig geaendert");
        }

        [Test]
        public void GeloeschtesLiegtImPapierkorb()
        {
            string delta = Write("Delta", 5.0);
            Assert.IsTrue(SaveSlots.Exists(delta));

            string gone = SaveSlots.Discard(delta);

            Assert.IsNotNull(gone, "Nichts verschoben");
            Assert.IsFalse(SaveSlots.Exists(delta), "Der Stand liegt noch im Ordner");
            Assert.IsTrue(File.Exists(gone), "Im Papierkorb liegt nichts");
            StringAssert.Contains("Papierkorb", gone);

            foreach (var slot in SaveSlots.List())
                Assert.AreNotEqual(delta, slot.Name, "Der Stand steht noch in der Liste");
        }

        [UnityTest]
        public IEnumerator DerWechselTauschtDieFirmaUndDieWelt()
        {
            string epsilon = Write("Epsilon", 77.0);

            string before = Runtime.Slot;
            var company = Runtime.Company;
            var player = Bootstrap.Player;

            Assert.IsTrue(Runtime.LoadSlot(epsilon), "Der Stand laedt nicht");
            Bootstrap.Rebuild();
            yield return null;

            Assert.AreEqual(epsilon, Runtime.Slot, "Der Slot hat nicht gewechselt");
            Assert.AreNotSame(company, Runtime.Company, "Die alte Firma rechnet weiter");
            Assert.AreEqual(7700L, Runtime.Company.Wallet.Balance.Cents, "Das Geld kommt nicht an");

            Assert.AreNotSame(player, Bootstrap.Player, "Der alte Spieler steht noch da");
            Assert.AreSame(Runtime.Company.Crew.Me, Bootstrap.Player.Carry.Member,
                           "Der Spieler traegt fuer die alte Firma");
            Assert.IsNotNull(Object.FindFirstObjectByType<Lathe>(), "Keine Drechselbank in der neuen Welt");

            // Back to where the run started, so the next fixture finds the same game.
            Runtime.LoadSlot(before);
            Bootstrap.Rebuild();
        }
    }
}
