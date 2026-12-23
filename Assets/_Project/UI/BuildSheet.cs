using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// What the workshop builds for itself: machines in the order the wood goes through them,
    /// transport, roofs and light, and the chain out in the wood. Which page a machine stands
    /// on is in machines.json.
    /// </summary>
    public sealed class BuildSheet : Catalog
    {
        protected override bool Wanted => BuildMenu.Open;

        protected override string Headline => Lang.T("build.title");
        protected override string Notice() => BuildMenu.Notice;

        protected override int At
        {
            get => BuildMenu.Tab;
            set => BuildMenu.Tab = value;
        }

        protected override void Shut() => BuildMenu.Close();

        protected override string Stamp(CompanyState company) =>
            company.Factory.Count + "/" + company.Conveyors.Count + "/"
            + company.UnlockedUpgrades.Count + "/" + company.Landings.Count + "/"
            + company.Roofs.Count + "/" + company.Lights.Count;

        protected override void Pages()
        {
            Page(Lang.T("shop.saws"), Lang.T("shop.saws.note"), () => Machines("saw"));
            Page(Lang.T("shop.turning"), Lang.T("shop.turning.note"), () => Machines("turn"));
            Page(Lang.T("shop.finish"), Lang.T("shop.finish.note"), () => Machines("finish"));
            Page(Lang.T("shop.packing"), Lang.T("shop.packing.note"), () => Machines("pack"));
            Page(Lang.T("shop.transport"), Lang.T("shop.transport.note"), Belts);
            Page(Lang.T("shop.yard"), Lang.T("shop.yard.note"), Yard);
            Page(Lang.T("shop.forest"), Lang.T("shop.forest.note"), Forest);
        }

        /// <summary>
        /// Buying one has it put down in the yard, and the same one can be bought again,
        /// because a machine is a thing and not an unlock.
        /// </summary>
        void Machines(string shelf)
        {
            var runtime = GameRuntime.Instance;

            foreach (var pair in runtime.Content.Machines)
            {
                var def = pair.Value;
                if (def.PriceCents <= 0 || def.Shelf != shelf) continue;

                int standing = 0;
                foreach (var machine in runtime.Company.Factory.All)
                    if (machine.KindId == def.Id) standing++;

                var offer = new Offer
                {
                    Name = def.Display,
                    Says = def.Says,
                    Facts = Works(def),
                    Picture = "machine:" + def.Id,
                    State = Standing(standing),
                    Cents = def.PriceCents
                };

                var recipe = def.Recipes.Count > 0 ? runtime.Content.Recipe(def.Recipes[0]) : null;
                if (recipe != null && recipe.Input.Count > 0 && recipe.Output.Count > 0)
                {
                    offer.From = new ItemKey(recipe.Input[0].Item, "spruce", recipe.Input[0].Quality);
                    offer.To = new ItemKey(recipe.Output[0].Item, "spruce", recipe.Output[0].Quality);
                }

                string id = def.Id;
                offer.Buy = () =>
                {
                    Shop.BuildMachine(id);
                    BuildMenu.Say(Shop.Notice);
                    if (Game.Machines.Awaited != null) BuildMenu.Close();
                };

                Sell(offer);
            }
        }

        /// <summary>Whether somebody has to stand there, and what it draws.</summary>
        static string Works(MachineDef def)
        {
            string text = def.Level >= AutomationLevel.FullAuto
                          ? Lang.T("shop.says.auto")
                          : Lang.T("shop.says.attend");

            if (def.PowerKw > 0f) text += ", " + Lang.T("shop.says.power", def.PowerKw.ToString("0.0"));
            return text;
        }

        /// <summary>
        /// Transport, section by section, or a whole run pulled through the hall. The same
        /// section is bought again and again, that is how a line gets longer.
        /// </summary>
        void Belts()
        {
            var runtime = GameRuntime.Instance;

            foreach (var pair in runtime.Content.Belts)
            {
                var def = pair.Value;
                if (def.PriceCents <= 0) continue;

                // A lift without a floor above it lifts into the roof.
                if (def.Lifts && !runtime.Company.Deckbuilt) continue;

                int lying = 0;
                foreach (var belt in runtime.Company.Conveyors.All)
                    if (belt.KindId == def.Id) lying++;

                string id = def.Id;
                Sell(new Offer
                {
                    Name = def.Display,
                    Says = def.Says,
                    Facts = def.PowerKw > 0f ? Lang.T("shop.says.power", def.PowerKw.ToString("0.0")) : null,
                    Picture = "belt:" + id,
                    State = lying <= 0 ? null
                            : lying == 1 ? Lang.T("shop.lying.one") : Lang.T("shop.lying.many", lying),
                    Cents = def.PriceCents,
                    Buy = () =>
                    {
                        Shop.BuyBelt(id);
                        BuildMenu.Say(Shop.Notice);
                    },
                    Other = Lang.T("run.pull"),
                    Otherwise = () =>
                    {
                        BeltRun.Arm(id);
                        BuildMenu.Close();
                    }
                });
            }
        }

        /// <summary>
        /// Roofs and lamps. Bought again and again like a machine, because both are things
        /// standing somewhere and not an unlock.
        /// </summary>
        void Yard()
        {
            var runtime = GameRuntime.Instance;

            Group(Lang.T("shop.lamps"));

            foreach (var pair in runtime.Content.Lamps)
            {
                var def = pair.Value;
                if (def.PriceCents <= 0) continue;

                int standing = 0;
                for (int i = 0; i < runtime.Company.Lights.Count; i++)
                    if (runtime.Company.Lights.At(i).KindId == def.Id) standing++;

                string id = def.Id;
                Sell(new Offer
                {
                    Name = def.Display,
                    Says = def.Says,
                    Facts = Lang.T("lamp.reach", def.Reach.ToString("0.#")),
                    Picture = "lamp:" + id,
                    State = Standing(standing),
                    Cents = def.PriceCents,
                    Buy = () =>
                    {
                        Shop.BuyLamp(id);
                        BuildMenu.Say(Shop.Notice);
                    }
                });
            }

            Part(Lang.T("shop.roofs"));

            foreach (var pair in runtime.Content.Canopies)
            {
                var def = pair.Value;
                if (def.PriceCents <= 0) continue;

                int standing = 0;
                for (int i = 0; i < runtime.Company.Roofs.Count; i++)
                    if (runtime.Company.Roofs.At(i).KindId == def.Id) standing++;

                string id = def.Id;
                Sell(new Offer
                {
                    Name = def.Display,
                    Says = def.Says,
                    Facts = Lang.T("canopy.size", def.SizeX.ToString("0.#"), def.SizeZ.ToString("0.#")),
                    Picture = "canopy:" + id,
                    State = Standing(standing),
                    Cents = def.PriceCents,
                    Buy = () =>
                    {
                        Shop.BuyCanopy(id);
                        BuildMenu.Say(Shop.Notice);
                    }
                });
            }
        }

        /// <summary>
        /// The wood, patch by patch. Each one takes a collection point, and once that stands
        /// a harvester can go on it.
        /// </summary>
        void Forest()
        {
            var runtime = GameRuntime.Instance;
            var company = runtime.Company;

            var landingDef = runtime.Content.Upgrade(Forestry.LandingUpgrade);
            var harvesterDef = runtime.Content.Upgrade(Forestry.HarvesterUpgrade);

            var stands = company.Forest.Stands;

            for (int i = 0; i < stands.Count; i++)
            {
                var stand = stands[i];

                bool mine = string.IsNullOrEmpty(stand.Right) || company.IsUnlocked(stand.Right);
                var landing = company.Landings.Of(stand.Id);

                var sector = runtime.Content.Sector(stand.SectorId);
                string name = (sector != null ? sector.Display : stand.SectorId) + " " + (i + 1);
                string id = stand.Id;

                if (!mine)
                {
                    var right = runtime.Content.Upgrade(stand.Right);
                    Later(name, Lang.T("shop.needs", right != null ? right.Display : stand.Right));
                }
                else if (landing == null || !landing.Harvester)
                {
                    bool bare = landing == null;
                    var next = bare ? landingDef : harvesterDef;
                    if (next == null) continue;

                    Sell(new Offer
                    {
                        Name = name,
                        Says = bare ? Lang.T("shop.forest.empty", (int)stand.Away)
                                    : Lang.T("shop.forest.stacked", landing.Store.TotalItems),
                        Facts = next.Display,
                        Picture = "tree:" + (stand.Woods.Count > 0 ? stand.Woods[0] : "spruce"),
                        Cents = next.PriceCents,
                        Buy = () =>
                        {
                            if (bare) Shop.BuildLanding(id);
                            else Shop.BuyHarvester(id);
                            BuildMenu.Say(Shop.Notice);
                        }
                    });
                }
                else
                {
                    Have(name, Lang.T("shop.forest.working", landing.Store.TotalItems));
                }
            }
        }
    }
}
