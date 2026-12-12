using NUnit.Framework;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The board says where the firm stands. It reads that off the workshop itself, so a save
    /// that was handed everything by the console lands in the act it deserves.
    /// </summary>
    public class ActTests
    {
        static ContentDatabase Content()
        {
            var db = new ContentDatabase();
            db.Add(new ItemDef { Id = "log", Name = "Log", StackSize = 4 });
            db.Add(new WoodDef { Id = "spruce", Name = "Spruce" });
            db.Add(new MachineDef { Id = "bandsaw", Name = "Band saw", PriceCents = 100 });
            db.Add(new MachineDef { Id = "bundler", Name = "Bundler", PriceCents = 100 });

            db.Add(new ActDef
            {
                Id = "garage",
                Name = "Garage",
                Goals =
                {
                    new GoalDef { Id = "machine", Kind = "machines", Need = 1 },
                    new GoalDef { Id = "sold", Kind = "sold", Need = 100 }
                }
            });

            db.Add(new ActDef
            {
                Id = "works",
                Name = "Works",
                Goals =
                {
                    new GoalDef { Id = "bundler", Kind = "kind", Value = "bundler", Need = 1 }
                }
            });

            return db;
        }

        static CompanyState Firm(ContentDatabase content) =>
            new CompanyState(content, new Money(10000));

        [Test]
        public void DasErsteUnfertigeKapitelIstDasLaufende()
        {
            var content = Content();
            var company = Firm(content);

            Assert.AreEqual("garage", Acts.Current(content, company).Id);

            string note;
            company.Factory.Place(content, "bandsaw", 0f, 0f, 0f, out note);
            company.DowelsSold = 100;

            Assert.AreEqual("works", Acts.Current(content, company).Id);
        }

        [Test]
        public void DasBrettZaehltWasDaIstUndNichtMehr()
        {
            var content = Content();
            var company = Firm(content);
            company.DowelsSold = 40;

            var goals = Acts.Of(content.Act("garage"), content, company);

            Assert.AreEqual(2, goals.Count);
            Assert.IsFalse(goals[0].Done);
            Assert.AreEqual(40, goals[1].Have);
            Assert.AreEqual(100, goals[1].Need);
            Assert.AreEqual(0.4f, goals[1].Part, 0.001f);
        }

        [Test]
        public void EineBauartWirdGezaehltUndNichtNurGefunden()
        {
            var content = Content();
            var company = Firm(content);

            string note;
            company.Factory.Place(content, "bandsaw", 0f, 0f, 0f, out note);
            Assert.AreEqual(0, Acts.Have(content.Act("works").Goals[0], content, company));

            company.Factory.Place(content, "bundler", 4f, 0f, 0f, out note);
            Assert.AreEqual(1, Acts.Have(content.Act("works").Goals[0], content, company));
        }

        [Test]
        public void IstAllesFertigBleibtDasLetzteKapitelStehen()
        {
            var content = Content();
            var company = Firm(content);

            string note;
            company.Factory.Place(content, "bandsaw", 0f, 0f, 0f, out note);
            company.Factory.Place(content, "bundler", 4f, 0f, 0f, out note);
            company.DowelsSold = 100;

            Assert.AreEqual("works", Acts.Current(content, company).Id);
            Assert.IsTrue(Acts.Done(content.Act("works"), content, company));
            Assert.AreEqual(1f, Acts.Part(content.Act("works"), content, company), 0.001f);
        }
    }
}
