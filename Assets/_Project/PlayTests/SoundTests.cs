using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Game;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// The recordings. Not how they sound, which no test can tell, but that they are found at
    /// all: a renamed folder or a file left out of the build would otherwise fall back to the
    /// written tone without a word, and nobody would notice until the game is quiet and thin.
    /// </summary>
    public sealed class SoundTests
    {
        static readonly string[] Recorded =
        {
            "chop", "stroke", "chisel", "step", "stepfloor", "ambient",
            "snap", "crash", "spin", "tap", "clunk", "lid"
        };

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            // The world is built from code, so nothing exists in the first frame.
            yield return null;
            yield return null;
        }

        [Test]
        public void Aufnahmen_sind_da()
        {
            foreach (var name in Recorded)
                Assert.AreNotEqual(Sounds.From.Written, Sounds.Where(name),
                                   "Fuer " + name + " gibt es keine Aufnahme, nur den geschriebenen Ton");
        }

        /// <summary>
        /// The money still comes from the loose file under StreamingAssets, which is the one
        /// recording in the game whose origin is not written down. It stays until it is either
        /// traced or replaced, and this test says where it comes from while it does.
        /// </summary>
        [Test]
        public void Die_Kasse_kommt_aus_einer_losen_Datei()
        {
            Assert.AreEqual(Sounds.From.File, Sounds.Where("coin"));
        }

        [Test]
        public void Maschinen_teilen_sich_eine_Aufnahme()
        {
            Assert.AreNotEqual(Sounds.From.Written, Sounds.Where("work"),
                               "Die Maschinen laufen auf dem geschriebenen Ton");

            var saw = Sounds.Work("saw", 2);
            var press = Sounds.Work("press", 8);

            Assert.IsNotNull(saw);
            Assert.AreSame(saw, press, "Ohne eigene Datei nehmen alle Maschinen dieselbe Aufnahme");
            Assert.AreNotEqual(Sounds.Tone("saw", 2), Sounds.Tone("press", 8),
                               "Zwei Maschinenarten laufen in derselben Tonhoehe");
        }

        [Test]
        public void Hallenton_ist_der_Hofton()
        {
            Assert.IsNotNull(Sounds.Ambient, "Kein Hofton");
            Assert.IsTrue(Sounds.RoomIsYard, "Der Hallenton ist eine eigene Aufnahme geworden");
            Assert.AreSame(Sounds.Ambient, Sounds.AmbientRoom);
        }

        [Test]
        public void Die_Wand_daempft_den_Hallenton()
        {
            var air = Object.FindFirstObjectByType<Ambience>();
            Assert.IsNotNull(air, "Keine Raumluft im Spiel");

            var room = air.transform.Find("Hallenton");
            Assert.IsNotNull(room, "Keine Quelle fuer den Hallenton");

            var wall = room.GetComponent<AudioLowPassFilter>();
            Assert.IsNotNull(wall, "Der Hallenton laeuft ungedaempft");
            Assert.Less(wall.cutoffFrequency, 1500f, "Die Wand laesst zu viel durch");
        }

        [Test]
        public void Schritte_und_Luft_haengen_nur_am_Gesamtregler()
        {
            float was = Sounds.ToolVolume;
            try
            {
                Sounds.ToolVolume = 0f;
                Assert.Greater(Sounds.LevelOf(Sounds.Step), 0f, "Die Schritte sind mit den Werkzeugen aus");
                Assert.Greater(Sounds.LevelOf(Sounds.Ambient), 0f, "Die Luft ist mit den Werkzeugen aus");
            }
            finally
            {
                Sounds.ToolVolume = was;
            }
        }
    }
}
