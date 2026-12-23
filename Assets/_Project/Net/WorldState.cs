using System.Collections.Generic;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Core.World;

namespace WoodWorkshop.Net
{
    /// <summary>
    /// The shared workshop in bytes: money, store, stand and every crew member's pack. The host
    /// writes it, a guest reads it over its own copy. A guest never changes any of this itself,
    /// which is why a wrong guest cannot steal anything.
    /// </summary>
    public static class WorldState
    {
        /// <summary>
        /// The workshop in pieces. A piece travels only when something in it changed, so a till
        /// that rings does not send three hundred belts along with it.
        /// </summary>
        public enum Part : byte
        {
            Numbers, Upgrades, Store, Stand, Pile, Machines, Belts, Edges, Orders, Hands, Market,
            Ramp, Marks, Forest, Yard, Awards, Ground, Trays, Trees, Crew
        }

        public const int Parts = 20;

        const byte End = 255;

        /// <summary>Whether a piece is among those that came in.</summary>
        public static bool Has(int came, Part part) => (came & (1 << (int)part)) != 0;

        /// <summary>Everything, for somebody who comes in.</summary>
        public static void Write(CompanyState company, NetWriter writer)
        {
            var piece = new NetWriter(4096);

            for (int i = 0; i < Parts; i++)
            {
                piece.Reset();
                WritePart(company, (Part)i, piece);
                writer.Byte((byte)i);
                writer.Bytes(piece);
            }

            writer.Byte(End);
        }

        /// <summary>Takes in whatever pieces came and says which those were.</summary>
        public static int Read(CompanyState company, NetReader reader)
        {
            int came = 0;

            while (!reader.AtEnd)
            {
                int part = reader.Byte();
                if (part == End) break;

                var piece = reader.Bytes();
                if (part >= Parts) continue;

                ReadPart(company, (Part)part, new NetReader(piece));
                came |= 1 << part;
            }

            return came;
        }

        internal static void WritePart(CompanyState company, Part part, NetWriter writer)
        {
            switch (part)
            {
                case Part.Numbers: WriteNumbers(company, writer); break;
                case Part.Upgrades: WriteUpgrades(company, writer); break;
                case Part.Store: WriteInventory(company.Store, writer); break;
                case Part.Stand: WriteInventory(company.Stand, writer); break;
                case Part.Pile: WriteInventory(company.Pile, writer); break;
                case Part.Machines: WriteMachines(company, writer); break;
                case Part.Belts: WriteBelts(company, writer); break;
                case Part.Edges: WriteEdges(company, writer); break;
                case Part.Orders: WriteOrders(company, writer); break;
                case Part.Hands: WriteHands(company, writer); break;
                case Part.Market: WriteMarket(company, writer); break;
                case Part.Ramp:
                    WriteInventory(company.Ramp, writer);
                    writer.Int(company.Shipped);
                    writer.Long(company.ShippedCents);
                    break;
                case Part.Marks: WriteMarks(company, writer); break;
                case Part.Forest: WriteForest(company, writer); break;
                case Part.Yard: WriteYard(company, writer); break;
                case Part.Awards: WriteAwards(company, writer); break;
                case Part.Ground: WriteGround(company, writer); break;
                case Part.Trays: WriteTrays(company, writer); break;
                case Part.Trees: WriteTrees(company, writer); break;
                case Part.Crew: WriteCrew(company, writer); break;
            }
        }

        static void ReadPart(CompanyState company, Part part, NetReader reader)
        {
            switch (part)
            {
                case Part.Numbers: ReadNumbers(company, reader); break;
                case Part.Upgrades: ReadUpgrades(company, reader); break;
                case Part.Store: ReadInventory(company.Store, reader); break;
                case Part.Stand: ReadInventory(company.Stand, reader); break;
                case Part.Pile: ReadInventory(company.Pile, reader); break;
                case Part.Machines: ReadMachines(company, reader); break;
                case Part.Belts: ReadBelts(company, reader); break;
                case Part.Edges: ReadEdges(company, reader); break;
                case Part.Orders: ReadOrders(company, reader); break;
                case Part.Hands: ReadHands(company, reader); break;
                case Part.Market: ReadMarket(company, reader); break;
                case Part.Ramp:
                    ReadInventory(company.Ramp, reader);
                    company.Shipped = reader.Int();
                    company.ShippedCents = reader.Long();
                    break;
                case Part.Marks: ReadMarks(company, reader); break;
                case Part.Forest: ReadForest(company, reader); break;
                case Part.Yard: ReadYard(company, reader); break;
                case Part.Awards: ReadAwards(company, reader); break;
                case Part.Ground: ReadGround(company, reader); break;
                case Part.Trays: ReadTrays(company, reader); break;
                case Part.Trees: ReadTrees(company, reader); break;
                case Part.Crew: ReadCrew(company, reader); break;
            }
        }

        static void WriteNumbers(CompanyState company, NetWriter writer)
        {
            writer.Long(company.Wallet.Balance.Cents);
            writer.Long(company.Clock.Tick);
            writer.Long(company.DowelsMade);
            writer.Long(company.HandMade);
            writer.Long(company.DowelsSold);
            writer.Long(company.TreesFelled);

            // The rest of what the book, the goals and the guide look at.
            writer.Long(company.Wallet.TotalEarned.Cents);
            writer.Long(company.Wallet.TotalSpent.Cents);
            writer.Long(company.Accidents);
            writer.Int(company.OrdersDone);
            writer.Int(company.Unpaid);
            writer.Byte((byte)company.Guide.Now);
            writer.Float(company.Output.PerHour(company.Clock.Seconds));
            writer.Float(company.Output.Alone(company.Clock.Seconds));
        }

        static void ReadNumbers(CompanyState company, NetReader reader)
        {
            company.Wallet.SetBalance(new Money(reader.Long()));
            company.Clock.ResetTo(reader.Long());
            company.DowelsMade = reader.Long();
            company.HandMade = reader.Long();
            company.DowelsSold = reader.Long();
            company.TreesFelled = reader.Long();

            var earned = new Money(reader.Long());
            company.Wallet.Remember(earned, new Money(reader.Long()));
            company.Accidents = reader.Long();
            company.OrdersDone = reader.Int();
            company.Unpaid = reader.Int();
            company.Guide.Now = (FirstDay.Step)reader.Byte();

            float rate = reader.Float();
            company.Output.Tell(rate, reader.Float());
        }

        static void WriteUpgrades(CompanyState company, NetWriter writer)
        {
            writer.Short((short)company.UnlockedUpgrades.Count);
            foreach (var id in company.UnlockedUpgrades) writer.Text(id);

            writer.Byte((byte)company.UnlockedWoods.Count);
            foreach (var id in company.UnlockedWoods) writer.Text(id);
        }

        static void ReadUpgrades(CompanyState company, NetReader reader)
        {
            int upgrades = reader.Short();
            company.UnlockedUpgrades.Clear();
            for (int i = 0; i < upgrades; i++)
            {
                string id = reader.Text();
                if (!string.IsNullOrEmpty(id)) company.UnlockedUpgrades.Add(id);
            }

            int woods = reader.Byte();
            company.UnlockedWoods.Clear();
            for (int i = 0; i < woods; i++)
            {
                string id = reader.Text();
                if (!string.IsNullOrEmpty(id)) company.UnlockedWoods.Add(id);
            }

            company.Fitting();
        }

        static void WriteCrew(CompanyState company, NetWriter writer)
        {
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

        static void ReadCrew(CompanyState company, NetReader reader)
        {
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
        /// What lies on the floor. Every piece keeps its number and its row, so the body a
        /// guest sees stays the same body and slides instead of being built again.
        /// </summary>
        static void WriteGround(CompanyState company, NetWriter writer)
        {
            var all = company.Ground.All;
            writer.Short((short)all.Count);

            for (int i = 0; i < all.Count; i++)
            {
                var thing = all[i];

                writer.Int(thing.Id);
                writer.Text(thing.Key.ItemId);
                writer.Text(thing.Key.WoodId);
                writer.Byte((byte)thing.Key.Quality);
                writer.Int(thing.Count);
                writer.Small(thing.X);
                writer.Small(thing.Y);
                writer.Small(thing.Z);
                writer.Angle(thing.Pitch);
                writer.Angle(thing.Yaw);
                writer.Angle(thing.Roll);
            }
        }

        static void ReadGround(CompanyState company, NetReader reader)
        {
            int count = reader.Short();
            var here = new HashSet<int>();

            for (int i = 0; i < count; i++)
            {
                int id = reader.Int();
                string item = reader.Text();
                string wood = reader.Text();
                var key = new ItemKey(item, wood, (Quality)reader.Byte());

                var thing = company.Ground.Find(id);
                bool fresh = thing == null || !thing.Key.Equals(key);

                if (fresh)
                {
                    if (thing != null) company.Ground.Remove(id);
                    thing = new Loose { Id = id, Key = key };
                }

                thing.Count = reader.Int();
                thing.X = reader.Small();
                thing.Y = reader.Small();
                thing.Z = reader.Small();
                thing.Pitch = reader.Angle();
                thing.Yaw = reader.Angle();
                thing.Roll = reader.Angle();

                here.Add(id);
                if (fresh) company.Ground.Adopt(thing);
            }

            company.Ground.Keep(here);
        }

        /// <summary>What waits in the trays of the benches, for whoever empties them.</summary>
        static void WriteTrays(CompanyState company, NetWriter writer)
        {
            writer.Byte((byte)company.Trays.Count);

            foreach (var pair in company.Trays)
            {
                writer.Text(pair.Key);
                WriteInventory(pair.Value, writer);
            }
        }

        static void ReadTrays(CompanyState company, NetReader reader)
        {
            int count = reader.Byte();

            for (int i = 0; i < count; i++)
            {
                string station = reader.Text();
                ReadInventory(company.Tray(station), reader);
            }
        }

        /// <summary>Which trees are down and since when. The rest of the wood stands.</summary>
        static void WriteTrees(CompanyState company, NetWriter writer)
        {
            var down = company.Trees.Down;
            writer.Short((short)down.Count);

            for (int i = 0; i < down.Count; i++)
            {
                writer.Text(down[i].Id);
                writer.Long(down[i].Since);
                writer.Long(down[i].Takes);
            }
        }

        static void ReadTrees(CompanyState company, NetReader reader)
        {
            int count = reader.Short();
            var down = new List<Trees.Stump>();

            for (int i = 0; i < count; i++)
                down.Add(new Trees.Stump
                {
                    Id = reader.Text(),
                    Since = reader.Long(),
                    Takes = reader.Long()
                });

            company.Trees.Follow(down);
        }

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

            // A sign that stands where one stood is the same sign, and its post stays up.
            var old = new List<Mark>(company.Marks.All);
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

                Mark same = null;
                for (int k = 0; same == null && k < old.Count; k++)
                    if (old[k].By == by && old[k].Level == level && !Apart(old[k].X, x) &&
                        !Apart(old[k].Z, z)) same = old[k];

                if (same != null)
                {
                    old.Remove(same);
                    same.Kind = kind;
                    same.Until = until;
                    company.Marks.Adopt(same);
                    continue;
                }

                company.Marks.Adopt(kind, by, x, y, z, level, until);
            }
        }

        /// <summary>
        /// The machines, so a guest sees the same hall. Everything a guest needs is here: where
        /// it stands, what is in it, how far the cycle got and why it is standing still. A
        /// guest never steps the factory itself, which is why the host's numbers are enough.
        /// </summary>
        static void WriteMachines(CompanyState company, NetWriter writer)
        {
            var factory = company.Factory;
            int count = factory.Count;

            writer.Short((short)count);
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
                writer.Byte((byte)machine.Drive);
                writer.Byte((byte)machine.Guide);
                writer.Byte((byte)machine.Store);
                writer.Byte((byte)((machine.Rough ? 1 : 0) | (machine.Dark ? 2 : 0) |
                                   (machine.Attended ? 4 : 0) | (machine.Helper ? 8 : 0)));

                WriteInventory(machine.Input, writer);
                WriteInventory(machine.Output, writer);
            }
        }

        static void ReadMachines(CompanyState company, NetReader reader)
        {
            var factory = company.Factory;
            var content = company.Content;

            int count = reader.Short();
            factory.PowerSupply = reader.Float();
            factory.SetUse(reader.Float());

            bool moved = false;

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
                int drive = reader.Byte();
                int guide = reader.Byte();
                int stock = reader.Byte();
                int flags = reader.Byte();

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

                if (Apart(machine.X, x) || Apart(machine.Z, z) || Apart(machine.Yaw, yaw) ||
                    machine.Level != level) moved = true;

                machine.X = x;
                machine.Z = z;
                machine.Level = level;
                machine.Yaw = yaw;
                machine.Drive = drive;
                machine.Guide = guide;
                machine.Store = stock;
                machine.Rough = (flags & 1) != 0;
                machine.Dark = (flags & 2) != 0;
                machine.Attended = (flags & 4) != 0;
                machine.Helper = (flags & 8) != 0;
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
            if (moved) factory.Moved();
        }

        /// <summary>
        /// Transport. A section is cheap to send: where it lies, how high, and the parcels on
        /// it with their slot. A guest never steps it, so the host's picture is the truth.
        /// </summary>
        static void WriteBelts(CompanyState company, NetWriter writer)
        {
            var belts = company.Conveyors;
            int count = belts.Count;

            writer.Short((short)count);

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
                writer.Byte((byte)((belt.Tap ? 1 : 0) | (belt.Cranked ? 2 : 0)));

                int load = belt.Load.Count < 255 ? belt.Load.Count : 255;
                writer.Byte((byte)load);

                for (int r = 0; r < load; r++)
                {
                    var ride = belt.Load[r];

                    writer.Text(ride.Key.ItemId);
                    writer.Text(ride.Key.WoodId);
                    writer.Byte((byte)ride.Key.Quality);
                    writer.Int(ride.Count);
                    writer.Byte((byte)ride.Slot);
                }
            }
        }

        static void ReadBelts(CompanyState company, NetReader reader)
        {
            var belts = company.Conveyors;
            int count = reader.Short();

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
                int flags = reader.Byte();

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
                belt.Tap = (flags & 1) != 0;
                belt.Cranked = (flags & 2) != 0;

                int load = reader.Byte();
                belt.Load.Clear();

                for (int r = 0; r < load; r++)
                {
                    string item = reader.Text();
                    string wood = reader.Text();
                    var quality = (Quality)reader.Byte();
                    int pieces = reader.Int();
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

        /// <summary>
        /// The wood: the seed it was laid out from, and every collection point in it. Without
        /// the seed a guest would stand in a different forest, and a landing would be a box in
        /// a field.
        /// </summary>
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

        /// <summary>
        /// What the trade has had enough of. The prices themselves come out of the clock, which
        /// both sides have, so only the piles have to travel.
        /// </summary>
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
            writer.Int(company.Hands.Hired);

            for (int i = 0; i < count; i++)
            {
                var hand = hands[i];

                writer.Text(hand.Id);
                writer.Text(hand.Kind);
                writer.Text(hand.Name);
                writer.Short((short)hand.Post);
                writer.Int(hand.Spoiled);
                writer.Int(hand.Handled);
                writer.Short((short)(hand.X * 100f));
                writer.Short((short)(hand.Z * 100f));
                writer.Byte((byte)hand.Level);
                writer.Byte((byte)hand.Doing);
                writer.Bool(hand.AtPost);
                writer.Int(hand.Carried);
                writer.Text(hand.Carried > 0 ? hand.Load.ItemId : null);
                writer.Text(hand.Carried > 0 ? hand.Load.WoodId : null);
                writer.Byte((byte)(hand.Carried > 0 ? hand.Load.Quality : Quality.None));
            }
        }

        static void ReadHands(CompanyState company, NetReader reader)
        {
            int count = reader.Byte();
            company.Hands.Clear();
            company.Hands.Hired = reader.Int();

            for (int i = 0; i < count; i++)
            {
                var hand = new Apprentice
                {
                    Id = reader.Text(),
                    Kind = reader.Text(),
                    Name = reader.Text(),
                    Post = reader.Short(),
                    Spoiled = reader.Int(),
                    Handled = reader.Int()
                };

                hand.X = reader.Short() / 100f;
                hand.Z = reader.Short() / 100f;
                hand.Level = reader.Byte();
                hand.Doing = (Apprentice.Errand)reader.Byte();
                hand.AtPost = reader.Bool();
                hand.Carried = reader.Int();

                string item = reader.Text();
                string wood = reader.Text();
                var grade = (Quality)reader.Byte();
                if (!string.IsNullOrEmpty(item)) hand.Load = new ItemKey(item, wood, grade);

                company.Hands.Adopt(hand);
            }
        }

        /// <summary>
        /// The board by the door, as the host has it. A guest may take an order on and hand one
        /// over, so a guest has to see the same deadlines.
        /// </summary>
        static void WriteOrders(CompanyState company, NetWriter writer)
        {
            writer.Int(company.Reputation);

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
                writer.Int(order.Count);
                writer.Long(order.PayCents);
                writer.Byte((byte)order.Reputation);
                writer.Long(order.Due);
                writer.Byte(order.Taken ? (byte)1 : (byte)0);
            }
        }

        static void ReadOrders(CompanyState company, NetReader reader)
        {
            company.Reputation = reader.Int();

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
                    Count = reader.Int(),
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
            writer.Short((short)inventory.SlotCount);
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
                writer.Int(slot.Count);
            }
        }

        static void ReadInventory(Inventory inventory, NetReader reader)
        {
            int slots = reader.Short();
            inventory.Clear();

            for (int i = 0; i < slots; i++)
            {
                string item = reader.Text();
                if (string.IsNullOrEmpty(item)) continue;

                string wood = reader.Text();
                var quality = (Quality)reader.Byte();
                int count = reader.Int();
                if (i < inventory.SlotCount)
                    inventory.AddAt(i, new ItemKey(item, wood, quality), count);
            }
        }
    }
}
