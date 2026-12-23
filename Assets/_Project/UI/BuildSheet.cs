using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// What the workshop builds for itself: machines, transport and the chain out in the wood.
    /// Every line says what the thing does, because a name alone tells a beginner nothing.
    /// </summary>
    public sealed class BuildSheet : Catalog
    {
        protected override bool Wanted => BuildMenu.Open;

        protected override string Headline => Lang.T("build.title");

        protected override string Notice() => BuildMenu.Notice;

        protected override void Shut() => BuildMenu.Close();

        protected override string Stamp(CompanyState company) =>
            company.Factory.Count + "/" + company.Conveyors.Count + "/"
            + company.UnlockedUpgrades.Count + "/" + company.Landings.Count;

        protected override void Build()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            Machines(runtime);
            Belts(runtime);
            Roofs(runtime);
            Lanterns(runtime);
            Forest(runtime);
        }

        /// <summary>
        /// Buying one has it put down in the yard, and the same one can be bought again,
        /// because a machine is a thing and not an unlock.
        /// </summary>
        void Machines(GameRuntime runtime)
        {
            Group(Lang.T("shop.machines"), Lang.T("shop.machines.note"));

            foreach (var pair in runtime.Content.Machines)
            {
                var def = pair.Value;
                if (def.PriceCents <= 0) continue;

                VisualElement right;
                Line(def.Display, def.Says, out right, Works(def));

                int standing = 0;
                foreach (var machine in runtime.Company.Factory.All)
                    if (machine.KindId == def.Id) standing++;

                if (standing > 0)
                    State(right, standing == 1
                        ? Lang.T("shop.standing.one")
                        : Lang.T("shop.standing.many", standing));

                string id = def.Id;
                Price(right, def.PriceCents, () =>
                {
                    Shop.BuildMachine(id);
                    BuildMenu.Say(Shop.Notice);
                    if (Game.Machines.Awaited != null) BuildMenu.Close();
                });
            }
        }

        /// <summary>What it costs to run, on its own line under what it does.</summary>
        static string Works(Core.Content.MachineDef def)
        {
            string text = def.Level >= Core.Content.AutomationLevel.FullAuto
                          ? Lang.T("shop.says.auto")
                          : Lang.T("shop.says.attend");

            if (def.PowerKw > 0f) text += ", " + Lang.T("shop.says.power", def.PowerKw.ToString("0.0"));
            if (def.ServiceHours > 0f) text += ", " + Lang.T("shop.says.service", (int)def.ServiceHours);

            return text;
        }

        /// <summary>
        /// Transport, section by section, or a whole run pulled through the hall. The same
        /// section is bought again and again, that is how a line gets longer.
        /// </summary>
        void Belts(GameRuntime runtime)
        {
            Group(Lang.T("shop.transport"), Lang.T("shop.transport.note"));

            foreach (var pair in runtime.Content.Belts)
            {
                var def = pair.Value;
                if (def.PriceCents <= 0) continue;

                // A lift without a floor above it lifts into the roof.
                if (def.Lifts && !runtime.Company.Deckbuilt) continue;

                VisualElement right;
                Line(def.Display, def.Says, out right);

                int lying = 0;
                foreach (var belt in runtime.Company.Conveyors.All)
                    if (belt.KindId == def.Id) lying++;

                if (lying > 0)
                    State(right, lying == 1
                        ? Lang.T("shop.lying.one")
                        : Lang.T("shop.lying.many", lying));

                string id = def.Id;

                right.Add(Bits.Knob(Lang.T("run.pull"), () =>
                {
                    BeltRun.Arm(id);
                    BuildMenu.Close();
                }, "knob--quiet"));

                Price(right, def.PriceCents, () =>
                {
                    Shop.BuyBelt(id);
                    BuildMenu.Say(Shop.Notice);
                });
            }
        }

        /// <summary>
        /// Roofs for the yard. Bought again and again like a machine, because a canopy is a
        /// thing standing somewhere and not an unlock.
        /// </summary>
        void Roofs(GameRuntime runtime)
        {
            if (runtime.Content.Canopies.Count == 0) return;

            Group(Lang.T("shop.roofs"), Lang.T("shop.roofs.note"));

            foreach (var pair in runtime.Content.Canopies)
            {
                var def = pair.Value;
                if (def.PriceCents <= 0) continue;

                VisualElement right;
                Line(def.Display, def.Says, out right,
                     Lang.T("canopy.size", def.SizeX.ToString("0.#"), def.SizeZ.ToString("0.#")));

                int standing = 0;
                for (int i = 0; i < runtime.Company.Roofs.Count; i++)
                    if (runtime.Company.Roofs.At(i).KindId == def.Id) standing++;

                if (standing > 0)
                    State(right, standing == 1
                        ? Lang.T("shop.standing.one")
                        : Lang.T("shop.standing.many", standing));

                string id = def.Id;

                Price(right, def.PriceCents, () =>
                {
                    Shop.BuyCanopy(id);
                    BuildMenu.Say(Shop.Notice);
                });
            }
        }

        /// <summary>
        /// Lamps for the works. The same sort of purchase as a roof: a thing that stands
        /// somewhere, bought as often as there are dark corners.
        /// </summary>
        void Lanterns(GameRuntime runtime)
        {
            if (runtime.Content.Lamps.Count == 0) return;

            Group(Lang.T("shop.lamps"), Lang.T("shop.lamps.note"));

            foreach (var pair in runtime.Content.Lamps)
            {
                var def = pair.Value;
                if (def.PriceCents <= 0) continue;

                VisualElement right;
                Line(def.Display, def.Says, out right,
                     Lang.T("lamp.reach", def.Reach.ToString("0.#")));

                int standing = 0;
                for (int i = 0; i < runtime.Company.Lights.Count; i++)
                    if (runtime.Company.Lights.At(i).KindId == def.Id) standing++;

                if (standing > 0)
                    State(right, standing == 1
                        ? Lang.T("shop.standing.one")
                        : Lang.T("shop.standing.many", standing));

                string id = def.Id;

                Price(right, def.PriceCents, () =>
                {
                    Shop.BuyLamp(id);
                    BuildMenu.Say(Shop.Notice);
                });
            }
        }

        /// <summary>
        /// The wood, patch by patch. Each one takes a collection point, and once that stands
        /// a harvester can go on it.
        /// </summary>
        void Forest(GameRuntime runtime)
        {
            var company = runtime.Company;
            if (company == null) return;

            Group(Lang.T("shop.forest"), Lang.T("shop.forest.note"));

            var landingDef = runtime.Content.Upgrade(Forestry.LandingUpgrade);
            var harvesterDef = runtime.Content.Upgrade(Forestry.HarvesterUpgrade);

            long landPrice = landingDef != null ? landingDef.PriceCents : 0L;
            long harvPrice = harvesterDef != null ? harvesterDef.PriceCents : 0L;

            var stands = company.Forest.Stands;

            for (int i = 0; i < stands.Count; i++)
            {
                var stand = stands[i];

                bool mine = string.IsNullOrEmpty(stand.Right) || company.IsUnlocked(stand.Right);
                var landing = company.Landings.Of(stand.Id);

                var sector = runtime.Content.Sector(stand.SectorId);
                string name = (sector != null ? sector.Display : stand.SectorId) + " " + (i + 1);

                string says;
                if (!mine) says = Lang.T("shop.forest.noright");
                else if (landing == null) says = Lang.T("shop.forest.empty", (int)stand.Away);
                else if (!landing.Harvester) says = Lang.T("shop.forest.stacked", landing.Store.TotalItems);
                else says = Lang.T("shop.forest.working", landing.Store.TotalItems);

                VisualElement right;
                var row = Line(name, says, out right);

                string id = stand.Id;

                if (!mine)
                {
                    State(right, Lang.T("shop.forest.locked"));
                    row.AddToClassList("line--off");
                }
                else if (landing == null)
                {
                    Price(right, landPrice, () =>
                    {
                        Shop.BuildLanding(id);
                        BuildMenu.Say(Shop.Notice);
                    });
                }
                else if (!landing.Harvester)
                {
                    Price(right, harvPrice, () =>
                    {
                        Shop.BuyHarvester(id);
                        BuildMenu.Say(Shop.Notice);
                    });
                }
                else
                {
                    State(right, Lang.T("shop.forest.done"), "t--good");
                }
            }
        }
    }
}
