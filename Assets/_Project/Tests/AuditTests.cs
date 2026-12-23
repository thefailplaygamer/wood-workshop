using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Core.Saves;
using WoodWorkshop.Core.Simulation;
using WoodWorkshop.Core.World;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The mistakes found when the whole game was gone through once before the first evening
    /// with other people. One test per mistake, so none of them comes back quietly.
    /// </summary>
    public sealed class AuditTests
    {
        ContentDatabase _content;
        CompanyState _company;

        [SetUp]
        public void SetUp()
        {
            _content = TestContent.Load();
            _company = new CompanyState(_content, Money.FromEuro(100000));
            _company.Factory.PowerSupply = 500f;
        }

        static ItemKey Dowel(Quality grade = Quality.None, string wood = "spruce") =>
            new ItemKey("dowel_8x40", wood, grade);

        Machine Put(string kind, float x = 0f, float z = 0f)
        {
            string note;
            var machine = _company.Factory.Place(_content, kind, x, z, 0f, out note);
            Assert.IsNotNull(machine, kind + ": " + note);
            return machine;
        }

        // ---- orders ------------------------------------------------------------------

        [Test]
        public void DerRufFaelltNieUnterNull()
        {
            _company.Reputation = 1;
            _company.Orders.Adopt(new Order { Id = "a", Item = "firewood", Reputation = 5, Due = 10, Taken = true });
            _company.Clock.AdvanceSeconds(60);
            _company.Orders.Refresh(_company, _content);

            Assert.AreEqual(0, _company.Reputation);
        }

        [Test]
        public void FristenRuhenWaehrendDasSpielZuIst()
        {
            var order = new Order { Id = "a", Item = "firewood", Count = 10, Due = 3600 * 10, Taken = true };
            _company.Orders.Adopt(order);
            double before = order.HoursLeft(_company.Clock);

            Shift.Run(_company, _content, 6 * 3600);

            Assert.AreEqual(before, order.HoursLeft(_company.Clock), 0.001);
            _company.Orders.Refresh(_company, _content);
            Assert.IsNotNull(_company.Orders.Find("a"), "Der Auftrag ist ueber Nacht geplatzt");
        }

        [Test]
        public void AmAnfangFragtNiemandNachUnmoeglichem()
        {
            _company.Reputation = 60;

            for (int i = 0; i < 300; i++)
            {
                _company.Clock.AdvanceSeconds(15 * 60);
                _company.Orders.Clear();
                _company.Orders.Refresh(_company, _content);

                foreach (var order in _company.Orders.All)
                {
                    var size = _content.Item(order.Item).Size;
                    Assert.IsTrue(string.IsNullOrEmpty(size) || size == "8x40",
                                  "Von Hand geht nur 8x40, gefragt ist " + order.Item);
                    Assert.LessOrEqual((int)order.Grade, (int)Quality.Sanded, "Gefragt ist " + order.Grade);
                    Assert.IsFalse(_content.IsFamily(order.Item, "carton"), "Kartons ohne Presse");
                    Assert.IsFalse(_content.IsFamily(order.Item, "pallet"), "Paletten ohne Palettierer");
                    Assert.AreNotEqual("briquette", order.Item, "Briketts ohne Presse");
                }
            }
        }

        [Test]
        public void MitDerMaschineKommenDieAuftraegeDazu()
        {
            _company.Reputation = 60;
            Put("cnc_lathe");

            bool other = false;

            for (int i = 0; i < 200 && !other; i++)
            {
                _company.Clock.AdvanceSeconds(15 * 60);
                _company.Orders.Clear();
                _company.Orders.Refresh(_company, _content);

                foreach (var order in _company.Orders.All)
                    if (_content.IsFamily(order.Item, "dowel") && order.Item != "dowel_8x40") other = true;
            }

            Assert.IsTrue(other, "Mit der CNC-Drehbank wird immer noch nur nach 8x40 gefragt");
        }

        [Test]
        public void BessereGueteReichtFuerDenAuftrag()
        {
            var order = new Order
            {
                Id = "a", Item = "dowel_8x40", WoodId = "spruce", Grade = Quality.Sanded, Count = 10,
                PayCents = 500, Due = 100000, Taken = true
            };
            _company.Orders.Adopt(order);

            _company.Store.Add(Dowel(Quality.None), 50);
            _company.Store.Add(Dowel(Quality.Sanded), 4);
            Assert.IsFalse(OrderBoard.Ready(order, _company), "Rohe Duebel sind keine geschliffenen");

            _company.Store.Add(Dowel(Quality.Waxed), 20);
            Assert.IsTrue(OrderBoard.Ready(order, _company));
            Assert.IsTrue(_company.Orders.Hand("a", _company, _content));

            Assert.AreEqual(0, _company.Store.CountOf(Dowel(Quality.Sanded)), "Die einfachen gehen zuerst weg");
            Assert.AreEqual(14, _company.Store.CountOf(Dowel(Quality.Waxed)));
            Assert.AreEqual(50, _company.Store.CountOf(Dowel(Quality.None)));
            Assert.AreEqual(1, _company.OrdersDone);
        }

        // ---- machines ----------------------------------------------------------------

        [Test]
        public void DreiStueckBucheHaltenDieEicheNichtAuf()
        {
            var lathe = Put("cnc_lathe");
            lathe.Input.Add(new ItemKey("blank", "beech"), 3);
            lathe.Input.Add(new ItemKey("blank", "oak"), 20);

            _company.Factory.Step(_content, 1);

            Assert.AreEqual("oak", lathe.WoodId);
        }

        [Test]
        public void UmstellenAendertDenLaufendenGangNicht()
        {
            var lathe = Put("cnc_lathe");
            lathe.Input.Add(new ItemKey("blank", "spruce"), 4);
            _company.Factory.Step(_content, 1);
            Assert.Greater(lathe.Needed, 0);

            lathe.SizeId = "20x80";
            _company.Factory.Step(_content, 2000);

            Assert.AreEqual(4, lathe.Output.CountOf(new ItemKey("dowel_8x40", "spruce")));
        }

        /// <summary>
        /// A machine must never fill up with leftovers of different woods. Whatever comes down
        /// the belt, there has to be a way on.
        /// </summary>
        [Test]
        public void GemischtesHolzVerstopftKeineMaschine()
        {
            var woods = new[] { "spruce", "pine", "birch", "beech", "oak" };

            foreach (var kind in new[] { "palletizer", "carton_press", "bundler", "gang_saw" })
            {
                SetUp();
                var machine = Put(kind);
                var recipe = _content.Recipe(_content.Machine(kind).Recipes[0]);
                string item = recipe.Input[0].Item;
                int done = 0;

                for (int i = 0; i < 4000; i++)
                {
                    // Two woods in turn, one piece at a time, the way a mixed belt brings them.
                    var key = new ItemKey(item, woods[i % 2]);
                    int left = Factory.Feed(_content, machine, key, 1);
                    Assert.LessOrEqual(left, 1);

                    _company.Factory.Step(_content, 20);
                    done += machine.Output.TotalItems;
                    machine.Output.Clear();
                }

                Assert.Greater(done, 3, kind + " steht nach gemischtem Holz still");
            }
        }

        [Test]
        public void EineMaschineNimmtNurWasSieBraucht()
        {
            var saw = Put("bandsaw_feed");

            Assert.AreEqual(5, Factory.Feed(_content, saw, new ItemKey("sawdust"), 5));
            Assert.AreEqual(0, Factory.Feed(_content, saw, new ItemKey("log", "oak"), 1));

            saw.Input.Clear();
            saw.Input.Add(new ItemKey("sawdust"), 5);
            _company.Factory.Step(_content, 1);
            Assert.AreEqual(MachineStop.Wrong, saw.Stop);
        }

        /// <summary>The frame saw is six metres long, and a belt at its end has to reach it.</summary>
        [Test]
        public void EinBandErreichtJedeMaschineAnIhrerSeite()
        {
            foreach (var pair in _content.Machines)
            {
                if (pair.Value.PriceCents <= 0) continue;

                SetUp();
                var machine = Put(pair.Key);

                float x, z;
                machine.Outlet(pair.Value, out x, out z);
                Assert.AreSame(machine, _company.Factory.Touching(_content, x, z, Conveyors.Into), pair.Key + " am Ausgang");

                machine.Inlet(pair.Value, out x, out z);
                Assert.AreSame(machine, _company.Factory.Touching(_content, x, z, Conveyors.Into), pair.Key + " am Eingang");
            }
        }

        [Test]
        public void VerkaufteMaschineGibtIhrHolzZurueck()
        {
            var saw = Put("bandsaw_feed");
            saw.Input.Add(new ItemKey("log", "oak"), 1);
            _company.Factory.Step(_content, 1);
            Assert.Greater(saw.Needed, 0);

            string note;
            Assert.IsTrue(_company.Scrap(saw, out note), note);
            Assert.AreEqual(1, _company.Store.CountOf(new ItemKey("log", "oak")));
        }

        // ---- the hired hands ---------------------------------------------------------

        [Test]
        public void NachEinemVerkaufStehtJederNochAnSeinerMaschine()
        {
            var first = Put("belt_sander", -2f);
            Put("belt_sander", 0f);
            var third = Put("belt_sander", 2f);

            var a = _company.Hands.Hire(_content.Crew("apprentice"), _company);
            var c = _company.Hands.Hire(_content.Crew("apprentice"), _company);
            _company.Hands.Post(a.Id, 0, _company);
            _company.Hands.Post(c.Id, 2, _company);

            string note;
            Assert.IsTrue(_company.Scrap(first, out note), note);

            Assert.IsFalse(a.Posted, "Wer an der verkauften Maschine stand, steht jetzt an einer anderen");
            Assert.AreSame(third, _company.Factory.At(c.Post));
        }

        [Test]
        public void EinLehrlingBeliefertAuchDieZaehlwaage()
        {
            var scale = Put("counting_scale", 0f, 1f);
            scale.SizeId = "10x40";

            var hand = _company.Hands.Hire(_content.Crew("apprentice"), _company);
            _company.Hands.Post(hand.Id, 0, _company);

            // Too few of the one, enough of the other: he has to bring the one that is enough.
            _company.Store.Add(new ItemKey("dowel_10x40", "beech", Quality.Sanded), 30);
            _company.Store.Add(new ItemKey("dowel_10x40", "spruce", Quality.Sanded), 120);

            for (int i = 0; i < 6000; i++)
            {
                _company.Hands.Step(_company, _content, 1);
                _company.Factory.Step(_content, 1);
            }

            var bundle = new ItemKey("bundle_10x40", "spruce", Quality.Sanded);
            Assert.GreaterOrEqual(_company.Store.CountOf(bundle) + scale.Output.CountOf(bundle), 1,
                                  "Die Waage hat nichts gebuendelt, sie steht auf " + scale.Stop);
            Assert.AreEqual(30, _company.Store.CountOf(new ItemKey("dowel_10x40", "beech", Quality.Sanded)));
        }

        // ---- counting ----------------------------------------------------------------

        [Test]
        public void EinDuebelZaehltNurEinmal()
        {
            _company.Made(_content.Recipe("mill_dowel"), Dowel(), 10, false);
            _company.Made(_content.Recipe("sand_dowel"), Dowel(Quality.Sanded), 10, false);
            _company.Made(_content.Recipe("bundle_dowels"), new ItemKey("bundle_8x40", "spruce"), 1, false);
            _company.Made(_content.Recipe("split_firewood"), new ItemKey("firewood", "spruce"), 2, true);

            Assert.AreEqual(10, _company.DowelsMade);
        }

        [Test]
        public void EinDickerDuebelBrauchtMehrHolz()
        {
            var thin = _content.Size("6x30");
            var thick = _content.Size("20x80");

            Assert.Greater(thin.Give, thin.Take, "Aus einem Rohling kommt nur ein duenner Duebel");
            Assert.Greater(thick.Take, 4 * thick.Give, "Der dicke braucht zu wenig Holz");

            var lathe = Put("cnc_lathe");
            lathe.SizeId = "20x80";
            lathe.Input.Add(new ItemKey("blank", "spruce"), 4 * thick.Take);
            _company.Factory.Step(_content, 8000);

            Assert.AreEqual(4 * thick.Give, lathe.Output.CountOf(new ItemKey("dowel_20x80", "spruce")));
            Assert.AreEqual(0, lathe.Input.TotalItems);
        }

        // ---- tools -------------------------------------------------------------------

        [Test]
        public void JederArbeitetMitSeinemEigenenWerkzeug()
        {
            var guest = _company.Crew.Seat(1, "anna", "Anna");
            guest.Pack.Items.Add(new ItemKey("axe"), 1);
            guest.Pack.Selected = 0;

            Assert.Greater(_company.ToolBonus("fell_speed", _content, guest), 1f);
            Assert.AreEqual(1f, _company.ToolBonus("fell_speed", _content), "Der Gastgeber hat keine Axt");
        }

        // ---- the save ----------------------------------------------------------------

        [Test]
        public void BodenAblageUndBaeumeStehenImStand()
        {
            _company.Ground.Put(new ItemKey("log", "oak"), 1, 3f, 0.2f, -4f);
            _company.Tray("bench").Add(new ItemKey("blank", "oak"), 5);
            var spot = _company.Forest.Spots[3];
            Assert.IsTrue(_company.Fell(spot.Id, spot.WoodId));
            _company.OrdersDone = 4;

            var again = SaveMapper.FromSave(SaveMapper.ToSave(_company), _content);

            Assert.AreEqual(1, again.Ground.Count);
            Assert.AreEqual("oak", again.Ground.All[0].Key.WoodId);
            Assert.AreEqual(3f, again.Ground.All[0].X);
            Assert.AreEqual(5, again.Tray("bench").TotalItems);
            Assert.AreEqual(0f, again.Trees.Grown(spot.Id, again.Clock.Tick), 0.01f);
            Assert.AreEqual(4, again.OrdersDone);
            Assert.AreEqual(_company.Wallet.TotalSpent.Cents, again.Wallet.TotalSpent.Cents);
        }

        [Test]
        public void EinBaumWaechstNachUndStehtImmerAmSelbenFleck()
        {
            var here = Forest.Lay(7, _content);
            var there = Forest.Lay(7, _content);

            Assert.AreEqual(here.Spots.Count, there.Spots.Count);
            Assert.Greater(here.Spots.Count, 30);

            for (int i = 0; i < here.Spots.Count; i++)
            {
                Assert.AreEqual(here.Spots[i].Id, there.Spots[i].Id);
                Assert.AreEqual(here.Spots[i].X, there.Spots[i].X);
                Assert.AreEqual(here.Spots[i].WoodId, there.Spots[i].WoodId);
            }

            var spot = _company.Forest.Spots[0];
            _company.Fell(spot.Id, spot.WoodId);
            Assert.IsFalse(_company.Fell(spot.Id, spot.WoodId), "Ein liegender Baum faellt noch einmal");
            Assert.AreEqual(1, _company.TreesFelled);

            _company.Clock.AdvanceSeconds(3600);
            _company.Trees.Step(_company.Clock.Tick);
            Assert.AreEqual(1f, _company.Trees.Grown(spot.Id, _company.Clock.Tick));
            Assert.AreEqual(0, _company.Trees.Count);
        }

        [Test]
        public void DerBodenLaeuftNichtVoll()
        {
            for (int i = 0; i < 1000; i++)
                _company.Ground.Spill(new ItemKey("billet", "oak"), 2, 1f, 0f, 1f);

            Assert.AreEqual(1, _company.Ground.Count, "Ein Haufen reicht");
            Assert.AreEqual(2000, _company.Ground.All[0].Count);

            for (int i = 0; i < 1000; i++)
                _company.Ground.Put(new ItemKey("log", "oak"), 1, i, 0f, 0f);

            Assert.LessOrEqual(_company.Ground.Count, Ground.Most);
        }
    }
}
