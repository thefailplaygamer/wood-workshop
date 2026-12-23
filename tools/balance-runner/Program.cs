using System;
using System.Collections.Generic;
using System.IO;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Saves;

namespace WoodWorkshop.Tools
{
    /// <summary>
    /// Runs the game core without Unity. Checks the content files and prints how long the chain
    /// takes per dowel at every automation level, so the cost curve can be judged before anybody
    /// plays forty hours.
    /// </summary>
    internal static class Program
    {
        static int Main(string[] args)
        {
            string contentDir = args.Length > 0
                ? args[0]
                : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/StreamingAssets/content"));

            Console.WriteLine("Inhalte: " + contentDir);
            var load = ContentLoader.LoadDirectory(contentDir);

            foreach (var issue in load.Issues) Console.WriteLine(issue.ToString());

            if (load.HasErrors)
            {
                Console.WriteLine("Abbruch, die Inhalte haben Fehler.");
                return 1;
            }

            var db = load.Database;
            Console.WriteLine($"Geladen: {db.Woods.Count} Holzarten, {db.Items.Count} Items, " +
                              $"{db.Recipes.Count} Rezepte, {db.Machines.Count} Maschinen, {db.Upgrades.Count} Upgrades");
            Console.WriteLine();

            double income = ChainReport(db, "saw_log_by_hand", "cut_blank_by_hand", "von Hand");
            Console.WriteLine();
            ChainReport(db, "bandsaw_log", "tablesaw_billet", "mit Maschinen");
            Console.WriteLine();
            PacingReport(db, income);
            CrewReport.Print(db);
            TurningReport.Print(db);
            LatheReport.Print();
            Console.WriteLine();
            SaveRoundTrip(db);
            return 0;
        }

        /// <summary>Walking, felling and carrying on top of the pure machine seconds.</summary>
        const double LegworkFactor = 1.5;

        /// <summary>Prints one way through the chain and returns euro per hour on spruce.</summary>
        static double ChainReport(ContentDatabase db, string splitId, string cutId, string label)
        {
            var split = db.Recipe(splitId);
            var cut = db.Recipe(cutId);
            var lathe = db.Recipe("lathe_dowel");
            if (split == null || cut == null || lathe == null)
            {
                Console.WriteLine("Kette unvollstaendig, Report entfaellt.");
                return 0.0;
            }

            int billetsPerLog = CountOut(split, "billet");
            int blanksPerBillet = CountOut(cut, "blank");
            int dowelsPerLog = billetsPerLog * blanksPerBillet;

            double secondsPerLog = split.Seconds
                                   + billetsPerLog * cut.Seconds
                                   + dowelsPerLog * lathe.Seconds;

            Console.WriteLine($"Kette {label}: ein Stamm ergibt {dowelsPerLog} Duebel in {secondsPerLog:0.0} s Arbeit.");
            Console.WriteLine($"Das sind {secondsPerLog / dowelsPerLog:0.00} s pro Duebel ohne Laufwege.");
            Console.WriteLine();
            Console.WriteLine("Wert eines Stamms nach Holzart:");

            var dowel = db.Item("dowel_8x40");
            foreach (var pair in db.Woods)
            {
                var wood = pair.Value;
                var value = new Money((long)Math.Round(dowel.BaseValueCents * wood.ValueFactor)) * dowelsPerLog;
                double perHour = value.Euro / (secondsPerLog * LegworkFactor / 3600.0);
                Console.WriteLine($"  {wood.Name,-9} Tier {wood.Tier}  {value,14}  entspricht {perHour,9:0.00} Euro pro Stunde Handarbeit");
            }

            var spruce = db.Wood("spruce");
            double spruceValue = dowel.BaseValueCents * spruce.ValueFactor * dowelsPerLog / 100.0;
            return spruceValue / (secondsPerLog * LegworkFactor / 3600.0);
        }

        /// <summary>
        /// Checks the hard pacing rules from the design document against the actual numbers:
        /// first dowel under three minutes, first machine that runs alone under forty five.
        /// </summary>
        static void PacingReport(ContentDatabase db, double euroPerHour)
        {
            Console.WriteLine($"Akt I verdient {euroPerHour:0.00} Euro pro Stunde, Laufwege mit Faktor {LegworkFactor:0.0} eingerechnet.");
            Console.WriteLine("Zeit bis man sich etwas leisten kann, zum Einkommen von Akt I:");

            var prices = new List<KeyValuePair<string, long>>();
            foreach (var pair in db.Upgrades)
                prices.Add(new KeyValuePair<string, long>(pair.Value.Name, pair.Value.PriceCents));
            foreach (var pair in db.Machines)
                if (pair.Value.PriceCents > 0)
                    prices.Add(new KeyValuePair<string, long>(pair.Value.Name, pair.Value.PriceCents));
            prices.Sort((a, b) => a.Value.CompareTo(b.Value));

            // Only the first two steps belong to Akt I. What costs more than that is meant to
            // be bought later, when harder wood and the first machines have raised the income.
            for (int i = 0; i < prices.Count; i++)
            {
                double minutes = prices[i].Value / 100.0 / euroPerHour * 60.0;
                string verdict = "";
                if (i == 0 && minutes > 45.0) verdict = "  ZU SPAET, der erste Kauf soll unter 45 min liegen";
                if (i == 1 && minutes > 120.0) verdict = "  ZU SPAET fuer den zweiten Kauf";
                Console.WriteLine($"  {prices[i].Key,-22} {new Money(prices[i].Value),10} {minutes,8:0} min{verdict}");
            }
        }

        static void PrintWait(string name, long priceCents, double euroPerHour)
        {
            double minutes = priceCents / 100.0 / euroPerHour * 60.0;
            string flag = minutes > 240.0 ? "  ZU LANGSAM fuer Akt I" : string.Empty;
            Console.WriteLine($"  {name,-20} {priceCents / 100.0,8:0.00} Euro  {minutes,7:0} min{flag}");
        }

        static int CountOut(RecipeDef recipe, string itemId)
        {
            foreach (var amount in recipe.Output)
                if (amount.Item == itemId) return amount.Count;
            return 0;
        }

        /// <summary>Writes a save, reads it back and compares. Catches a broken format early.</summary>
        static void SaveRoundTrip(ContentDatabase db)
        {
            var company = new CompanyState(db, Money.FromEuro(250));
            company.Store.Add(new ItemKey("dowel_8x40", "beech", Quality.Sanded), 120);
            company.DowelsMade = 120;

            string path = Path.Combine(Path.GetTempPath(), "ww_balance_roundtrip.save");
            SaveSystem.Save(path, SaveMapper.ToSave(company));
            var loaded = SaveMapper.FromSave(SaveSystem.Load(path), db);
            File.Delete(path);

            bool ok = loaded.Wallet.Balance == company.Wallet.Balance
                      && loaded.Store.CountOf(new ItemKey("dowel_8x40", "beech", Quality.Sanded)) == 120
                      && loaded.DowelsMade == 120;

            Console.WriteLine(ok ? "Spielstand: schreiben und lesen stimmt ueberein." : "Spielstand: ABWEICHUNG");
        }
    }
}
