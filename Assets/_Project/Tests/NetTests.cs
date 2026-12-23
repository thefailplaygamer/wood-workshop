using System.Collections.Generic;
using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Net;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The lobby without Unity. Host and guest run in one process over a loopback wire, which
    /// is the same code path two computers take, minus the socket.
    /// </summary>
    [TestFixture]
    public class NetTests
    {
        /// <summary>A workshop that does nothing but hold state, so the test can look at it.</summary>
        sealed class Workshop : IHostWorld, IGuestWorld
        {
            public readonly CompanyState Company;
            public readonly List<NetIntent> Heard = new List<NetIntent>();
            public readonly Dictionary<int, PlayerFrame> Seen = new Dictionary<int, PlayerFrame>();
            public string Hash = "gleich";
            public string Dropout;
            public int MySeat = -1;
            public PlayerFrame Mine;
            public bool Dirty = true;
            public int Writes;

            public Workshop(ContentDatabase content, Money money)
            {
                Company = new CompanyState(content, money);
            }

            public string ContentHash => Hash;
            public string CompanyName => Company.CompanyName;

            public void Accept(int player, string key, string name, string look)
            {
                var member = Company.Crew.Seat(player, "gast" + player, name);
                member.Appearance = look ?? "";
            }

            public void Forget(int player) => Company.Crew.Clear(player);

            public void Apply(int player, NetIntent intent)
            {
                Heard.Add(intent);
                if (intent.Kind == IntentKind.Buy)
                {
                    Company.Wallet.Earn(Money.FromEuro(1.0));
                    Dirty = true;
                }
            }

            public void Place(int player, PlayerFrame frame) => Seen[player] = frame;

            public void CollectFrames(List<PlayerFrame> into)
            {
                into.Add(new PlayerFrame { Id = 0, X = 1f, Y = 0f, Z = 2f });
                foreach (var pair in Seen) into.Add(pair.Value);
            }

            public bool WorldChanged
            {
                get
                {
                    bool was = Dirty;
                    Dirty = false;
                    return was;
                }
            }

            public readonly WorldPicture Picture = new WorldPicture();
            public int Came;

            public void WriteWorld(NetWriter writer, bool all)
            {
                Writes++;
                Picture.Write(Company, writer, all);
            }

            public void WriteLive(NetWriter writer) { }

            public void ReadLive(NetReader reader) { }

            public void Seated(int me, string companyName)
            {
                MySeat = me;
                Company.CompanyName = companyName;
                Company.Crew.SitHere(me, "gast" + me, "Gast");
            }

            public void ReadWorld(NetReader reader) => Came = WorldState.Read(Company, reader);

            public void ShowOthers(List<PlayerFrame> frames, int me)
            {
                Seen.Clear();
                for (int i = 0; i < frames.Count; i++)
                    if (frames[i].Id != me) Seen[frames[i].Id] = frames[i];
            }

            public PlayerFrame MyFrame() => Mine;

            public string Heard2;

            public void Told(string line) => Heard2 = line;

            public void Dropped(string why) => Dropout = why;
        }

        static ContentDatabase Content()
        {
            var db = new ContentDatabase();
            db.Add(new WoodDef { Id = "spruce", Name = "Fichte", ColorHex = "#D9C08A" });
            db.Add(new ItemDef { Id = "log", Name = "Stamm", Weight = 10f, StackSize = 1 });
            db.Add(new ItemDef { Id = "dowel_8x40", Name = "Duebel", Weight = 0.02f, StackSize = 200 });
            db.Add(new SizeDef { Id = "12x60", Name = "Duebel 12x60", Diameter = 12, Length = 60 });
            db.Add(new ItemDef { Id = "blank", Name = "Rohling", Weight = 1f, StackSize = 24 });
            db.Add(new ItemDef
            {
                Id = "dowel_12x60", Name = "Duebel 12x60", Weight = 0.05f, StackSize = 200,
                Family = "dowel", Size = "12x60"
            });
            db.Add(new MachineDef
            {
                Id = "rod_mill", Name = "Rundstabfraese", InputSlots = 2, OutputSlots = 2
            });
            db.Add(new MarkDef { Id = "broken", Name = "Kaputt", Colour = "d1544f", Minutes = 12f });
            db.Add(new CanopyDef { Id = "canopy_small", Name = "Vordach", SizeX = 3f, SizeZ = 3f });
            db.Add(new LampDef { Id = "lamp_work", Name = "Arbeitslampe", Reach = 4.5f });
            return db;
        }

        Workshop _host;
        Workshop _guest;
        NetHost _server;
        NetClient _client;
        LoopbackTransport _wire;

        [SetUp]
        public void Prepare()
        {
            var content = Content();
            _host = new Workshop(content, Money.FromEuro(50.0));
            _guest = new Workshop(content, Money.Zero);

            _wire = new LoopbackTransport();
            _server = new NetHost();
            _server.Start(_wire, _host);

            _client = new NetClient();
        }

        [TearDown]
        public void Pack()
        {
            if (_client != null) _client.Stop();
            if (_server != null) _server.Stop();
        }

        /// <summary>Runs the lobby for a while, like the game does every frame.</summary>
        void Run(int steps = 4)
        {
            for (int i = 0; i < steps; i++)
            {
                _client.Update(Protocol.SendInterval);
                _server.Update(Protocol.SendInterval);
                _client.Update(0.0);
            }
        }

        void Join()
        {
            _client.Start(_wire.JoinLocal(), _guest, "Lucas", null);
            Run();
        }

        [Test]
        public void AGuestGetsASeatAndTheWorkshop()
        {
            Join();

            Assert.IsTrue(_client.Seated, "Niemand hat uns hereingelassen");
            Assert.AreEqual(1, _client.Me, "Der Gast sitzt nicht auf Platz eins");
            Assert.AreEqual(2, _server.CrewCount, "Der Host zaehlt die Mannschaft falsch");
            Assert.AreEqual(5000, _guest.Company.Wallet.Balance.Cents, "Das Geld kam nicht an");
            // The host keeps the roster, so the name a guest sees is the one the host filed.
            Assert.AreEqual("Lucas", _guest.Company.Crew.Me.Name);
        }

        /// <summary>
        /// The whole workshop comes through the door, not only the money. A guest that joins
        /// in the middle of a shift has to see the hall as it stands: the machines with what
        /// they are set to, the box, the signs in the room and everybody who works here. This
        /// is the picture that stands in for the save a guest never gets.
        /// </summary>
        [Test]
        public void DerGanzeSpielstandKommtBeimBeitrittMit()
        {
            var company = _host.Company;
            var content = company.Content;

            company.UnlockedUpgrades.Add("hall_two");
            company.Fitting();

            var machine = new Machine
            {
                KindId = "rod_mill",
                X = 2f,
                Z = 2f,
                Input = new Inventory(2, content),
                Output = new Inventory(2, content)
            };

            company.Factory.Adopt(machine);

            machine.SizeId = "12x60";
            machine.WoodId = "oak";
            machine.Input.Add(new ItemKey("blank", "oak"), 3);

            company.Store.Add(new ItemKey("dowel_12x60", "oak", Quality.Waxed), 40);
            company.Reputation = 7;
            company.DowelsSold = 1234;

            company.Marks.Put(company.Clock, content, "broken", company.Crew.Me.Key,
                              4f, 0.1f, 5f, 0);

            Join();

            var seen = _guest.Company;

            Assert.AreEqual(1, seen.Factory.Count, "Die Maschine fehlt beim Gast");
            Assert.AreEqual("12x60", seen.Factory.At(0).SizeId, "Die Groesse kam nicht mit");
            Assert.AreEqual("oak", seen.Factory.At(0).WoodId, "Das Holz kam nicht mit");
            Assert.AreEqual(3, seen.Factory.At(0).Input.TotalItems, "Der Kasten kam leer an");

            Assert.AreEqual(40, seen.Store.CountOf(new ItemKey("dowel_12x60", "oak", Quality.Waxed)),
                            "Die Kiste kam nicht mit");
            Assert.AreEqual(7, seen.Reputation, "Der Ruf kam nicht mit");
            Assert.AreEqual(1234, seen.DowelsSold, "Die Zahlen kamen nicht mit");

            Assert.AreEqual(1, seen.Marks.Count, "Das Zeichen im Raum kam nicht mit");
            Assert.AreEqual("broken", seen.Marks.All[0].Kind, "Das falsche Zeichen kam an");

            Assert.IsTrue(seen.UnlockedUpgrades.Contains("hall_two"), "Die Halle kam nicht mit");
        }

        [Test]
        public void ADifferentPriceListIsTurnedAwayAtTheDoor()
        {
            _guest.Hash = "andere zahlen";
            Join();

            Assert.IsFalse(_client.Seated, "Ein Gast mit anderen Zahlen kam herein");
            StringAssert.Contains("net.content", _client.Trouble ?? "");
        }

        [Test]
        public void AnotherVersionIsTurnedAwayToo()
        {
            // The guest says hello with the version it was built with, so the host has to be
            // the one that refuses. Faking it from this side is the only way to test it.
            var writer = new NetWriter();
            writer.Byte((byte)ToHost.Hello);
            writer.Int(Protocol.Version + 1);
            writer.Text("gleich");
            writer.Text("Alt");

            var guest = _wire.JoinLocal();
            guest.Send(0, writer.ToArray());
            _server.Update(Protocol.SendInterval);

            NetEvent what;
            Assert.IsTrue(guest.Poll(out what), "Der Host sagt gar nichts");
            var reader = new NetReader(what.Data);
            Assert.AreEqual((byte)ToGuest.Refused, reader.Byte());
            Assert.AreEqual((byte)Refusal.WrongVersion, reader.Byte());
        }

        [Test]
        public void WhatAGuestWantsReachesTheHost()
        {
            Join();

            _client.Want(IntentKind.HoldBegin, "lathe");
            _client.Want(IntentKind.Select, null, 3);
            Run();

            Assert.AreEqual(2, _host.Heard.Count, "Die Absichten sind unterwegs verloren gegangen");
            Assert.AreEqual(IntentKind.HoldBegin, _host.Heard[0].Kind);
            Assert.AreEqual("lathe", _host.Heard[0].Target);
            Assert.AreEqual(3, _host.Heard[1].A);
        }

        [Test]
        public void TheHostDecidesAndTheGuestFindsOut()
        {
            Join();
            long before = _guest.Company.Wallet.Balance.Cents;

            _client.Want(IntentKind.Buy, "handcart");
            Run();

            Assert.AreEqual(before + 100, _guest.Company.Wallet.Balance.Cents,
                            "Was der Host entschieden hat, steht beim Gast nicht");
        }

        [Test]
        public void WalkingDoesNotResendTheWholeWorkshop()
        {
            Join();
            int writes = _host.Writes;

            _guest.Mine = new PlayerFrame { X = 3f, Z = 4f, Yaw = 90f };
            Run(10);

            Assert.AreEqual(writes, _host.Writes, "Der Host schickt die Werkstatt beim Laufen mit");
            Assert.AreEqual(1, _host.Seen.Count, "Der Host weiss nicht, wo der Gast steht");
            Assert.AreEqual(3f, _host.Seen[1].X, 0.02f);
            Assert.AreEqual(90f, _host.Seen[1].Yaw, 2f);
        }

        [Test]
        public void EverybodySeesEverybodyElse()
        {
            Join();
            _guest.Mine = new PlayerFrame { X = 5f, Z = 1f };
            Run(6);

            Assert.AreEqual(1, _guest.Seen.Count, "Der Gast sieht den Host nicht");
            Assert.IsTrue(_guest.Seen.ContainsKey(0), "Der Host fehlt in der Werkstatt");
            Assert.AreEqual(1f, _guest.Seen[0].X, 0.02f);
        }

        /// <summary>The host can say something to one person without telling the room.</summary>
        [Test]
        public void TheHostCanTellOnePersonSomething()
        {
            Join();

            _server.Say(1, "Dübel fertig, 0,48 €");
            Run();

            Assert.AreEqual("Dübel fertig, 0,48 €", _guest.Heard2);
        }

        [Test]
        public void SomebodyWhoLeavesStopsBeingCrew()
        {
            Join();
            Assert.IsTrue(_host.Company.Crew.At(1) != null);

            _client.Stop();
            _server.Update(Protocol.SendInterval);

            Assert.IsNull(_host.Company.Crew.At(1), "Der Platz bleibt besetzt");
        }

        [Test]
        public void ALateJoinerGetsTheWorkshopAsItIs()
        {
            _host.Company.Wallet.Earn(Money.FromEuro(13.0));
            _host.Company.Store.Add(new ItemKey("dowel_8x40", "spruce", Quality.Sanded), 40);
            _host.Company.DowelsMade = 77;

            Join();

            Assert.AreEqual(6300, _guest.Company.Wallet.Balance.Cents);
            Assert.AreEqual(40, _guest.Company.Store.CountOf(
                new ItemKey("dowel_8x40", "spruce", Quality.Sanded)), "Das Lager kam nicht mit");
            Assert.AreEqual(77, _guest.Company.DowelsMade);
        }

        [Test]
        public void LagHoldsAMessageBackWithoutLosingIt()
        {
            var guest = _wire.JoinLocal();
            guest.Lag = 0.25;
            _client.Start(guest, _guest, "Lucas", null);

            _server.Update(Protocol.SendInterval);
            _client.Update(Protocol.SendInterval);
            Assert.IsFalse(_client.Seated, "Die Verzoegerung wirkt nicht");

            System.Threading.Thread.Sleep(300);
            _server.Update(Protocol.SendInterval);
            System.Threading.Thread.Sleep(300);
            _client.Update(Protocol.SendInterval);

            Assert.IsTrue(_client.Seated, "Die Nachricht ist in der Verzoegerung verschwunden");
        }

        [Test]
        public void TheWorkshopSurvivesTheTripThroughTheWire()
        {
            var company = _host.Company;
            company.Wallet.Earn(Money.FromEuro(4.2));
            company.Store.Add(new ItemKey("log", "spruce"), 3);
            company.Stand.Add(new ItemKey("dowel_8x40", "spruce", Quality.Sanded), 12);
            company.UnlockedUpgrades.Add("quick_feet");
            var mate = company.Crew.Seat(1, "gast1", "Jonas");
            mate.Pack.Items.AddAt(4, new ItemKey("log", "spruce"), 1);
            mate.Pack.Selected = 4;

            var writer = new NetWriter();
            WorldState.Write(company, writer);
            WorldState.Read(_guest.Company, new NetReader(writer.ToArray()));

            var copy = _guest.Company;
            Assert.AreEqual(company.Wallet.Balance.Cents, copy.Wallet.Balance.Cents);
            Assert.AreEqual(3, copy.Store.CountOf(new ItemKey("log", "spruce")));
            Assert.AreEqual(12, copy.Stand.CountOf(new ItemKey("dowel_8x40", "spruce", Quality.Sanded)));
            Assert.IsTrue(copy.IsUnlocked("quick_feet"));

            var there = copy.Crew.Find("gast1");
            Assert.IsNotNull(there, "Der Mitspieler fehlt");
            Assert.AreEqual("Jonas", there.Name);
            Assert.AreEqual(4, there.Pack.Selected, "Die Hand sitzt auf dem falschen Fach");
            Assert.AreEqual(1, there.Pack.Items.Slot(4).Count, "Der Stamm liegt im falschen Fach");
        }

        static int Told(int came)
        {
            int parts = 0;
            for (int i = 0; i < WorldState.Parts; i++) if ((came & (1 << i)) != 0) parts++;
            return parts;
        }

        /// <summary>
        /// Only what changed goes over the wire, and one piece more in turn. A till that rings
        /// used to send the whole hall along, ten times a second and to everybody.
        /// </summary>
        [Test]
        public void NurWasSichGeaendertHatGehtHinaus()
        {
            Join();

            _host.Company.Stand.Add(new ItemKey("log", "spruce"), 1);
            _host.Dirty = true;
            Run(1);

            Assert.IsTrue(WorldState.Has(_guest.Came, WorldState.Part.Stand), "Der Stand kam nicht mit");
            Assert.LessOrEqual(Told(_guest.Came), 3, "Es geht mehr hinaus, als sich geaendert hat");
            Assert.AreEqual(1, _guest.Company.Stand.TotalItems);
        }

        /// <summary>
        /// Somebody comes in while a log lies on the counter for a moment. For the others it
        /// was never there, for them it was, so the next picture has to be a whole one.
        /// </summary>
        [Test]
        public void NachEinemBeitrittGehtAllesNocheinmalHinaus()
        {
            var picture = new WorldPicture();
            var company = _host.Company;
            picture.Write(company, new NetWriter(), false);

            company.Stand.Add(new ItemKey("log", "spruce"), 1);
            picture.Write(company, new NetWriter(), true);
            company.Stand.Clear();

            var next = new NetWriter();
            picture.Write(company, next, false);
            int came = WorldState.Read(_guest.Company, new NetReader(next.ToArray()));

            Assert.AreEqual(WorldState.Parts, Told(came), "Dem Neuen fehlt etwas");
        }

        /// <summary>
        /// A guest that shows something else than the host is put right within one round, even
        /// when nothing changes at the host.
        /// </summary>
        [Test]
        public void EinFalschesBildWirdVonAlleinWiederRichtig()
        {
            _host.Company.Store.Add(new ItemKey("log", "spruce"), 2);
            Join();
            _guest.Company.Store.Clear();

            for (int i = 0; i <= WorldState.Parts; i++) { _host.Dirty = true; Run(1); }

            Assert.AreEqual(2, _guest.Company.Store.TotalItems, "Der Irrtum bleibt stehen");
        }

        /// <summary>
        /// Steps may get lost, wishes may not. With a line that loses everything it is allowed
        /// to lose, the work still arrives.
        /// </summary>
        [Test]
        public void SchritteDuerfenVerlorenGehenWuenscheNicht()
        {
            Join();
            var line = _wire;
            line.Loss = 1.0;

            _client.Want(IntentKind.Buy, "handcart");
            _host.Dirty = true;
            Run(3);

            Assert.AreEqual(1, _host.Heard.Count, "Der Wunsch ging verloren");
            Assert.IsTrue(_client.Seated);
        }

        /// <summary>A wish goes out with the next frame and does not wait for the next step.</summary>
        [Test]
        public void EinWunschWartetAufNichts()
        {
            Join();

            _client.Want(IntentKind.Stroke, "bench", 1, Aim.Pack(0f));
            _client.Update(0.001);
            _server.Update(0.0);

            Assert.AreEqual(1, _host.Heard.Count, "Der Schlag wartet auf den naechsten Takt");
        }

        void Send()
        {
            var writer = new NetWriter();
            WorldState.Write(_host.Company, writer);
            WorldState.Read(_guest.Company, new NetReader(writer.ToArray()));
        }

        /// <summary>
        /// Logs on the floor, trees that are down and what waits in a tray are the same for
        /// everybody. The same log stays the same thing, or its body would be built anew ten
        /// times a second.
        /// </summary>
        [Test]
        public void BodenBaeumeUndAblagenSindBeimGastDieselben()
        {
            var company = _host.Company;
            var log = company.Ground.Put(new ItemKey("log", "spruce"), 1, -12.34f, 0.2f, 21.5f);
            company.Ground.Put(new ItemKey("log", "spruce"), 7, 1f, 0f, 1f);
            company.Trees.Fell("home_1/4", 100, 5000);
            company.Tray("sawhorse").Add(new ItemKey("blank", "spruce"), 3);
            Send();

            var copy = _guest.Company;
            Assert.AreEqual(2, copy.Ground.Count, "Der Boden kam nicht mit");
            var there = copy.Ground.Find(log.Id);
            Assert.AreEqual(-12.34f, there.X, 0.011f);
            Assert.AreEqual(21.5f, there.Z, 0.011f);
            Assert.AreEqual(3, copy.Tray("sawhorse").TotalItems, "Die Ablage ist leer");
            Assert.IsNotNull(copy.Trees.Of("home_1/4"), "Der Baum steht noch");

            int wood = copy.Trees.Version;
            log.X = 3f;
            Send();
            Assert.AreSame(there, copy.Ground.Find(log.Id), "Der Stamm wurde neu gebaut");
            Assert.AreEqual(3f, there.X, 0.011f, "Der Stamm ist nicht gerollt");
            Assert.AreEqual(wood, copy.Trees.Version, "Der Wald wird jedes Mal neu gezeichnet");

            company.Ground.Remove(log.Id);
            company.Trees.Clear();
            company.Tray("sawhorse").Clear();
            Send();
            Assert.AreEqual(1, copy.Ground.Count, "Der aufgehobene Stamm liegt noch da");
            Assert.AreEqual(0, copy.Trees.Count, "Der Baum wuchs nicht nach");
            Assert.AreEqual(0, copy.Tray("sawhorse").TotalItems, "Die Ablage leert sich nicht");
        }

        /// <summary>
        /// Everything the windows read. A works with three hundred machines and a pile of forty
        /// thousand dowels goes through as well, and not modulo something.
        /// </summary>
        [Test]
        public void GrosseZahlenUndAlleFelderKommenAn()
        {
            var company = _host.Company;
            var content = company.Content;

            for (int i = 0; i < 300; i++)
                company.Factory.Adopt(new Machine
                {
                    KindId = "rod_mill", X = i * 0.1f, Drive = 2, Guide = 3, Store = 1,
                    Rough = true, Helper = true,
                    Input = new Inventory(2, content), Output = new Inventory(2, content)
                });
            for (int i = 0; i < 400; i++) company.Conveyors.Adopt(new Belt { KindId = "belt", X = i });

            company.Reputation = 70000;
            company.OrdersDone = 9;
            company.Accidents = 4;
            company.Unpaid = 2;
            company.Guide.Now = FirstDay.Step.Axe;
            company.UnlockedWoods.Add("oak");
            company.Orders.Adopt(new Core.Economy.Order { Id = "a", Item = "dowel_12x60", Count = 40000 });
            company.Hands.Adopt(new Apprentice
            {
                Id = "h1", Kind = "apprentice", Name = "Jörg", Carried = 12, AtPost = true,
                Load = new ItemKey("dowel_12x60", "oak"), Spoiled = 50000
            });
            Send();

            var copy = _guest.Company;
            Assert.AreEqual(300, copy.Factory.Count);
            Assert.AreEqual(400, copy.Conveyors.Count);
            var machine = copy.Factory.At(299);
            Assert.AreEqual(2, machine.Drive);
            Assert.AreEqual(3, machine.Guide);
            Assert.AreEqual(1, machine.Store);
            Assert.IsTrue(machine.Rough && machine.Helper && !machine.Dark);
            Assert.AreEqual(70000, copy.Reputation);
            Assert.AreEqual(9, copy.OrdersDone);
            Assert.AreEqual(4, copy.Accidents);
            Assert.AreEqual(2, copy.Unpaid);
            Assert.AreEqual(FirstDay.Step.Axe, copy.Guide.Now);
            Assert.IsTrue(copy.UnlockedWoods.Contains("oak"));
            Assert.AreEqual(40000, copy.Orders.All[0].Count);
            var hand = copy.Hands.All[0];
            Assert.AreEqual("Jörg", hand.Name);
            Assert.AreEqual(12, hand.Carried);
            Assert.AreEqual("oak", hand.Load.WoodId);
            Assert.AreEqual(50000, hand.Spoiled);
            Assert.IsTrue(hand.AtPost);
        }

        [Test]
        public void EinLangerSatzKommtGanzAn()
        {
            var writer = new NetWriter();
            string line = new string('ä', 400);
            writer.Line(line);
            writer.Text(new string('ü', 200));
            writer.Int(7);

            var reader = new NetReader(writer.ToArray());
            Assert.AreEqual(line, reader.Line());
            Assert.Greater(reader.Text().Length, 90);
            Assert.AreEqual(7, reader.Int(), "Was danach kommt, ist verrutscht");
        }

        /// <summary>A pulled plug says no goodbye. The bench it stood at must not stay taken.</summary>
        [Test]
        public void WerVerstummtGiltAlsWeg()
        {
            Join();
            for (int i = 0; i < 40; i++) _server.Update(0.5);
            Assert.AreEqual(1, _server.CrewCount, "Der Host wartet ewig auf den Gast");

            for (int i = 0; i < 40; i++) _client.Update(0.5);
            Assert.IsNotNull(_client.Trouble, "Der Gast merkt nichts");
        }

        [Test]
        public void EineAdresseIstKeinCode()
        {
            Assert.IsFalse(LobbyCode.LooksLikeCode("192.168.1.20"));
            Assert.IsFalse(LobbyCode.LooksLikeCode("10.0.0.2"));
        }

        /// <summary>
        /// A roof and a lamp belong in the picture a guest gets. Read twice over, because the
        /// state arrives again every few frames and nothing may be taken apart and built again
        /// when it has not changed.
        /// </summary>
        [Test]
        public void DerHofKommtBeimGastAn()
        {
            var company = _host.Company;

            string note;
            Assert.IsNotNull(company.Roofs.Put(company.Content, "canopy_small", 2f, -5.5f, 0f, out note),
                             note);
            Assert.IsNotNull(company.Lights.Put(company.Content, "lamp_work", -14.5f, 0f, out note),
                             note);

            var writer = new NetWriter();
            WorldState.Write(company, writer);
            WorldState.Read(_guest.Company, new NetReader(writer.ToArray()));

            var copy = _guest.Company;
            Assert.AreEqual(1, copy.Roofs.Count, "Das Vordach ist unterwegs geblieben");
            Assert.AreEqual("canopy_small", copy.Roofs.At(0).KindId);
            Assert.AreEqual(2f, copy.Roofs.At(0).X, 0.01f);

            Assert.AreEqual(1, copy.Lights.Count, "Die Lampe ist unterwegs geblieben");
            Assert.AreEqual(-14.5f, copy.Lights.At(0).X, 0.01f);

            int turn = copy.Roofs.Layout;
            int lit = copy.Lights.Layout;

            var again = new NetWriter();
            WorldState.Write(company, again);
            WorldState.Read(copy, new NetReader(again.ToArray()));

            Assert.AreEqual(turn, copy.Roofs.Layout, "Das Vordach wird jedes Mal neu gebaut");
            Assert.AreEqual(lit, copy.Lights.Layout, "Die Lampe wird jedes Mal neu gebaut");
        }

        /// <summary>
        /// The awards belong to the firm, so a guest reads the same list. Only what fell while
        /// they were in the room gets a line, or joining a grown workshop would be one long
        /// parade of old news.
        /// </summary>
        [Test]
        public void DieErfolgeKommenBeimGastAn()
        {
            var company = _host.Company;
            company.Clock.ResetTo(500);
            company.HandMade = 42;
            company.Awards.Adopt("first_dowel", 10);

            var writer = new NetWriter();
            WorldState.Write(company, writer);
            WorldState.Read(_guest.Company, new NetReader(writer.ToArray()));

            var copy = _guest.Company;
            Assert.IsTrue(copy.Awards.Has("first_dowel"), "Der Erfolg ist unterwegs geblieben");
            Assert.AreEqual(42, copy.HandMade, "Die Handarbeit ist unterwegs geblieben");
            Assert.IsNull(copy.Awards.Take(), "Beim Beitritt rauscht die ganze Liste durch");

            company.Awards.Adopt("trees_1", 495);

            var again = new NetWriter();
            WorldState.Write(company, again);
            WorldState.Read(copy, new NetReader(again.ToArray()));

            Assert.AreEqual("trees_1", copy.Awards.Take(), "Der frische Erfolg kommt beim Gast nicht an");
        }

        /// <summary>
        /// The same lobby over a real socket. Everything else here runs on a loopback queue, so
        /// without this nothing would prove that two computers ever talk.
        /// </summary>
        [Test]
        public void TwoProcessesFindEachOtherOverTheSocket()
        {
            var listening = new TcpTransport();
            listening.Host(Protocol.MaxPlayers);

            if (listening.State != LobbyState.Hosting)
            {
                listening.Dispose();
                Assert.Ignore("Der Port ist belegt, das sagt nichts ueber den Code");
                return;
            }

            var server = new NetHost();
            server.Start(listening, _host);

            var dialing = new TcpTransport();
            var client = new NetClient();
            client.Start(dialing, _guest, "Lucas", "127.0.0.1:" + TcpTransport.DefaultPort);

            // Connecting runs on its own thread, so this waits the way the game waits: by
            // pumping and looking again.
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (clock.Elapsed.TotalSeconds < 6.0 && !client.Seated)
            {
                server.Update(Protocol.SendInterval);
                client.Update(Protocol.SendInterval);
                System.Threading.Thread.Sleep(20);
            }

            Assert.IsTrue(client.Seated, "Ueber die Leitung kam niemand herein");
            Assert.AreEqual(5000, _guest.Company.Wallet.Balance.Cents, "Die Werkstatt kam nicht an");

            client.Want(IntentKind.Buy, "handcart");
            clock.Restart();
            while (clock.Elapsed.TotalSeconds < 4.0 && _host.Heard.Count == 0)
            {
                client.Update(Protocol.SendInterval);
                server.Update(Protocol.SendInterval);
                System.Threading.Thread.Sleep(20);
            }

            Assert.AreEqual(1, _host.Heard.Count, "Der Wunsch kam nicht an");

            client.Stop();
            server.Stop();
            listening.Dispose();
            dialing.Dispose();
        }

        [Test]
        public void EveryFieldComesBackOutTheSame()
        {
            var writer = new NetWriter(8);
            writer.Byte(200);
            writer.Bool(true);
            writer.Short(-1234);
            writer.Int(-123456789);
            writer.Long(9876543210L);
            writer.Float(1.25f);
            writer.Small(-12.34f);
            writer.Angle(271f);
            writer.Text("Sägebock");
            writer.Text(null);

            var reader = new NetReader(writer.ToArray());
            Assert.AreEqual(200, reader.Byte());
            Assert.IsTrue(reader.Bool());
            Assert.AreEqual(-1234, reader.Short());
            Assert.AreEqual(-123456789, reader.Int());
            Assert.AreEqual(9876543210L, reader.Long());
            Assert.AreEqual(1.25f, reader.Float());
            Assert.AreEqual(-12.34f, reader.Small(), 0.011f);
            Assert.AreEqual(271f, reader.Angle(), 2f);
            Assert.AreEqual("Sägebock", reader.Text());
            Assert.IsNull(reader.Text());
            Assert.IsTrue(reader.AtEnd, "Da ist noch etwas uebrig");
        }
    }
}
