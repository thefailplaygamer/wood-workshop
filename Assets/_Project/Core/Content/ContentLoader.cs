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
        public const string RecipesFile = "recipes.json";
        public const string MachinesFile = "machines.json";
        public const string UpgradesFile = "upgrades.json";
        public const string BeltsFile = "belts.json";

        public static ContentLoadResult LoadDirectory(string directory)
        {
            var result = new ContentLoadResult();

            if (!Directory.Exists(directory))
            {
                result.Error("content", "Ordner fehlt: " + directory);
                return result;
            }

            ReadList<WoodDef>(result, directory, WoodsFile, d => d.Id, d => result.Database.Add(d));
            ReadList<ItemDef>(result, directory, ItemsFile, d => d.Id, d => result.Database.Add(d));
            ReadList<RecipeDef>(result, directory, RecipesFile, d => d.Id, d => result.Database.Add(d));
            ReadList<MachineDef>(result, directory, MachinesFile, d => d.Id, d => result.Database.Add(d));
            ReadList<UpgradeDef>(result, directory, UpgradesFile, d => d.Id, d => result.Database.Add(d));
            ReadList<BeltDef>(result, directory, BeltsFile, d => d.Id, d => result.Database.Add(d));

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
