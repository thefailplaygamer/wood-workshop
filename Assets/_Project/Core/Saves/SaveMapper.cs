using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Core.Saves
{
    public static class SaveMapper
    {
        public static SaveData ToSave(CompanyState company)
        {
            var data = new SaveData
            {
                CompanyName = company.CompanyName,
                MoneyCents = company.Wallet.Balance.Cents,
                Tick = company.Clock.Tick,
                Cheated = company.Cheated,
                DowelsMade = company.DowelsMade,
                DowelsSold = company.DowelsSold,
                TreesFelled = company.TreesFelled,
                Accidents = company.Accidents
            };

            foreach (var id in company.UnlockedUpgrades) data.UnlockedUpgrades.Add(id);
            foreach (var id in company.UnlockedWoods) data.UnlockedWoods.Add(id);

            Write(data.Store, company.Store);
            Write(data.Stand, company.Stand);
            WriteMachines(data, company);

            foreach (var member in company.Crew.Members)
            {
                var saved = new SavedCrewMember
                {
                    PlayerKey = member.Key,
                    Name = member.Name,
                    TicksWorked = member.TicksWorked,
                    SelectedSlot = member.Pack.Selected
                };
                Write(saved.Backpack, member.Pack.Items);
                data.Crew.Add(saved);
            }

            return data;
        }

        static void Write(System.Collections.Generic.List<SavedStack> into, Inventory from)
        {
            foreach (var slot in from.Used())
                into.Add(new SavedStack
                {
                    Item = slot.Key.ItemId,
                    Wood = slot.Key.WoodId,
                    Quality = (int)slot.Key.Quality,
                    Count = slot.Count
                });
        }

        static void WriteMachines(SaveData into, CompanyState company)
        {
            foreach (var machine in company.Factory.All)
            {
                var saved = new SavedMachine
                {
                    Kind = machine.KindId,
                    X = machine.X,
                    Z = machine.Z,
                    Yaw = machine.Yaw,
                    Recipe = machine.RecipeId,
                    Wood = machine.WoodId,
                    Progress = machine.Progress,
                    Needed = machine.Needed,
                    TicksRun = machine.TicksRun
                };

                if (machine.Input != null) Write(saved.Input, machine.Input);
                if (machine.Output != null) Write(saved.Output, machine.Output);

                into.Machines.Add(saved);
            }
        }

        /// <summary>
        /// Machines back into the hall, exactly where they stood. Nothing is asked about
        /// whether they fit, because a save is a fact and not a proposal.
        /// </summary>
        static void ReadMachines(CompanyState company, SaveData data, ContentDatabase content)
        {
            if (data.Machines == null) return;

            foreach (var saved in data.Machines)
            {
                var def = content != null ? content.Machine(saved.Kind) : null;
                if (def == null) continue;

                var machine = new Production.Machine
                {
                    KindId = saved.Kind,
                    X = saved.X,
                    Z = saved.Z,
                    Yaw = saved.Yaw,
                    RecipeId = saved.Recipe,
                    WoodId = saved.Wood,
                    Progress = saved.Progress,
                    Needed = saved.Needed,
                    TicksRun = saved.TicksRun,
                    Input = new Inventory(def.InputSlots, content),
                    Output = new Inventory(def.OutputSlots, content)
                };

                Read(machine.Input, saved.Input);
                Read(machine.Output, saved.Output);

                company.Factory.Adopt(machine);
            }
        }

        static void Read(Inventory into, System.Collections.Generic.List<SavedStack> from)
        {
            if (from == null) return;
            foreach (var stack in from)
                into.Add(new ItemKey(stack.Item, stack.Wood, (Quality)stack.Quality), stack.Count);
        }

        public static CompanyState FromSave(SaveData data, ContentDatabase content)
        {
            var company = new CompanyState(content, new Money(data.MoneyCents))
            {
                CompanyName = data.CompanyName,
                Cheated = data.Cheated,
                DowelsMade = data.DowelsMade,
                DowelsSold = data.DowelsSold,
                TreesFelled = data.TreesFelled,
                Accidents = data.Accidents
            };

            company.Clock.ResetTo(data.Tick);
            company.UnlockedUpgrades.Clear();
            foreach (var id in data.UnlockedUpgrades) company.UnlockedUpgrades.Add(id);
            company.UnlockedWoods.Clear();
            foreach (var id in data.UnlockedWoods) company.UnlockedWoods.Add(id);
            Read(company.Store, data.Store);
            ReadMachines(company, data, content);
            Read(company.Stand, data.Stand);

            if (data.Crew != null && data.Crew.Count > 0)
            {
                var members = new System.Collections.Generic.List<CrewMember>();
                foreach (var saved in data.Crew)
                {
                    var member = company.Crew.Make(
                        string.IsNullOrEmpty(saved.PlayerKey) ? Crew.HostKey : saved.PlayerKey,
                        string.IsNullOrEmpty(saved.Name) ? "Geselle" : saved.Name);
                    member.TicksWorked = saved.TicksWorked;
                    Read(member.Pack.Items, saved.Backpack);
                    member.Pack.Selected = saved.SelectedSlot;
                    members.Add(member);
                }
                company.Crew.Replace(members);
            }

            return company;
        }
    }
}
