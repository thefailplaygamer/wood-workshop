using System.Collections.Generic;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Core
{
    /// <summary>
    /// One hired hand. Stands at a machine, walks to the box when the machine runs dry, carries
    /// what came out back, and costs wages whether the machine runs or not.
    ///
    /// While somebody is away fetching, the machine is on its own. That is the reason a machine
    /// fed by a belt is worth more than a machine fed by a person.
    /// </summary>
    public sealed class Apprentice
    {
        public string Id;

        /// <summary>Which kind out of the content data: wage, pace, mistakes.</summary>
        public string Kind;

        public string Name;

        /// <summary>The machine this one stands at, or minus one for nobody's machine.</summary>
        public int Post = -1;

        /// <summary>Pieces handled and pieces spoiled, which is how the next mistake is due.</summary>
        public int Handled;
        public int Spoiled;

        /// <summary>
        /// The part of a mistake that has built up and is not a whole piece yet. Kept as a sum
        /// and not worked out of the two counts above: how careful somebody works changes with
        /// the lamp over the machine, and a lamp must not spoil fifty pieces in arrears.
        /// </summary>
        public double Slip;

        /// <summary>Ticks since the last wage was paid.</summary>
        public long SinceWage;

        public bool Posted => Post >= 0;

        /// <summary>Where this one stands, in metres like everything else in the world.</summary>
        public float X;
        public float Z;

        /// <summary>Which floor they are on while they walk. The stairs are the only way over.</summary>
        public int Level;

        /// <summary>What it is doing right now.</summary>
        public Errand Doing = Errand.Standing;

        /// <summary>What it has in its arms, and how much of it.</summary>
        public ItemKey Load;
        public int Carried;

        /// <summary>The way it is walking, and how far along that way it is.</summary>
        public List<Walk.Step> Way;
        public int Leg;

        /// <summary>Whether it is near enough to its machine to be the hand on it.</summary>
        public bool AtPost;

        /// <summary>What a hired hand can be doing.</summary>
        public enum Errand
        {
            /// <summary>No post, or nothing to be done, or walled in.</summary>
            Standing = 0,

            /// <summary>On the way to the box.</summary>
            ToStore = 1,

            /// <summary>On the way to the machine.</summary>
            ToPost = 2,

            /// <summary>At the machine, where it belongs.</summary>
            Working = 3,

            /// <summary>On the way to the logs in the yard.</summary>
            ToPile = 4
        }
    }

    /// <summary>
    /// Everyone the workshop pays. Hiring, posting, walking, wages and mistakes, all of it here,
    /// because all of it decides numbers that end up in the save.
    /// </summary>
    public sealed class Workforce
    {
        /// <summary>How close counts as standing at a machine.</summary>
        public const float Reach = 1.1f;

        readonly List<Apprentice> _hands = new List<Apprentice>();

        public IReadOnlyList<Apprentice> All => _hands;
        public int Count => _hands.Count;

        /// <summary>Counts up, so every hand gets a name of its own.</summary>
        public int Hired;

        public Apprentice Find(string id)
        {
            for (int i = 0; i < _hands.Count; i++)
                if (_hands[i].Id == id) return _hands[i];

            return null;
        }

        /// <summary>Who stands at this machine, if anybody.</summary>
        public Apprentice At(int machine)
        {
            for (int i = 0; i < _hands.Count; i++)
                if (_hands[i].Post == machine) return _hands[i];

            return null;
        }

        public void Adopt(Apprentice hand)
        {
            if (hand != null) _hands.Add(hand);
        }

        public void Clear() => _hands.Clear();

        /// <summary>Takes somebody on, against the hiring fee. They start at the box.</summary>
        public Apprentice Hire(CrewDef def, CompanyState company)
        {
            if (def == null || company == null) return null;
            if (!company.Wallet.TrySpend(new Money(def.HirePriceCents))) return null;

            Hired++;

            var hand = new Apprentice
            {
                Id = "hand" + Hired,
                Kind = def.Id,
                Name = def.Display + " " + Hired,
                X = company.StoreX,
                Z = company.StoreZ
            };

            _hands.Add(hand);
            return hand;
        }

        /// <summary>
        /// Lets somebody go. No notice, no severance, this is a small workshop. What they were
        /// carrying goes into the box, because it belongs to the firm.
        /// </summary>
        public bool Fire(string id, CompanyState company = null)
        {
            var hand = Find(id);
            if (hand == null) return false;

            if (company != null && hand.Carried > 0)
                company.Store.Add(hand.Load, hand.Carried);

            _hands.Remove(hand);
            return true;
        }

        /// <summary>
        /// Puts somebody at a machine, and takes whoever stood there off it: two people at one
        /// machine would be two pairs of hands for one job. A post below zero is no post.
        /// </summary>
        public bool Post(string id, int machine, CompanyState company)
        {
            var hand = Find(id);
            if (hand == null) return false;

            if (machine >= 0)
            {
                if (company == null || machine >= company.Factory.Count) return false;

                var there = At(machine);
                if (there != null && there != hand) Release(there);
            }

            if (hand.Post != machine) Release(hand);

            hand.Post = machine < 0 ? -1 : machine;
            return true;
        }

        /// <summary>
        /// A machine is gone and everything behind it moved up by one. Whoever stood at it has
        /// no post any more, everybody else keeps theirs.
        /// </summary>
        public void Removed(int machine)
        {
            if (machine < 0) return;

            for (int i = 0; i < _hands.Count; i++)
            {
                if (_hands[i].Post == machine) Release(_hands[i]);
                else if (_hands[i].Post > machine) _hands[i].Post--;
            }
        }

        /// <summary>Takes somebody off whatever they were in the middle of.</summary>
        static void Release(Apprentice hand)
        {
            hand.Post = -1;
            hand.Way = null;
            hand.Leg = 0;
            hand.AtPost = false;
            hand.Doing = Apprentice.Errand.Standing;
        }

        /// <summary>
        /// One pass of hired work, in whole ticks like everything else, so the same run gives
        /// the same result.
        /// </summary>
        public void Step(CompanyState company, ContentDatabase content, int ticks)
        {
            if (company == null || content == null || ticks <= 0 || _hands.Count == 0) return;

            long hour = 3600L * SimClock.TicksPerSecond;

            for (int i = _hands.Count - 1; i >= 0; i--)
            {
                var hand = _hands[i];
                var def = content.Crew(hand.Kind);
                if (def == null) continue;

                hand.SinceWage += ticks;

                // Wages are due by the hour, and an hour of standing around costs the same as
                // an hour of work. That is what a wage is.
                bool gone = false;
                while (hand.SinceWage >= hour)
                {
                    hand.SinceWage -= hour;

                    long wage = (long)(def.WageCentsPerHour * company.Multiplier("wage", content));
                    if (company.Wallet.TrySpend(new Money(wage))) continue;

                    if (hand.Carried > 0) company.Store.Add(hand.Load, hand.Carried);

                    _hands.RemoveAt(i);
                    company.Unpaid++;
                    gone = true;
                    break;
                }

                if (gone) continue;

                if (!hand.Posted)
                {
                    hand.AtPost = false;
                    hand.Doing = Apprentice.Errand.Standing;
                    continue;
                }

                if (hand.Post >= company.Factory.Count)
                {
                    Release(hand);
                    continue;
                }

                Work(company, content, def, hand, ticks);
            }
        }

        /// <summary>
        /// One hand's tick: walk if walking, and when standing somewhere that matters, do the
        /// thing that place is for.
        /// </summary>
        static void Work(CompanyState company, ContentDatabase content, CrewDef def, Apprentice hand,
                         int ticks)
        {
            var machine = company.Factory.At(hand.Post);
            if (machine == null) return;

            float speed = def.WalkSpeed > 0f ? def.WalkSpeed : 1.3f;

            // The place at this machine: beside it, since the machine itself fills its cells.
            float standX, standZ;
            company.Floor.Spot(machine.Level, machine.X, machine.Z, out standX, out standZ);

            if (hand.Doing == Apprentice.Errand.ToStore || hand.Doing == Apprentice.Errand.ToPile ||
                hand.Doing == Apprentice.Errand.ToPost)
            {
                if (!Walked(hand, speed, ticks))
                {
                    // Whoever is still walking is not the hand on anything.
                    hand.AtPost = false;
                    return;
                }

                if (hand.Doing != Apprentice.Errand.ToPost)
                    AtStore(company, content, def, hand, machine, standX, standZ);
                else
                    hand.Doing = Apprentice.Errand.Working;
            }

            if (hand.Doing == Apprentice.Errand.Standing)
                Send(company, hand, standX, standZ, Apprentice.Errand.ToPost, machine.Level);

            // Standing at the machine is having arrived there, not being within some distance
            // of it: the way ends on the one spot that belongs to this machine.
            hand.AtPost = hand.Doing == Apprentice.Errand.Working;
            if (!hand.AtPost) return;

            machine.Helper = true;

            AtMachine(company, content, def, hand, machine, standX, standZ);
        }

        /// <summary>
        /// At the machine: put in what was fetched, pick up what came out, and decide whether
        /// there is a reason to walk to the box.
        /// </summary>
        static void AtMachine(CompanyState company, ContentDatabase content, CrewDef def,
                              Apprentice hand, Machine machine, float standX, float standZ)
        {
            // What was fetched goes in. What does not fit stays in the arms.
            if (hand.Carried > 0 && Factory.Wants(content, machine, hand.Load) > 0)
            {
                int left = Factory.Feed(content, machine, hand.Load, hand.Carried);
                hand.Carried = left;
                if (hand.Carried <= 0) hand.Load = default(ItemKey);
            }

            if (hand.Carried > 0)
            {
                // Something in the arms that this machine does not want, or cannot take while
                // another wood is waiting in it: back to the box with it.
                if (Factory.RoomIn(content, machine, hand.Load) <= 0 &&
                    machine.Stop != MachineStop.Runs)
                {
                    Send(company, hand, company.StoreX, company.StoreZ, Apprentice.Errand.ToStore);
                    return;
                }

                return;
            }

            // Standing here is the job, so the output is only carried off once it is worth a
            // trip, or once the machine has stopped for a full box.
            int room = Load(def);
            bool blocked = machine.Stop == MachineStop.OutputFull;

            if (blocked || machine.Output.TotalItems >= room / 2)
                foreach (var slot in machine.Output.Used())
                {
                    int take = slot.Count < room ? slot.Count : room;
                    if (take <= 0) break;
                    if (!machine.Output.Remove(slot.Key, take)) break;

                    hand.Load = slot.Key;
                    hand.Carried = take;
                    break;
                }

            if (hand.Carried > 0)
            {
                Send(company, hand, company.StoreX, company.StoreZ, Apprentice.Errand.ToStore);
                return;
            }

            Inventory where;
            if (Short(company, content, machine, out where) != null) Fetch(company, hand, where);
        }

        /// <summary>Off to the box, or out to the logs, whichever has what is missing.</summary>
        static void Fetch(CompanyState company, Apprentice hand, Inventory where)
        {
            if (ReferenceEquals(where, company.Pile))
                Send(company, hand, company.PileX, company.PileZ, Apprentice.Errand.ToPile);
            else
                Send(company, hand, company.StoreX, company.StoreZ, Apprentice.Errand.ToStore);
        }

        /// <summary>
        /// At the box or at the logs: put down what was carried, take one load of whatever the machine is
        /// short of, and walk back. Now and then a piece is spoiled on the way, and that is
        /// what a cheap hand is cheap for.
        /// </summary>
        static void AtStore(CompanyState company, ContentDatabase content, CrewDef def,
                            Apprentice hand, Machine machine, float standX, float standZ)
        {
            var here = hand.Doing == Apprentice.Errand.ToPile ? company.Pile : company.Store;

            if (hand.Carried > 0)
            {
                int left = here.Add(hand.Load, hand.Carried);
                hand.Carried = left;
                if (hand.Carried <= 0) hand.Load = default(ItemKey);
            }

            if (hand.Carried <= 0)
            {
                Inventory where;
                var want = Short(company, content, machine, out where);

                // What is missing lies in the other place. One more walk, then.
                if (want != null && !ReferenceEquals(where, here))
                {
                    Fetch(company, hand, where);
                    return;
                }

                if (want != null)
                {
                    var key = want.Value;
                    int room = Load(def);

                    int stock = here.CountOf(key);
                    int take = stock < room ? stock : room;

                    int space = Factory.RoomIn(content, machine, key);
                    if (take > space) take = space;

                    if (take > 0 && here.Remove(key, take))
                    {
                        // The guide line of the machine it goes to counts as well: a better fence
                        // is what keeps a piece from being ruined on the way in.
                        float care = company.Multiplier("mistake", content)
                                     * Production.Upgrades.Guided(content, machine);

                        // And the light over the machine. More goes wrong in a dark corner, and
                        // that is the whole reason to hang a lamp there.
                        if (machine.Dark) care *= content.Dark.Mistake;

                        int spoiled = Spoil(def, hand, take, care);
                        company.Accidents += spoiled;

                        hand.Load = key;
                        hand.Carried = take - spoiled;
                    }
                }
            }

            Send(company, hand, standX, standZ, Apprentice.Errand.ToPost, machine.Level);
        }

        /// <summary>How many pieces one of these carries at a time.</summary>
        static int Load(CrewDef def) => def.CarryPieces > 0 ? def.CarryPieces : 20;

        /// <summary>
        /// What this machine is short of and the firm has lying, in the size the machine stands
        /// at, and where it lies: in the box, or as a log in the yard.
        /// </summary>
        static ItemKey? Short(CompanyState company, ContentDatabase content, Machine machine,
                              out Inventory where)
        {
            where = company.Store;
            var kind = content.Machine(machine.KindId);
            if (kind == null) return null;

            for (int r = 0; r < kind.Recipes.Count; r++)
            {
                var recipe = content.Recipe(kind.Recipes[r]);
                if (recipe == null) continue;

                for (int i = 0; i < recipe.Input.Count; i++)
                {
                    var amount = recipe.Input[i];
                    string itemId = Factory.InSize(content, amount.Item, machine.SizeId);
                    int need = Factory.Takes(content, recipe, amount, machine.SizeId);

                    var key = Pick(company.Store, content, machine, itemId, amount, need);
                    if (key != null) return key;

                    if (itemId != company.Pile.Only) continue;

                    key = Pick(company.Pile, content, machine, itemId, amount, need);
                    if (key == null) continue;

                    where = company.Pile;
                    return key;
                }
            }

            return null;
        }

        /// <summary>
        /// Which stack this hand reaches for. Only a kind that is enough for a whole cycle,
        /// counting what lies in the machine already: twenty beech dowels in a bundling machine
        /// that wants fifty would block it for good. What is already in the machine goes first,
        /// then what the box holds most of, because a line fed one wood stays on one wood and
        /// the setup time is not paid twice an hour.
        ///
        /// Nothing at all when the machine already has a cycle waiting. Topping up a box that
        /// can still run would mean walking all day.
        /// </summary>
        static ItemKey? Pick(Inventory store, ContentDatabase content, Machine machine,
                              string itemId, ItemAmount amount, int need)
        {
            ItemKey? best = null;
            int bestIn = -1, bestHere = 0;

            for (int i = 0; i < store.SlotCount; i++)
            {
                var slot = store.Slot(i);
                if (slot.IsEmpty || slot.Key.ItemId != itemId) continue;

                // Scrap goes into the bundle only when somebody puts it there on purpose.
                if (amount.TakesAnyGrade ? slot.Key.Quality == Quality.Scrap
                                         : slot.Key.Quality != amount.Quality) continue;

                int inside = machine.Input.CountOf(slot.Key);
                if (inside >= need) return null;

                int here = store.CountOf(slot.Key);
                if (inside + here < need) continue;
                if (Factory.RoomIn(content, machine, slot.Key) <= 0) continue;
                if (inside < bestIn || (inside == bestIn && here <= bestHere)) continue;

                best = slot.Key;
                bestIn = inside;
                bestHere = here;
            }

            return best;
        }

        /// <summary>
        /// Walks a piece of the way. Returns true the moment the last step is reached, which is
        /// all the caller has to know.
        /// </summary>
        static bool Walked(Apprentice hand, float speed, int ticks)
        {
            if (hand.Way == null || hand.Leg >= hand.Way.Count)
            {
                hand.Way = null;
                hand.Leg = 0;
                return true;
            }

            float left = speed * ticks * (float)SimClock.SecondsPerTick;

            while (left > 0f && hand.Leg < hand.Way.Count)
            {
                var step = hand.Way[hand.Leg];

                float dx = step.X - hand.X;
                float dz = step.Z - hand.Z;
                float away = (float)System.Math.Sqrt(dx * dx + dz * dz);

                if (away <= left)
                {
                    hand.X = step.X;
                    hand.Z = step.Z;
                    hand.Level = step.Level;
                    hand.Leg++;
                    left -= away;
                    continue;
                }

                hand.X += dx / away * left;
                hand.Z += dz / away * left;
                break;
            }

            if (hand.Leg < hand.Way.Count) return false;

            hand.Way = null;
            hand.Leg = 0;
            return true;
        }

        /// <summary>
        /// Sends somebody somewhere, around the machines. No way at all means the spot is
        /// walled in, and then they stand still instead of walking through a machine.
        /// </summary>
        static void Send(CompanyState company, Apprentice hand, float x, float z,
                         Apprentice.Errand doing, int level = Simulation.Walk.Ground)
        {
            if (hand.Level == level && Apart(hand.X, hand.Z, x, z) < 0.05f)
            {
                hand.Way = null;
                hand.Leg = 0;
                hand.Doing = doing == Apprentice.Errand.ToPost
                             ? Apprentice.Errand.Working : doing;
                return;
            }

            var floor = company.Floor;
            var way = floor != null
                      ? floor.Find(hand.Level, hand.X, hand.Z, level, x, z) : null;

            if (way == null || way.Count == 0)
            {
                hand.Way = null;
                hand.Leg = 0;
                hand.Doing = Apprentice.Errand.Standing;
                return;
            }

            hand.Way = way;
            hand.Leg = 0;
            hand.Doing = doing;
        }

        static float Apart(float x, float z, float toX, float toZ)
        {
            float dx = toX - x;
            float dz = toZ - z;

            return (float)System.Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>
        /// How many pieces of this handful go wrong. Added up and never rolled, so the same run
        /// spoils the same pieces.
        /// </summary>
        static int Spoil(CrewDef def, Apprentice hand, int pieces, float care)
        {
            float mistake = def.Mistake * care;
            if (mistake <= 0f || pieces <= 0) return 0;

            hand.Handled += pieces;
            hand.Slip += pieces * (double)mistake;

            // A hair of room, or twelve pieces at a twelfth each come out as nothing.
            int due = (int)(hand.Slip + 1e-6);
            if (due <= 0) return 0;
            if (due > pieces) due = pieces;

            hand.Slip -= due;
            hand.Spoiled += due;
            return due;
        }
    }
}
