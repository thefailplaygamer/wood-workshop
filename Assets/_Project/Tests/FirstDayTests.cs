using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Saves;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The first hour. It has to move on by itself, skip what somebody has already done, keep
    /// quiet once it is switched off, and survive a save, because being told to buy an axe
    /// after a day of work would be worse than no hint at all.
    /// </summary>
    public sealed class FirstDayTests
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
            _company = new CompanyState(_content, Money.FromEuro(0));
        }

        [Test]
        public void DerAnfangFragtNachEinemBaum()
        {
            Assert.AreEqual(FirstDay.Step.Fell, _company.Guide.Now);
            Assert.AreEqual("first.fell", _company.Guide.Line);
        }

        /// <summary>
        /// Every step has to be possible with what the steps before it left in somebody's
        /// hands. The guide used to begin with an axe for ten euros and an empty wallet.
        /// </summary>
        [Test]
        public void DerErsteTagGehtInDerRichtigenReihenfolge()
        {
            var guide = _company.Guide;

            _company.Fell("home_0/0", "spruce");
            guide.Watch(_company);
            Assert.AreEqual(FirstDay.Step.Saw, guide.Now);

            _company.Pack.Items.Add(new ItemKey("billet", "spruce"), 2);
            guide.Watch(_company);
            Assert.AreEqual(FirstDay.Step.Blank, guide.Now);

            _company.Tray("bench").Add(new ItemKey("blank", "spruce"), 3);
            guide.Watch(_company);
            Assert.AreEqual(FirstDay.Step.Dowel, guide.Now, "Was in der Ablage liegt, zaehlt nicht");

            _company.Made(_content.Recipe("lathe_dowel"), new ItemKey("dowel_8x40", "spruce"), 1, true);
            guide.Watch(_company);
            Assert.AreEqual(FirstDay.Step.Sell, guide.Now);

            _company.Sold(new ItemKey("dowel_8x40", "spruce"), 1);
            guide.Watch(_company);
            Assert.AreEqual(FirstDay.Step.Axe, guide.Now);

            _company.Store.Add(new ItemKey("axe"), 1);
            guide.Watch(_company);
            Assert.AreEqual(FirstDay.Step.Machine, guide.Now);
        }

        [Test]
        public void WerSchonAllesHatBekommtNichtsGesagt()
        {
            // Everything the guide asks for, done at once: it has to run through to the end in
            // a single look, not one step per tick.
            _company.Store.Add(new ItemKey("axe"), 1);
            _company.TreesFelled = 3;
            _company.DowelsMade = 12;
            _company.DowelsSold = 9;

            _company.Wallet.Earn(Money.FromEuro(50000));
            // Whatever the workshop may buy at this point: which machine it is does not matter,
            // only that one stands in the hall.
            _company.Reputation = 100;

            string note;
            bool standing = false;
            foreach (var pair in _content.Machines)
                if (_company.TryBuyMachine(pair.Value, 0f, 2f, 0f, out note) != null) { standing = true; break; }

            Assert.IsTrue(standing, "keine Maschine war zu kaufen");

            bool running = false;
            foreach (var pair in _content.Belts)
                if (_company.TryBuyBelt(pair.Value, -2f, 0f, 0f, 0f, out note) != null) { running = true; break; }

            Assert.IsTrue(running, "kein Foerderband war zu kaufen");

            _company.Guide.Watch(_company);

            Assert.IsTrue(_company.Guide.Silent);
            Assert.IsNull(_company.Guide.Line);
        }

        [Test]
        public void AbgeschaltetBleibtAbgeschaltet()
        {
            _company.Guide.Skip();
            _company.Guide.Watch(_company);

            Assert.IsTrue(_company.Guide.Off);
            Assert.IsNull(_company.Guide.Line);
        }

        [Test]
        public void DerStandMerktSichDenSchritt()
        {
            _company.Store.Add(new ItemKey("axe"), 1);
            _company.TreesFelled = 1;
            _company.Guide.Watch(_company);

            var step = _company.Guide.Now;
            Assert.AreNotEqual(FirstDay.Step.Fell, step);

            var again = SaveMapper.FromSave(SaveMapper.ToSave(_company), _content);

            Assert.AreEqual(step, again.Guide.Now);
            Assert.IsFalse(again.Guide.Off);
        }

        [Test]
        public void AbschaltenUeberlebtDenStand()
        {
            _company.Guide.Skip();

            var again = SaveMapper.FromSave(SaveMapper.ToSave(_company), _content);

            Assert.IsTrue(again.Guide.Off);
        }

        [Test]
        public void JederSchrittStehtImWortschatz()
        {
            string folder = System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets",
                                                   "content");
            var words = ContentLoader.LoadLanguage(folder, Lang.Base);

            for (int i = 0; i < FirstDay.Steps; i++)
            {
                var guide = new FirstDay { Now = (FirstDay.Step)i };

                Assert.IsNotNull(guide.Line, "Schritt " + i);
                Assert.IsTrue(words.ContainsKey(guide.Line), guide.Line + " fehlt im Wortschatz");
            }
        }
    }
}
