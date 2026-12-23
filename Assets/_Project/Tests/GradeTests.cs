using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Minigames;
using WoodWorkshop.Core.Production;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The second half of the chain: sanding, fluting, waxing, bundling. All four work on the
    /// same dowel and tell it apart by its grade, so these run against the real content files.
    /// A recipe that demands the wrong grade would let a waxed dowel back into the sander.
    /// </summary>
    public sealed class GradeTests
    {
        ContentDatabase _content;
        Factory _factory;

        [SetUp]
        public void SetUp()
        {
            var result = ContentLoader.LoadDirectory(
                System.IO.Path.Combine(TestPaths.ProjectRoot, "Assets", "StreamingAssets", "content"));

            Assert.IsFalse(result.HasErrors, string.Join(" | ", result.Issues));
            _content = result.Database;

            _factory = new Factory { PowerSupply = 40f };
        }

        Machine Put(string kind, float x)
        {
            string note;
            var machine = _factory.Place(_content, kind, x, 0f, 0f, out note);
            Assert.IsNotNull(machine, "Nicht hingestellt: " + note);

            // Half automatic machines run while somebody stands there, and in a test nobody
            // walks, so the standing is said outright.
            machine.Attended = true;
            return machine;
        }

        static ItemKey Dowel(Quality grade) => new ItemKey("dowel_8x40", "spruce", grade);

        [Test]
        public void SchleifenRiffelnWachsen()
        {
            var sander = Put("belt_sander", 0f);
            sander.Input.Add(Dowel(Quality.None), 4);
            _factory.Step(_content, 220);

            Assert.AreEqual(4, sander.Output.CountOf(Dowel(Quality.Sanded)), "Geschliffen wird nicht");
            Assert.AreEqual(0, sander.Output.CountOf(Dowel(Quality.None)), "Rohe Duebel kommen zurueck");
            Assert.Greater(sander.Output.CountOf(new ItemKey("sawdust")), 0, "Schleifen macht keinen Staub");

            var press = Put("flute_press", 4f);
            press.Input.Add(Dowel(Quality.Sanded), 4);
            _factory.Step(_content, 220);

            Assert.AreEqual(4, press.Output.CountOf(Dowel(Quality.Fluted)), "Geriffelt wird nicht");

            var bath = Put("wax_bath", 8f);
            bath.Input.Add(Dowel(Quality.Fluted), 10);
            _factory.Step(_content, 320);

            Assert.AreEqual(10, bath.Output.CountOf(Dowel(Quality.Waxed)), "Gewachst wird nicht");
        }

        /// <summary>
        /// A grade in a recipe is a demand and not a wish. The sander takes the plain dowel and
        /// leaves the waxed one alone, because sanding a waxed dowel is damage.
        /// </summary>
        [Test]
        public void DerSchleiferNimmtKeinenGewachstenDuebel()
        {
            var sander = Put("belt_sander", 0f);
            sander.Input.Add(Dowel(Quality.Waxed), 8);

            _factory.Step(_content, 220);

            Assert.AreEqual(8, sander.Input.CountOf(Dowel(Quality.Waxed)), "Der Gewachste wurde angefasst");
            Assert.AreEqual(0, sander.Output.CountOf(Dowel(Quality.Sanded)));
            Assert.AreEqual(MachineStop.Wrong, sander.Stop, "Die Maschine sagt nicht, dass etwas Falsches in ihr liegt");
        }

        /// <summary>
        /// A dowel off the hand lathe that tore in one place: not scrap, not smooth, just plain.
        /// Turned here for real, so the test cannot assume a grade the bench never gives.
        /// </summary>
        static ItemKey Turned()
        {
            var job = new LatheJob();
            job.SetDepth(job.Start - job.MaxBite * 2f);
            job.Cut(0.5f, 0.001f);

            float depth = job.Start;
            for (int pass = 0; pass < 500 && !job.Done && !job.Broken; pass++)
            {
                depth -= 0.05f;
                job.SetDepth(depth);

                for (int i = 0; i <= 40; i++)
                    job.Cut(-job.Overrun + (1f + 2f * job.Overrun) * i / 40f, 0.06f);
            }

            Assert.IsTrue(job.Done, "Der Duebel wird nicht fertig");
            Assert.Greater(job.Torn, 0, "Der Duebel ist zu sauber fuer diesen Test");
            Assert.AreNotEqual(Quality.Scrap, job.Result, "Der Duebel ist Ausschuss");
            Assert.AreNotEqual(Quality.Sanded, job.Result, "Der Duebel ist schon glatt");

            return Dowel(job.Result);
        }

        [Test]
        public void DieWerkbankSchleiftDenHandgedrehtenDuebel()
        {
            var recipe = _content.AtBench("bench", Turned(), 1);

            Assert.IsNotNull(recipe, "Die Werkbank lehnt den handgedrehten Duebel ab");
            Assert.AreEqual("sand_by_hand", recipe.Id);
        }

        [TestCase("belt_sander")]
        [TestCase("thru_sander")]
        public void BeideSchleiferSchleifenDenHandgedrehtenDuebel(string kind)
        {
            var sander = Put(kind, 0f);
            Assert.Greater(Factory.RoomIn(_content, sander, Turned()), 0, "Er kommt gar nicht hinein");

            sander.Input.Add(Turned(), 4);
            _factory.Step(_content, 220);

            Assert.AreEqual(4, sander.Output.CountOf(Dowel(Quality.Sanded)), "Geschliffen wird nicht");
            Assert.AreEqual(0, sander.Input.TotalItems, "Es bleibt etwas liegen");
        }

        [TestCase(Quality.Scrap)]
        [TestCase(Quality.Sanded)]
        [TestCase(Quality.Fluted)]
        [TestCase(Quality.Waxed)]
        public void AndereGuetenSchleiftNiemand(Quality grade)
        {
            Assert.IsNull(_content.AtBench("bench", Dowel(grade), 1), "Die Werkbank nimmt " + grade);

            foreach (var kind in new[] { "belt_sander", "thru_sander" })
            {
                var sander = Put(kind, kind == "belt_sander" ? 0f : 4f);
                Assert.AreEqual(0, Factory.Wants(_content, sander, Dowel(grade)), kind + " nimmt " + grade);
            }
        }

        /// <summary>
        /// By hand or by machine, a plain dowel is a plain dowel. Two hands of them have to fill
        /// one bundle and lie in one slot.
        /// </summary>
        [Test]
        public void HandgedrehtUndMaschinellIstDasselbe()
        {
            var made = _content.Recipe("lathe_dowel").Output[0];
            var machine = Dowel(made.Quality);

            Assert.AreEqual(machine, Turned());

            var store = new Inventory(4, _content);
            store.Add(machine, 1);
            store.Add(Turned(), 1);
            Assert.AreEqual(2, store.Slot(0).Count, "Sie liegen in zwei Faechern");

            var bundler = Put("bundler", 0f);
            bundler.Input.Add(machine, 25);
            bundler.Input.Add(Turned(), 25);
            _factory.Step(_content, 320);

            Assert.AreEqual(1, bundler.Output.CountOf(new ItemKey("bundle_8x40", "spruce")),
                            "Aus gemischten Duebeln wird kein Buendel");
        }

        [Test]
        public void EinAuftragNimmtDenHandgedrehtenDuebel()
        {
            var plain = new Order { Item = "dowel_8x40", WoodId = "spruce" };
            var sanded = new Order { Item = "dowel_8x40", WoodId = "spruce", Grade = Quality.Sanded };

            Assert.IsTrue(plain.Accepts(Turned()));
            Assert.IsFalse(plain.Accepts(Dowel(Quality.Scrap)));
            Assert.IsFalse(sanded.Accepts(Turned()));
        }

        /// <summary>
        /// The bundling machine takes any grade and the bundle keeps it, which is the whole
        /// point of Any and Keep: one recipe instead of one per grade.
        /// </summary>
        [Test]
        public void DasBuendelBehaeltSeineGuete()
        {
            var bundler = Put("bundler", 0f);
            bundler.Input.Add(Dowel(Quality.Waxed), 50);

            _factory.Step(_content, 320);

            Assert.AreEqual(1, bundler.Output.CountOf(new ItemKey("bundle_8x40", "spruce", Quality.Waxed)),
                            "Das Buendel ist nicht gewachst");
            Assert.AreEqual(0, bundler.Output.CountOf(new ItemKey("bundle_8x40", "spruce")),
                            "Das Buendel hat seine Guete verloren");

            // And the grade is in the money, otherwise the whole chain would be decoration.
            var waxed = Pricing.ValueOf(new ItemKey("bundle_8x40", "spruce", Quality.Waxed), _content);
            var plain = Pricing.ValueOf(new ItemKey("bundle_8x40", "spruce"), _content);

            Assert.Greater(waxed.Cents, plain.Cents, "Gewachst bringt nicht mehr");
        }

        /// <summary>
        /// A second line through the same machine: one plain bundle and one waxed bundle out of
        /// one box, because every cycle asks again which grade lies there.
        /// </summary>
        [Test]
        public void ZweiGueteklassenAusEinerKiste()
        {
            var bundler = Put("bundler", 0f);
            bundler.Input.Add(Dowel(Quality.None), 50);
            bundler.Input.Add(Dowel(Quality.Waxed), 50);

            _factory.Step(_content, 700);

            Assert.AreEqual(1, bundler.Output.CountOf(new ItemKey("bundle_8x40", "spruce")),
                            "Kein rohes Buendel");
            Assert.AreEqual(1, bundler.Output.CountOf(new ItemKey("bundle_8x40", "spruce", Quality.Waxed)),
                            "Kein gewachstes Buendel");
        }

        /// <summary>
        /// Scrap is not rubbish. Eight broken dowels become a briquette, which is what keeps a
        /// bad run at the lathe from being a total loss.
        /// </summary>
        [Test]
        public void AusschussWirdZumBrikett()
        {
            var press = Put("briquette_press", 0f);
            press.Input.Add(Dowel(Quality.Scrap), 8);

            _factory.Step(_content, 320);

            Assert.AreEqual(1, press.Output.CountOf(new ItemKey("briquette")), "Der Ausschuss bleibt liegen");
        }

        /// <summary>
        /// Changing over costs time, staying on one thing does not. Two grades through one
        /// machine take longer than twice the same grade, and that is the reason the sorter
        /// exists.
        /// </summary>
        [Test]
        public void DasUmruestenKostetZeit()
        {
            var steady = Put("bundler", 0f);
            steady.Input.Add(Dowel(Quality.Waxed), 100);

            var mixed = Put("bundler", 4f);
            mixed.Input.Add(Dowel(Quality.Waxed), 50);
            mixed.Input.Add(Dowel(Quality.None), 50);

            _factory.Step(_content, 400);

            Assert.AreEqual(2, steady.Output.TotalItems, "Zwei gleiche Buendel wurden nicht fertig");
            Assert.AreEqual(1, mixed.Output.TotalItems,
                            "Der Wechsel zwischen zwei Gueten kostet nichts");
        }

        /// <summary>
        /// While it is being set up the machine says so, and it produces nothing. A yellow lamp
        /// and a number of seconds beat a machine that just stands there.
        /// </summary>
        [Test]
        public void WaehrendDesUmruestensSagtDieMaschineBescheid()
        {
            var press = Put("flute_press", 0f);
            press.Input.Add(Dowel(Quality.Sanded), 4);

            _factory.Step(_content, 20);

            Assert.AreEqual(MachineStop.Setup, press.Stop, "Sie sagt nicht, dass sie umgeruestet wird");
            Assert.Greater(press.Setup, 0, "Es laeuft keine Umruestzeit");
            Assert.AreEqual(0, press.Output.TotalItems, "Beim Umruesten fiel schon etwas an");

            _factory.Step(_content, 200);

            Assert.AreEqual(4, press.Output.CountOf(Dowel(Quality.Fluted)), "Danach laeuft sie nicht");

            // Set up for the same thing again: no second setup.
            press.Input.Add(Dowel(Quality.Sanded), 4);
            _factory.Step(_content, 1);

            Assert.AreEqual(0, press.Setup, "Fuer dasselbe wird nochmal umgeruestet");
        }
    }
}
