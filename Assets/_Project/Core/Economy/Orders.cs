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
        /// The sizes the firm could turn today, which is what the best machine in the hall
        /// allows. Nobody is asked for twenty millimetres while the only lathe is a hand lathe.
        /// </summary>
        static List<string> Turnable(CompanyState company, ContentDatabase content)
        {
            var best = AutomationLevel.Hand;

            foreach (var machine in company.Factory.All)
            {
                var def = content.Machine(machine.KindId);
                if (def != null && def.Level > best) best = def.Level;
            }

            var found = new List<string>();

            for (int i = 0; i < content.Sizes.Count; i++)
                if (content.Sizes[i].MinLevel <= best) found.Add(content.Sizes[i].Id);

            return found;
        }

        /// <summary>
        /// Writes one offer. The wood and the grade come out of what the firm can really make,
        /// so the board never asks for teak before the right to fell it.
        /// </summary>
        Order Draw(CompanyState company, ContentDatabase content, long now)
        {
            var kinds = new List<OrderDef>();
            foreach (var pair in content.OrderKinds)
            {
                var def = pair.Value;
                if (def.MinReputation > company.Reputation) continue;
                if (content.Item(def.Item) == null) continue;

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
                var sizes = Turnable(company, content);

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
            order != null && company != null && company.Store.Has(order.Key, order.Count);

        /// <summary>
        /// Hands the order over: out of the box, money and reputation in. All of it at once,
        /// because half an order is not a delivery.
        /// </summary>
        public bool Hand(string id, CompanyState company, ContentDatabase content = null)
        {
            var order = Find(id);
            if (order == null || !order.Taken || company == null) return false;
            if (order.Late(company.Clock) || !Ready(order, company)) return false;
            if (!company.Store.Remove(order.Key, order.Count)) return false;

            company.Wallet.Earn(new Money(order.PayCents));
            company.Reputation += order.Reputation;

            if (content != null && content.IsFamily(order.Item, "dowel"))
                company.DowelsSold += order.Count;

            _orders.Remove(order);
            return true;
        }
    }
}
