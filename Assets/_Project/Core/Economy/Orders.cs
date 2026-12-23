using System.Collections.Generic;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Simulation;

namespace WoodWorkshop.Core.Economy
{
    /// <summary>
    /// One order on the board. Written out and not a reference to a template, because an order
    /// has to stay what it was when it was offered, even after the content files change.
    /// </summary>
    public sealed class Order
    {
        public string Id;
        public string Item;
        public string WoodId;
        public Quality Grade;
        public int Count;

        /// <summary>What it pays in full, for all of it.</summary>
        public long PayCents;

        /// <summary>Reputation for delivering, and the same number lost for missing it.</summary>
        public int Reputation = 1;

        /// <summary>The tick it was put up, and the tick it is due.</summary>
        public long Offered;
        public long Due;

        /// <summary>Taken on. An offer nobody took simply goes away again.</summary>
        public bool Taken;

        public ItemKey Key => new ItemKey(Item, WoodId, Grade);

        /// <summary>
        /// Whether this piece will do. What is finer than asked for is taken as well: nobody
        /// ever sent a waxed dowel back because the order said sanded.
        /// </summary>
        public bool Accepts(ItemKey key) =>
            key.ItemId == Item && key.WoodId == WoodId &&
            (Grade == Quality.None ? key.Quality != Quality.Scrap : key.Quality >= Grade);

        public double HoursLeft(SimClock clock) =>
            clock == null ? 0.0 : (Due - clock.Tick) * SimClock.SecondsPerTick / 3600.0;

        public bool Late(SimClock clock) => clock != null && clock.Tick > Due;
    }

    /// <summary>
    /// The board by the door. Offers come up, you take one, you deliver out of the box, and a
    /// missed deadline costs the reputation that got you the better offers in the first place.
    ///
    /// Everything here is the host's. A guest sees the board in the picture it is sent.
    /// </summary>
    public sealed class OrderBoard
    {
        /// <summary>How many offers hang there at once.</summary>
        public const int Slots = 4;

        /// <summary>Ticks between two offers appearing, a quarter hour of game time.</summary>
        public const long Between = 15 * 60 * SimClock.TicksPerSecond;

        readonly List<Order> _orders = new List<Order>();

        public IReadOnlyList<Order> All => _orders;

        /// <summary>The tick the board last put something up.</summary>
        public long LastOffer;

        /// <summary>Counts up, so every order gets a name of its own.</summary>
        public int Written;

        public Order Find(string id)
        {
            for (int i = 0; i < _orders.Count; i++)
                if (_orders[i].Id == id) return _orders[i];

            return null;
        }

        public void Adopt(Order order)
        {
            if (order != null) _orders.Add(order);
        }

        public void Clear() => _orders.Clear();

        /// <summary>
        /// Puts up what fits and takes away what nobody took. An offer stands for as long as
        /// its deadline: whoever leaves it hanging has decided.
        /// </summary>
        public void Refresh(CompanyState company, ContentDatabase content)
        {
            if (company == null || content == null) return;

            long now = company.Clock.Tick;

            for (int i = _orders.Count - 1; i >= 0; i--)
            {
                var order = _orders[i];
                if (!order.Late(company.Clock)) continue;

                // A deadline that passed on a taken order costs reputation. An offer nobody
                // took costs nothing, it was never a promise.
                if (order.Taken) company.Reputation -= order.Reputation;

                _orders.RemoveAt(i);
            }

            if (now - LastOffer < Between && LastOffer > 0) return;

            int open = 0;
            for (int i = 0; i < _orders.Count; i++) if (!_orders[i].Taken) open++;

            if (open >= Slots) return;

            var put = Draw(company, content, now);
            if (put == null) return;

            _orders.Add(put);
            LastOffer = now;
        }

        /// <summary>
        /// Everything the firm could make today in one size, with its grade: the two benches
        /// and the hand lathe, and every machine it owns. Starts at the log and follows the
        /// recipes until nothing new turns up, so an order for cartons waits for the carton
        /// press and one for waxed dowels for the bath, without either of them being named.
        /// </summary>
        static HashSet<string> Makeable(CompanyState company, ContentDatabase content, string sizeId)
        {
            var known = new HashSet<string> { Named("log", Quality.None) };
            var recipes = new List<KeyValuePair<RecipeDef, string>>();

            // By hand only the one size the recipes name.
            foreach (var pair in content.Recipes)
                if (pair.Value.MinLevel == AutomationLevel.Hand && Plain(content, pair.Value, sizeId))
                    recipes.Add(new KeyValuePair<RecipeDef, string>(pair.Value, null));

            foreach (var machine in company.Factory.All)
            {
                var def = content.Machine(machine.KindId);
                if (def == null || !Production.Factory.Allows(content, def, sizeId)) continue;

                for (int r = 0; r < def.Recipes.Count; r++)
                {
                    var recipe = content.Recipe(def.Recipes[r]);
                    if (recipe != null && recipe.MinLevel <= def.Level)
                        recipes.Add(new KeyValuePair<RecipeDef, string>(recipe, sizeId));
                }
            }

            for (bool more = true; more;)
            {
                more = false;

                foreach (var pair in recipes)
                    if (Follow(content, pair.Key, pair.Value, known)) more = true;
            }

            return known;
        }

        /// <summary>Whether a hand recipe is about this size, or about nothing that has one.</summary>
        static bool Plain(ContentDatabase content, RecipeDef recipe, string sizeId)
        {
            if (string.IsNullOrEmpty(sizeId)) return true;

            for (int i = 0; i < recipe.Output.Count; i++)
            {
                var item = content.Item(recipe.Output[i].Item);
                if (item != null && !string.IsNullOrEmpty(item.Size) && item.Size != sizeId) return false;
            }

            return true;
        }

        static readonly Quality[] Grades =
            { Quality.None, Quality.Raw, Quality.Sanded, Quality.Fluted, Quality.Waxed };

        /// <summary>One recipe once. True when it turned out something that was not known yet.</summary>
        static bool Follow(ContentDatabase content, RecipeDef recipe, string sizeId, HashSet<string> known)
        {
            bool found = false;

            for (int g = 0; g < Grades.Length; g++)
            {
                bool all = true, open = false;

                for (int i = 0; i < recipe.Input.Count && all; i++)
                {
                    var amount = recipe.Input[i];
                    if (amount.TakesAnyGrade) open = true;

                    string id = Production.Factory.InSize(content, amount.Item, sizeId);
                    all = known.Contains(Named(id, amount.TakesAnyGrade ? Grades[g] : amount.Quality));
                }

                if (all)
                    for (int o = 0; o < recipe.Output.Count; o++)
                    {
                        var amount = recipe.Output[o];
                        string id = Production.Factory.InSize(content, amount.Item, sizeId);
                        if (known.Add(Named(id, amount.KeepsGrade ? Grades[g] : amount.Quality))) found = true;
                    }

                // Without a part that takes any grade there is only the one way through.
                if (!open) break;
            }

            return found;
        }

        static string Named(string itemId, Quality grade) => itemId + "/" + (int)grade;

        /// <summary>
        /// Writes one offer. The wood and the grade come out of what the firm can really make,
        /// so the board never asks for teak before the right to fell it.
        /// </summary>
        Order Draw(CompanyState company, ContentDatabase content, long now)
        {
            // What can be made in which size, asked once per offer and not per kind.
            var able = new List<HashSet<string>>();
            for (int i = 0; i < content.Sizes.Count; i++)
                able.Add(Makeable(company, content, content.Sizes[i].Id));

            var plain = Makeable(company, content, null);

            var kinds = new List<OrderDef>();
            foreach (var pair in content.OrderKinds)
            {
                var def = pair.Value;
                if (def.MinReputation > company.Reputation) continue;
                if (content.Item(def.Item) == null) continue;
                if (!plain.Contains(Named(def.Item, def.Quality)) &&
                    !(def.AnySize && Sized(content, def, able).Count > 0)) continue;

                kinds.Add(def);
            }

            if (kinds.Count == 0) return null;

            var woods = new List<string>();
            foreach (var wood in company.UnlockedWoods)
                if (content.Wood(wood) != null) woods.Add(wood);

            woods.Sort();
            if (woods.Count == 0) return null;

            // One number out of the tick decides everything about the offer, so the host and a
            // save made from it write the same board.
            long seed = now + Written * 7919L;
            var kind = kinds[(int)(Roll(seed, 1) % (uint)kinds.Count)];
            string woodId = woods[(int)(Roll(seed, 2) % (uint)woods.Count)];

            string itemId = kind.Item;

            if (kind.AnySize)
            {
                var sizes = Sized(content, kind, able);

                if (sizes.Count > 0)
                    itemId = Production.Factory.InSize(
                        content, kind.Item, sizes[(int)(Roll(seed, 4) % (uint)sizes.Count)]);
            }

            var item = content.Item(itemId);
            int count = kind.Count + (int)(Roll(seed, 3) % (uint)(kind.Spread + 1));

            var key = new ItemKey(itemId, item.HasWood ? woodId : null, kind.Quality);
            var worth = Pricing.ValueOf(key, content, count);

            Written++;

            return new Order
            {
                Id = "order" + Written,
                Item = itemId,
                WoodId = item.HasWood ? woodId : null,
                Grade = kind.Quality,
                Count = count,
                PayCents = (long)(worth.Cents * kind.PayFactor * company.Multiplier("order_pay", content)),
                Reputation = kind.Reputation,
                Offered = now,
                Due = now + (long)(kind.Hours * 3600.0 * SimClock.TicksPerSecond)
            };
        }

        /// <summary>The sizes this kind of order can be asked for in today.</summary>
        static List<string> Sized(ContentDatabase content, OrderDef kind, List<HashSet<string>> able)
        {
            var found = new List<string>();

            for (int i = 0; i < content.Sizes.Count; i++)
            {
                string id = Production.Factory.InSize(content, kind.Item, content.Sizes[i].Id);
                if (able[i].Contains(Named(id, kind.Quality))) found.Add(content.Sizes[i].Id);
            }

            return found;
        }

        /// <summary>
        /// Moves every date on the board along. While the game was closed nobody could deliver
        /// anything, so that time does not count against a deadline.
        /// </summary>
        public void Pause(long ticks)
        {
            if (ticks <= 0) return;

            for (int i = 0; i < _orders.Count; i++)
            {
                _orders[i].Offered += ticks;
                _orders[i].Due += ticks;
            }

            if (LastOffer > 0) LastOffer += ticks;
        }

        /// <summary>
        /// A number out of a number. Nothing here may ask the machine for a random value: the
        /// host and the save have to end up with the same board.
        /// </summary>
        static uint Roll(long seed, int round)
        {
            ulong x = (ulong)seed * 6364136223846793005UL + (ulong)round * 1442695040888963407UL;
            x ^= x >> 33;
            x *= 0xff51afd7ed558ccdUL;
            x ^= x >> 33;

            return (uint)(x & 0x7fffffff);
        }

        /// <summary>Takes an offer on. From here on the deadline means something.</summary>
        public bool Take(string id, SimClock clock)
        {
            var order = Find(id);
            if (order == null || order.Taken || order.Late(clock)) return false;

            order.Taken = true;
            return true;
        }

        /// <summary>Whether the box holds what this order asks for, all of it.</summary>
        public static bool Ready(Order order, CompanyState company) =>
            order != null && company != null && Stock(order, company) >= order.Count;

        /// <summary>How much lies in the box that would do for this order.</summary>
        public static int Stock(Order order, CompanyState company)
        {
            int sum = 0;

            for (int i = 0; i < company.Store.SlotCount; i++)
            {
                var slot = company.Store.Slot(i);
                if (!slot.IsEmpty && order.Accepts(slot.Key)) sum += slot.Count;
            }

            return sum;
        }

        /// <summary>Out of the box, the plainest first: the fine ones are worth keeping.</summary>
        static void Fetch(Order order, CompanyState company)
        {
            int left = order.Count;

            for (int g = (int)order.Grade; g <= (int)Quality.Waxed && left > 0; g++)
            {
                var key = new ItemKey(order.Item, order.WoodId, (Quality)g);
                if (!order.Accepts(key)) continue;

                int have = company.Store.CountOf(key);
                int take = have < left ? have : left;

                if (take > 0 && company.Store.Remove(key, take)) left -= take;
            }
        }

        /// <summary>
        /// Hands the order over: out of the box, money and reputation in. All of it at once,
        /// because half an order is not a delivery.
        /// </summary>
        public bool Hand(string id, CompanyState company, ContentDatabase content = null)
        {
            var order = Find(id);
            if (order == null || !order.Taken || company == null) return false;
            if (order.Late(company.Clock) || !Ready(order, company)) return false;

            Fetch(order, company);

            company.Wallet.Earn(new Money(order.PayCents));
            company.Reputation += order.Reputation;

            company.OrdersDone++;

            // An order does not press on the market. Somebody wanted exactly this, and that is
            // why it pays more than the counter does.
            if (content != null) company.DowelsSold += (long)content.DowelsIn(order.Item) * order.Count;

            _orders.Remove(order);
            return true;
        }
    }
}
