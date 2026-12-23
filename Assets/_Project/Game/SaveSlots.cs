using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Saves;

namespace WoodWorkshop.Game
{
    /// <summary>One line about a save, enough to pick one from a list.</summary>
    public struct SlotInfo
    {
        public string Name;
        public string Company;
        public Money Money;
        public long Dowels;
        public long Ticks;
        public DateTime When;

        /// <summary>False when the file is there but cannot be read.</summary>
        public bool Readable;

        /// <summary>Playing time out of the tick count, which is what the clock counted.</summary>
        public string Played
        {
            get
            {
                long minutes = Ticks / 600;
                if (minutes < 60) return minutes + " min";
                return (minutes / 60) + " h " + (minutes % 60) + " min";
            }
        }

        public string Date => When.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Several saves instead of the one file. A slot is a file in the save folder, its name is
    /// the file name, and the list is what the folder holds. No index file, because an index
    /// that disagrees with the folder is worse than no index.
    ///
    /// Deleting moves the file into a bin next door. Nobody loses twenty hours to a mouse slip.
    /// </summary>
    public static class SaveSlots
    {
        public const string Extension = ".save";

        /// <summary>The name the game used before there were slots.</summary>
        public const string FirstName = "company_01";

        /// <summary>A test run has a folder of its own and never even looks into the real one.</summary>
        public static string Folder => Path.Combine(
            GameRuntime.UnderTest ? Path.Combine(Application.temporaryCachePath, "Tests")
                                  : Application.persistentDataPath, "Saves");
        public static string Bin => Path.Combine(Folder, "Papierkorb");

        public static string PathOf(string name) => Path.Combine(Folder, Clean(name) + Extension);

        public static bool Exists(string name) => File.Exists(PathOf(name));

        /// <summary>Every readable and unreadable save, the one worked on last at the top.</summary>
        public static List<SlotInfo> List()
        {
            var found = new List<SlotInfo>();

            try
            {
                if (!Directory.Exists(Folder)) return found;

                foreach (var file in Directory.GetFiles(Folder, "*" + Extension))
                    found.Add(Peek(Path.GetFileNameWithoutExtension(file)));
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError("[Save] Ordner nicht lesbar: " + e.Message);
            }

            found.Sort((a, b) => b.When.CompareTo(a.When));
            return found;
        }

        /// <summary>What is in that save, without loading it into the game.</summary>
        public static SlotInfo Peek(string name)
        {
            string path = PathOf(name);
            var slot = new SlotInfo { Name = Clean(name), Company = Clean(name) };

            try
            {
                slot.When = File.GetLastWriteTime(path);

                var data = SaveSystem.Open(path);
                if (data == null) return slot;

                slot.Company = string.IsNullOrEmpty(data.CompanyName) ? slot.Name : data.CompanyName;
                slot.Money = new Money(data.MoneyCents);
                slot.Dowels = data.DowelsSold;
                slot.Ticks = data.Tick;
                slot.Readable = true;
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError("[Save] " + name + " nicht lesbar: " + e.Message);
            }

            return slot;
        }

        /// <summary>The save worked on last, or null when the folder is empty.</summary>
        public static string Newest()
        {
            var all = List();
            return all.Count == 0 ? null : all[0].Name;
        }

        /// <summary>
        /// A name that no save carries yet. "Werkstatt" becomes "Werkstatt 2" and so on, so a
        /// new game can never land on top of an old one.
        /// </summary>
        public static string FreeName(string wish)
        {
            string wanted = Clean(wish);
            if (!Exists(wanted)) return wanted;

            for (int number = 2; number < 1000; number++)
            {
                string tried = wanted + " " + number;
                if (!Exists(tried)) return tried;
            }

            return wanted + " " + DateTime.Now.ToString("HHmmss", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Into the bin, together with the rotating backups. Returns where it went, or null
        /// when there was nothing to move.
        /// </summary>
        public static string Discard(string name)
        {
            string path = PathOf(name);
            if (!File.Exists(path)) return null;

            try
            {
                Directory.CreateDirectory(Bin);

                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                string target = Path.Combine(Bin, Clean(name) + " " + stamp + Extension);
                File.Move(path, target);

                foreach (var extra in new[] { ".bak1", ".bak2", ".bak3", ".vorher" })
                    if (File.Exists(path + extra))
                        File.Move(path + extra, target + extra);

                return target;
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError("[Save] " + name + " nicht verschiebbar: " + e.Message);
                return null;
            }
        }

        /// <summary>
        /// A file name and nothing else. Letters, digits, spaces and the two harmless signs
        /// stay, everything that could point at another folder goes.
        /// </summary>
        public static string Clean(string wish)
        {
            if (string.IsNullOrEmpty(wish)) return Lang.T("save.default");

            var text = new StringBuilder(wish.Length);
            foreach (char c in wish.Trim())
            {
                if (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_') text.Append(c);
                if (text.Length >= 24) break;
            }

            string clean = text.ToString().Trim();
            return clean.Length == 0 ? Lang.T("save.default") : clean;
        }
    }
}
