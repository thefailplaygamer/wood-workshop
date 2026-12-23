using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The signs in the room. One key puts one down, says the next thing, and takes it away
    /// again, and everything anybody leaves behind goes away by itself after a few minutes.
    /// </summary>
    public sealed class MarkTests
    {
        ContentDatabase _content;
        CompanyState _company;

        [SetUp]
        public void SetUp()
        {
            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));

            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));
            _content = result.Database;
            _company = new CompanyState(_content, Money.Zero);
        }

        Mark Put(float x, float z, string kind = "here", string by = "host") =>
            _company.Marks.Put(_company.Clock, _content, kind, by, x, 0f, z, 0);

        /// <summary>Four kinds, each with a colour and a word of its own.</summary>
        [Test]
        public void VierArtenVonZeichenStehenImInhalt()
        {
            Assert.AreEqual(4, _content.MarkKinds.Count, "Es sind nicht vier Arten");

            foreach (var def in _content.MarkKinds)
            {
                Assert.AreEqual(6, def.Colour.Length, def.Id + ": Farbe ist keine Hexzahl");
                Assert.Greater(def.Minutes, 0f, def.Id + ": steht keine Zeit");
            }
        }

        /// <summary>One press puts one down where somebody stands.</summary>
        [Test]
        public void EinDruckSetztEinZeichen()
        {
            var mark = Put(3f, 4f);

            Assert.IsNotNull(mark, "Kein Zeichen gesetzt");
            Assert.AreEqual("here", mark.Kind);
            Assert.AreEqual(1, _company.Marks.Count);
            Assert.AreSame(mark, _company.Marks.At("host", 3f, 4f, 0), "Am eigenen Zeichen steht nichts");
        }

        /// <summary>
        /// The same spot again says the next thing, and after the last kind the sign is gone.
        /// That is how one key covers four words and a way back.
        /// </summary>
        [Test]
        public void DerNaechsteDruckSagtDasNaechste()
        {
            var mark = Put(0f, 0f);

            for (int i = 1; i < _content.MarkKinds.Count; i++)
            {
                mark = _company.Marks.Turn(_company.Clock, _content, mark);
                Assert.IsNotNull(mark, "Das Zeichen ging zu frueh weg");
                Assert.AreEqual(_content.MarkKinds[i].Id, mark.Kind, "Die falsche Art kam dran");
            }

            Assert.IsNull(_company.Marks.Turn(_company.Clock, _content, mark),
                          "Nach der letzten Art steht immer noch etwas");
            Assert.AreEqual(0, _company.Marks.Count, "Das Zeichen steht noch im Raum");
        }

        /// <summary>A fifth sign pushes that person's oldest over, so nobody papers the hall.</summary>
        [Test]
        public void MehrAlsVierZeichenHatNiemand()
        {
            var first = Put(0f, 0f);

            for (int i = 1; i < Marks.Each; i++) Put(i * 3f, 0f);
            Assert.AreEqual(Marks.Each, _company.Marks.Count, "Vier Zeichen stehen nicht");

            Put(30f, 0f);

            Assert.AreEqual(Marks.Each, _company.Marks.Count, "Es wurden fuenf");
            Assert.IsNull(_company.Marks.At("host", 0f, 0f, 0), "Das aelteste steht noch");
            Assert.AreNotSame(first, _company.Marks.All[0], "Das aelteste ging nicht");
        }

        /// <summary>Each person has their own four, and nobody touches somebody else's.</summary>
        [Test]
        public void JederHatSeineEigenenVier()
        {
            for (int i = 0; i < Marks.Each; i++) Put(i * 3f, 0f);
            for (int i = 0; i < Marks.Each; i++) Put(i * 3f, 9f, "here", "guest");

            Assert.AreEqual(Marks.Each * 2, _company.Marks.Count, "Die Zeichen gingen durcheinander");
            Assert.IsNotNull(_company.Marks.At("host", 0f, 0f, 0), "Das eigene ging weg");
            Assert.IsNull(_company.Marks.At("guest", 0f, 0f, 0), "Ein fremdes steht am eigenen Platz");
        }

        /// <summary>It stands for the minutes the content file gives it, then it is gone.</summary>
        [Test]
        public void EinZeichenGehtVonSelbstWiederWeg()
        {
            var def = _content.Mark("here");
            Put(0f, 0f);

            long stands = (long)(def.Minutes * 60.0 * SimClock.TicksPerSecond);

            _company.Clock.ResetTo(stands - 1);
            _company.Marks.Step(_company.Clock);
            Assert.AreEqual(1, _company.Marks.Count, "Es ging zu frueh");

            _company.Clock.ResetTo(stands);
            _company.Marks.Step(_company.Clock);
            Assert.AreEqual(0, _company.Marks.Count, "Es steht laenger als es darf");
        }

        /// <summary>Whoever leaves the workshop takes their signs with them.</summary>
        [Test]
        public void WerGehtNimmtSeineZeichenMit()
        {
            Put(0f, 0f);
            Put(3f, 0f, "here", "guest");

            _company.Marks.Forget("guest");

            Assert.AreEqual(1, _company.Marks.Count, "Die Zeichen des Gastes stehen noch");
            Assert.AreEqual("host", _company.Marks.All[0].By, "Das falsche Zeichen ging weg");
        }

        /// <summary>A guest takes over what the host sent and decides nothing itself.</summary>
        [Test]
        public void DerGastUebernimmtWasDerHostSchickt()
        {
            var mark = _company.Marks.Adopt("broken", "host", 1f, 0.2f, 2f, 0, 4000);

            Assert.IsNotNull(mark, "Nichts uebernommen");
            Assert.AreEqual("broken", mark.Kind);
            Assert.AreEqual(4000, mark.Until, "Die Zeit kam nicht mit");
            Assert.AreEqual(1, _company.Marks.Count);
        }
    }
}
