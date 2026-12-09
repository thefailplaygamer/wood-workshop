using System.Collections.Generic;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;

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
