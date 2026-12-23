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
                HandMade = company.HandMade,
                DowelsSold = company.DowelsSold,
                TreesFelled = company.TreesFelled,
                Accidents = company.Accidents
            };

            data.EarnedCents = company.Wallet.TotalEarned.Cents;
            data.SpentCents = company.Wallet.TotalSpent.Cents;
            data.OrdersDone = company.OrdersDone;

            foreach (var thing in company.Ground.All)
                data.Ground.Add(new SavedLoose
                {
                    Item = thing.Key.ItemId, Wood = thing.Key.WoodId, Quality = (int)thing.Key.Quality,
                    Count = thing.Count, X = thing.X, Y = thing.Y, Z = thing.Z,
                    Pitch = thing.Pitch, Yaw = thing.Yaw, Roll = thing.Roll
                });

            foreach (var pair in company.Trays)
            {
                if (pair.Value.TotalItems == 0) continue;

                var tray = new SavedTray { Station = pair.Key };
                Write(tray.Items, pair.Value);
                data.Trays.Add(tray);
            }

            foreach (var stump in company.Trees.Down)
                data.Stumps.Add(new SavedStump { Tree = stump.Id, Since = stump.Since, Takes = stump.Takes });

            foreach (var got in company.Awards.All)
                data.Awards.Add(new SavedAward { Id = got.Key, Tick = got.Value });

            foreach (var id in company.UnlockedUpgrades) data.UnlockedUpgrades.Add(id);
            foreach (var id in company.UnlockedWoods) data.UnlockedWoods.Add(id);

            Write(data.Store, company.Store);
            Write(data.Stand, company.Stand);
            Write(data.Pile, company.Pile);
            WriteMachines(data, company);
            WriteBelts(data, company);

            data.Reputation = company.Reputation;
            data.LastOffer = company.Orders.LastOffer;
            data.OrdersWritten = company.Orders.Written;

            foreach (var order in company.Orders.All)
                data.Orders.Add(new SavedOrder
                {
                    Id = order.Id,
                    Item = order.Item,
                    Wood = order.WoodId,
                    Grade = (int)order.Grade,
                    Count = order.Count,
                    PayCents = order.PayCents,
                    Reputation = order.Reputation,
                    Offered = order.Offered,
                    Due = order.Due,
                    Taken = order.Taken
                });

            Write(data.Ramp, company.Ramp);
            data.RampTicks = company.RampTicks;
            data.Shipped = company.Shipped;
            data.ShippedCents = company.ShippedCents;

            data.MarketRound = company.Market.Round;

            foreach (var pair in company.Market.Sold)
                data.Market.Add(new SavedGlut { Item = pair.Key, Pieces = pair.Value });

            data.WorldSeed = company.WorldSeed;

            for (int i = 0; i < company.Roofs.Count; i++)
            {
                var roof = company.Roofs.At(i);
                data.Canopies.Add(new SavedCanopy
                {
                    Kind = roof.KindId, X = roof.X, Z = roof.Z, Yaw = roof.Yaw
                });
            }

            for (int i = 0; i < company.Lights.Count; i++)
            {
                var lamp = company.Lights.At(i);
                data.Lamps.Add(new SavedLamp { Kind = lamp.KindId, X = lamp.X, Z = lamp.Z });
            }
            data.GuideStep = (int)company.Guide.Now;
            data.GuideOff = company.Guide.Off;

            for (int i = 0; i < company.Landings.Count; i++)
            {
                var landing = company.Landings.At(i);

                var saved = new SavedLanding
                {
                    Stand = landing.StandId,
                    Harvester = landing.Harvester,
                    Ticks = landing.Ticks
                };

                Write(saved.Store, landing.Store);
                data.Landings.Add(saved);
            }

            data.Unpaid = company.Unpaid;
            data.HandsHired = company.Hands.Hired;

            foreach (var hand in company.Hands.All)
                data.Hands.Add(new SavedHand
                {
                    Id = hand.Id,
                    Kind = hand.Kind,
                    Name = hand.Name,
                    Post = hand.Post,
                    Handled = hand.Handled,
                    Spoiled = hand.Spoiled,
                    Slip = hand.Slip,
                    SinceWage = hand.SinceWage,
                    X = hand.X,
                    Z = hand.Z,
                    Level = hand.Level,
                    Item = hand.Carried > 0 ? hand.Load.ItemId : null,
                    Wood = hand.Carried > 0 ? hand.Load.WoodId : null,
                    Grade = hand.Carried > 0 ? (int)hand.Load.Quality : 0,
                    Carried = hand.Carried
                });

            data.WrittenAt = (long)(System.DateTime.UtcNow -
                                    new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc))
                             .TotalSeconds;

            foreach (var pair in company.Edges)
                data.Edges.Add(new SavedEdge { Item = pair.Key, Edge = pair.Value });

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
                saved.Appearance = member.Appearance ?? "";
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
                    Level = machine.Level,
                    Yaw = machine.Yaw,
                    Recipe = machine.RecipeId,
                    Wood = machine.WoodId,
                    Grade = (int)machine.Grade,
                    Setup = machine.Setup,
                    SetRecipe = machine.SetRecipe,
                    SetWood = machine.SetWood,
                    SetGrade = (int)machine.SetGrade,
                    SizeId = machine.SizeId,
                    SetSize = machine.SetSize,
                    Progress = machine.Progress,
                    Needed = machine.Needed,
                    TicksRun = machine.TicksRun,
                    Drive = machine.Drive,
                    Guide = machine.Guide,
                    Store = machine.Store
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
        static void WriteBelts(SaveData into, CompanyState company)
        {
            foreach (var belt in company.Conveyors.All)
            {
                var saved = new SavedBelt
                {
                    Kind = belt.KindId,
                    X = belt.X,
                    Z = belt.Z,
                    Level = belt.Level,
                    Yaw = belt.Yaw,
                    Height = belt.Height,
                    Carry = belt.Carry,
                    Turn = belt.Turn,
                    Wanted = belt.Wanted ?? "",
                    Tap = belt.Tap
                };

                for (int i = 0; i < belt.Load.Count; i++)
                {
                    var ride = belt.Load[i];

                    saved.Load.Add(new SavedRide
                    {
                        Item = ride.Key.ItemId,
                        Wood = ride.Key.WoodId,
                        Quality = (int)ride.Key.Quality,
                        Count = ride.Count,
                        Slot = ride.Slot
                    });
                }

                into.Belts.Add(saved);
            }
        }

        static void ReadBelts(CompanyState company, SaveData data, ContentDatabase content)
        {
            if (data.Belts == null) return;

            foreach (var saved in data.Belts)
            {
                if (content != null && content.Belt(saved.Kind) == null) continue;

                var belt = new Production.Belt
                {
                    KindId = saved.Kind,
                    X = saved.X,
                    Z = saved.Z,
                    Level = saved.Level,
                    Yaw = saved.Yaw,
                    Height = saved.Height,
                    Carry = saved.Carry,
                    Turn = saved.Turn,
                    Wanted = saved.Wanted ?? "",
                    Tap = saved.Tap
                };

                if (saved.Load != null)
                    foreach (var ride in saved.Load)
                        belt.Load.Add(new Production.Ride
                        {
                            Key = new ItemKey(ride.Item, ride.Wood, (Quality)ride.Quality),
                            Count = ride.Count,
                            Slot = ride.Slot
                        });

                company.Conveyors.Adopt(belt);
            }
        }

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
                    Level = saved.Level,
                    Yaw = saved.Yaw,
                    RecipeId = saved.Recipe,
                    WoodId = saved.Wood,
                    Grade = (Quality)saved.Grade,
                    Setup = saved.Setup,
                    SetRecipe = saved.SetRecipe,
                    SetWood = saved.SetWood,
                    SetGrade = (Quality)saved.SetGrade,
                    SizeId = saved.SizeId,
                    SetSize = saved.SetSize,
                    Progress = saved.Progress,
                    Needed = saved.Needed,
                    TicksRun = saved.TicksRun,
                    Drive = saved.Drive,
                    Guide = saved.Guide,
                    Store = saved.Store,
                    Input = new Inventory(def.InputSlots, content),
                    Output = new Inventory(def.OutputSlots, content)
                };

                // The steps came out of the save, the room they bought did not.
                Production.Upgrades.Fit(content, def, machine);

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
                HandMade = data.HandMade,
                DowelsSold = data.DowelsSold,
                TreesFelled = data.TreesFelled,
                Accidents = data.Accidents
            };

            company.Wallet.Remember(new Money(data.EarnedCents), new Money(data.SpentCents));
            company.OrdersDone = data.OrdersDone;

            company.Awards.Clear();
            if (data.Awards != null)
            {
                for (int i = 0; i < data.Awards.Count; i++)
                {
                    var got = data.Awards[i];
                    if (got != null) company.Awards.Adopt(got.Id, got.Tick);
                }
            }

            company.Clock.ResetTo(data.Tick);
            company.UnlockedUpgrades.Clear();
            foreach (var id in data.UnlockedUpgrades) company.UnlockedUpgrades.Add(id);
            company.UnlockedWoods.Clear();
            foreach (var id in data.UnlockedWoods) company.UnlockedWoods.Add(id);
            company.Fitting();
            Read(company.Store, data.Store);
            Read(company.Pile, data.Pile);
            ReadMachines(company, data, content);
            ReadBelts(company, data, content);

            if (data.Edges != null)
                foreach (var edge in data.Edges)
                    company.SetEdge(edge.Item, edge.Edge);

            Read(company.Ramp, data.Ramp);
            company.RampTicks = data.RampTicks;
            company.Shipped = data.Shipped;
            company.ShippedCents = data.ShippedCents;

            company.Roofs.Clear();
            if (data.Canopies != null)
            {
                foreach (var roof in data.Canopies)
                {
                    if (content != null && content.Canopy(roof.Kind) == null) continue;

                    company.Roofs.Adopt(new Production.Canopy
                    {
                        KindId = roof.Kind, X = roof.X, Z = roof.Z, Yaw = roof.Yaw
                    });
                }
            }

            company.Lights.Clear();
            if (data.Lamps != null)
            {
                foreach (var lamp in data.Lamps)
                {
                    if (content != null && content.Lamp(lamp.Kind) == null) continue;

                    company.Lights.Adopt(new Production.Lamp
                    {
                        KindId = lamp.Kind, X = lamp.X, Z = lamp.Z
                    });
                }
            }

            company.Market.Clear();
            company.Market.Round = data.MarketRound;

            if (data.Market != null)
                foreach (var glut in data.Market)
                    company.Market.Adopt(glut.Item, glut.Pieces);

            // The seed first: everything about the wood hangs off it, and a landing without
            // its patch would be a box standing in a field.
            company.Reseed(data.WorldSeed > 0 ? data.WorldSeed : 1);

            foreach (var stump in data.Stumps)
                company.Trees.Adopt(stump.Tree, stump.Since, stump.Takes);

            foreach (var thing in data.Ground)
                company.Ground.Adopt(new World.Loose
                {
                    Key = new ItemKey(thing.Item, thing.Wood, (Quality)thing.Quality),
                    Count = thing.Count, X = thing.X, Y = thing.Y, Z = thing.Z,
                    Pitch = thing.Pitch, Yaw = thing.Yaw, Roll = thing.Roll
                });

            foreach (var tray in data.Trays)
                if (!string.IsNullOrEmpty(tray.Station)) Read(company.Tray(tray.Station), tray.Items);

            int guide = data.GuideStep;
            if (guide < 0) guide = 0;
            if (guide > (int)FirstDay.Step.Done) guide = (int)FirstDay.Step.Done;
            company.Guide.Now = (FirstDay.Step)guide;
            company.Guide.Off = data.GuideOff;
            company.Landings.Clear();

            foreach (var saved in data.Landings)
            {
                if (string.IsNullOrEmpty(saved.Stand)) continue;

                var landing = company.Landings.Add(saved.Stand, content);
                landing.Harvester = saved.Harvester;
                landing.Ticks = saved.Ticks;

                Read(landing.Store, saved.Store);
            }

            company.Unpaid = data.Unpaid;
            company.Hands.Clear();
            company.Hands.Hired = data.HandsHired;

            if (data.Hands != null)
                foreach (var hand in data.Hands)
                    company.Hands.Adopt(new Apprentice
                    {
                        Id = hand.Id,
                        Kind = hand.Kind,
                        Name = hand.Name,
                        Post = hand.Post,
                        Handled = hand.Handled,
                        Spoiled = hand.Spoiled,
                        Slip = hand.Slip,
                        SinceWage = hand.SinceWage,
                        X = hand.X,
                        Z = hand.Z,
                        Level = hand.Level,
                        Load = string.IsNullOrEmpty(hand.Item)
                               ? default(ItemKey)
                               : new ItemKey(hand.Item, hand.Wood, (Quality)hand.Grade),
                        Carried = string.IsNullOrEmpty(hand.Item) ? 0 : hand.Carried
                    });

            company.Reputation = data.Reputation;
            company.Orders.Clear();
            company.Orders.LastOffer = data.LastOffer;
            company.Orders.Written = data.OrdersWritten;

            if (data.Orders != null)
                foreach (var order in data.Orders)
                    company.Orders.Adopt(new Economy.Order
                    {
                        Id = order.Id,
                        Item = order.Item,
                        WoodId = order.Wood,
                        Grade = (Quality)order.Grade,
                        Count = order.Count,
                        PayCents = order.PayCents,
                        Reputation = order.Reputation,
                        Offered = order.Offered,
                        Due = order.Due,
                        Taken = order.Taken
                    });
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
                    member.Appearance = saved.Appearance ?? "";
                    members.Add(member);
                }
                company.Crew.Replace(members);
            }

            // What this workshop had already reached before anybody counted it. Quietly, or a
            // save from an older version would read its whole life out on the way in.
            company.Awards.Settle(company, content);

            return company;
        }
    }
}
