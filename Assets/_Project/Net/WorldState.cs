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
            writer.Long(company.DowelsSold);
            writer.Long(company.TreesFelled);

            WriteInventory(company.Store, writer);
            WriteInventory(company.Stand, writer);

            writer.Byte((byte)company.UnlockedUpgrades.Count);
            foreach (var id in company.UnlockedUpgrades) writer.Text(id);

            WriteMachines(company, writer);

            var crew = company.Crew.Members;
            writer.Byte((byte)crew.Count);
            for (int i = 0; i < crew.Count; i++)
            {
                var member = crew[i];
                writer.Text(member.Key);
                writer.Text(member.Name);
                writer.Short((short)member.Seat);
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
            company.DowelsSold = reader.Long();
            company.TreesFelled = reader.Long();

            ReadInventory(company.Store, reader);
            ReadInventory(company.Stand, reader);

            int upgrades = reader.Byte();
            company.UnlockedUpgrades.Clear();
            for (int i = 0; i < upgrades; i++)
            {
                string id = reader.Text();
                if (!string.IsNullOrEmpty(id)) company.UnlockedUpgrades.Add(id);
            }

            ReadMachines(company, reader);

            int count = reader.Byte();
            var members = new List<CrewMember>();
            for (int i = 0; i < count; i++)
            {
                string key = reader.Text();
                string name = reader.Text();
                int seat = reader.Short();
                int selected = reader.Byte();
                float limit = reader.Float();

                var member = company.Crew.Find(key) ?? company.Crew.Make(key, name);
                member.Name = name;
                member.Seat = seat;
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
                writer.Byte((byte)(Factory.Quarter(machine.Yaw) / 90f));
                writer.Byte((byte)machine.Stop);
                writer.Text(machine.RecipeId);
                writer.Text(machine.WoodId);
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
                float yaw = reader.Byte() * 90f;
                var stop = (MachineStop)reader.Byte();
                string recipe = reader.Text();
                string wood = reader.Text();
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
                machine.Yaw = yaw;
                machine.Stop = stop;
                machine.RecipeId = recipe;
                machine.WoodId = wood;
                machine.Progress = progress;
                machine.Needed = needed;
                machine.TicksRun = run;

                ReadInventory(machine.Input, reader);
                ReadInventory(machine.Output, reader);
            }

            factory.Trim(count);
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
