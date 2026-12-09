using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The shift that runs while nobody plays. It has to pay out something for a night, cap
    /// itself at eight hours, and leave hand work alone, because a workshop that runs itself
    /// completely would make playing pointless.
    /// </summary>
    public sealed class ShiftTests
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

        /// <summary>A fully automatic saw with wood in it keeps going all night.</summary>
        Machine Saw(int logs)
        {
            string note;
            var machine = _company.Factory.Place(_content, "bandsaw_feed", 0f, 0f, 0f, out note);
            Assert.IsNotNull(machine, "Nicht hingestellt: " + note);

            machine.Input.Add(new ItemKey("log", "spruce"), logs);
            return machine;
        }

        [Test]
        public void EineNachtBringtEtwasHeraus()
        {
            var saw = Saw(40);

            var shift = Shift.Run(_company, _content, 3600.0);

            Assert.IsTrue(shift.Ran, "Die Schicht hat nichts getan");
            Assert.AreEqual(3600.0, shift.Seconds, 0.01, "Eine Stunde wurde nicht gelaufen");
            Assert.Greater(shift.Made, 0, "Es kam nichts heraus");
            Assert.AreEqual(shift.Made, saw.Output.TotalItems, "Die Zahl passt nicht zu dem, was liegt");
        }

        [Test]
        public void AchtStundenSindDasEnde()
        {
            Saw(4000);

            var week = Shift.Run(_company, _content, 7.0 * 24.0 * 3600.0);

            Assert.AreEqual(Shift.MaxSeconds, week.Seconds, 0.01, "Eine Woche laeuft einfach durch");

            var fresh = new CompanyState(_content, Money.FromEuro(0));
            string note;
            var saw = fresh.Factory.Place(_content, "bandsaw_feed", 0f, 0f, 0f, out note);
            saw.Input.Add(new ItemKey("log", "spruce"), 4000);

            var capped = Shift.Run(fresh, _content, Shift.MaxSeconds);

            Assert.AreEqual(capped.Made, week.Made, "Die Woche brachte mehr als die acht Stunden");
        }

        /// <summary>
        /// Hand work waits for hands. A machine that needs somebody standing there produces
        /// nothing over night, and that is what keeps the game worth playing.
        /// </summary>
        [Test]
        public void HandarbeitStehtWaehrendDerSchicht()
        {
            string note;
            var press = _company.Factory.Place(_content, "briquette_press", 0f, 0f, 0f, out note);
            Assert.IsNotNull(press, note);

            press.Input.Add(new ItemKey("sawdust"), 200);

            var shift = Shift.Run(_company, _content, 3600.0);

            Assert.AreEqual(0, press.Output.TotalItems, "Die halbautomatische Presse lief allein");
            Assert.IsFalse(shift.Ran, "Die Schicht meldet Arbeit, die niemand gemacht hat");
            Assert.AreEqual(MachineStop.NoHand, press.Stop, "Sie sagt nicht, dass eine Hand fehlt");
        }

        [Test]
        public void OhneZeitKeineSchicht()
        {
            Saw(40);

            Assert.IsFalse(Shift.Run(_company, _content, 0.0).Ran, "Null Sekunden bringen etwas");
            Assert.IsFalse(Shift.Run(_company, _content, -500.0).Ran, "Rueckwaerts bringt etwas");
        }

        /// <summary>
        /// The clock moves on with the shift, otherwise regrowth and wear would stand still
        /// over night while production did not.
        /// </summary>
        [Test]
        public void DieUhrLaeuftMit()
        {
            Saw(40);

            long before = _company.Clock.Tick;
            Shift.Run(_company, _content, 600.0);

            Assert.AreEqual(before + 600 * SimClock.TicksPerSecond, _company.Clock.Tick,
                            "Die Uhr steht nach der Schicht noch da, wo sie war");
        }
    }
}
