using System.Collections.Generic;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Core
{
    /// <summary>
    /// The company. Belongs to the host save, shared by everybody in the lobby. Everything that
    /// survives a restart lives here or hangs off it.
    /// </summary>
    public sealed class CompanyState
    {
        public string CompanyName = "Holzwerkstatt";
        public Wallet Wallet;
        public Inventory Store;

        /// <summary>The frame of logs in the yard. Holds logs, and has nothing to do with the box.</summary>
        public Inventory Pile;

        /// <summary>How many logs the frame takes. A log is a stack of its own.</summary>
        public const int PileSlots = 24;

        /// <summary>
        /// What the trade thinks of the workshop. Delivered orders push it up, missed deadlines
        /// pull it down, and the better offers only come up once it is high enough.
        /// </summary>
        public int Reputation
        {
            get => _reputation;

            // Never below nothing. A name can be lost, but it cannot be owed, and a workshop
            // that needs four orders to get back to nought has no way back at all.
            set => _reputation = value < 0 ? 0 : value;
        }

        int _reputation;

        /// <summary>Orders handed over in full, since the firm began.</summary>
        public int OrdersDone;

        /// <summary>The board by the door. Only the host writes on it.</summary>
        public readonly Economy.OrderBoard Orders = new Economy.OrderBoard();

        /// <summary>The purchase that puts the ramp in the yard.</summary>
        public const string RampUpgrade = "shipping_ramp";

        /// <summary>Whether the yard has a ramp at all.</summary>
        public bool HasRamp => IsUnlocked(RampUpgrade);

        /// <summary>
        /// What lies on the ramp, waiting to be taken away. Not a store: anything put here is
        /// sold, and it is gone within seconds.
        /// </summary>
        public Inventory Ramp;

        /// <summary>Ticks saved up towards the next piece leaving.</summary>
        public long RampTicks;

        /// <summary>How much has gone out over the ramp, and what it brought in.</summary>
        public int Shipped;
        public long ShippedCents;

        /// <summary>What the trade pays today, and what it has had enough of.</summary>
        public readonly Economy.Market Market = new Economy.Market();

        /// <summary>Everybody the workshop pays.</summary>
        public readonly Workforce Hands = new Workforce();

        /// <summary>The signs standing in the room right now. They are nobody's property.</summary>
        public readonly Marks Marks = new Marks();

        /// <summary>Every roof the firm has put up out in the yard.</summary>
        public readonly Production.Canopies Roofs = new Production.Canopies();

        /// <summary>Every lamp the firm has put up where it works.</summary>
        public readonly Production.Lamps Lights = new Production.Lamps();

        /// <summary>
        /// Puts a lamp up and pays for it. Where it stands is where it was aimed at: a lamp is
        /// a point and has nothing to line up with.
        /// </summary>
        public Production.Lamp Light(string kindId, float x, float z, out string note)
        {
            note = null;

            var def = _content != null ? _content.Lamp(kindId) : null;
            if (def == null)
            {
                note = "lamp.nokind";
                return null;
            }

            if (!Wallet.TrySpend(new Money(def.PriceCents)))
            {
                note = "lamp.poor";
                return null;
            }

            var lamp = Lights.Put(_content, kindId, x, z, out note);
            if (lamp == null) Wallet.Earn(new Money(def.PriceCents));

            return lamp;
        }

        /// <summary>Takes a lamp down again and pays back half, the same as a roof.</summary>
        public bool Unlight(Production.Lamp lamp, out string note)
        {
            note = null;

            var def = lamp != null && _content != null ? _content.Lamp(lamp.KindId) : null;

            if (!Lights.Remove(lamp))
            {
                note = "lamp.none";
                return false;
            }

            if (def != null && def.PriceCents > 0) Wallet.Earn(new Money(def.PriceCents / 2));
            return true;
        }

        /// <summary>
        /// Puts a roof up and pays for it. Snapping happens inside, so wherever the player
        /// aimed, the roof lands on the grid every other roof is on.
        /// </summary>
        public Production.Canopy Roof(string kindId, float x, float z, float yaw, out string note)
        {
            note = null;

            var def = _content != null ? _content.Canopy(kindId) : null;
            if (def == null)
            {
                note = "canopy.nokind";
                return null;
            }

            if (!Wallet.TrySpend(new Money(def.PriceCents)))
            {
                note = "canopy.poor";
                return null;
            }

            var canopy = Roofs.Put(_content, kindId, x, z, yaw, out note);
            if (canopy == null) Wallet.Earn(new Money(def.PriceCents));

            return canopy;
        }

        /// <summary>Takes a roof down again and pays back half, the same as a machine.</summary>
        public bool Unroof(Production.Canopy canopy, out string note)
        {
            note = null;

            var def = canopy != null && _content != null ? _content.Canopy(canopy.KindId) : null;

            if (!Roofs.Remove(canopy))
            {
                note = "canopy.none";
                return false;
            }

            if (def != null && def.PriceCents > 0) Wallet.Earn(new Money(def.PriceCents / 2));
            return true;
        }

        /// <summary>
        /// Raises one upgrade line of one machine by a step and pays for it. The steps sit on
        /// the machine, so this is the only purchase in the game that is not company wide.
        /// </summary>
        public bool Raise(Production.Machine machine, string line, out string note) =>
            Production.Upgrades.Buy(this, _content, machine, line, out note);

        /// <summary>Where the box stands. Set once by whoever builds the world.</summary>
        public float StoreX = 2.3f;
        public float StoreZ = 0f;

        /// <summary>Where a hired hand stands to take a log off the frame in the yard.</summary>
        public float PileX = -3.2f;
        public float PileZ = -4.2f;

        Simulation.Walk _floor;
        int _floorFrom = -1;

        /// <summary>
        /// The floor as something that can be walked: a grid with the machines punched out of
        /// it. Built again only when a machine was put down, moved or taken away, which the
        /// factory counts for exactly this.
        /// </summary>
        public Simulation.Walk Floor
        {
            get
            {
                if (_floor == null)
                    _floor = new Simulation.Walk(Simulation.Walk.WorksMinX, Simulation.Walk.WorksMinZ,
                                                 Simulation.Walk.WorksMaxX, Simulation.Walk.WorksMaxZ);

                if (_floorFrom != Factory.Layout)
                {
                    _floor.Build(_content, Factory);
                    _floorFrom = Factory.Layout;
                }

                return _floor;
            }
        }

        /// <summary>How often somebody walked out because there was no wage. Shown, not hidden.</summary>
        public int Unpaid;

        /// <summary>
        /// Every machine standing in the workshop. Belongs to the firm and not to the scene, so
        /// it is saved, it is sent to guests and it runs without Unity.
        /// </summary>
        public readonly Production.Factory Factory = new Production.Factory();

        /// <summary>
        /// Every section of transport. Same deal as the machines: it belongs to the firm, it is
        /// saved, and it runs without Unity.
        /// </summary>
        public readonly Production.Conveyors Conveyors = new Production.Conveyors();

        /// <summary>
        /// The line that says what there is to do next, for as long as there is one. Part of
        /// the company, because what has been done once stays done.
        /// </summary>
        public readonly FirstDay Guide = new FirstDay();

        /// <summary>What the workshop has achieved. Earned once, never lost.</summary>
        public readonly Progress.Awards Awards = new Progress.Awards();

        /// <summary>Whether the steel is up, which is what makes the mezzanine a floor.</summary>
        public bool Deckbuilt => IsUnlocked(Production.Upgrades.Deck);
        public SimClock Clock = new SimClock();

        /// <summary>Everybody who works here, each with their own pack.</summary>
        public Crew Crew;

        /// <summary>What the person at this computer carries.</summary>
        public PlayerPack Pack => Crew.Me.Pack;

        /// <summary>Goods laid out on the sales stand. Only these are for sale.</summary>
        public Inventory Stand;

        public readonly HashSet<string> UnlockedUpgrades = new HashSet<string>();
        public readonly HashSet<string> UnlockedWoods = new HashSet<string>();

        /// <summary>
        /// What the workshop finished in the last hour and how much of it ran without a hand
        /// on it. The two numbers that stand in the picture all the time.
        /// </summary>
        public readonly Tally Output = new Tally();

        public long DowelsMade;

        /// <summary>How many of those somebody turned themselves. The rest came off a machine.</summary>
        public long HandMade;

        public long DowelsSold;
        public long TreesFelled;

        /// <summary>Pieces spoiled on the way to a machine, counted since the firm began.</summary>
        public long Accidents;
        /// <summary>Marks a save that was touched by the debug console. Never cleared again.</summary>
        public bool Cheated;

        readonly ContentDatabase _content;

        /// <summary>
        /// The numbers behind the firm. Handed out because a snapshot from the host has to be
        /// able to build a box with the right number of slots.
        /// </summary>
        public ContentDatabase Content => _content;

        public CompanyState(ContentDatabase content, Money startMoney)
        {
            _content = content;
            Wallet = new Wallet(startMoney);
            Store = new Inventory(48, content);
            Pile = new Inventory(PileSlots, content) { Only = "log" };
            Crew = new Crew(content);
            Stand = new Inventory(12, content);
            Ramp = new Inventory(12, content);
            UnlockedWoods.Add("spruce");
            Factory.Delivered = (recipe, key, count) => Made(recipe, key, count, false);
            Fitting();
        }

        /// <summary>
        /// Something was finished. Only what the firm sells counts: sawdust and offcuts are not
        /// what anybody measures a workshop by. By hand means a person stood there and did it,
        /// which is the half of the work the firm is trying to get rid of.
        ///
        /// A dowel counts once, when it is turned. Sanding it, waxing it and tying it up makes
        /// it worth more, but it does not make it a second dowel.
        /// </summary>
        public void Made(RecipeDef recipe, ItemKey key, int count, bool byHand)
        {
            if (count <= 0 || key.IsEmpty || _content == null) return;

            var item = _content.Item(key.ItemId);
            if (item == null || item.Category != ItemCategory.Product) return;

            if (recipe != null)
                for (int i = 0; i < recipe.Input.Count; i++)
                {
                    var part = _content.Item(recipe.Input[i].Item);
                    if (part != null && part.Category == ItemCategory.Product) return;
                }

            Output.Made(Clock.Seconds, count, byHand);
            if (item.Family != "dowel") return;

            DowelsMade += count;
            if (byHand) HandMade += count;
        }

        /// <summary>
        /// Something was sold, whichever way it left. A carton is five hundred dowels to the
        /// goals of the firm and to the market both, because that is what is in it.
        /// </summary>
        public void Sold(ItemKey key, int count)
        {
            if (count <= 0 || key.IsEmpty) return;

            int inside = _content != null ? _content.DowelsIn(key.ItemId) : 0;
            if (inside > 0) DowelsSold += (long)inside * count;

            Market.Took(key.ItemId, count, _content);
        }

        /// <summary>How much weight the player manages, with the handcart counted in.</summary>
        public float CarryLimit => LimitFor(Crew.Me);

        /// <summary>
        /// What one person manages. The apron goes on before the handcart: pockets are kilos
        /// the person carries themselves, and the cart carries whatever it is given. Somebody
        /// at the other end of the trunk doubles it, which is the plainest reason in the game
        /// to work with somebody else instead of beside them.
        /// </summary>
        public float LimitFor(CrewMember member)
        {
            var who = member ?? Crew.Me;
            float kilos = WoodWorkshop.Core.Content.Workwear.Kilos(_content, this, who.Appearance);
            float hands = who.Helpers > 0 ? 2f : 1f;

            return (who.Pack.BaseLimit + kilos) * Multiplier("carry_limit", _content) * hands;
        }

        /// <summary>
        /// How close two have to stand for one to take the other end. Two metres is an arm and
        /// a trunk, and far enough apart that nobody has to stand in somebody else.
        /// </summary>
        public const float Reach = 2.4f;

        /// <summary>
        /// Who stands next to whom. The host calls this with everybody's place, in the same
        /// order as the crew, and the answer goes out with the rest of the world.
        /// </summary>
        public void Shoulders(IReadOnlyList<CrewMember> who, IReadOnlyList<float> x,
                              IReadOnlyList<float> z)
        {
            if (who == null || x == null || z == null) return;

            for (int i = 0; i < who.Count; i++)
            {
                if (who[i] == null) continue;

                int near = 0;

                for (int o = 0; o < who.Count; o++)
                {
                    if (o == i || who[o] == null || !who[o].Here) continue;

                    float dx = x[i] - x[o];
                    float dz = z[i] - z[o];
                    if (dx * dx + dz * dz <= Reach * Reach) near++;
                }

                // A hired hand that happens to stand there takes the other end too. Somebody
                // who plays alone has hands to hire, so the rule is not a rule for guests only.
                var hands = Hands.All;

                for (int h = 0; h < hands.Count; h++)
                {
                    float dx = x[i] - hands[h].X;
                    float dz = z[i] - hands[h].Z;
                    if (dx * dx + dz * dz <= Reach * Reach) near++;
                }

                who[i].Helpers = near;
            }
        }

        /// <summary>Puts something in the pack and returns what did not fit.</summary>
        public int PickUp(ItemKey key, int count) => PickUp(Crew.Me, key, count);

        /// <summary>Into one person's pack. A guest's work never lands in the host's.</summary>
        public int PickUp(CrewMember member, ItemKey key, int count)
        {
            var who = member ?? Crew.Me;
            return who.Pack.Add(key, count, LimitFor(who));
        }

        public bool IsUnlocked(string upgradeId) => UnlockedUpgrades.Contains(upgradeId);

        /// <summary>
        /// Combined effect of every unlocked upgrade with this key, multiplied together. An
        /// effect nobody bought returns one, so callers can use it without asking first.
        /// </summary>
        /// <summary>
        /// What the workshop itself and the crew are worth for this effect. Tools that are
        /// items are left out on purpose: they only count while somebody carries them, which
        /// is what <see cref="ToolBonus"/> answers.
        /// </summary>
        public float Multiplier(string effect, ContentDatabase content)
        {
            float value = 1f;
            foreach (var id in UnlockedUpgrades)
            {
                var def = content.Upgrade(id);
                if (def == null || def.Effect != effect || def.IsItem) continue;
                value *= def.Value;
            }
            return value;
        }

        /// <summary>
        /// What the tools in the pack add. A tool you swing has to be the slot in your hand, a
        /// tool you work with at a station only has to be with you. The best one counts, not all
        /// of them multiplied, so carrying three axes is pointless.
        /// </summary>
        public float ToolBonus(string effect, ContentDatabase content, CrewMember who = null)
        {
            if (content == null || string.IsNullOrEmpty(effect)) return 1f;

            // The tools of whoever does the work. A guest swings the axe in their own hand and
            // not the one the host happens to hold.
            var pack = (who ?? Crew.Me).Pack;

            float best = 1f;
            foreach (var slot in pack.Items.Used())
            {
                var def = content.Item(slot.Key.ItemId);
                if (def == null || def.Tool != effect) continue;
                if (def.ToolInHand && pack.SelectedKey.ItemId != def.Id) continue;

                // A blunt tool is worth as much as no tool. Everything in between is the
                // edge, straight across.
                float worth = 1f + (def.ToolValue - 1f) * Edge(def.Id);
                if (worth > best) best = worth;
            }
            return best;
        }

        /// <summary>Everything that counts for this effect right now.</summary>
        public float Power(string effect, ContentDatabase content, CrewMember who = null) =>
            Multiplier(effect, content) * ToolBonus(effect, content, who);

        /// <summary>
        /// True when a bought tool is somewhere the company can still reach it. A tool left in
        /// the forest is gone, and then the catalogue sells it again.
        /// </summary>
        public bool Owns(string itemId) => Owns(itemId, Crew.Me);

        /// <summary>
        /// Does this person have one, counting the shared store. Somebody else's axe does not
        /// count, otherwise the second person in the lobby could never buy one.
        /// </summary>
        public bool Owns(string itemId, CrewMember who)
        {
            if (string.IsNullOrEmpty(itemId)) return false;

            var pack = (who ?? Crew.Me).Pack;
            foreach (var slot in pack.Items.Used()) if (slot.Key.ItemId == itemId) return true;
            foreach (var slot in Store.Used()) if (slot.Key.ItemId == itemId) return true;
            foreach (var slot in Stand.Used()) if (slot.Key.ItemId == itemId) return true;
            return false;
        }

        /// <summary>
        /// Buys one entry off the board. An entry that hands over an item may be bought again
        /// once that item is gone, so losing your axe costs money and not the run.
        /// </summary>
        public bool TryBuyUpgrade(UpgradeDef def) => TryBuyUpgrade(def, Crew.Me);

        /// <summary>
        /// The same, for one person. Everybody needs their own axe, so what counts as owned is
        /// what the buyer has, not what somebody else is carrying.
        /// </summary>
        public bool TryBuyUpgrade(UpgradeDef def, CrewMember buyer)
        {
            if (def == null) return false;

            var who = buyer ?? Crew.Me;
            if (def.IsItem ? Owns(def.Item, who) : IsUnlocked(def.Id)) return false;

            foreach (var need in def.Requires)
                if (!HasBought(need)) return false;

            // What the trade grants a name it knows cannot be bought before there is a name.
            if (def.MinReputation > Reputation) return false;

            if (!Wallet.TrySpend(new Money(def.PriceCents))) return false;

            if (def.IsItem)
            {
                var key = new ItemKey(def.Item, null);
                if (PickUp(who, key, 1) > 0) Store.Add(key, 1);
            }

            UnlockedUpgrades.Add(def.Id);
            Fitting();
            return true;
        }

        /// <summary>
        /// Buys a machine and has it put down near the spot asked for. A machine is a thing and
        /// not an unlock, so the same one can be bought twice, and the money is only gone once
        /// it really stands somewhere.
        /// </summary>
        public Production.Machine TryBuyMachine(MachineDef def, float wishX, float wishZ, float yaw,
                                                out string note) =>
            TryBuyMachine(def, wishX, wishZ, yaw, Simulation.Walk.Ground, out note);

        public Production.Machine TryBuyMachine(MachineDef def, float wishX, float wishZ, float yaw,
                                                int level, out string note)
        {
            note = null;

            if (def == null)
            {
                note = "build.nokind";
                return null;
            }

            if (def.PriceCents <= 0)
            {
                note = "build.notforsale";
                return null;
            }

            if (level == Simulation.Walk.Deck && !Deckbuilt)
            {
                note = "build.nodeck";
                return null;
            }

            float x, z;
            if (!Factory.FreeSpotNear(_content, def.Id, wishX, wishZ, yaw, level, out x, out z))
            {
                note = "build.noroom";
                return null;
            }

            if (!Wallet.TrySpend(new Money(def.PriceCents)))
            {
                note = "shop.short";
                return null;
            }

            var machine = Factory.Place(_content, def.Id, x, z, yaw, level, out note);
            if (machine == null) Wallet.Earn(new Money(def.PriceCents));

            return machine;
        }

        /// <summary>
        /// Buys one section of transport and has it delivered near the spot asked for. The
        /// height is where its surface lies, which is what a chute lives off.
        /// </summary>
        public Production.Belt TryBuyBelt(BeltDef def, float wishX, float wishZ, float yaw,
                                          float height, out string note)
        {
            note = null;

            if (def == null)
            {
                note = "build.nobelt";
                return null;
            }

            if (def.PriceCents <= 0)
            {
                note = "build.notforsale";
                return null;
            }

            float x, z;
            if (!Conveyors.FreeSpotNear(_content, Factory, def, wishX, wishZ, yaw, height, out x, out z))
            {
                note = "build.noroom";
                return null;
            }

            if (!Wallet.TrySpend(new Money(def.PriceCents)))
            {
                note = "shop.short";
                return null;
            }

            var belt = Conveyors.Place(_content, Factory, def.Id, x, z, yaw, height, out note);
            if (belt == null) Wallet.Earn(new Money(def.PriceCents));

            return belt;
        }

        /// <summary>
        /// Buys one section and puts it exactly where it is asked for, with no looking around
        /// for a free spot nearby. A run of sections is pulled in a line, and a section that
        /// quietly moved aside would break the line.
        /// </summary>
        public Production.Belt TryBuyBeltAt(BeltDef def, float x, float z, float yaw,
                                            float height, out string note)
        {
            note = null;

            if (def == null)
            {
                note = "build.nobelt";
                return null;
            }

            if (def.PriceCents <= 0)
            {
                note = "build.notforsale";
                return null;
            }

            if (!Conveyors.Free(_content, Factory, def, x, z, yaw, height, null))
            {
                note = "build.noroom";
                return null;
            }

            if (!Wallet.TrySpend(new Money(def.PriceCents)))
            {
                note = "shop.short";
                return null;
            }

            var belt = Conveyors.Place(_content, Factory, def.Id, x, z, yaw, height, out note);
            if (belt == null) Wallet.Earn(new Money(def.PriceCents));

            return belt;
        }

        /// <summary>
        /// Pulls a run of sections from one spot towards another, as many as fit in the
        /// distance and as many as the firm can pay for. Returns how many are standing.
        /// </summary>
        public int TryBuyBeltRun(BeltDef def, float fromX, float fromZ, float toX, float toZ,
                                 float height, out string note)
        {
            return TryBuyBeltRun(def, fromX, fromZ, toX, toZ, height, false, out note);
        }

        /// <summary>
        /// The same run, told whether its first section has to pull out of what it starts at.
        /// A line out of a machine helps itself; a line out of a box, a shelf or a landing has
        /// to be tapped, and the one who draws the line should not have to know that.
        /// </summary>
        public int TryBuyBeltRun(BeltDef def, float fromX, float fromZ, float toX, float toZ,
                                 float height, bool tapStart, out string note)
        {
            note = null;

            if (def == null || def.Length <= 0f)
            {
                note = "build.nobelt";
                return 0;
            }

            // A run goes along one axis. The longer side of what was drawn decides which.
            float dx = toX - fromX;
            float dz = toZ - fromZ;

            bool alongZ = System.Math.Abs(dz) >= System.Math.Abs(dx);
            float span = alongZ ? System.Math.Abs(dz) : System.Math.Abs(dx);

            int many = (int)(span / def.Length);
            if (many > Production.Conveyors.MostInARun) many = Production.Conveyors.MostInARun;

            if (many < 1)
            {
                note = "build.tooshort";
                return 0;
            }

            float step = alongZ ? (dz < 0f ? -def.Length : def.Length)
                                : (dx < 0f ? -def.Length : def.Length);

            float yaw = alongZ ? (dz < 0f ? 180f : 0f) : (dx < 0f ? 270f : 90f);

            int placed = 0;

            for (int i = 0; i < many; i++)
            {
                float along = (i + 0.5f) * step;
                float x = alongZ ? fromX : fromX + along;
                float z = alongZ ? fromZ + along : fromZ;

                string said;
                var section = TryBuyBeltAt(def, x, z, yaw, height, out said);

                if (section != null)
                {
                    if (placed == 0 && tapStart) section.Tap = true;

                    placed++;
                    continue;
                }

                note = said;
                break;
            }

            return placed;
        }

        /// <summary>
        /// Takes a section away again, half the price comes back. It has to be empty, for the
        /// same reason a machine does: nothing disappears on the way out.
        /// </summary>
        public bool ScrapBelt(Production.Belt belt, out string note)
        {
            note = null;

            if (belt == null)
            {
                note = "build.nobelt";
                return false;
            }

            if (belt.Load.Count > 0)
            {
                note = "build.clearbelt";
                return false;
            }

            var def = _content != null ? _content.Belt(belt.KindId) : null;

            if (!Conveyors.Remove(belt))
            {
                note = "build.nobelt";
                return false;
            }

            if (def != null && def.PriceCents > 0) Wallet.Earn(new Money(def.PriceCents / 2));
            return true;
        }

        /// <summary>
        /// Takes a machine away again and gives half the price back. Both boxes have to be
        /// empty: a machine that swallows its contents on the way out would be a quiet way of
        /// losing a day of work.
        /// </summary>
        public bool Scrap(Production.Machine machine, out string note)
        {
            note = null;

            if (machine == null)
            {
                note = "build.nokind";
                return false;
            }

            if (machine.Input != null && machine.Input.TotalItems > 0 ||
                machine.Output != null && machine.Output.TotalItems > 0)
            {
                note = "build.clearboxes";
                return false;
            }

            var def = _content != null ? _content.Machine(machine.KindId) : null;
            int index = Factory.IndexOf(machine);

            if (!Factory.Remove(machine))
            {
                note = "build.nokind";
                return false;
            }

            // The wood of a job that was still running goes back into the box, and everybody
            // who stood at a machine further down the list still stands at the same machine.
            Production.Factory.Unload(_content, machine, Store);
            Hands.Removed(index);

            if (def != null && def.PriceCents > 0) Wallet.Earn(new Money(def.PriceCents / 2));
            return true;
        }

        /// <summary>
        /// What the house connection carries, with the box in the cellar counted in. The
        /// machines ask this before they draw anything.
        /// </summary>
        public float PowerSupply =>
            Production.Factory.BaseSupply * Multiplier("power_kw", _content);

        /// <summary>Stacks in the box before any shelf is bought.</summary>
        public const int BaseStoreSlots = 48;

        /// <summary>The purchase that pulls the sawdust out of the machines.</summary>
        public const string Extraction = "extraction";

        /// <summary>
        /// Makes the box and the machines match what the firm owns. Called after every purchase
        /// and after a save or a host tells us what is owned, because all three change the
        /// answer and none of them may end up with a different one.
        /// </summary>
        public void Fitting()
        {
            Store.Grow((int)(BaseStoreSlots * Multiplier("store_slots", _content)));

            Factory.Dust = IsUnlocked(Extraction) ? Store : null;
            Factory.SetupFactor = Multiplier("setup_time", _content);

            // A right over a piece of forest is also the permission to work its woods, so the
            // list of known woods comes out of the rights and is never kept by hand.
            if (_content == null) return;

            foreach (var pair in _content.Sectors)
            {
                var sector = pair.Value;
                if (!string.IsNullOrEmpty(sector.Right) && !IsUnlocked(sector.Right)) continue;

                foreach (var wood in sector.Woods) UnlockedWoods.Add(wood);
            }
        }

        // ---- the wood ----------------------------------------------------------------

        /// <summary>
        /// The number the forest is laid out from. It is in the save and goes over the wire,
        /// so host and guests stand in the same wood.
        /// </summary>
        public int WorldSeed = 1;

        World.Forest _forest;
        int _forestFrom = int.MinValue;

        /// <summary>
        /// Where the wood stands. Laid out once per seed and then kept, because the layout is
        /// asked for every time a tree is felled or a landing is placed.
        /// </summary>
        public World.Forest Forest
        {
            get
            {
                if (_forest == null || _forestFrom != WorldSeed)
                {
                    _forest = World.Forest.Lay(WorldSeed, _content);
                    _forestFrom = WorldSeed;
                }

                return _forest;
            }
        }

        /// <summary>Which trees are down and growing back.</summary>
        public readonly World.Trees Trees = new World.Trees();

        /// <summary>What lies about in the works and in the wood.</summary>
        public readonly World.Ground Ground = new World.Ground();

        /// <summary>
        /// What a hand station still holds because the pack of whoever worked there was full.
        /// One tray per station, by its name.
        /// </summary>
        public readonly Dictionary<string, Inventory> Trays = new Dictionary<string, Inventory>();

        public Inventory Tray(string station)
        {
            Inventory tray;
            if (Trays.TryGetValue(station ?? "", out tray)) return tray;

            tray = new Inventory(6, _content);
            Trays[station ?? ""] = tray;
            return tray;
        }

        /// <summary>
        /// Something comes down in the wood. The time it needs to grow back is the wood's own.
        /// </summary>
        public bool Fell(string treeId, string woodId)
        {
            var wood = _content != null ? _content.Wood(woodId) : null;
            double seconds = wood != null ? wood.RegrowSeconds : 180.0;

            if (!Trees.Fell(treeId, Clock.Tick, (long)(seconds * SimClock.TicksPerSecond))) return false;

            TreesFelled++;
            return true;
        }

        /// <summary>
        /// What lies in a workshop on its very first morning: one log by the sawhorse and three
        /// in the drive. Once, for a new firm, and never again after that.
        /// </summary>
        public void FirstLogs()
        {
            Ground.Clear();
            Ground.Put(new ItemKey("log", "spruce"), 1, 1.4f, 0.4f, -1.8f);
            Ground.Put(new ItemKey("log", "spruce"), 1, -2.6f, 0.4f, -8.7f);
            Ground.Put(new ItemKey("log", "pine"), 1, -2.0f, 0.4f, -9.4f);
            Ground.Put(new ItemKey("log", "beech"), 1, 2.4f, 0.4f, -9.0f);
        }

        /// <summary>The collection points out in the wood, and the harvesters on them.</summary>
        public readonly Production.Forestry Landings = new Production.Forestry();

        /// <summary>
        /// Builds a collection point in one patch. Needs the right over that piece of wood,
        /// because a box in somebody else's forest is still somebody else's forest.
        /// </summary>
        public bool BuildLanding(string standId, out string note)
        {
            note = "";

            var stand = Forest.Of(standId);
            if (stand == null) { note = "forest.nostand"; return false; }

            if (!string.IsNullOrEmpty(stand.Right) && !IsUnlocked(stand.Right))
            {
                note = "forest.noright";
                return false;
            }

            if (Landings.Of(standId) != null) { note = "forest.hasland"; return false; }

            var def = _content != null ? _content.Upgrade(Production.Forestry.LandingUpgrade) : null;
            long price = def != null ? def.PriceCents : 6000L;

            if (!Wallet.TrySpend(new Money(price))) { note = "forest.poor"; return false; }

            Landings.Add(standId, _content);
            return true;
        }

        /// <summary>
        /// Puts a harvester on a collection point. From here the wood comes in by itself, and
        /// that is the end of the chain the whole milestone is about.
        /// </summary>
        public bool BuyHarvester(string standId, out string note)
        {
            note = "";

            var landing = Landings.Of(standId);
            if (landing == null) { note = "forest.noland"; return false; }
            if (landing.Harvester) { note = "forest.hasharv"; return false; }

            var def = _content != null ? _content.Upgrade(Production.Forestry.HarvesterUpgrade) : null;
            long price = def != null ? def.PriceCents : 28000L;

            if (!Wallet.TrySpend(new Money(price))) { note = "forest.poor"; return false; }

            landing.Harvester = true;
            return true;
        }

        /// <summary>Lays the wood out again, for a new seed.</summary>
        public void Reseed(int seed)
        {
            WorldSeed = seed;
            _forest = null;
            Trees.Clear();
        }

        // ---- the edge ----------------------------------------------------------------

        /// <summary>
        /// How sharp each kind of tool is, from zero to one. One entry per kind and not per
        /// piece: a workshop has one axe in use, and a number per piece would need a place in
        /// every stack and in every slot of the save.
        /// </summary>
        public readonly Dictionary<string, float> Edges = new Dictionary<string, float>();

        /// <summary>A new tool is sharp, so an unknown kind counts as one.</summary>
        public float Edge(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 1f;

            float edge;
            return Edges.TryGetValue(itemId, out edge) ? edge : 1f;
        }

        public void SetEdge(string itemId, float edge)
        {
            if (string.IsNullOrEmpty(itemId)) return;

            Edges[itemId] = edge < 0f ? 0f : (edge > 1f ? 1f : edge);
        }

        /// <summary>
        /// Takes the edge off. Hard wood takes more, and a tool that is already blunt cannot
        /// get blunter, which is what keeps the number from running away.
        /// </summary>
        public void Blunt(string itemId, float amount, float hardness = 1f)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0f) return;

            SetEdge(itemId, Edge(itemId) - amount * (hardness > 0f ? hardness : 1f));
        }

        /// <summary>Puts an edge back on. Returns what was really added.</summary>
        public float Sharpen(string itemId, float amount)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0f) return 0f;

            float before = Edge(itemId);
            SetEdge(itemId, before + amount);
            return Edge(itemId) - before;
        }

        /// <summary>
        /// The tool of this kind that is in use, blunted by the work. Called by whoever does
        /// the work, because only they know how much of it was done.
        /// </summary>
        public void Worked(string effect, ContentDatabase content, float amount, float hardness = 1f,
                           CrewMember who = null)
        {
            if (content == null || string.IsNullOrEmpty(effect)) return;

            var pack = (who ?? Crew.Me).Pack;

            foreach (var slot in pack.Items.Used())
            {
                var def = content.Item(slot.Key.ItemId);
                if (def == null || def.Tool != effect) continue;
                if (def.ToolInHand && pack.SelectedKey.ItemId != def.Id) continue;
                if (def.BluntPerUse <= 0f) continue;

                Blunt(def.Id, amount * def.BluntPerUse, hardness);
            }
        }

        /// <summary>Was this ever bought, whether it is a flag or a thing in a slot.</summary>
        public bool HasBought(string upgradeId) => IsUnlocked(upgradeId);
    }
}
