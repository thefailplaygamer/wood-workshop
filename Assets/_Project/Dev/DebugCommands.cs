using System.Globalization;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;

namespace WoodWorkshop.Dev
{
    /// <summary>
    /// Every command that exists. Rule for the whole project: a new feature brings its own
    /// command, so it can be reached without playing up to it.
    /// </summary>
    public static class DebugCommands
    {
        public static void RegisterAll()
        {
            CommandRegistry.Add("help", "help", "Listet alle Befehle", (args, console) =>
            {
                foreach (var command in CommandRegistry.Commands)
                    console.Print("  " + command.Usage.PadRight(28) + command.Help);
            });

            CommandRegistry.Add("clear", "clear", "Leert die Ausgabe", (args, console) => console.Clear());

            CommandRegistry.Add("money", "money <betrag|+betrag>", "Setzt oder erhoeht das Konto", (args, console) =>
            {
                var company = Company(console);
                if (company == null) return;
                if (args.Length == 0)
                {
                    console.Print("Konto: " + company.Wallet.Balance);
                    return;
                }

                bool add = args[0].StartsWith("+");
                double euro;
                if (!double.TryParse(args[0].TrimStart('+'), NumberStyles.Float, CultureInfo.InvariantCulture, out euro))
                {
                    console.Print("Keine Zahl: " + args[0]);
                    return;
                }

                company.Cheated = true;
                if (add) company.Wallet.Earn(Money.FromEuro(euro));
                else company.Wallet.SetBalance(Money.FromEuro(euro));
                console.Print("Konto: " + company.Wallet.Balance);
            });

            CommandRegistry.Add("give", "give <item> [holz] [anzahl]", "Legt Gegenstaende hin oder ins Lager", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null || args.Length == 0) { console.Print("give <item> [holz] [anzahl]"); return; }

                string itemId = args[0];
                if (runtime.Content.Item(itemId) == null) { console.Print("Unbekanntes Item: " + itemId); return; }

                string woodId = null;
                int count = 1;
                for (int i = 1; i < args.Length; i++)
                {
                    if (runtime.Content.Wood(args[i]) != null) woodId = args[i];
                    else int.TryParse(args[i], out count);
                }
                if (count < 1) count = 1;

                var key = new ItemKey(itemId, woodId);
                runtime.Company.Cheated = true;

                if (count == 1 && Bootstrap.Player != null)
                {
                    var head = Bootstrap.Player.Head;
                    Vector3 at = head.position + head.forward * 1.1f;
                    RaycastHit hit;
                    if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out hit, 8f)) at = hit.point + Vector3.up * 0.2f;
                    ItemFactory.Spawn(key, at, Bootstrap.WorldRoot);
                    console.Print("Hingelegt: " + runtime.Content.DisplayName(key));
                    return;
                }

                int left = runtime.Company.Store.Add(key, count);
                console.Print("Ins Lager: " + (count - left) + " x " + runtime.Content.DisplayName(key) +
                              (left > 0 ? ", " + left + " passten nicht" : string.Empty));
            });

            CommandRegistry.Add("items", "items", "Listet alle Item-Ids", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null) return;
                foreach (var pair in runtime.Content.Items)
                    console.Print("  " + pair.Key.PadRight(14) + pair.Value.Name + ", " +
                                  new Money(pair.Value.BaseValueCents) + ", Stapel " + pair.Value.StackSize);
            });

            CommandRegistry.Add("woods", "woods", "Listet alle Holzarten", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null) return;
                foreach (var pair in runtime.Content.Woods)
                    console.Print("  " + pair.Key.PadRight(10) + pair.Value.Name + ", Haerte " +
                                  pair.Value.Hardness.ToString("0.00", CultureInfo.InvariantCulture) +
                                  ", Wert x" + pair.Value.ValueFactor.ToString("0.00", CultureInfo.InvariantCulture) +
                                  ", Tier " + pair.Value.Tier);
            });

            CommandRegistry.Add("store", "store", "Zeigt das Lager", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null) return;
                var total = Money.Zero;
                foreach (var slot in runtime.Company.Store.Used())
                {
                    var value = Pricing.ValueOf(slot.Key, runtime.Content, slot.Count);
                    total += value;
                    console.Print("  " + slot.Count.ToString().PadLeft(5) + " x " +
                                  runtime.Content.DisplayName(slot.Key).PadRight(26) + value);
                }
                console.Print("Lagerwert: " + total);
            });

            CommandRegistry.Add("timescale", "timescale [faktor]", "Zeitraffer fuer die Fabrik", (args, console) =>
            {
                var company = Company(console);
                if (company == null) return;
                if (args.Length == 0)
                {
                    console.Print("timescale " + company.Clock.TimeScale.ToString("0.##", CultureInfo.InvariantCulture));
                    return;
                }

                double factor;
                if (!double.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out factor))
                {
                    console.Print("Keine Zahl: " + args[0]);
                    return;
                }

                company.Clock.TimeScale = factor;
                if (factor > 1.0) company.Cheated = true;
                console.Print("timescale " + company.Clock.TimeScale.ToString("0.##", CultureInfo.InvariantCulture));
            });

            CommandRegistry.Add("unlock", "unlock <upgrade|all>", "Schaltet Upgrades ohne Kosten frei", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null || args.Length == 0) return;
                runtime.Company.Cheated = true;

                if (args[0] == "all")
                {
                    foreach (var pair in runtime.Content.Upgrades) runtime.Company.UnlockedUpgrades.Add(pair.Key);
                    console.Print("Alle " + runtime.Content.Upgrades.Count + " Upgrades frei");
                    return;
                }

                if (runtime.Content.Upgrade(args[0]) == null) { console.Print("Unbekannt: " + args[0]); return; }
                runtime.Company.UnlockedUpgrades.Add(args[0]);
                console.Print("Frei: " + args[0]);
            });

            CommandRegistry.Add("scenario", "scenario early|mid|late", "Setzt einen Teststand", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null || args.Length == 0) { console.Print("scenario early|mid|late"); return; }
                var company = runtime.Company;
                company.Cheated = true;
                company.Store.Clear();

                switch (args[0])
                {
                    case "early":
                        company.Wallet.SetBalance(Money.FromEuro(25));
                        company.Store.Add(new ItemKey("blank", "spruce"), 20);
                        break;
                    case "mid":
                        company.Wallet.SetBalance(Money.FromEuro(400));
                        company.Store.Add(new ItemKey("dowel_8x40", "beech", Quality.Sanded), 600);
                        company.UnlockedWoods.Add("beech");
                        foreach (var pair in runtime.Content.Upgrades) company.UnlockedUpgrades.Add(pair.Key);
                        break;
                    case "late":
                        company.Wallet.SetBalance(Money.FromEuro(12000));
                        company.Store.Add(new ItemKey("dowel_8x40", "oak", Quality.Waxed), 4000);
                        company.UnlockedWoods.Add("beech");
                        company.UnlockedWoods.Add("oak");
                        foreach (var pair in runtime.Content.Upgrades) company.UnlockedUpgrades.Add(pair.Key);
                        break;
                    default:
                        console.Print("early, mid oder late");
                        return;
                }
                console.Print("Teststand " + args[0] + ", Konto " + company.Wallet.Balance);
            });

            CommandRegistry.Add("content", "content", "Laedt die JSON-Dateien neu", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null) return;
                runtime.ReloadContent();
                foreach (var issue in runtime.LoadResult.Issues) console.Print("  " + issue);
                console.Print("Neu geladen, " + runtime.Content.Count + " Eintraege");
            });

            CommandRegistry.Add("save", "save", "Schreibt den Spielstand", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null) return;
                runtime.SaveNow();
                console.Print(runtime.SavePath);
            });

            CommandRegistry.Add("load", "load", "Liest den Spielstand", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null) return;
                console.Print(runtime.TryLoad() ? "Geladen" : "Kein Spielstand da");
            });

            CommandRegistry.Add("stats", "stats", "Zahlen der Firma", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null) return;
                var c = runtime.Company;
                console.Print("Firma:      " + c.CompanyName + (c.Cheated ? "  (Sandbox)" : string.Empty));
                console.Print("Konto:      " + c.Wallet.Balance + ", eingenommen " + c.Wallet.TotalEarned);
                console.Print("Lager:      " + c.Store.TotalItems + " Teile");
                console.Print("Takt:       " + c.Clock.Tick + " Schritte, " +
                              (c.Clock.Seconds / 60.0).ToString("0.0", CultureInfo.InvariantCulture) + " min Spielzeit");
                console.Print("Duebel:     " + c.DowelsMade + " gemacht, " + c.DowelsSold + " verkauft");
                console.Print("Baeume:     " + c.TreesFelled);
                console.Print("Upgrades:   " + c.UnlockedUpgrades.Count + " von " + runtime.Content.Upgrades.Count);
            });

            CommandRegistry.Add("tp", "tp <x> <y> <z>", "Setzt den Spieler um", (args, console) =>
            {
                if (Bootstrap.Player == null || args.Length < 3) return;
                float x, y, z;
                if (!float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
                    !float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
                    !float.TryParse(args[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                {
                    console.Print("tp <x> <y> <z>");
                    return;
                }

                var body = Bootstrap.Player.GetComponent<CharacterController>();
                if (body != null) body.enabled = false;
                Bootstrap.Player.transform.position = new Vector3(x, y, z);
                if (body != null) body.enabled = true;
                console.Print("Position " + Bootstrap.Player.transform.position);
            });
        }

        static CompanyState Company(DebugConsole console)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null)
            {
                console.Print("Kein laufendes Spiel");
                return null;
            }
            return runtime.Company;
        }
    }
}
