using System.Collections.Generic;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;

namespace WoodWorkshop.Net
{
    /// <summary>
    /// The shared workshop in bytes: money, store, stand and every crew member's pack. The host
    /// writes it, a guest reads it over its own copy. A guest never changes any of this itself,
    /// which is why a wrong guest cannot steal anything.
    /// </summary>
    public static class WorldState
    {
        public static void Write(CompanyState company, NetWriter writer)
        {
            writer.Long(company.Wallet.Balance.Cents);
            writer.Long(company.Clock.Tick);
            writer.Long(company.DowelsMade);
            writer.Long(company.HandMade);
            writer.Long(company.DowelsSold);
            writer.Long(company.TreesFelled);

            writer.Byte((byte)company.UnlockedUpgrades.Count);
            foreach (var id in company.UnlockedUpgrades) writer.Text(id);

            WriteInventory(company.Store, writer);
            WriteInventory(company.Stand, writer);

            WriteMachines(company, writer);
            WriteBelts(company, writer);
            WriteEdges(company, writer);
            WriteOrders(company, writer);
            WriteHands(company, writer);
            WriteMarket(company, writer);
            WriteInventory(company.Ramp, writer);
            writer.Int(company.Shipped);
            writer.Long(company.ShippedCents);

            WriteMarks(company, writer);
            WriteForest(company, writer);
            WriteYard(company, writer);
            WriteAwards(company, writer);

            var crew = company.Crew.Members;
            writer.Byte((byte)crew.Count);
            for (int i = 0; i < crew.Count; i++)
            {
                var member = crew[i];
                writer.Text(member.Key);
                writer.Text(member.Name);
                writer.Text(member.Appearance ?? "");
                writer.Short((short)member.Seat);
                writer.Byte((byte)(member.Helpers < 255 ? member.Helpers : 255));
                writer.Byte((byte)member.Pack.Selected);
                writer.Float(member.Pack.BaseLimit);
                WriteInventory(member.Pack.Items, writer);
            }
        }

        public static void Read(CompanyState company, NetReader reader)
        {
            company.Wallet.SetBalance(new Money(reader.Long()));
            company.Clock.ResetTo(reader.Long());
            company.DowelsMade = reader.Long();
            company.HandMade = reader.Long();
            company.DowelsSold = reader.Long();
            company.TreesFelled = reader.Long();

            int upgrades = reader.Byte();
            company.UnlockedUpgrades.Clear();
            for (int i = 0; i < upgrades; i++)
            {
                string id = reader.Text();
                if (!string.IsNullOrEmpty(id)) company.UnlockedUpgrades.Add(id);
            }

            company.Fitting();

            ReadInventory(company.Store, reader);
            ReadInventory(company.Stand, reader);

            ReadMachines(company, reader);
            ReadBelts(company, reader);
            ReadEdges(company, reader);
            ReadOrders(company, reader);
            ReadHands(company, reader);
            ReadMarket(company, reader);
            ReadInventory(company.Ramp, reader);
            company.Shipped = reader.Int();
            company.ShippedCents = reader.Long();

            ReadMarks(company, reader);
            ReadForest(company, reader);
            ReadYard(company, reader);
            ReadAwards(company, reader);

            int count = reader.Byte();
            var members = new List<CrewMember>();
            for (int i = 0; i < count; i++)
            {
                string key = reader.Text();
                string name = reader.Text();
                string appearance = reader.Text();
                int seat = reader.Short();
                int helpers = reader.Byte();
                int selected = reader.Byte();
                float limit = reader.Float();

                var member = company.Crew.Find(key) ?? company.Crew.Make(key, name);
                member.Name = name;
                member.Appearance = appearance;
                member.Seat = seat;
                member.Helpers = helpers;
                member.Pack.BaseLimit = limit;
                ReadInventory(member.Pack.Items, reader);
                member.Pack.Selected = selected;
                members.Add(member);
            }

            company.Crew.Take(members);
        }

        /// <summary>
        /// The machines, so a guest sees the same hall. Everything a guest needs is here: where
        /// it stands, what is in it, how far the cycle got and why it is standing still. A
        /// guest never steps the factory itself, which is why the host's numbers are enough.
        /// </summary>
        /// <summary>
        /// The signs in the room. They are small and few, so they go out whole every time
        /// instead of being tracked one by one.
        /// </summary>
        static void WriteMarks(CompanyState company, NetWriter writer)
        {
            var marks = company.Marks.All;
            int count = marks.Count < 255 ? marks.Count : 255;

            writer.Byte((byte)count);

            for (int i = 0; i < count; i++)
            {
                var mark = marks[i];

                writer.Text(mark.Kind);
                writer.Text(mark.By);
                writer.Short((short)(mark.X * 100f));
                writer.Short((short)(mark.Y * 100f));
                writer.Short((short)(mark.Z * 100f));
                writer.Byte((byte)mark.Level);
                writer.Long(mark.Until);
            }
        }

        static void ReadMarks(CompanyState company, NetReader reader)
        {
            int count = reader.Byte();
            company.Marks.Clear();

            for (int i = 0; i < count; i++)
            {
                string kind = reader.Text();
                string by = reader.Text();
                float x = reader.Short() / 100f;
                float y = reader.Short() / 100f;
                float z = reader.Short() / 100f;
                int level = reader.Byte();
                long until = reader.Long();

                company.Marks.Adopt(kind, by, x, y, z, level, until);
            }
        }

        static void WriteMachines(CompanyState company, NetWriter writer)
        {
            var factory = company.Factory;
            int count = factory.Count < 255 ? factory.Count : 255;

            writer.Byte((byte)count);
            writer.Float(factory.PowerSupply);
            writer.Float(factory.PowerUse);

            for (int i = 0; i < count; i++)
            {
                var machine = factory.At(i);

                writer.Text(machine.KindId);
                writer.Short((short)(machine.X * 100f));
                writer.Short((short)(machine.Z * 100f));
                writer.Byte((byte)machine.Level);
                writer.Byte((byte)(Factory.Quarter(machine.Yaw) / 90f));
                writer.Byte((byte)machine.Stop);
                writer.Text(machine.RecipeId);
                writer.Text(machine.WoodId);
                writer.Text(machine.SizeId);
                writer.Text(machine.SetSize);
                writer.Byte((byte)machine.Grade);
                writer.Long(machine.Setup);
                writer.Long(machine.Progress);
                writer.Long(machine.Needed);
                writer.Long(machine.TicksRun);

                WriteInventory(machine.Input, writer);
                WriteInventory(machine.Output, writer);
            }
        }

        static void ReadMachines(CompanyState company, NetReader reader)
        {
            var factory = company.Factory;
            var content = company.Content;

            int count = reader.Byte();
            factory.PowerSupply = reader.Float();
            factory.SetUse(reader.Float());

            for (int i = 0; i < count; i++)
            {
                string kind = reader.Text();
                float x = reader.Short() / 100f;
                float z = reader.Short() / 100f;
                int level = reader.Byte();
                float yaw = reader.Byte() * 90f;
                var stop = (MachineStop)reader.Byte();
                string recipe = reader.Text();
                string wood = reader.Text();
                string sizeId = reader.Text();
                string setSize = reader.Text();
                var grade = (Quality)reader.Byte();
                long setup = reader.Long();
                long progress = reader.Long();
                long needed = reader.Long();
                long run = reader.Long();

                // The same machine keeps its row, so the body in the hall stays the same body.
                var machine = i < factory.Count ? factory.At(i) : null;

                if (machine == null || machine.KindId != kind)
                {
                    var def = content != null ? content.Machine(kind) : null;

                    machine = new Machine
                    {
                        KindId = kind,
                        Input = new Inventory(def != null ? def.InputSlots : 2, content),
                        Output = new Inventory(def != null ? def.OutputSlots : 2, content)
                    };

                    if (i < factory.Count) factory.Replace(i, machine);
                    else factory.Adopt(machine);
                }

                machine.X = x;
                machine.Z = z;
                machine.Level = level;
                machine.Yaw = yaw;
                machine.Stop = stop;
                machine.RecipeId = recipe;
                machine.WoodId = wood;
                machine.SizeId = sizeId;
                machine.SetSize = setSize;
                machine.Grade = grade;
                machine.Setup = setup;
                machine.Progress = progress;
                machine.Needed = needed;
                machine.TicksRun = run;

                ReadInventory(machine.Input, reader);
                ReadInventory(machine.Output, reader);
            }

            factory.Trim(count);
        }

        /// <summary>
        /// Transport. A section is cheap to send: where it lies, how high, and the parcels on
        /// it with their slot. A guest never steps it, so the host's picture is the truth.
        /// </summary>
        static void WriteBelts(CompanyState company, NetWriter writer)
        {
            var belts = company.Conveyors;
            int count = belts.Count < 255 ? belts.Count : 255;

            writer.Byte((byte)count);

            for (int i = 0; i < count; i++)
            {
                var belt = belts.At(i);

                writer.Text(belt.KindId);
                writer.Short((short)(belt.X * 100f));
                writer.Short((short)(belt.Z * 100f));
                writer.Byte((byte)belt.Level);
                writer.Byte((byte)(Factory.Quarter(belt.Yaw) / 90f));
                writer.Short((short)(belt.Height * 100f));
                writer.Byte((byte)belt.Stop);
                writer.Text(belt.Wanted ?? "");
                writer.Byte((byte)(belt.Tap ? 1 : 0));

                int load = belt.Load.Count < 255 ? belt.Load.Count : 255;
                writer.Byte((byte)load);

                for (int r = 0; r < load; r++)
                {
                    var ride = belt.Load[r];

                    writer.Text(ride.Key.ItemId);
                    writer.Text(ride.Key.WoodId);
                    writer.Byte((byte)ride.Key.Quality);
                    writer.Short((short)ride.Count);
                    writer.Byte((byte)ride.Slot);
                }
            }
        }

        static void ReadBelts(CompanyState company, NetReader reader)
        {
            var belts = company.Conveyors;
            int count = reader.Byte();

            for (int i = 0; i < count; i++)
            {
                string kind = reader.Text();
                float x = reader.Short() / 100f;
                float z = reader.Short() / 100f;
                int level = reader.Byte();
                float yaw = reader.Byte() * 90f;
                float height = reader.Short() / 100f;
                var stop = (BeltStop)reader.Byte();
                string wanted = reader.Text();
                bool tap = reader.Byte() != 0;

                var belt = i < belts.Count ? belts.At(i) : null;

                if (belt == null || belt.KindId != kind)
                {
                    belt = new Belt { KindId = kind };

                    if (i < belts.Count) belts.Replace(i, belt);
                    else belts.Adopt(belt);
                }

                belt.X = x;
                belt.Z = z;
                belt.Level = level;
                belt.Yaw = yaw;
                belt.Height = height;
                belt.Stop = stop;
                belt.Wanted = wanted;
                belt.Tap = tap;

                int load = reader.Byte();
                belt.Load.Clear();

                for (int r = 0; r < load; r++)
                {
                    string item = reader.Text();
                    string wood = reader.Text();
                    var quality = (Quality)reader.Byte();
                    int pieces = reader.Short();
                    int slot = reader.Byte();

                    if (string.IsNullOrEmpty(item)) continue;

                    belt.Load.Add(new Ride
                    {
                        Key = new ItemKey(item, wood, quality),
                        Count = pieces,
                        Slot = slot
                    });
                }
            }

            belts.Trim(count);
        }

        /// <summary>
        /// What the trade has had enough of. The prices themselves come out of the clock, which
        /// both sides have, so only the piles have to travel.
        /// </summary>
        /// <summary>
        /// The wood: the seed it was laid out from, and every collection point in it. Without
        /// the seed a guest would stand in a different forest, and a landing would be a box in
        /// a field.
        /// </summary>
        /// <summary>
        /// What the firm has put up in the works: the roofs out in the yard and the lamps. A
        /// guest needs both, or a machine under a roof looks to them like one standing in the
        /// rain and a lit corner like a dark one.
        /// </summary>
        static void WriteYard(CompanyState company, NetWriter writer)
        {
            var roofs = company.Roofs;
            int count = roofs.Count < 200 ? roofs.Count : 200;

            writer.Byte((byte)count);
            for (int i = 0; i < count; i++)
            {
                var roof = roofs.At(i);

                writer.Text(roof.KindId);
                writer.Float(roof.X);
                writer.Float(roof.Z);
                writer.Float(roof.Yaw);
            }

            var lamps = company.Lights;
            int lit = lamps.Count < 200 ? lamps.Count : 200;

            writer.Byte((byte)lit);
            for (int i = 0; i < lit; i++)
            {
                var lamp = lamps.At(i);

                writer.Text(lamp.KindId);
                writer.Float(lamp.X);
                writer.Float(lamp.Z);
            }
        }

        /// <summary>
        /// The same, read over the guest's own copy. Only when something really differs is the
        /// list taken apart: every roof that is read again would otherwise be built again in
        /// the world, and that happens with every packet.
        /// </summary>
        static void ReadYard(CompanyState company, NetReader reader)
        {
            int count = reader.Byte();
            var roofs = new List<Canopy>();

            for (int i = 0; i < count; i++)
            {
                string kind = reader.Text();
                float x = reader.Float();
                float z = reader.Float();
                float yaw = reader.Float();

                if (company.Content != null && company.Content.Canopy(kind) == null) continue;

                roofs.Add(new Canopy { KindId = kind, X = x, Z = z, Yaw = yaw });
            }

            if (Differs(company.Roofs, roofs))
            {
                company.Roofs.Clear();
                for (int i = 0; i < roofs.Count; i++) company.Roofs.Adopt(roofs[i]);
            }

            int lit = reader.Byte();
            var lamps = new List<Lamp>();

            for (int i = 0; i < lit; i++)
            {
                string kind = reader.Text();
                float x = reader.Float();
                float z = reader.Float();

                if (company.Content != null && company.Content.Lamp(kind) == null) continue;

                lamps.Add(new Lamp { KindId = kind, X = x, Z = z });
            }

            if (Differs(company.Lights, lamps))
            {
                company.Lights.Clear();
                for (int i = 0; i < lamps.Count; i++) company.Lights.Adopt(lamps[i]);
            }
        }

        static bool Differs(Canopies have, List<Canopy> got)
        {
            if (have.Count != got.Count) return true;

            for (int i = 0; i < got.Count; i++)
            {
                var mine = have.At(i);

                if (mine.KindId != got[i].KindId) return true;
                if (Apart(mine.X, got[i].X) || Apart(mine.Z, got[i].Z)) return true;
                if (Apart(mine.Yaw, got[i].Yaw)) return true;
            }

            return false;
        }

        static bool Differs(Lamps have, List<Lamp> got)
        {
            if (have.Count != got.Count) return true;

            for (int i = 0; i < got.Count; i++)
            {
                var mine = have.At(i);

                if (mine.KindId != got[i].KindId) return true;
                if (Apart(mine.X, got[i].X) || Apart(mine.Z, got[i].Z)) return true;
            }

            return false;
        }

        static bool Apart(float a, float b) => System.Math.Abs(a - b) > 0.01f;

        /// <summary>
        /// What the workshop has achieved. It belongs to the firm, so everybody in it sees the
        /// same list, and whoever is in the room when one falls reads the same line.
        /// </summary>
        static void WriteAwards(CompanyState company, NetWriter writer)
        {
            var awards = company.Awards;
            int count = awards.Count < 255 ? awards.Count : 255;

            writer.Byte((byte)count);

            int at = 0;
            foreach (var got in awards.All)
            {
                if (at >= count) break;
                at++;

                writer.Text(got.Key);
                writer.Long(got.Value);
            }
        }

        static void ReadAwards(CompanyState company, NetReader reader)
        {
            int count = reader.Byte();

            var ids = new List<string>();
            var ticks = new List<long>();

            for (int i = 0; i < count; i++)
            {
                ids.Add(reader.Text());
                ticks.Add(reader.Long());
            }

            // Awards are never lost, so a shorter list than our own can only come from the
            // console. Then the guest starts over with it as well.
            if (company.Awards.Count > ids.Count) company.Awards.Clear();

            for (int i = 0; i < ids.Count; i++)
                company.Awards.Arrive(ids[i], ticks[i], company.Clock.Tick);
        }

        static void WriteForest(CompanyState company, NetWriter writer)
        {
            writer.Int(company.WorldSeed);

            int count = company.Landings.Count < 60 ? company.Landings.Count : 60;
            writer.Byte((byte)count);

            for (int i = 0; i < count; i++)
            {
                var landing = company.Landings.At(i);

                writer.Text(landing.StandId);
                writer.Byte((byte)(landing.Harvester ? 1 : 0));
                writer.Int(landing.Ticks);

                WriteInventory(landing.Store, writer);
            }
        }

        static void ReadForest(CompanyState company, NetReader reader)
        {
            int seed = reader.Int();
            if (seed != company.WorldSeed) company.Reseed(seed);

            int count = reader.Byte();

            for (int i = 0; i < count; i++)
            {
                string standId = reader.Text();
                bool harvester = reader.Byte() != 0;
                int ticks = reader.Int();

                var landing = company.Landings.Add(standId, company.Content);
                landing.Harvester = harvester;
                landing.Ticks = ticks;

                ReadInventory(landing.Store, reader);
            }
        }

        static void WriteMarket(CompanyState company, NetWriter writer)
        {
            writer.Long(company.Market.Round);

            var piles = company.Market.Sold;
            int count = piles.Count < 120 ? piles.Count : 120;
            writer.Byte((byte)count);

            int written = 0;
            foreach (var pair in piles)
            {
                if (written >= count) break;

                writer.Text(pair.Key);
                writer.Int(pair.Value);
                written++;
            }
        }

        static void ReadMarket(CompanyState company, NetReader reader)
        {
            company.Market.Clear();
            company.Market.Round = reader.Long();

            int count = reader.Byte();

            for (int i = 0; i < count; i++)
            {
                string id = reader.Text();
                company.Market.Adopt(id, reader.Int());
            }
        }

        /// <summary>
        /// Who the workshop pays, and where they stand. A guest puts hands at machines too, so
        /// a guest needs the same list in the same order.
        /// </summary>
        static void WriteHands(CompanyState company, NetWriter writer)
        {
            var hands = company.Hands.All;
            int count = hands.Count < 60 ? hands.Count : 60;

            writer.Byte((byte)count);
            writer.Short((short)company.Hands.Hired);

            for (int i = 0; i < count; i++)
            {
                var hand = hands[i];

                writer.Text(hand.Id);
                writer.Text(hand.Kind);
                writer.Text(hand.Name);
                writer.Short((short)hand.Post);
                writer.Short((short)(hand.Spoiled < short.MaxValue ? hand.Spoiled : short.MaxValue));
                writer.Short((short)(hand.X * 100f));
                writer.Short((short)(hand.Z * 100f));
                writer.Byte((byte)hand.Level);
                writer.Byte((byte)hand.Doing);
            }
        }

        static void ReadHands(CompanyState company, NetReader reader)
        {
            int count = reader.Byte();
            company.Hands.Clear();
            company.Hands.Hired = reader.Short();

            for (int i = 0; i < count; i++)
            {
                var hand = new Apprentice
                {
                    Id = reader.Text(),
                    Kind = reader.Text(),
                    Name = reader.Text(),
                    Post = reader.Short(),
                    Spoiled = reader.Short()
                };

                hand.X = reader.Short() / 100f;
                hand.Z = reader.Short() / 100f;
                hand.Level = reader.Byte();
                hand.Doing = (Apprentice.Errand)reader.Byte();

                company.Hands.Adopt(hand);
            }
        }

        /// <summary>
        /// The board by the door, as the host has it. A guest may take an order on and hand one
        /// over, so a guest has to see the same deadlines.
        /// </summary>
        static void WriteOrders(CompanyState company, NetWriter writer)
        {
            writer.Short((short)company.Reputation);

            var orders = company.Orders.All;
            int count = orders.Count < 40 ? orders.Count : 40;
            writer.Byte((byte)count);

            for (int i = 0; i < count; i++)
            {
                var order = orders[i];

                writer.Text(order.Id);
                writer.Text(order.Item);
                writer.Text(order.WoodId);
                writer.Byte((byte)order.Grade);
                writer.Short((short)order.Count);
                writer.Long(order.PayCents);
                writer.Byte((byte)order.Reputation);
                writer.Long(order.Due);
                writer.Byte(order.Taken ? (byte)1 : (byte)0);
            }
        }

        static void ReadOrders(CompanyState company, NetReader reader)
        {
            company.Reputation = reader.Short();

            int count = reader.Byte();
            company.Orders.Clear();

            for (int i = 0; i < count; i++)
            {
                var order = new Order
                {
                    Id = reader.Text(),
                    Item = reader.Text(),
                    WoodId = reader.Text(),
                    Grade = (Quality)reader.Byte(),
                    Count = reader.Short(),
                    PayCents = reader.Long(),
                    Reputation = reader.Byte(),
                    Due = reader.Long()
                };

                order.Taken = reader.Byte() != 0;
                company.Orders.Adopt(order);
            }
        }

        /// <summary>
        /// How sharp the tools are. A guest needs it for the prompt at the grindstone, and
        /// the number itself belongs to the host like everything else about the workshop.
        /// </summary>
        static void WriteEdges(CompanyState company, NetWriter writer)
        {
            int count = company.Edges.Count < 255 ? company.Edges.Count : 255;
            writer.Byte((byte)count);

            int written = 0;
            foreach (var pair in company.Edges)
            {
                if (written >= count) break;

                writer.Text(pair.Key);
                writer.Byte((byte)(pair.Value * 200f));
                written++;
            }
        }

        static void ReadEdges(CompanyState company, NetReader reader)
        {
            int count = reader.Byte();

            for (int i = 0; i < count; i++)
            {
                string item = reader.Text();
                float edge = reader.Byte() / 200f;

                company.SetEdge(item, edge);
            }
        }

        static void WriteInventory(Inventory inventory, NetWriter writer)
        {
            writer.Byte((byte)inventory.SlotCount);
            for (int i = 0; i < inventory.SlotCount; i++)
            {
                var slot = inventory.Slot(i);
                if (slot.IsEmpty)
                {
                    writer.Text(null);
                    continue;
                }

                writer.Text(slot.Key.ItemId);
                writer.Text(slot.Key.WoodId);
                writer.Byte((byte)slot.Key.Quality);
                writer.Short((short)slot.Count);
            }
        }

        static void ReadInventory(Inventory inventory, NetReader reader)
        {
            int slots = reader.Byte();
            inventory.Clear();

            for (int i = 0; i < slots; i++)
            {
                string item = reader.Text();
                if (string.IsNullOrEmpty(item)) continue;

                string wood = reader.Text();
                var quality = (Quality)reader.Byte();
                int count = reader.Short();
                if (i < inventory.SlotCount)
                    inventory.AddAt(i, new ItemKey(item, wood, quality), count);
            }
        }
    }
}
