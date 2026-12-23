using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace WoodWorkshop.Core.Saves
{
    /// <summary>The save was written by a newer version of the game than this one.</summary>
    public sealed class NewerSaveException : IOException
    {
        public NewerSaveException(int version)
            : base("The save was written by a newer version of the game (format " + version + ")") { }
    }

    /// <summary>
    /// One file per company: gzip over JSON, written through a temporary file so a crash during
    /// saving cannot leave a half written save behind. Three backups rotate along.
    /// Migration exists from the first day, otherwise every save ever made dies at the first
    /// change to the format.
    /// </summary>
    public static class SaveSystem
    {
        public const int CurrentSchemaVersion = 27;

        public static void Save(string path, SaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            data.SchemaVersion = CurrentSchemaVersion;

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            string json = JsonConvert.SerializeObject(data, Formatting.None);
            byte[] bytes = Encoding.UTF8.GetBytes(json);

            string tmp = path + ".tmp";
            using (var file = File.Create(tmp))
            using (var zip = new GZipStream(file, CompressionLevel.Optimal))
                zip.Write(bytes, 0, bytes.Length);

            RotateBackups(path);

            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        /// <summary>
        /// Opens a save and, if that file is broken, the newest backup that is not. A machine
        /// that loses power while the game is writing leaves a file nobody can read, and three
        /// backups lying next to it that nobody was looking at.
        ///
        /// What it fell back to goes into the notes, because losing the last ten minutes is
        /// something the player has to be told, not something to hide.
        /// </summary>
        public static SaveData Open(string path, List<string> notes = null)
        {
            string trouble = null;

            foreach (string candidate in new[] { path, path + ".bak1", path + ".bak2", path + ".bak3" })
            {
                if (!File.Exists(candidate)) continue;

                try
                {
                    var data = Load(candidate, notes);
                    if (data == null) continue;

                    if (candidate != path)
                        notes?.Add("Spielstand war kaputt, Sicherung " + Path.GetExtension(candidate) +
                                   " geladen" + (trouble != null ? " (" + trouble + ")" : ""));

                    return data;
                }
                catch (NewerSaveException)
                {
                    // Not broken, only written by a newer game. Falling back to a backup here
                    // would throw away everything since then.
                    throw;
                }
                catch (Exception bad)
                {
                    if (trouble == null) trouble = bad.Message;
                }
            }

            if (trouble != null) throw new InvalidDataException(trouble);

            return null;
        }

        public static SaveData Load(string path, List<string> notes = null)
        {
            if (!File.Exists(path)) return null;

            string json;
            using (var file = File.OpenRead(path))
            using (var zip = new GZipStream(file, CompressionMode.Decompress))
            using (var reader = new StreamReader(zip, Encoding.UTF8))
                json = reader.ReadToEnd();

            var root = JObject.Parse(json);
            int version = root.Value<int?>("SchemaVersion") ?? 0;

            while (version < CurrentSchemaVersion)
            {
                int next = version + 1;
                if (!Migrations.TryGetValue(next, out var step))
                    throw new InvalidDataException("Kein Migrationsschritt auf Version " + next);
                step(root);
                root["SchemaVersion"] = next;
                notes?.Add("Spielstand von Version " + version + " auf " + next + " gehoben");
                version = next;
            }

            if (version > CurrentSchemaVersion)
                throw new NewerSaveException(version);

            return root.ToObject<SaveData>();
        }

        /// <summary>
        /// One entry per format change. Key is the version the step produces. A step only ever
        /// touches the JSON, never the live classes, so old steps keep working.
        /// </summary>
        static readonly Dictionary<int, Action<JObject>> Migrations = new Dictionary<int, Action<JObject>>
        {
            // Version 2 gave the player a pack and the sales stand its own goods. An old save
            // starts with empty hands and an empty stand, everything it had stays in the store.
            {
                2, root =>
                {
                    root["Backpack"] = new JArray();
                    root["Stand"] = new JArray();
                    root["SelectedSlot"] = 0;
                }
            },

            // Version 3 turned axe, chisel and saw from permanent unlocks into things you
            // carry. A save that paid for one gets the item once, into the store, and keeps the
            // old entry so what it unlocks further on still counts.
            {
                3, root =>
                {
                    var unlocked = root["UnlockedUpgrades"] as JArray;
                    if (unlocked == null) return;

                    var store = root["Store"] as JArray;
                    if (store == null)
                    {
                        store = new JArray();
                        root["Store"] = store;
                    }

                    var handedOut = new Dictionary<string, string>
                    {
                        { "sharp_axe", "axe" },
                        { "sharp_chisel", "chisel" },
                        { "hand_saw_good", "handsaw" }
                    };

                    foreach (var entry in unlocked)
                    {
                        string id = entry.Value<string>();
                        if (id == null || !handedOut.TryGetValue(id, out var itemId)) continue;

                        store.Add(new JObject
                        {
                            { "Item", itemId },
                            { "Wood", null },
                            { "Quality", 0 },
                            { "Count", 1 }
                        });
                    }
                }
            },

            // Version 4 gave every crew member their own pack. The one pack a version three
            // save had belonged to whoever hosted, so it moves to the host's crew entry.
            {
                4, root =>
                {
                    var crew = root["Crew"] as JArray;
                    if (crew == null)
                    {
                        crew = new JArray();
                        root["Crew"] = crew;
                    }

                    if (crew.Count > 0) return;

                    crew.Add(new JObject
                    {
                        { "PlayerKey", "host" },
                        { "Name", "Meister" },
                        { "TicksWorked", 0 },
                        { "Backpack", root["Backpack"] ?? new JArray() },
                        { "SelectedSlot", root["SelectedSlot"] ?? 0 }
                    });
                }
            },

            // Version 5 put machines into the workshop. An older save has none, and an empty
            // list is written in so the loaded save says that instead of leaving it open.
            {
                5, root =>
                {
                    if (root["Machines"] == null) root["Machines"] = new JArray();
                }
            },

            // Version 6 added transport. Same thing: an older workshop carries by hand.
            {
                6, root =>
                {
                    if (root["Belts"] == null) root["Belts"] = new JArray();
                }
            },

            // Version 7 added the junctions. A section from before is a plain one: it waits for
            // no turn and sorts nothing, which is exactly what those two numbers say when they
            // are not there.
            {
                7, root =>
                {
                    var belts = root["Belts"] as JArray;
                    if (belts == null) return;

                    foreach (var belt in belts)
                    {
                        if (belt["Turn"] == null) belt["Turn"] = 0;
                        if (belt["Wanted"] == null) belt["Wanted"] = "";
                    }
                }
            },

            // Version 8 gave tools an edge. A workshop from before kept them sharp, so an
            // empty list is the truthful answer and every tool counts as new.
            {
                8, root =>
                {
                    if (root["Edges"] == null) root["Edges"] = new JArray();
                }
            },

            // Version 9 lets a cycle carry a grade. No machine of the old kind had one, and
            // zero is no grade.
            {
                9, root =>
                {
                    var machines = root["Machines"] as JArray;
                    if (machines == null) return;

                    foreach (var machine in machines)
                        if (machine["Grade"] == null) machine["Grade"] = 0;
                }
            },

            // Version 10 brought setup times. A machine from before stands set up for what it
            // was last running, so the first cycle after loading costs nothing extra.
            {
                10, root =>
                {
                    var machines = root["Machines"] as JArray;
                    if (machines == null) return;

                    foreach (var machine in machines)
                    {
                        if (machine["Setup"] == null) machine["Setup"] = 0;
                        if (machine["SetRecipe"] == null) machine["SetRecipe"] = machine["Recipe"];
                        if (machine["SetWood"] == null) machine["SetWood"] = machine["Wood"];
                        if (machine["SetGrade"] == null) machine["SetGrade"] = machine["Grade"];
                    }
                }
            },

            // Version 11 writes down when it was written, for the shift that runs while nobody
            // plays. A save from before has no time, and then there is no shift: inventing one
            // would hand out hours that nobody waited.
            {
                11, root =>
                {
                    if (root["WrittenAt"] == null) root["WrittenAt"] = 0;
                }
            },

            // Version 12 brought the board by the door. An empty board and no reputation is
            // where every workshop starts, and the first offer goes up right away.
            {
                12, root =>
                {
                    if (root["Reputation"] == null) root["Reputation"] = 0;
                    if (root["LastOffer"] == null) root["LastOffer"] = 0;
                    if (root["OrdersWritten"] == null) root["OrdersWritten"] = 0;
                    if (root["Orders"] == null) root["Orders"] = new JArray();
                }
            },

            // Version 13 brought hired hands. A workshop from before did everything itself.
            {
                13, root =>
                {
                    if (root["Unpaid"] == null) root["Unpaid"] = 0;
                    if (root["HandsHired"] == null) root["HandsHired"] = 0;
                    if (root["Hands"] == null) root["Hands"] = new JArray();
                }
            },

            // Version 14 brought moving prices. A save from before owes the trade nothing, and
            // the round it starts in comes out of its own clock on the first tick.
            {
                14, root =>
                {
                    if (root["MarketRound"] == null) root["MarketRound"] = 0;
                    if (root["Market"] == null) root["Market"] = new JArray();
                }
            },

            // Version 15 brought the ramp in the yard. A workshop from before has none, and an
            // empty ramp is the same thing as no ramp.
            {
                15, root =>
                {
                    if (root["Ramp"] == null) root["Ramp"] = new JArray();
                    if (root["RampTicks"] == null) root["RampTicks"] = 0;
                    if (root["Shipped"] == null) root["Shipped"] = 0;
                    if (root["ShippedCents"] == null) root["ShippedCents"] = 0;
                }
            },

            // Version 16 let the hands walk. Before that they stood at their machine and
            // reached into the box from there, so a hand out of an older save starts at its
            // machine with empty arms.
            {
                16, root =>
                {
                    var hands = root["Hands"] as JArray;
                    if (hands == null) return;

                    foreach (var hand in hands)
                    {
                        if (hand["X"] == null) hand["X"] = 0f;
                        if (hand["Z"] == null) hand["Z"] = 0f;
                        if (hand["Carried"] == null) hand["Carried"] = 0;
                    }
                }
            },

            // Version 17 laid the wood out from a seed and put collection points in it. An
            // older save gets the first seed, which is the forest it already had, and no
            // landings, because nobody could have built one yet.
            {
                17, root =>
                {
                    if (root["WorldSeed"] == null) root["WorldSeed"] = 1;
                    root["Landings"] = new JArray();
                }
            },

            // Version 18 added the line that says what to do next. A workshop that already has
            // a machine and a belt has been through all of it, so it starts silent instead of
            // being told to pick up an axe it has long since worn out.
            {
                18, root =>
                {
                    var machines = root["Machines"] as JArray;
                    var belts = root["Belts"] as JArray;

                    bool running = machines != null && machines.Count > 0 &&
                                   belts != null && belts.Count > 0;

                    root["GuideStep"] = running ? 7 : 0;
                    root["GuideOff"] = false;
                }
            },

            // Version 19 gave every section a tap it can be set to. Nobody had one, so nobody
            // had it switched on.
            {
                19, root =>
                {
                    var belts = root["Belts"] as JArray;
                    if (belts == null) return;

                    foreach (var belt in belts)
                        belt["Tap"] = false;
                }
            },

            // Version 20 let the single machine be upgraded and the yard be roofed. A workshop
            // from before has nothing added to any machine and no roof in the yard, because
            // there was nothing to build one from. How far the hall and the ground have been
            // bought out has always been a purchase and stays one.
            {
                20, root =>
                {
                    var machines = root["Machines"] as JArray;
                    if (machines != null)
                    {
                        foreach (var machine in machines)
                        {
                            machine["Drive"] = 0;
                            machine["Guide"] = 0;
                            machine["Store"] = 0;
                        }
                    }

                    root["Canopies"] = new JArray();
                }
            },

            // Version 21 let lamps be put up where the work happens. A workshop from before
            // has none, and what its rooms were lit by was never written down anyway.
            {
                21, root =>
                {
                    root["Lamps"] = new JArray();
                }
            },

            // Version 22 keeps the awards and counts the dowels somebody turned themselves. An
            // old save has neither, and what it already made counts as machine work: guessing
            // the other way round would hand out awards nobody earned.
            {
                22, root =>
                {
                    root["Awards"] = new JArray();
                    root["HandMade"] = 0;
                }
            },

            // Version 23 put a mezzanine over the big halls. Everything that was ever built
            // stands on the ground, which is what a missing floor number means anyway.
            {
                23, root =>
                {
                    var machines = root["Machines"] as JArray;
                    if (machines == null) return;

                    foreach (var machine in machines)
                    {
                        var one = machine as JObject;
                        if (one != null) one["Level"] = 0;
                    }

                    var hands = root["Hands"] as JArray;

                    if (hands != null)
                        foreach (var hand in hands)
                        {
                            var one = hand as JObject;
                            if (one != null) one["Level"] = 0;
                        }

                    var belts = root["Belts"] as JArray;
                    if (belts == null) return;

                    foreach (var belt in belts)
                    {
                        var one = belt as JObject;
                        if (one != null) one["Level"] = 0;
                    }
                }
            },

            // Version 24 gave the dowel a size. Everything that was ever turned is eight by
            // forty, so every machine stands changed over to nothing in particular and the one
            // bundle there was becomes the bundle of that size.
            {
                24, root =>
                {
                    var machines = root["Machines"] as JArray;

                    if (machines != null)
                        foreach (var machine in machines)
                        {
                            var one = machine as JObject;
                            if (one == null) continue;

                            if (one["SizeId"] == null) one["SizeId"] = "";
                            if (one["SetSize"] == null) one["SetSize"] = "";
                        }

                    Rename(root, "bundle", "bundle_8x40");
                }
            },

            // Version 25 keeps what lies on the floor, what waits in the trays and which trees
            // are down. A workshop from before never wrote any of it, so its floor is swept and
            // its wood stands. The guide goes another way round now: first the whole dowel by hand, then the axe.
            // A sorter that was set to the old bundle is set to the one that took its place.
            {
                // The frame in the yard became a store of its own. It starts empty: every log
                // that was in the box stays in the box, nothing is moved behind anybody's back.
                26, root => root["Pile"] = new JArray()
            },

            // Version 27 knows one plain dowel. The hand lathe used to write a two where every
            // machine wrote nothing, and no bench and no sander took the two. It can stand
            // wherever a thing lies, rides or is worked on, so the whole save is searched.
            {
                27, root =>
                {
                    foreach (var token in root.Descendants())
                    {
                        var field = token as JProperty;
                        if (field == null || field.Value.Type != JTokenType.Integer) continue;
                        if (field.Name != "Quality" && field.Name != "Grade" && field.Name != "SetGrade") continue;
                        if (field.Value.Value<int>() == 2) ((JValue)field.Value).Value = 0;
                    }
                }
            },
            {
                25, root =>
                {
                    root["Ground"] = new JArray();
                    root["Trays"] = new JArray();
                    root["Stumps"] = new JArray();
                    root["EarnedCents"] = root["ShippedCents"] ?? 0;
                    root["SpentCents"] = 0;
                    root["OrdersDone"] = 0;

                    int[] steps = { 0, 0, 1, 1, 4, 5, 7, 8 };
                    int step = root.Value<int?>("GuideStep") ?? 0;
                    root["GuideStep"] = step >= 0 && step < steps.Length ? steps[step] : 8;

                    var hands = root["Hands"] as JArray;

                    if (hands != null)
                        foreach (var hand in hands)
                        {
                            var one = hand as JObject;
                            if (one != null) one["Slip"] = 0.0;
                        }

                    var belts = root["Belts"] as JArray;
                    if (belts == null) return;

                    foreach (var belt in belts)
                    {
                        var one = belt as JObject;
                        if (one != null && (string)one["Wanted"] == "bundle") one["Wanted"] = "bundle_8x40";
                    }
                }
            },

        };

        /// <summary>
        /// Writes a new item id over an old one, everywhere a save can hold one: in every box,
        /// on every belt, in every pack and on the board. Renaming an item without this would
        /// leave the old thing lying in the store, nameless and worth nothing.
        /// </summary>
        static void Rename(JObject root, string was, string now)
        {
            foreach (var token in root.Descendants())
            {
                var one = token as JObject;
                if (one == null) continue;

                var item = one["Item"];
                if (item != null && (string)item == was) one["Item"] = now;
            }
        }

        static void RotateBackups(string path)
        {
            try
            {
                string b1 = path + ".bak1", b2 = path + ".bak2", b3 = path + ".bak3";
                if (File.Exists(b3)) File.Delete(b3);
                if (File.Exists(b2)) File.Move(b2, b3);
                if (File.Exists(b1)) File.Move(b1, b2);
                if (File.Exists(path)) File.Copy(path, b1, true);
            }
            catch (IOException)
            {
                // A locked backup file must never stop the actual save.
            }
        }
    }
}
