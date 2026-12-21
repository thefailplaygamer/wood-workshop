using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Core.Saves;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// Light at the workstation. The core never sees a lamp burning, it only asks whether a
    /// spot is lit, and what a dark spot costs is the pieces a hand spoils on the way in.
    /// </summary>
    [TestFixture]
    public class LightTests
    {
        ContentDatabase _content;
        CompanyState _company;

        [SetUp]
        public void SetUp()
        {
            Factory.Lamplit = null;

            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));

            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));
            _content = result.Database;
            _company = new CompanyState(_content, Money.FromEuro(500));
        }

        [TearDown]
        public void Forget()
        {
            // Static, so a test that leaves it set would put the next one in the dark.
            Factory.Lamplit = null;
        }

        Machine Press(float x = 0f, float z = 0f)
        {
            string note;
            var machine = _company.Factory.Place(_content, "briquette_press", x, z, 0f, out note);
            Assert.IsNotNull(machine, note);
            return machine;
        }

        [Test]
        public void OhneAntwortIstAllesHell()
        {
            var press = Press();
            _company.Factory.Step(_content, 1);

            Assert.IsFalse(press.Dark, "Ohne Welt muss alles hell sein");
        }

        [Test]
        public void ImDunkelnStehtEsAnDerMaschine()
        {
            var press = Press();
            Factory.Lamplit = (x, z) => false;

            _company.Factory.Step(_content, 1);

            Assert.IsTrue(press.Dark, "Die Maschine merkt nicht, dass niemand etwas sieht");
        }

        [Test]
        public void EineLampeLeuchtetNurSoWeitWieIhreReichweite()
        {
            string note;
            Assert.IsNotNull(_company.Lights.Put(_content, "lamp_work", 0f, 0f, out note), note);

            var def = _content.Lamp("lamp_work");
            Assert.IsNotNull(def);

            Assert.IsTrue(_company.Lights.Lights(_content, def.Reach - 0.5f, 0f),
                          "Innerhalb der Reichweite ist es nicht hell");
            Assert.IsFalse(_company.Lights.Lights(_content, def.Reach + 0.5f, 0f),
                           "Weiter weg leuchtet sie immer noch");
        }

        [Test]
        public void ZweiLampenAufDemselbenFleckGehenNicht()
        {
            string note;
            Assert.IsNotNull(_company.Lights.Put(_content, "lamp_work", 2f, 2f, out note), note);

            Assert.IsNull(_company.Lights.Put(_content, "lamp_work", 2.4f, 2f, out note),
                          "Die zweite Lampe steht in der ersten");
            Assert.AreEqual("lamp.taken", note);
        }

        [Test]
        public void EineAbgelehnteLampeKostetNichts()
        {
            string note;
            Assert.IsNotNull(_company.Light("lamp_work", 0f, 0f, out note), note);

            long after = _company.Wallet.Balance.Cents;

            Assert.IsNull(_company.Light("lamp_work", 0.2f, 0f, out note), "Sie steht doch");
            Assert.AreEqual(after, _company.Wallet.Balance.Cents, "Das Geld ist weg");
        }

        [Test]
        public void AbbauenBringtDieHaelfteZurueck()
        {
            var def = _content.Lamp("lamp_flood");
            long before = _company.Wallet.Balance.Cents;

            string note;
            var lamp = _company.Light("lamp_flood", 0f, 0f, out note);
            Assert.IsNotNull(lamp, note);

            Assert.IsTrue(_company.Unlight(lamp, out note), note);
            Assert.AreEqual(before - def.PriceCents / 2, _company.Wallet.Balance.Cents,
                            "Die Haelfte kommt nicht zurueck");
        }

        /// <summary>
        /// The number that matters: the same run, once lit and once dark. The hand is the same
        /// kind of hand, so what differs is the light over the machine and nothing else.
        /// </summary>
        [Test]
        public void ImDunkelnVerschneidetDieHandMehr()
        {
            Press();
            _company.Store.Add(new ItemKey("sawdust"), 2000);

            var bright = _company.Hands.Hire(_content.Crew("apprentice"), _company);
            Assert.IsTrue(_company.Hands.Post(bright.Id, 0, _company));

            for (int i = 0; i < 4000; i++)
            {
                _company.Hands.Step(_company, _content, 1);
                _company.Factory.Step(_content, 1);
            }

            var dim = new CompanyState(_content, Money.FromEuro(500));
            string note;
            dim.Factory.Place(_content, "briquette_press", 0f, 0f, 0f, out note);
            dim.Store.Add(new ItemKey("sawdust"), 2000);

            var hand = dim.Hands.Hire(_content.Crew("apprentice"), dim);
            Assert.IsTrue(dim.Hands.Post(hand.Id, 0, dim));

            Factory.Lamplit = (x, z) => false;

            for (int i = 0; i < 4000; i++)
            {
                dim.Hands.Step(dim, _content, 1);
                dim.Factory.Step(_content, 1);
            }

            Assert.Greater(bright.Handled, 0, "Im Hellen wurde nichts angefasst");
            Assert.Greater(hand.Spoiled, bright.Spoiled,
                           "Im Dunkeln geht nicht mehr daneben als im Hellen");
        }

        [Test]
        public void DieLampenStehenNachDemLadenNochDa()
        {
            string note;
            Assert.IsNotNull(_company.Light("lamp_work", 3f, -2f, out note), note);
            Assert.IsNotNull(_company.Light("lamp_flood", -6f, 4f, out note), note);

            var back = SaveMapper.FromSave(SaveMapper.ToSave(_company), _content);

            Assert.AreEqual(2, back.Lights.Count, "Die Lampen sind weg");
            Assert.AreEqual("lamp_work", back.Lights.At(0).KindId);
            Assert.AreEqual(-6f, back.Lights.At(1).X, 0.01f);
        }
    }
}
