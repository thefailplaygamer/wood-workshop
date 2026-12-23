using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace WoodWorkshop.Core.Content
{
    public enum IssueLevel { Warning, Error }

    public struct ContentIssue
    {
        public IssueLevel Level;
        public string Source;
        public string Message;

        public override string ToString() => "[" + Level + "] " + Source + ": " + Message;
    }

    public sealed class ContentLoadResult
    {
        public ContentDatabase Database = new ContentDatabase();
        public readonly List<ContentIssue> Issues = new List<ContentIssue>();

        public bool HasErrors
        {
            get
            {
                foreach (var i in Issues) if (i.Level == IssueLevel.Error) return true;
                return false;
            }
        }

        public void Error(string source, string message) =>
            Issues.Add(new ContentIssue { Level = IssueLevel.Error, Source = source, Message = message });

        public void Warn(string source, string message) =>
            Issues.Add(new ContentIssue { Level = IssueLevel.Warning, Source = source, Message = message });
    }

    /// <summary>
    /// Reads the JSON files that hold every number in the game. Nothing here throws on bad data,
    /// problems come back as a list so the game can start and show them in the console.
    /// </summary>
    public static class ContentLoader
    {
        public const string WoodsFile = "woods.json";
        public const string ItemsFile = "items.json";
        public const string SizesFile = "sizes.json";
        public const string MarksFile = "marks.json";
        public const string RecipesFile = "recipes.json";
        public const string MachinesFile = "machines.json";
        public const string UpgradesFile = "upgrades.json";
        public const string MachineLinesFile = "machine_lines.json";
        public const string OutsideFile = "outside.json";
        public const string CanopiesFile = "canopies.json";
        public const string LooksFile = "looks.json";
        public const string LampsFile = "lamps.json";
        public const string LightFile = "light.json";
        public const string MarketFile = "market.json";
        public const string AwardsFile = "awards.json";
        public const string BeltsFile = "belts.json";
        public const string SectorsFile = "sectors.json";
        public const string OrdersFile = "orders.json";
        public const string CrewFile = "crew.json";
        public const string CosmeticsFile = "cosmetics.json";
        public const string ActsFile = "acts.json";

        /// <summary>The folder with one file per language, inside the content folder.</summary>
        public const string LanguageFolder = "lang";

        /// <summary>Which languages lie there, by their short code.</summary>
        public static List<string> Languages(string directory)
        {
            var found = new List<string>();
            string folder = Path.Combine(directory, LanguageFolder);

            if (!Directory.Exists(folder)) return found;

            foreach (string file in Directory.GetFiles(folder, "*.json"))
                found.Add(Path.GetFileNameWithoutExtension(file));

            found.Sort();
            return found;
        }

        /// <summary>
        /// Reads one language table. A missing file is not an error worth stopping for: the
        /// game then speaks English, which is what every key is written in.
        /// </summary>
        public static Dictionary<string, string> LoadLanguage(string directory, string code,
                                                              ContentLoadResult into = null)
        {
            var words = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(code)) return words;

            string path = Path.Combine(directory, LanguageFolder, code + ".json");

            if (!File.Exists(path))
            {
                if (into != null) into.Warn(code + ".json", "Sprachdatei fehlt");
                return words;
            }

            try
            {
                var read = JsonConvert.DeserializeObject<Dictionary<string, string>>(
                    File.ReadAllText(path));

                if (read != null)
                    foreach (var pair in read)
                        if (!string.IsNullOrEmpty(pair.Key)) words[pair.Key] = pair.Value;
            }
            catch (Exception e)
            {
                if (into != null) into.Error(code + ".json", "JSON ist kaputt: " + e.Message);
            }

            return words;
        }

        /// <summary>
        /// Lays down English and switches to the wanted language in one go. Everything that
        /// loads content does this, so no screen is ever half translated.
        /// </summary>
        public static void LoadWords(string directory, string code, ContentLoadResult into = null)
        {
            Lang.Lay(LoadLanguage(directory, Lang.Base, into));

            if (string.IsNullOrEmpty(code) || code == Lang.Base) Lang.Use(Lang.Base, null);
            else Lang.Use(code, LoadLanguage(directory, code, into));
        }

        public static ContentLoadResult LoadDirectory(string directory)
        {
            var result = new ContentLoadResult();

            if (!Directory.Exists(directory))
            {
                result.Error("content", "Ordner fehlt: " + directory);
                return result;
            }

            ReadList<WoodDef>(result, directory, WoodsFile, d => d.Id, d => result.Database.Add(d));
            ReadList<SizeDef>(result, directory, SizesFile, d => d.Id, d => result.Database.Add(d));
            ReadList<MarkDef>(result, directory, MarksFile, d => d.Id, d => result.Database.Add(d));
            ReadList<ItemDef>(result, directory, ItemsFile, d => d.Id, d => result.Database.Add(d));
            ReadList<RecipeDef>(result, directory, RecipesFile, d => d.Id, d => result.Database.Add(d));
            ReadList<MachineDef>(result, directory, MachinesFile, d => d.Id, d => result.Database.Add(d));
            ReadList<UpgradeDef>(result, directory, UpgradesFile, d => d.Id, d => result.Database.Add(d));
            ReadList<MachineLineDef>(result, directory, MachineLinesFile, d => d.Id, d => result.Database.Add(d));
            ReadList<OutsideDef>(result, directory, OutsideFile, d => d.Id, d => result.Database.Add(d));
            ReadList<CanopyDef>(result, directory, CanopiesFile, d => d.Id, d => result.Database.Add(d));
            ReadList<LookDef>(result, directory, LooksFile, d => d.Id, d => result.Database.Add(d));
            ReadList<LampDef>(result, directory, LampsFile, d => d.Id, d => result.Database.Add(d));
            ReadList<DarkDef>(result, directory, LightFile, d => d.Id, d => result.Database.Add(d));
            ReadList<MarketDef>(result, directory, MarketFile, d => d.Id, d => result.Database.Add(d));
            ReadList<AwardDef>(result, directory, AwardsFile, d => d.Id, d => result.Database.Add(d));
            ReadList<BeltDef>(result, directory, BeltsFile, d => d.Id, d => result.Database.Add(d));
            ReadList<SectorDef>(result, directory, SectorsFile, d => d.Id, d => result.Database.Add(d));
            ReadList<OrderDef>(result, directory, OrdersFile, d => d.Id, d => result.Database.Add(d));
            ReadList<CrewDef>(result, directory, CrewFile, d => d.Id, d => result.Database.Add(d));
            ReadList<CosmeticDef>(result, directory, CosmeticsFile, d => d.Id, d => result.Database.Add(d));
            ReadList<ActDef>(result, directory, ActsFile, d => d.Id, d => result.Database.Add(d));

            ContentValidator.Validate(result);
            return result;
        }

        static void ReadList<T>(ContentLoadResult result, string dir, string file,
            Func<T, string> idOf, Action<T> add) where T : class
        {
            string path = Path.Combine(dir, file);
            if (!File.Exists(path))
            {
                result.Error(file, "Datei fehlt");
                return;
            }

            List<T> list;
            try
            {
                string text = File.ReadAllText(path);
                result.Database.Mix(text);
                list = JsonConvert.DeserializeObject<List<T>>(text);
            }
            catch (Exception e)
            {
                result.Error(file, "JSON ist kaputt: " + e.Message);
                return;
            }

            if (list == null)
            {
                result.Error(file, "Datei enthaelt keine Liste");
                return;
            }

            var seen = new HashSet<string>();
            for (int i = 0; i < list.Count; i++)
            {
                var entry = list[i];
                if (entry == null)
                {
                    result.Error(file, "Eintrag " + i + " ist leer");
                    continue;
                }
                string id = idOf(entry);
                if (string.IsNullOrEmpty(id))
                {
                    result.Error(file, "Eintrag " + i + " hat keine Id");
                    continue;
                }
                if (!seen.Add(id))
                {
                    result.Error(file, "Id doppelt: " + id);
                    continue;
                }
                add(entry);
            }
        }
    }
}
