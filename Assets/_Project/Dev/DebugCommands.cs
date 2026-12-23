using System.Globalization;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Core.Production;
using WoodWorkshop.Game;

namespace WoodWorkshop.Dev
{
    /// <summary>
    /// Every command that exists. Rule for the whole project: a new feature brings its own
    /// command, so it can be reached without playing up to it.
    /// </summary>
    public static class DebugCommands
    {
        /// <summary>A number from the command line, dot or comma, never a crash.</summary>
        static double Number(string text)
        {
            double value;
            if (string.IsNullOrEmpty(text)) return 0.0;
            text = text.Replace(',', '.');
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                ? value : 0.0;
        }

        static string Fingerprint()
        {
            var runtime = GameRuntime.Instance;
            return runtime != null && runtime.Content != null ? runtime.Content.Fingerprint : "leer";
        }

        public static void RegisterAll()
        {
            CommandRegistry.Add("help", "help", "Listet alle Befehle", (args, console) =>
            {
                foreach (var command in CommandRegistry.Commands)
                    console.Print("  " + command.Usage.PadRight(28) + command.Help);
            });

            CommandRegistry.Add("clear", "clear", "Leert die Ausgabe", (args, console) => console.Clear());

            CommandRegistry.Add("menu",
                "menu <titel|pause|einstellungen|hosten|anheuern|neu|staende|zu>",
                "Oeffnet eine Seite des Hauptmenues",
                (args, console) =>
                {
                    var open = GameFlow.OpenPage;
                    if (open == null)
                    {
                        console.Print("Kein Menue im Spiel");
                        return;
                    }

                    string page = args.Length > 0 ? args[0].ToLowerInvariant() : "titel";
                    if (!open(page))
                    {
                        console.Print("Seiten: titel, pause, einstellungen, hosten, anheuern, neu, staende, zu");
                        return;
                    }

                    console.Print("Menue: " + page);
                });

            CommandRegistry.Add("net",
                "net <host [steam]|join <adresse|code>|code|leave|status|lag <ms>|fakeclients <n>>",
                "Werkstatt aufmachen, beitreten oder die Leitung aergern", (args, console) =>
            {
                var net = NetGame.Instance;
                if (net == null)
                {
                    console.Print("Das Netz steht noch nicht");
                    return;
                }

                if (args.Length == 0)
                {
                    console.Print(net.Status());
                    return;
                }

                switch (args[0])
                {
                    case "host":
                        if (args.Length > 1 && args[1] == "steam")
                            net.StartHostingOnSteam(args.Length > 2 ? args[2] : "Meister");
                        else
                            net.StartHosting(args.Length > 1 ? args[1] : "Meister");
                        console.Print(net.Status());
                        return;

                    case "code":
                        console.Print(string.IsNullOrEmpty(net.Code)
                            ? "Kein Code, erst hosten"
                            : "Code: " + net.Code);
                        return;

                    case "join":
                        if (args.Length < 2)
                        {
                            console.Print("net join 192.168.1.20, net join ABCDE-FGHJK oder net join <Steam-Code>");
                            return;
                        }
                        net.JoinAt(args[1], args.Length > 2 ? args[2] : "Geselle");
                        console.Print(net.Status());
                        return;

                    case "leave":
                        net.Close();
                        console.Print("Allein in der Werkstatt");
                        return;

                    case "status":
                        console.Print(net.Status());
                        console.Print("Inhalt: " + Fingerprint());
                        console.Print("Benannte Dinge: " + NetThings.Count);
                        return;

                    case "lag":
                    {
                        double ms = args.Length > 1 ? Number(args[1]) : 0.0;
                        double loss = args.Length > 2 ? Number(args[2]) / 100.0 : 0.0;
                        net.SetLag(ms / 1000.0, loss);
                        return;
                    }

                    case "fakeclients":
                    {
                        int count = args.Length > 1 ? (int)Number(args[1]) : 1;
                        net.AddFakes(Mathf.Clamp(count, 1, 9));
                        console.Print(net.Status());
                        return;
                    }
                }

                console.Print("net host, net host steam, net join <adresse oder code>, net code, net leave, net status, net lag <ms>, net fakeclients <n>");
            });

            CommandRegistry.Add("open", "open <kiste|regal|stapel|stand|haendler|bau>",
                "Oeffnet ein Fenster von hier aus", (args, console) =>
            {
                if (args.Length == 0)
                {
                    console.Print("open kiste, regal, stapel, stand, haendler oder bau");
                    return;
                }

                switch (args[0])
                {
                    case "kiste":
                        var crate = Box("crate");
                        if (crate != null) crate.Interact(null);
                        console.Print(crate != null ? "Kiste offen" : "Keine Kiste da");
                        return;
                    case "regal":
                        var rack = Box("shelves");
                        if (rack != null) rack.Interact(null);
                        console.Print(rack != null ? "Regal offen" : "Kein Regal da");
                        return;
                    case "stapel":
                        var pile = Box("woodpile");
                        if (pile != null) pile.Interact(null);
                        console.Print(pile != null ? "Holzstapel offen" : "Kein Stapel da");
                        return;
                    case "stand":
                        var stand = Object.FindFirstObjectByType<SalesStand>();
                        if (stand != null) stand.Interact(null);
                        console.Print(stand != null ? "Stand offen" : "Kein Stand da");
                        return;
                    case "haendler":
                    case "tafel":
                        var shop = Object.FindFirstObjectByType<Shop>();
                        if (shop != null) shop.Interact(null);
                        console.Print(shop != null ? "Haendler offen" : "Kein Haendler da");
                        return;
                    case "bau":
                        BuildMenu.Show();
                        console.Print(BuildMenu.Open ? "Baumenue offen" : "Geht gerade nicht");
                        return;
                    default:
                        console.Print("Unbekannt: " + args[0]);
                        return;
                }
            });

            CommandRegistry.Add("ton", "ton [name]", "Spielt einen Ton, ohne Namen die Liste", (args, console) =>
            {
                var where = Camera.main != null ? Camera.main.transform.position : Vector3.zero;

                if (args.Length == 0)
                {
                    console.Print("Ordner: " + SoundFiles.Folder);
                    foreach (var name in Sounds.Names)
                    {
                        var from = Sounds.Where(name);
                        console.Print("  " + name.PadRight(12) +
                                      (from == Sounds.From.File ? "eigene Datei"
                                       : from == Sounds.From.Shipped ? "Aufnahme" : "geschrieben"));
                    }
                    console.Print("  " + "werk".PadRight(12) + "Maschinen: " +
                                  (Sounds.Where("work") == Sounds.From.Written ? "geschrieben" : "Aufnahme"));
                    return;
                }

                if (args[0] == "neu")
                {
                    Sounds.Reload();
                    console.Print("Toene neu geladen");
                    return;
                }

                var clip = args[0] == "werk" ? Sounds.Work("machine", 3) : Sounds.ByName(args[0]);
                if (clip == null)
                {
                    console.Print("Kein Ton mit dem Namen");
                    return;
                }

                Sounds.Play(clip, where, 1f);
                console.Print(args[0] + " gespielt");
            });

            CommandRegistry.Add("lose", "lose [weg|<item> <anzahl>]",
                "Zeigt, was auf dem Boden liegt, raeumt es weg oder legt etwas dazu", (args, console) =>
            {
                var company = Company(console);
                var player = Bootstrap.Player;
                if (company == null || player == null) return;

                if (args.Length > 0 && args[0] == "weg")
                {
                    console.Print(company.Ground.Count + " Haufen weggeraeumt");
                    company.Ground.Clear();
                    return;
                }

                if (args.Length > 0)
                {
                    int count = args.Length > 1 ? (int)Number(args[1]) : 1;
                    var item = GameRuntime.Instance.Content.Item(args[0]);
                    if (item == null) { console.Print("Unbekannt: " + args[0]); return; }

                    var at = player.transform.position + player.transform.forward;
                    company.Cheated = true;
                    company.Ground.Put(new ItemKey(args[0], item.HasWood ? "spruce" : null),
                                       Mathf.Max(count, 1), at.x, at.y + 0.3f, at.z);
                }

                foreach (var thing in company.Ground.All)
                    console.Print(thing.Id + "  " + thing.Count + " " + thing.Key + "  bei " +
                                  thing.X.ToString("0.0") + " / " + thing.Z.ToString("0.0"));

                console.Print(company.Ground.Count + " von " + Core.World.Ground.Most + " Haufen");
            });

            CommandRegistry.Add("baeume", "baeume [grow]", "Zeigt nachwachsende Baeume oder laesst sie fertig wachsen", (args, console) =>
            {
                var grove = Grove.Instance;
                if (grove == null)
                {
                    console.Print("Kein Wald da");
                    return;
                }

                if (args.Length > 0 && args[0] == "grow")
                {
                    console.Print(grove.RushAll() + " Baeume ausgewachsen");
                    return;
                }

                int trees = Object.FindObjectsByType<FellableTree>(FindObjectsSortMode.None).Length;
                console.Print(trees + " Baeume stehen, " + grove.Growing + " wachsen nach");
            });

            CommandRegistry.Add("werkzeug", "werkzeug", "Legt Axt, Beitel und Saege in den Rucksack", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                var company = Company(console);
                if (company == null || runtime == null) return;

                company.Cheated = true;
                foreach (var id in new[] { "axe", "chisel", "handsaw" })
                {
                    if (runtime.Content.Item(id) == null) continue;
                    var key = new ItemKey(id, null);
                    if (company.Owns(id)) continue;
                    if (company.PickUp(key, 1) > 0) company.Store.Add(key, 1);
                }

                company.Pack.SelectFilled();
                console.Print("Werkzeug da. Axt muss in der Hand sein, der Rest reicht im Rucksack");
            });

            CommandRegistry.Add("takt", "takt", "Zeigt den Takt von dem, was man ansieht", (args, console) =>
            {
                var tree = Interactor.Target as FellableTree;
                if (tree != null)
                {
                    console.Print("Baum: Stufe " + tree.Hits + ", Band " +
                                  (tree.SweetHalf * 200f).ToString("0") + " Prozent" +
                                  (tree.Started ? "" : ", noch nicht angefangen"));
                    return;
                }

                var station = Interactor.Target as HandStation;
                if (station != null)
                {
                    console.Print(station.Label + ": " + station.Move +
                                  ", Stufe " + station.Bar.Level +
                                  ", Fortschritt " + (station.Progress * 100f).ToString("0") + " Prozent");
                    return;
                }

                console.Print("Nichts im Blick, das einen Takt hat");
            });

            CommandRegistry.Add("pack", "pack [item] [holz] [anzahl]", "Zeigt oder fuellt den Rucksack", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                var company = Company(console);
                if (company == null || runtime == null) return;

                if (args.Length == 0)
                {
                    console.Print("Last " + company.Pack.Weight.ToString("0.0") + " von " +
                                  company.CarryLimit.ToString("0.0") + ", Fach " + (company.Pack.Selected + 1));
                    for (int i = 0; i < PlayerPack.SlotCount; i++)
                    {
                        var slot = company.Pack.Items.Slot(i);
                        if (slot.IsEmpty) continue;
                        console.Print("  " + (i + 1) + ": " + runtime.Content.DisplayName(slot.Key) + " x" + slot.Count);
                    }
                    return;
                }

                string wood = args.Length > 1 ? args[1] : "spruce";
                int count = 1;
                if (args.Length > 2 && !int.TryParse(args[2], out count)) count = 1;

                var item = runtime.Content.Item(args[0]);
                if (item == null)
                {
                    console.Print("Unbekannt: " + args[0]);
                    return;
                }

                company.Cheated = true;
                int left = company.PickUp(new ItemKey(args[0], item.HasWood ? wood : null), count);
                company.Pack.SelectFilled();
                console.Print(left > 0 ? (count - left) + " eingepackt, " + left + " zu schwer" : count + " eingepackt");
            });

            CommandRegistry.Add("limit", "limit <zahl>", "Setzt das Traggewicht", (args, console) =>
            {
                var company = Company(console);
                if (company == null) return;

                float value;
                if (args.Length == 0 ||
                    !float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                {
                    console.Print("Traggewicht: " + company.CarryLimit.ToString("0.0"));
                    return;
                }

                company.Cheated = true;
                company.Pack.BaseLimit = Mathf.Max(0.5f, value);
                console.Print("Traggewicht: " + company.CarryLimit.ToString("0.0"));
            });

            CommandRegistry.Add("stand", "stand [sell]", "Zeigt den Verkaufsstand oder verkauft", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                var company = Company(console);
                if (company == null || runtime == null) return;

                if (args.Length > 0 && args[0] == "sell")
                {
                    var earned = SalesStand.Sell();
                    console.Print(earned.Cents > 0 ? "Verkauft fuer " + earned : "Nichts ausgelegt");
                    return;
                }

                if (company.Stand.TotalItems == 0)
                {
                    console.Print("Stand ist leer");
                    return;
                }

                foreach (var slot in company.Stand.Used())
                    console.Print("  " + runtime.Content.DisplayName(slot.Key) + " x" + slot.Count +
                                  "   " + Pricing.ValueOf(slot.Key, runtime.Content, slot.Count));
                console.Print("Zusammen " + SalesStand.Value(runtime));
            });

            CommandRegistry.Add("input", "input", "Zeigt Achsen und angeschlossene Geraete", (args, console) =>
            {
                console.Print("Horizontal " + Input.GetAxisRaw("Horizontal").ToString("0.00") +
                              "   Vertical " + Input.GetAxisRaw("Vertical").ToString("0.00") +
                              "   (werden nicht mehr zum Laufen benutzt)");
                var sticks = Input.GetJoystickNames();
                if (sticks.Length == 0)
                {
                    console.Print("Kein Joystick angemeldet");
                    return;
                }
                for (int i = 0; i < sticks.Length; i++)
                {
                    string name = string.IsNullOrEmpty(sticks[i]) ? "leerer Steckplatz" : sticks[i];
                    console.Print("  Joystick " + (i + 1) + ": " + name);
                }
            });

            CommandRegistry.Add("fell", "fell", "Faellt den naechsten Baum sofort", (args, console) =>
            {
                var player = Bootstrap.Player;
                if (player == null)
                {
                    console.Print("Kein Spieler da");
                    return;
                }

                FellableTree closest = null;
                float best = float.MaxValue;
                foreach (var tree in Object.FindObjectsByType<FellableTree>(FindObjectsSortMode.None))
                {
                    float distance = Vector3.Distance(player.transform.position, tree.transform.position);
                    if (distance >= best) continue;
                    best = distance;
                    closest = tree;
                }

                if (closest == null)
                {
                    console.Print("Kein Baum mehr da");
                    return;
                }

                closest.Health = 0.1f;
                closest.Interact(player);
                console.Print("Baum in " + best.ToString("0.0") + " m faellt");
            });

            CommandRegistry.Add("turn", "turn [anzahl]", "Dreht Duebel ohne Minispiel", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                var company = Company(console);
                if (company == null || runtime == null) return;

                int count = 1;
                if (args.Length > 0 && !int.TryParse(args[0], out count)) count = 1;
                if (count < 1) count = 1;

                var recipe = runtime.Content.Recipe("lathe_dowel");
                if (recipe == null)
                {
                    console.Print("Rezept lathe_dowel fehlt");
                    return;
                }

                company.Cheated = true;
                for (int i = 0; i < count; i++)
                {
                    company.Store.Add(new ItemKey("dowel_8x40", "spruce", Quality.Raw), 1);
                    company.DowelsMade++;
                }
                console.Print(count + " Duebel ins Lager");
            });

            CommandRegistry.Add("buy", "buy <id>", "Kauft ein Upgrade", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                var company = Company(console);
                if (company == null || runtime == null) return;

                if (args.Length == 0)
                {
                    foreach (var pair in runtime.Content.Upgrades)
                    {
                        var def = pair.Value;
                        console.Print("  " + def.Id.PadRight(16) + new Money(def.PriceCents).ToString().PadRight(14) +
                                      (company.IsUnlocked(def.Id) ? "gekauft" : def.Effect + " x" + def.Value));
                    }
                    return;
                }

                var wanted = runtime.Content.Upgrade(args[0]);
                if (wanted == null)
                {
                    console.Print("Unbekannt: " + args[0]);
                    return;
                }

                console.Print(company.TryBuyUpgrade(wanted) ? wanted.Name + " gekauft" : "Geht nicht, Geld oder Voraussetzung fehlt");
            });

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

                    // The rooms are not built here. Everything at once would put four rooms
                    // and a ramp in the yard before anybody could look, and "raum alles" is
                    // the command for that.
                    console.Print("Alle " + runtime.Content.Upgrades.Count + " Upgrades frei, raum alles baut sie");
                    return;
                }

                if (runtime.Content.Upgrade(args[0]) == null) { console.Print("Unbekannt: " + args[0]); return; }
                runtime.Company.UnlockedUpgrades.Add(args[0]);

                // A room that was bought has to stand there now, not after the next purchase.
                WorldBuilder.Fit(runtime);
                console.Print("Frei: " + args[0]);
            });

            CommandRegistry.Add("groesse",
                                "groesse [liste|<nummer> <6x30..20x80>]",
                                "Ruestet eine Maschine auf eine Duebelgroesse um",
                                (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null) return;

                var company = runtime.Company;

                if (args.Length == 0 || args[0] == "liste")
                {
                    for (int i = 0; i < company.Factory.Count; i++)
                    {
                        var machine = company.Factory.At(i);
                        var def = runtime.Content.Machine(machine.KindId);

                        if (!Core.Production.Factory.Allows(runtime.Content, def, "20x80")
                            && !Core.Production.Factory.Allows(runtime.Content, def, "6x30")) continue;

                        console.Print(i + ": " + (def != null ? def.Display : machine.KindId)
                                      + " auf " + (string.IsNullOrEmpty(machine.SizeId)
                                                   ? "wie geliefert" : machine.SizeId));
                    }

                    var all = runtime.Content.Sizes;
                    string line = "";
                    for (int i = 0; i < all.Count; i++) line += (i > 0 ? " " : "") + all[i].Id;
                    console.Print("Groessen: " + line);
                    return;
                }

                int which;
                if (args.Length < 2 || !int.TryParse(args[0], out which))
                {
                    console.Print("groesse <nummer> <6x30..20x80>");
                    return;
                }

                if (runtime.Content.Size(args[1]) == null)
                {
                    console.Print("Keine Groesse: " + args[1]);
                    return;
                }

                console.Print(Shop.Turn(company, runtime.Content, which, args[1])
                              ? "Maschine " + which + " dreht jetzt " + args[1]
                              : "Diese Maschine kann das nicht");
            });

            CommandRegistry.Add("raum",
                                "raum anbau|scheune|halle|halle2|halle3|saegewerk|hof|grund|alles",
                                "Baut eine Ausbaustufe sofort",
                                (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null) return;

                string[] wanted;

                switch (args.Length > 0 ? args[0] : "")
                {
                    case "anbau": wanted = new[] { WorldBuilder.Annex }; break;
                    case "scheune": wanted = new[] { WorldBuilder.BarnRoom }; break;
                    case "halle":
                        wanted = new[] { WorldBuilder.Annex, WorldBuilder.BarnRoom, WorldBuilder.BigHall };
                        break;
                    case "halle2":
                        wanted = new[]
                        {
                            WorldBuilder.Annex, WorldBuilder.BarnRoom, WorldBuilder.BigHall,
                            WorldBuilder.HallTwo
                        };
                        break;
                    case "halle3":
                        wanted = new[]
                        {
                            WorldBuilder.Annex, WorldBuilder.BarnRoom, WorldBuilder.BigHall,
                            WorldBuilder.HallTwo, WorldBuilder.YardPaved, WorldBuilder.GroundNorth,
                            WorldBuilder.HallThree
                        };
                        break;
                    case "saegewerk":
                        wanted = new[]
                        {
                            WorldBuilder.Annex, WorldBuilder.BarnRoom, WorldBuilder.BigHall,
                            WorldBuilder.HallTwo, WorldBuilder.YardPaved, WorldBuilder.GroundNorth,
                            WorldBuilder.HallThree, WorldBuilder.GroundEast,
                            Upgrades.Deck, WorldBuilder.Sawmill
                        };
                        break;
                    case "hof":
                        wanted = new[] { WorldBuilder.YardPaved };
                        break;
                    case "grund":
                        wanted = new[]
                        {
                            WorldBuilder.YardPaved, WorldBuilder.GroundNorth, WorldBuilder.GroundEast
                        };
                        break;
                    case "alles":
                        wanted = new[]
                        {
                            WorldBuilder.Annex, WorldBuilder.BarnRoom, WorldBuilder.BigHall,
                            WorldBuilder.HallTwo, WorldBuilder.Shelves,
                            WorldBuilder.YardPaved, WorldBuilder.GroundNorth, WorldBuilder.GroundEast,
                            WorldBuilder.HallThree, Upgrades.Deck, WorldBuilder.Sawmill
                        };
                        break;
                    default:
                        console.Print("anbau, scheune, halle, halle2, halle3, saegewerk, hof, " +
                                      "grund oder alles");
                        return;
                }

                runtime.Company.Cheated = true;

                for (int i = 0; i < wanted.Length; i++) runtime.Company.UnlockedUpgrades.Add(wanted[i]);

                WorldBuilder.Fit(runtime);
                console.Print("Gebaut: " + string.Join(", ", wanted));
            });


            CommandRegistry.Add("boden", "boden [bauen|hier|maschine|band|weg]",
                                "Baut den Zwischenboden, prueft ihn und stellt eine Maschine hinauf",
                                (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null || runtime.Company == null) return;

                var company = runtime.Company;
                string what = args.Length > 0 ? args[0].ToLowerInvariant() : "hier";

                if (what == "bauen")
                {
                    company.Cheated = true;

                    string[] wanted =
                    {
                        WorldBuilder.Annex, WorldBuilder.BarnRoom, WorldBuilder.BigHall,
                        WorldBuilder.HallTwo, WorldBuilder.YardPaved, WorldBuilder.GroundNorth,
                        WorldBuilder.HallThree, Core.Production.Upgrades.Deck
                    };

                    for (int i = 0; i < wanted.Length; i++) company.UnlockedUpgrades.Add(wanted[i]);

                    WorldBuilder.Fit(runtime);
                    company.Factory.Moved();
                    console.Print("Stahl steht, der Boden liegt. Die Treppe ist an der Westwand.");
                    return;
                }

                if (what == "weg")
                {
                    company.UnlockedUpgrades.Remove(Core.Production.Upgrades.Deck);

                    foreach (var machine in company.Factory.All)
                        if (machine.Level != Core.Simulation.Walk.Ground)
                            machine.Level = Core.Simulation.Walk.Ground;

                    WorldBuilder.Fit(runtime);
                    company.Factory.Moved();
                    console.Print("Der Boden ist weg, alles steht wieder unten.");
                    return;
                }

                if (what == "band")
                {
                    if (!company.Deckbuilt) { console.Print("Erst boden bauen"); return; }

                    var belts = company.Conveyors;
                    float edge = WorldBuilder.DeckArea.y - WorldBuilder.DeckArea.w / 2f;
                    string note;

                    // Below: a tapped belt out of the store, then the lift at the deck edge.
                    var feed = belts.Place(runtime.Content, company.Factory, "motor_belt",
                                           -2f, edge - 1.9f, 0f, 0.9f,
                                           Core.Simulation.Walk.Ground, out note);
                    if (feed == null) { console.Print("Unten ging nichts: " + Core.Lang.T(note)); return; }
                    feed.Tap = true;

                    var hoist = belts.Place(runtime.Content, company.Factory, "lift",
                                            -2f, edge - 0.55f, 0f, 0.9f,
                                            Core.Simulation.Walk.Ground, out note);
                    if (hoist == null) { console.Print("Der Aufzug ging nicht: " + Core.Lang.T(note)); return; }

                    // Above: one section on the deck, pointing away from the edge.
                    var top = belts.Place(runtime.Content, company.Factory, "motor_belt",
                                          -2f, edge + 0.95f, 0f,
                                          WorldBuilder.DeckTop + 0.9f,
                                          Core.Simulation.Walk.Deck, out note);
                    if (top == null) { console.Print("Oben ging nichts: " + Core.Lang.T(note)); return; }

                    company.Factory.Moved();
                    console.Print("Band, Aufzug und Band oben stehen bei x -2, z " +
                                  edge.ToString("0.0") + ".");
                    console.Print("Der untere Abschnitt zapft das Lager an.");
                    return;
                }

                if (what == "maschine")
                {
                    if (!company.Deckbuilt) { console.Print("Erst boden bauen"); return; }

                    var def = runtime.Content.Machine("hand_saw");
                    foreach (var pair in runtime.Content.Machines)
                        if (pair.Value.PriceCents > 0) { def = pair.Value; break; }

                    if (def == null) { console.Print("Keine Maschine im Inhalt"); return; }

                    string note;
                    var up = company.Factory.Place(runtime.Content, def.Id, 2f,
                                                  WorldBuilder.DeckArea.y, 0f,
                                                  Core.Simulation.Walk.Deck, out note);

                    company.Factory.Moved();
                    console.Print(up != null
                                  ? "Oben steht jetzt: " + def.Id
                                  : "Ging nicht: " + Core.Lang.T(note));
                    return;
                }

                var floor = company.Floor;
                var player = Bootstrap.Player;
                var at = player != null ? player.transform.position : Vector3.zero;

                int open = 0;
                for (int row = 0; row < floor.Rows; row++)
                    for (int column = 0; column < floor.Columns; column++)
                        if (floor.Open(column, row, Core.Simulation.Walk.Deck)) open++;

                int stairs = 0;
                for (int row = 0; row < floor.Rows; row++)
                    for (int column = 0; column < floor.Columns; column++)
                        if (floor.Stair(column, row)) stairs++;

                console.Print("Stahl gekauft: " + (company.Deckbuilt ? "ja" : "nein"));
                console.Print("Begehbar oben: " + open + " Felder, Treppenfelder: " + stairs);
                console.Print("Du stehst auf Hoehe " + at.y.ToString("0.0") + ", also " +
                              (at.y > WorldBuilder.DeckTop - 1f ? "oben" : "unten"));

                int up2 = 0;
                foreach (var machine in company.Factory.All)
                    if (machine.Level == Core.Simulation.Walk.Deck) up2++;

                console.Print("Maschinen oben: " + up2);
                console.Print("Zu haben: bauen, maschine, band, weg");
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

                WorldBuilder.Fit(runtime);
                console.Print("Teststand " + args[0] + ", Konto " + company.Wallet.Balance);
            });

            CommandRegistry.Add("maschine",
                "maschine [liste|<kennung>|fuellen|wartung|weg|strom <kw>|ruesten [linie]]",
                "Stellt Maschinen hin, fuellt sie und prueft Verschleiss",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null || runtime.Company == null) return;

                    var company = runtime.Company;
                    var factory = company.Factory;
                    string what = args.Length > 0 ? args[0].ToLowerInvariant() : "liste";

                    // Whatever is closest to the player is what the short commands mean.
                    var player = Bootstrap.Player;
                    var at = player != null ? player.transform.position : Vector3.zero;
                    var near = factory.Nearest(at.x, at.z, 4f);

                    switch (what)
                    {
                        case "liste":
                            if (factory.Count == 0)
                            {
                                console.Print("Keine Maschine in der Werkstatt");
                                console.Print("Zu haben: " + Kinds(runtime));
                                return;
                            }

                            for (int i = 0; i < factory.Count; i++)
                            {
                                var machine = factory.At(i);
                                var def = runtime.Content.Machine(machine.KindId);

                                console.Print(i + "  " + machine.KindId +
                                              "  bei " + machine.X.ToString("0.0") + " / " +
                                              machine.Z.ToString("0.0") +
                                              "  " + MachineThing.Says(machine, def) +
                                              "  Verschleiss " +
                                              (def != null ? (int)(machine.Wear(def) * 100f) : 0) + "%");
                            }

                            console.Print("Strom " + factory.PowerUse.ToString("0.0") + " von " +
                                          factory.PowerSupply.ToString("0.0") + " kW");
                            return;

                        case "fuellen":
                        {
                            if (near == null)
                            {
                                console.Print("Keine Maschine in Reichweite");
                                return;
                            }

                            var def = runtime.Content.Machine(near.KindId);
                            int put = Feed(runtime, near, def);
                            company.Cheated = true;
                            console.Print(put + " Teile hineingelegt");
                            return;
                        }

                        case "wartung":
                            if (near == null)
                            {
                                console.Print("Keine Maschine in Reichweite");
                                return;
                            }

                            near.Service();
                            console.Print("Gewartet");
                            return;

                        case "weg":
                        {
                            if (near == null)
                            {
                                console.Print("Keine Maschine in Reichweite");
                                return;
                            }

                            string note;
                            console.Print(company.Scrap(near, out note) ? "Weggestellt" : Core.Lang.T(note));
                            return;
                        }

                        case "ruesten":
                        {
                            if (near == null)
                            {
                                console.Print("Keine Maschine in Reichweite");
                                return;
                            }

                            var def = runtime.Content.Machine(near.KindId);

                            if (!Upgrades.Takes(def))
                            {
                                console.Print("Handarbeit wird nicht aufgeruestet");
                                return;
                            }

                            // Without a line it only reports, which is what you want while
                            // looking at a machine and wondering what it has.
                            if (args.Length < 2)
                            {
                                foreach (var line in Upgrades.Lines)
                                {
                                    long next = Upgrades.Price(runtime.Content, def, near, line);
                                    console.Print("  " + line.PadRight(6) +
                                                  "Stufe " + Upgrades.StepOf(near, line) +
                                                  " von " + Upgrades.Top(runtime.Content, line) +
                                                  (next > 0 ? "   naechste " + next + " Cent" : "   fertig"));
                                }

                                console.Print("Takt mal " + Upgrades.Pace(runtime.Content, near).ToString("0.00") +
                                              ", Umruesten mal " + Upgrades.Guided(runtime.Content, near).ToString("0.00") +
                                              ", Faecher " + Upgrades.Slots(runtime.Content, def, near, false) +
                                              " / " + Upgrades.Slots(runtime.Content, def, near, true));
                                return;
                            }

                            string which = args[1].ToLowerInvariant();
                            if (System.Array.IndexOf(Upgrades.Lines, which) < 0)
                            {
                                console.Print("Linien: " + string.Join(", ", Upgrades.Lines));
                                return;
                            }

                            int top = Upgrades.Top(runtime.Content, which);
                            if (Upgrades.StepOf(near, which) >= top)
                            {
                                console.Print(which + " steht schon auf " + top);
                                return;
                            }

                            // Free of charge, like everything else in here.
                            switch (which)
                            {
                                case Upgrades.Drive: near.Drive++; break;
                                case Upgrades.Guide: near.Guide++; break;
                                default: near.Store++; break;
                            }

                            Upgrades.Fit(runtime.Content, def, near);
                            company.Cheated = true;
                            console.Print(which + " jetzt auf Stufe " + Upgrades.StepOf(near, which));
                            return;
                        }

                        case "strom":
                        {
                            float kilowatts;
                            if (args.Length < 2 || !float.TryParse(args[1], out kilowatts))
                            {
                                console.Print("maschine strom <kw>");
                                return;
                            }

                            factory.PowerSupply = kilowatts;
                            company.Cheated = true;
                            console.Print("Anschluss " + kilowatts.ToString("0.0") + " kW, haelt bis zum Laden");
                            return;
                        }

                        default:
                        {
                            var def = runtime.Content.Machine(args[0]);
                            if (def == null)
                            {
                                console.Print("Unbekannt. Zu haben: " + Kinds(runtime));
                                return;
                            }

                            // Free of charge and right in front of the player, that is the
                            // point of the console.
                            var head = player != null ? player.transform.forward : Vector3.forward;
                            head.y = 0f;
                            if (head.sqrMagnitude < 0.01f) head = Vector3.forward;
                            head.Normalize();

                            var spot = at + head * 2f;

                            float x, z;
                            if (!factory.FreeSpotNear(runtime.Content, def.Id, spot.x, spot.z, 0f, out x, out z))
                            {
                                console.Print("Kein Platz dafuer");
                                return;
                            }

                            string note;
                            var made = factory.Place(runtime.Content, def.Id, x, z, 0f, out note);
                            if (made == null)
                            {
                                console.Print(Core.Lang.T(note));
                                return;
                            }

                            company.Cheated = true;
                            console.Print(def.Name + " steht bei " + x.ToString("0.0") + " / " +
                                          z.ToString("0.0"));
                            return;
                        }
                    }
                });

            CommandRegistry.Add("vordach", "vordach [liste|klein|gross|weg]",
                                "Stellt ein Vordach vor den Spieler oder nimmt es weg",
                                (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null || runtime.Company == null) return;

                var company = runtime.Company;
                var roofs = company.Roofs;

                var player = Bootstrap.Player;
                var at = player != null ? player.transform.position : Vector3.zero;

                string what = args.Length > 0 ? args[0].ToLowerInvariant() : "liste";

                if (what == "liste")
                {
                    if (roofs.Count == 0)
                    {
                        console.Print("Kein Vordach im Hof");
                        console.Print("Zu haben: klein, gross");
                        return;
                    }

                    for (int i = 0; i < roofs.Count; i++)
                    {
                        var one = roofs.At(i);
                        console.Print("  " + one.KindId + " bei " + one.X.ToString("0.0") + " / " +
                                      one.Z.ToString("0.0"));
                    }

                    console.Print("Unter Dach, wo du stehst: " +
                                  (WorldBuilder.Shelters(at.x, at.z) ? "ja" : "nein"));
                    return;
                }

                if (what == "weg")
                {
                    var near = roofs.Nearest(at.x, at.z, 6f);
                    if (near == null)
                    {
                        console.Print("Kein Vordach in Reichweite");
                        return;
                    }

                    string note;
                    console.Print(company.Unroof(near, out note) ? "Weggenommen" : Core.Lang.T(note));
                    WorldBuilder.Fit(runtime);
                    return;
                }

                string kind = what == "gross" ? "canopy_large" : "canopy_small";
                var def = runtime.Content.Canopy(kind);
                if (def == null)
                {
                    console.Print("So ein Dach gibt es nicht");
                    return;
                }

                var head = player != null ? player.transform.forward : Vector3.forward;
                head.y = 0f;
                if (head.sqrMagnitude < 0.01f) head = Vector3.forward;
                head.Normalize();

                var spot = at + head * (Mathf.Max(def.SizeX, def.SizeZ) / 2f + 1f);

                // Free of charge, like everything else in here.
                string put;
                var raised = roofs.Put(runtime.Content, kind, spot.x, spot.z, 0f, out put);
                if (raised == null)
                {
                    console.Print(put);
                    return;
                }

                company.Cheated = true;
                WorldBuilder.Fit(runtime);
                console.Print(kind + " steht bei " + raised.X.ToString("0.0") + " / " +
                              raised.Z.ToString("0.0"));
            });

            CommandRegistry.Add("licht", "licht [liste|lampe|strahler|weg|halle]",
                                "Stellt eine Lampe vor den Spieler, nimmt sie weg oder verkabelt alle Raeume",
                                (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null || runtime.Company == null) return;

                var company = runtime.Company;
                var lamps = company.Lights;

                var player = Bootstrap.Player;
                var at = player != null ? player.transform.position : Vector3.zero;

                string what = args.Length > 0 ? args[0].ToLowerInvariant() : "liste";

                if (what == "liste")
                {
                    if (lamps.Count == 0) console.Print("Keine Lampe aufgestellt");

                    for (int i = 0; i < lamps.Count; i++)
                    {
                        var one = lamps.At(i);
                        console.Print("  " + one.KindId + " bei " + one.X.ToString("0.0") + " / " +
                                      one.Z.ToString("0.0"));
                    }

                    console.Print("Hell, wo du stehst: " +
                                  (WorldBuilder.Lamplit(at.x, at.z) ? "ja" : "nein"));
                    console.Print("Zu haben: lampe, strahler, halle");
                    return;
                }

                if (what == "weg")
                {
                    var near = lamps.Nearest(at.x, at.z, 6f);
                    if (near == null)
                    {
                        console.Print("Keine Lampe in Reichweite");
                        return;
                    }

                    string note;
                    console.Print(company.Unlight(near, out note) ? "Weggenommen" : Core.Lang.T(note));
                    WorldBuilder.Fit(runtime);
                    return;
                }

                if (what == "halle")
                {
                    company.UnlockedUpgrades.Add(WorldBuilder.HallLights);
                    company.Cheated = true;
                    WorldBuilder.Fit(runtime);
                    console.Print("Alle Raeume sind verkabelt");
                    return;
                }

                string kind = what == "strahler" ? "lamp_flood" : "lamp_work";
                if (runtime.Content.Lamp(kind) == null)
                {
                    console.Print("So eine Lampe gibt es nicht");
                    return;
                }

                var head = player != null ? player.transform.forward : Vector3.forward;
                head.y = 0f;
                if (head.sqrMagnitude < 0.01f) head = Vector3.forward;
                head.Normalize();

                var spot = at + head * 1.2f;

                // Free of charge, like everything else in here.
                string put;
                var lit = lamps.Put(runtime.Content, kind, spot.x, spot.z, out put);
                if (lit == null)
                {
                    console.Print(put);
                    return;
                }

                company.Cheated = true;
                WorldBuilder.Fit(runtime);
                console.Print(kind + " steht bei " + lit.X.ToString("0.0") + " / " +
                              lit.Z.ToString("0.0"));
            });

            CommandRegistry.Add("erfolge", "erfolge [liste|zahlen|alles|<kennung>|weg]",
                                "Zeigt die Erfolge und die Zahlen dahinter, haengt einen an oder raeumt alle weg",
                                (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null || runtime.Company == null) return;

                var company = runtime.Company;
                var awards = runtime.Content != null ? runtime.Content.Awards : null;

                string what = args.Length > 0 ? args[0].ToLowerInvariant() : "liste";

                if (what == "zahlen")
                {
                    var names = Core.Progress.Scores.All;

                    for (int i = 0; i < names.Length; i++)
                        console.Print("  " + names[i] + ": " +
                                      Core.Progress.Scores.Of(company, names[i]));

                    return;
                }

                if (what == "liste")
                {
                    console.Print("Erfolge: " + company.Awards.Count + " von " +
                                  (awards != null ? awards.Count : 0));

                    for (int i = 0; awards != null && i < awards.Count; i++)
                    {
                        var def = awards[i];
                        if (def == null) continue;

                        console.Print("  " + (company.Awards.Has(def.Id) ? "x " : "  ") + def.Id +
                                      "  " + Core.Progress.Scores.Of(company, def.Need) + " / " +
                                      def.Amount + " " + def.Need);
                    }

                    console.Print("Zu haben: zahlen, alles, weg, <kennung>");
                    return;
                }

                if (what == "weg")
                {
                    company.Awards.Clear();
                    company.Cheated = true;
                    console.Print("Alle Erfolge weggeraeumt");
                    return;
                }

                if (what == "alles")
                {
                    for (int i = 0; awards != null && i < awards.Count; i++)
                        if (awards[i] != null) company.Awards.Adopt(awards[i].Id, company.Clock.Tick);

                    company.Cheated = true;
                    console.Print("Alle Erfolge angehaengt");
                    return;
                }

                var one = runtime.Content != null ? runtime.Content.Award(args[0]) : null;
                if (one == null)
                {
                    console.Print("So einen Erfolg gibt es nicht");
                    return;
                }

                company.Awards.Adopt(one.Id, company.Clock.Tick);
                company.Cheated = true;
                console.Print(one.Id + " angehaengt");
            });

            CommandRegistry.Add("wege", "wege [hier|kiste|<x> <z>]",
                                "Sagt, ob der Platz begehbar ist, und laeuft einen Weg zur Probe ab",
                                (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null || runtime.Company == null) return;

                var floor = runtime.Company.Floor;

                var player = Bootstrap.Player;
                var at = player != null ? player.transform.position : Vector3.zero;

                string what = args.Length > 0 ? args[0].ToLowerInvariant() : "hier";

                if (what == "hier")
                {
                    int open = 0;

                    for (int row = 0; row < floor.Rows; row++)
                        for (int column = 0; column < floor.Columns; column++)
                            if (floor.Open(column, row)) open++;

                    console.Print("Gitter: " + floor.Columns + " mal " + floor.Rows + ", davon " +
                                  open + " begehbar");
                    console.Print("Begehbar, wo du stehst: " +
                                  (floor.Open(floor.ColumnOf(at.x), floor.RowOf(at.z)) ? "ja" : "nein"));

                    float spotX, spotZ;
                    if (floor.Spot(at.x, at.z, out spotX, out spotZ))
                    {
                        console.Print("Naechster Standplatz: " + spotX.ToString("0.0") + " / " +
                                      spotZ.ToString("0.0"));
                    }

                    console.Print("Zu haben: kiste, <x> <z>");
                    return;
                }

                float toX = 2.3f;
                float toZ = 0f;

                if (what != "kiste")
                {
                    if (args.Length < 2 ||
                        !float.TryParse(args[0], System.Globalization.NumberStyles.Float,
                                        System.Globalization.CultureInfo.InvariantCulture, out toX) ||
                        !float.TryParse(args[1], System.Globalization.NumberStyles.Float,
                                        System.Globalization.CultureInfo.InvariantCulture, out toZ))
                    {
                        console.Print("Zwei Zahlen, zum Beispiel: wege -14.5 0");
                        return;
                    }
                }

                var way = floor.Find(at.x, at.z, toX, toZ);

                if (way == null)
                {
                    console.Print("Kein Weg dorthin");
                    return;
                }

                console.Print("Weg ueber " + way.Count + " Punkte nach " + toX.ToString("0.0") +
                              " / " + toZ.ToString("0.0"));

                for (int i = 0; i < way.Count; i++)
                {
                    console.Print("  " + way[i].X.ToString("0.0") + " / " + way[i].Z.ToString("0.0"));
                }
            });

            CommandRegistry.Add("band",
                "band [liste|<kennung>|auflegen|sortieren <item>|weg|kette]",
                "Legt Transportabschnitte hin und baut eine Linie zum Ausprobieren",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null || runtime.Company == null) return;

                    var company = runtime.Company;
                    var belts = company.Conveyors;
                    string what = args.Length > 0 ? args[0].ToLowerInvariant() : "liste";

                    var player = Bootstrap.Player;
                    var at = player != null ? player.transform.position : Vector3.zero;
                    var near = belts.Nearest(at.x, at.z, 3f);

                    switch (what)
                    {
                        case "liste":
                            if (belts.Count == 0)
                            {
                                console.Print("Kein Abschnitt in der Werkstatt");
                                console.Print("Zu haben: " + BeltKinds(runtime));
                                return;
                            }

                            for (int i = 0; i < belts.Count; i++)
                            {
                                var belt = belts.At(i);

                                console.Print(i + "  " + belt.KindId +
                                              "  bei " + belt.X.ToString("0.0") + " / " +
                                              belt.Z.ToString("0.0") +
                                              "  Hoehe " + belt.Height.ToString("0.00") +
                                              "  " + BeltThing.Says(belt) +
                                              "  " + belt.Pieces + " Teile" +
                                              (string.IsNullOrEmpty(belt.Wanted)
                                               ? "" : "  -> " + belt.Wanted));
                            }

                            console.Print("Baender ziehen " + belts.PowerUse.ToString("0.0") + " kW");
                            return;

                        case "auflegen":
                        {
                            if (near == null)
                            {
                                console.Print("Kein Abschnitt in Reichweite");
                                return;
                            }

                            int left = belts.PutOn(runtime.Content, near,
                                                   new ItemKey("billet", "spruce"), 2);
                            company.Cheated = true;
                            console.Print(left == 0 ? "Liegt drauf" : "Kein Platz drauf");
                            return;
                        }

                        case "sortieren":
                        {
                            if (near == null)
                            {
                                console.Print("Kein Abschnitt in Reichweite");
                                return;
                            }

                            var kind = runtime.Content.Belt(near.KindId);
                            if (kind == null || kind.Junction != Junction.Sort)
                            {
                                console.Print("Das ist kein Sortierer");
                                return;
                            }

                            string wish = args.Length > 1 ? args[1] : "";

                            if (wish.Length > 0 && runtime.Content.Item(wish) == null)
                            {
                                console.Print("Unbekannter Gegenstand: " + wish);
                                return;
                            }

                            near.Wanted = wish;
                            console.Print(BeltThing.Filter(near, runtime));
                            return;
                        }

                        case "weg":
                        {
                            if (near == null)
                            {
                                console.Print("Kein Abschnitt in Reichweite");
                                return;
                            }

                            string note;
                            console.Print(company.ScrapBelt(near, out note) ? "Weggeraeumt" : Core.Lang.T(note));
                            return;
                        }

                        case "kette":
                        {
                            // A whole line without playing up to it, in the second hall where
                            // nothing is in its way: a saw that feeds itself, a belt and the
                            // next machine at the end of it.
                            company.Cheated = true;
                            company.UnlockedUpgrades.Add(WorldBuilder.HallTwo);
                            company.UnlockedUpgrades.Add("power_box");
                            company.UnlockedUpgrades.Add("power_strong");
                            company.Fitting();
                            WorldBuilder.Fit(runtime);

                            string note;
                            var saw = company.Factory.Place(runtime.Content, "bandsaw_feed",
                                                            -9.3f, 2.1f, 180f, out note);
                            var next = saw == null ? null
                                     : company.Factory.Place(runtime.Content, "flute_press",
                                                             -9.3f, -2.2f, 180f, out note);
                            if (next == null)
                            {
                                console.Print("Die Maschinen passen nicht hin: " + Core.Lang.T(note));
                                return;
                            }

                            saw.Input.Add(new ItemKey("log", "spruce"), 4);

                            float fx, fz;
                            saw.Outlet(runtime.Content.Machine(saw.KindId), out fx, out fz);

                            var band = runtime.Content.Belt("motor_belt");
                            company.Wallet.Earn(Core.Economy.Money.FromEuro(1000));
                            if (company.TryBuyBeltRun(band, fx, fz, fx, fz - 3f, Belts.TableHeight,
                                                       false, out note) <= 0)
                            {
                                console.Print("Das Band passt nicht hin: " + Core.Lang.T(note));
                                return;
                            }

                            console.Print("Saege, Band und die naechste Maschine, in der zweiten Halle.");
                            return;
                        }

                        default:
                        {
                            var def = runtime.Content.Belt(args[0]);
                            if (def == null)
                            {
                                console.Print("Unbekannt. Zu haben: " + BeltKinds(runtime));
                                return;
                            }

                            var head = player != null ? player.transform.forward : Vector3.forward;
                            head.y = 0f;
                            if (head.sqrMagnitude < 0.01f) head = Vector3.forward;
                            head.Normalize();

                            var spot = at + head * 2f;

                            float x, z;
                            if (!belts.FreeSpotNear(runtime.Content, company.Factory, def,
                                                    spot.x, spot.z, 0f, 0.9f, out x, out z))
                            {
                                console.Print("Kein Platz dafuer");
                                return;
                            }

                            string note;
                            var laid = belts.Place(runtime.Content, company.Factory, def.Id,
                                                   x, z, 0f, 0.9f, out note);
                            if (laid == null)
                            {
                                console.Print(Core.Lang.T(note));
                                return;
                            }

                            company.Cheated = true;
                            console.Print(def.Name + " liegt bei " + x.ToString("0.0") + " / " +
                                          z.ToString("0.0"));
                            return;
                        }
                    }
                });

            CommandRegistry.Add("language",
                "language [<code>|keys]",
                "Switches the language or lists the keys nobody translated",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null) return;

                    if (args.Length < 1)
                    {
                        console.Print("Now: " + Lang.Current + ", " + Lang.Count + " words");
                        console.Print("There: " + string.Join(", ", runtime.Tongues.ToArray()));
                        return;
                    }

                    if (args[0].ToLowerInvariant() == "keys")
                    {
                        // Keys without a word in the chosen language. On English this is empty
                        // by definition, which is the point of English being the ground.
                        var table = ContentLoader.LoadLanguage(runtime.ContentPath, Lang.Current);
                        int open = 0;

                        foreach (string key in Lang.Keys)
                        {
                            if (table.ContainsKey(key)) continue;
                            console.Print("  " + key);
                            open++;
                        }

                        console.Print(open == 0 ? "Nothing open" : open + " without a word");
                        return;
                    }

                    string code = args[0].ToLowerInvariant();
                    if (!runtime.Tongues.Contains(code))
                    {
                        console.Print("No file for " + code + ". There: " +
                                      string.Join(", ", runtime.Tongues.ToArray()));
                        return;
                    }

                    Settings.Language = code;
                    Settings.Save();
                    runtime.Speak(code);
                    console.Print("Now: " + Lang.Current + ", " + Lang.Count + " words");
                });

            CommandRegistry.Add("schliff",
                "schliff [<item> <0..1>]",
                "Zeigt oder setzt den Schliff der Werkzeuge",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null || runtime.Company == null) return;

                    var company = runtime.Company;

                    if (args.Length < 2)
                    {
                        foreach (var pair in runtime.Content.Items)
                        {
                            var def = pair.Value;
                            if (def.BluntPerUse <= 0f) continue;

                            console.Print("  " + def.Id.PadRight(10) +
                                          (int)(company.Edge(def.Id) * 100f) + " Prozent");
                        }

                        console.Print("schliff <item> <0..1> setzt einen Wert");
                        return;
                    }

                    string id = args[0];
                    if (runtime.Content.Item(id) == null)
                    {
                        console.Print("Unbekannter Gegenstand: " + id);
                        return;
                    }

                    float wish;
                    if (!float.TryParse(args[1], System.Globalization.NumberStyles.Float,
                                        System.Globalization.CultureInfo.InvariantCulture, out wish))
                    {
                        console.Print("Das ist keine Zahl: " + args[1]);
                        return;
                    }

                    company.SetEdge(id, wish);
                    company.Cheated = true;
                    console.Print(id + " bei " + (int)(company.Edge(id) * 100f) + " Prozent");
                });

            CommandRegistry.Add("wald",
                "wald [<zahl>|sammelplatz|harvester]",
                "Legt den Wald neu aus oder baut die Kette hinein",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null || runtime.Company == null) return;

                    var company = runtime.Company;
                    company.Cheated = true;

                    if (args.Length < 1)
                    {
                        console.Print("Saat " + company.WorldSeed + ", " +
                                      company.Forest.Count + " Stücke Wald, " +
                                      company.Landings.Count + " Sammelplätze");

                        for (int i = 0; i < company.Forest.Count; i++)
                        {
                            var stand = company.Forest.At(i);
                            console.Print("  " + stand.Id + " bei " + (int)stand.X + " " +
                                          (int)stand.Z + ", " + stand.Trees + " Bäume");
                        }

                        return;
                    }

                    string what = args[0];

                    if (what == "sammelplatz" || what == "harvester")
                    {
                        int built = 0;

                        for (int i = 0; i < company.Forest.Count; i++)
                        {
                            var stand = company.Forest.At(i);
                            if (!string.IsNullOrEmpty(stand.Right) && !company.IsUnlocked(stand.Right))
                                continue;

                            var landing = company.Landings.Add(stand.Id, runtime.Content);
                            if (what == "harvester") landing.Harvester = true;

                            built++;
                        }

                        WorldBuilder.Fit(runtime);
                        console.Print(built + " Stücke Wald ausgerüstet");
                        return;
                    }

                    int seed;
                    if (!int.TryParse(what, out seed))
                    {
                        console.Print("Zahl, sammelplatz oder harvester");
                        return;
                    }

                    company.Reseed(seed);
                    company.Landings.Clear();

                    Bootstrap.Rebuild();
                    console.Print("Wald neu ausgelegt mit Saat " + seed);
                });

            CommandRegistry.Add("strecke",
                "strecke <art> <laenge> | strecke zapf",
                "Zieht eine Bandstrecke vom Spieler aus oder schaltet den Anzapf am naechsten Abschnitt",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    var company = runtime != null ? runtime.Company : null;
                    if (company == null)
                    {
                        console.Print("Keine Firma da");
                        return;
                    }

                    if (args.Length > 0 && args[0] == "zapf")
                    {
                        var player = Bootstrap.Player;
                        var at = player != null ? player.transform.position : Vector3.zero;

                        var near = company.Conveyors.Nearest(at.x, at.z, 4f);
                        if (near == null)
                        {
                            console.Print("Kein Abschnitt in der Naehe");
                            return;
                        }

                        near.Tap = !near.Tap;
                        console.Print("Anzapf " + (near.Tap ? "an" : "aus"));
                        return;
                    }

                    if (args.Length < 2)
                    {
                        console.Print("strecke <art> <laenge>");
                        return;
                    }

                    var def = runtime.Content.Belt(args[0]);
                    if (def == null)
                    {
                        console.Print("Die Art gibt es nicht");
                        return;
                    }

                    float metres;
                    if (!float.TryParse(args[1], System.Globalization.NumberStyles.Float,
                                        System.Globalization.CultureInfo.InvariantCulture, out metres))
                    {
                        console.Print("Laenge in Metern");
                        return;
                    }

                    var who = Bootstrap.Player;
                    var from = who != null ? who.transform.position : Vector3.zero;
                    var head = who != null && who.Head != null ? who.Head : null;

                    var ahead = head != null ? head.forward : Vector3.forward;
                    ahead.y = 0f;
                    if (ahead.sqrMagnitude < 0.001f) ahead = Vector3.forward;
                    ahead.Normalize();

                    var start = from + ahead * 1.6f;
                    var end = start + ahead * metres;

                    string note;
                    int placed = company.TryBuyBeltRun(def, start.x, start.z, end.x, end.z,
                                                       Belts.TableHeight, out note);

                    console.Print(placed + " Abschnitte gestellt"
                                  + (note != null ? ", dann: " + note : ""));
                });

            CommandRegistry.Add("fuehrung",
                "fuehrung [<schritt>|aus|an]",
                "Zeigt oder setzt den Schritt der Einfuehrung",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    var company = runtime != null ? runtime.Company : null;
                    if (company == null)
                    {
                        console.Print("Keine Firma da");
                        return;
                    }

                    var guide = company.Guide;

                    if (args.Length == 0)
                    {
                        console.Print("Schritt " + guide.Reached + " von " + Core.FirstDay.Steps +
                                      (guide.Off ? ", abgeschaltet" : "") +
                                      (guide.Line != null ? ": " + Core.Lang.T(guide.Line) : ""));
                        return;
                    }

                    if (args[0] == "aus") { guide.Skip(); console.Print("Fuehrung aus"); return; }

                    if (args[0] == "an")
                    {
                        guide.Off = false;
                        guide.Now = Core.FirstDay.Step.Axe;
                        console.Print("Fuehrung von vorn");
                        return;
                    }

                    int step;
                    if (!int.TryParse(args[0], out step))
                    {
                        console.Print("Zahl, aus oder an");
                        return;
                    }

                    if (step < 0) step = 0;
                    if (step > Core.FirstDay.Steps) step = Core.FirstDay.Steps;

                    guide.Off = false;
                    guide.Now = (Core.FirstDay.Step)step;
                    console.Print("Schritt " + step);
                });

            CommandRegistry.Add("aussehen",
                "aussehen [<zeile>|wuerfel|alles|vorlagen|vorlage <id>|wirkung]",
                "Zeigt oder setzt das Aussehen, nennt die Wirkung der Kleidung oder schaltet alles frei",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    var company = runtime != null ? runtime.Company : null;

                    if (args.Length == 0)
                    {
                        console.Print("Aussehen: " + Settings.Look.Pack());
                        return;
                    }

                    if (args[0] == "alles")
                    {
                        if (company == null)
                        {
                            console.Print("Keine Firma da");
                            return;
                        }

                        // The milestones are company numbers, so opening everything means
                        // setting those numbers, not a list of exceptions somewhere.
                        company.DowelsSold = 5000;
                        company.TreesFelled = 200;
                        company.Reputation = 50;
                        company.Cheated = true;

                        console.Print("Alle Kleidung offen");
                        return;
                    }

                    if (args[0] == "vorlagen")
                    {
                        if (runtime == null)
                        {
                            console.Print("Keine Welt da");
                            return;
                        }

                        foreach (var pair in runtime.Content.Presets)
                            console.Print(pair.Key + "  " + pair.Value.Line);

                        return;
                    }

                    if (args[0] == "wirkung")
                    {
                        if (runtime == null)
                        {
                            console.Print("Keine Welt da");
                            return;
                        }

                        string worn = Settings.Look.Pack();
                        var pieces = Core.Content.Workwear.Worn(runtime.Content, company, worn);

                        if (pieces.Count == 0)
                        {
                            console.Print("Die Kleidung tut nichts");
                            return;
                        }

                        foreach (var piece in pieces)
                            console.Print(piece.Id + ": " + piece.Effect + " " + piece.Value);

                        return;
                    }

                    if (args[0] == "vorlage")
                    {
                        if (runtime == null || args.Length < 2)
                        {
                            console.Print("aussehen vorlage <id>");
                            return;
                        }

                        var preset = runtime.Content.Preset(args[1]);
                        if (preset == null)
                        {
                            console.Print("Keine Vorlage " + args[1]);
                            return;
                        }

                        Settings.Look = Core.Content.Cosmetics.Of(runtime.Content, company, preset);
                        Settings.Save();

                        if (company != null && company.Crew.Me != null)
                            company.Crew.Me.Appearance = Settings.Look.Pack();

                        var wearer = Bootstrap.Player;
                        if (wearer != null) wearer.Rebuild(Settings.Look);

                        console.Print("Aussehen: " + Settings.Look.Pack());
                        return;
                    }

                    if (args[0] == "wuerfel")
                    {
                        var roll = new Core.Look
                        {
                            Build = Random.Range(0, Core.Look.Builds),
                            Skin = Random.Range(0, Core.Look.Skins.Length),
                            Hair = Random.Range(0, Core.Look.Hairs.Length),
                            HairCut = Random.Range(0, Core.Look.Cuts),
                            Beard = Random.Range(0, Core.Look.Beards),
                            Shirt = Random.Range(0, Core.Look.Cloths.Length),
                            Trousers = Random.Range(0, Core.Look.Cloths.Length)
                        };

                        Settings.Look = roll;
                    }
                    else
                    {
                        Settings.Look = Core.Look.Unpack(args[0]);
                    }

                    Settings.Save();

                    if (company != null && company.Crew.Me != null)
                        company.Crew.Me.Appearance = Settings.Look.Pack();

                    var player = Bootstrap.Player;
                    if (player != null) player.Rebuild(Settings.Look);

                    console.Print("Aussehen: " + Settings.Look.Pack());
                });

            CommandRegistry.Add("foto",
                "foto",
                "Legt ein Bild der Ansicht neben den Spielstand",
                (args, console) =>
                {
                    var eye = Camera.main;
                    if (eye == null)
                    {
                        console.Print("Keine Kamera");
                        return;
                    }

                    string file = "werkstatt_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";
                    string path = System.IO.Path.Combine(Application.persistentDataPath, file);

                    ScreenCapture.CaptureScreenshot(path);
                    console.Print(path);
                });

            CommandRegistry.Add("wind",
                "wind [<reichweite>]",
                "Stellt ein, wie weit der Wind in die Bäume greift",
                (args, console) =>
                {
                    if (Wind.Instance == null)
                    {
                        console.Print("Kein Wind, kein Wald");
                        return;
                    }

                    if (args.Length > 0)
                    {
                        float reach;
                        if (!float.TryParse(args[0], System.Globalization.NumberStyles.Float,
                                            System.Globalization.CultureInfo.InvariantCulture, out reach))
                        {
                            console.Print("Zahl erwartet");
                            return;
                        }

                        Wind.Instance.Reach = Mathf.Clamp(reach, 0f, 200f);
                    }

                    console.Print("Wind bis " + Wind.Instance.Reach + " Meter");
                });

            CommandRegistry.Add("rampe",
                "rampe [<ware> <menge>]",
                "Baut die Rampe und legt etwas darauf",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null || runtime.Company == null) return;

                    var company = runtime.Company;
                    company.Cheated = true;

                    if (!company.HasRamp)
                    {
                        company.UnlockedUpgrades.Add(CompanyState.RampUpgrade);
                        company.Fitting();
                        console.Print("Rampe steht im Hof");
                    }

                    if (args.Length > 1)
                    {
                        int pieces;
                        if (!int.TryParse(args[1], out pieces))
                        {
                            console.Print("Das ist keine Menge: " + args[1]);
                            return;
                        }

                        var key = new ItemKey(args[0], "spruce");
                        int left = company.Ramp.Add(key, pieces);
                        console.Print((pieces - left) + " draufgelegt");
                    }

                    console.Print(company.Ramp.TotalItems + " liegen bereit, " +
                                  company.Shipped + " raus fuer " +
                                  new Core.Economy.Money(company.ShippedCents));
                });

            CommandRegistry.Add("markt",
                "markt [liste|runde|abnehmen <ware> <menge>]",
                "Zeigt die Preise und laesst den Handel abnehmen",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null || runtime.Company == null) return;

                    var company = runtime.Company;
                    var market = company.Market;
                    string what = args.Length > 0 ? args[0] : "liste";

                    if (what == "runde")
                    {
                        // Forward to the next round, so the prices can be seen moving without
                        // waiting two hours for it.
                        company.Cheated = true;
                        company.Clock.AdvanceSeconds(Core.Economy.Market.RoundSeconds);
                        market.Refresh(company.Clock);
                        console.Print("Runde " + market.Round);
                        return;
                    }

                    if (what == "abnehmen" && args.Length > 2)
                    {
                        int pieces;
                        if (!int.TryParse(args[2], out pieces))
                        {
                            console.Print("Das ist keine Menge: " + args[2]);
                            return;
                        }

                        company.Cheated = true;
                        market.Took(args[1], pieces);
                        console.Print(args[1] + " zu " +
                                      (int)(market.Factor(args[1], company.Clock) * 100f) + " Prozent");
                        return;
                    }

                    console.Print("Runde " + market.Round);

                    foreach (var pair in runtime.Content.Items)
                    {
                        if (pair.Value.BaseValueCents <= 0) continue;

                        int glut = market.Glut(pair.Key);
                        console.Print("  " + pair.Key.PadRight(14) +
                                      (int)(market.Factor(pair.Key, company.Clock) * 100f) +
                                      " Prozent" + (glut > 0 ? ", " + glut + " abgenommen" : ""));
                    }
                });

            CommandRegistry.Add("verpacken",
                "verpacken [<groesse>]",
                "Stellt die Verpackungsreihe hin und legt Duebel daneben",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null || runtime.Company == null) return;

                    var company = runtime.Company;
                    var player = Bootstrap.Player;
                    if (player == null) return;

                    string size = args.Length > 0 ? args[0] : "8x40";
                    if (runtime.Content.Size(size) == null)
                    {
                        console.Print("Die Groesse kenne ich nicht: " + size);
                        return;
                    }

                    company.Cheated = true;
                    company.Factory.PowerSupply = 30f;

                    var at = player.transform.position;
                    string[] row = { "counting_scale", "bundler", "carton_press", "palletizer" };

                    for (int i = 0; i < row.Length; i++)
                    {
                        string note;
                        var made = company.Factory.Place(runtime.Content, row[i],
                                                        at.x + 2f + i * 2.6f, at.z + 2f, 0f, out note);

                        if (made == null)
                        {
                            console.Print(row[i] + ": " + Core.Lang.T(note));
                            continue;
                        }

                        made.SizeId = size;
                        made.SetSize = size;
                        console.Print(row[i] + " steht, eingestellt auf " + size);
                    }

                    // Enough for one pallet, so the whole row can be watched running once.
                    company.Store.Add(new ItemKey("dowel_" + size, "spruce", Quality.Raw), 10000);
                    console.Print("Zehntausend Duebel liegen im Lager, das ist genau eine Palette");
                });

            CommandRegistry.Add("zeichen",
                "zeichen [liste|setzen <art>|weg]",
                "Setzt Zeichen im Raum und raeumt sie wieder weg",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null || runtime.Company == null) return;

                    var company = runtime.Company;
                    var player = Bootstrap.Player;
                    string what = args.Length > 0 ? args[0] : "liste";

                    if (what == "weg")
                    {
                        company.Marks.Clear();
                        console.Print("Alle Zeichen weg");
                        return;
                    }

                    if (what == "setzen")
                    {
                        if (player == null) return;

                        string kind = args.Length > 1
                                      ? args[1]
                                      : (runtime.Content.MarkKinds.Count > 0
                                         ? runtime.Content.MarkKinds[0].Id : "here");

                        var at = player.transform.position;
                        int level = at.y > WorldBuilder.DeckTop - 1f
                                    ? Core.Simulation.Walk.Deck : Core.Simulation.Walk.Ground;

                        var put = company.Marks.Put(company.Clock, runtime.Content, kind,
                                                    company.Crew.Me.Key, at.x, at.y, at.z, level);

                        console.Print(put != null ? "Zeichen steht: " + kind
                                                  : "Die Art kenne ich nicht: " + kind);
                        return;
                    }

                    var kinds = runtime.Content.MarkKinds;
                    var ids = new string[kinds.Count];
                    for (int i = 0; i < kinds.Count; i++) ids[i] = kinds[i].Id;

                    console.Print("Arten: " + string.Join(", ", ids));
                    console.Print(company.Marks.Count + " Zeichen stehen, hoechstens " +
                                  Core.Marks.Most + ", je Person " + Core.Marks.Each);

                    var marks = company.Marks.All;
                    for (int i = 0; i < marks.Count; i++)
                    {
                        long left = marks[i].Until - company.Clock.Tick;
                        console.Print("  " + marks[i].Kind.PadRight(8) + marks[i].By.PadRight(10) +
                                      (int)(left / 600L) + " Minuten");
                    }
                });

            CommandRegistry.Add("anpacken",
                "anpacken",
                "Stellt einen Gesellen neben dich, der mit anfasst",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null || runtime.Company == null) return;

                    var company = runtime.Company;
                    var def = runtime.Content.Crew("apprentice");
                    var player = Bootstrap.Player;

                    if (def == null || player == null)
                    {
                        console.Print("Niemand da, der mit anfassen koennte");
                        return;
                    }

                    company.Cheated = true;
                    company.Wallet.Earn(new Core.Economy.Money(def.HirePriceCents));

                    var hired = company.Hands.Hire(def, company);
                    if (hired == null)
                    {
                        console.Print("Geht nicht");
                        return;
                    }

                    // Right where the player stands, so the next tick counts the hand.
                    var at = player.transform.position;
                    hired.X = at.x + 1f;
                    hired.Z = at.z;
                    hired.Level = 0;

                    console.Print(hired.Name + " steht neben dir, Last jetzt " +
                                  (int)company.CarryLimit + " Kilo");
                });

            CommandRegistry.Add("lehrling",
                "lehrling [liste|anstellen <art>|posten <id> <maschine>|weg <id>]",
                "Stellt Leute an und stellt sie an Maschinen",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null || runtime.Company == null) return;

                    var company = runtime.Company;
                    string what = args.Length > 0 ? args[0] : "liste";

                    if (what == "anstellen")
                    {
                        string kind = args.Length > 1 ? args[1] : "apprentice";
                        var def = runtime.Content.Crew(kind);

                        if (def == null)
                        {
                            console.Print("Die Art kenne ich nicht: " + kind);
                            return;
                        }

                        company.Cheated = true;
                        company.Wallet.Earn(new Core.Economy.Money(def.HirePriceCents));

                        var hired = company.Hands.Hire(def, company);
                        console.Print(hired != null ? hired.Id + " angestellt" : "geht nicht");
                        return;
                    }

                    if (what == "posten" && args.Length > 2)
                    {
                        int machine;
                        if (!int.TryParse(args[2], out machine))
                        {
                            console.Print("Das ist keine Maschine: " + args[2]);
                            return;
                        }

                        console.Print(company.Hands.Post(args[1], machine, company)
                                      ? "gestellt" : "geht nicht");
                        return;
                    }

                    if (what == "weg" && args.Length > 1)
                    {
                        console.Print(company.Hands.Fire(args[1], company) ? "gegangen" : "geht nicht");
                        return;
                    }

                    foreach (var hand in company.Hands.All)
                        console.Print("  " + hand.Id.PadRight(8) + hand.Kind.PadRight(12) +
                                      (hand.Posted ? "Maschine " + hand.Post : "steht herum") +
                                      ", " + hand.Spoiled + " verschnitten");

                    if (company.Hands.Count == 0) console.Print("  niemand");
                    if (company.Unpaid > 0) console.Print("  " + company.Unpaid + " ohne Lohn gegangen");
                });

            CommandRegistry.Add("auftrag",
                "auftrag [liste|nehmen <id>|liefern <id>|ruf <zahl>]",
                "Zeigt die Tafel, nimmt an, liefert ab",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null || runtime.Company == null) return;

                    var company = runtime.Company;
                    string what = args.Length > 0 ? args[0] : "liste";

                    if (what == "nehmen" && args.Length > 1)
                    {
                        console.Print(Noticeboard.Take(args[1]) ? "angenommen" : "geht nicht");
                        return;
                    }

                    if (what == "liefern" && args.Length > 1)
                    {
                        console.Print(Noticeboard.Hand(args[1]) ? "abgeliefert" : "geht nicht");
                        return;
                    }

                    if (what == "ruf" && args.Length > 1)
                    {
                        int ruf;
                        if (!int.TryParse(args[1], out ruf))
                        {
                            console.Print("Das ist keine Zahl: " + args[1]);
                            return;
                        }

                        company.Reputation = ruf;
                        company.Cheated = true;
                        console.Print("Ruf " + company.Reputation);
                        return;
                    }

                    console.Print("Ruf " + company.Reputation);

                    foreach (var order in company.Orders.All)
                        console.Print("  " + order.Id.PadRight(10) +
                                      (order.Taken ? "angenommen  " : "angeboten   ") +
                                      Noticeboard.Name(runtime, order) +
                                      ", " + new Core.Economy.Money(order.PayCents) +
                                      ", " + order.HoursLeft(company.Clock).ToString("0.0") + " h");

                    if (company.Orders.All.Count == 0) console.Print("  nichts");
                });

            CommandRegistry.Add("schicht",
                "schicht [<minuten>]",
                "Laesst die Werkstatt so lange allein weiterlaufen",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null || runtime.Company == null) return;

                    double minutes = 60.0;
                    if (args.Length > 0 &&
                        !double.TryParse(args[0], System.Globalization.NumberStyles.Float,
                                         System.Globalization.CultureInfo.InvariantCulture, out minutes))
                    {
                        console.Print("Das ist keine Zahl: " + args[0]);
                        return;
                    }

                    var shift = Core.Simulation.Shift.Run(runtime.Company, runtime.Content,
                                                          minutes * 60.0, Belts.Ends);

                    runtime.Company.Cheated = true;
                    console.Print((int)(shift.Seconds / 60.0) + " Minuten gelaufen, " +
                                  shift.Made + " Stueck dazu");

                    if (shift.Seconds < minutes * 60.0)
                        console.Print("Mehr als " + Core.Simulation.Shift.MaxHours +
                                      " Stunden zahlt eine Schicht nicht aus");
                });

            CommandRegistry.Add("content", "content", "Laedt die JSON-Dateien neu", (args, console) =>
            {
                var runtime = GameRuntime.Instance;
                if (runtime == null) return;
                runtime.ReloadContent();
                foreach (var issue in runtime.LoadResult.Issues) console.Print("  " + issue);
                console.Print("Neu geladen, " + runtime.Content.Count + " Eintraege");
            });

            CommandRegistry.Add("save",
                "save [liste|laden <name>|neu <name>|loeschen <name>]",
                "Schreibt, listet, wechselt oder entsorgt Spielstaende",
                (args, console) =>
                {
                    var runtime = GameRuntime.Instance;
                    if (runtime == null) return;

                    string what = args.Length > 0 ? args[0].ToLowerInvariant() : "";
                    string name = args.Length > 1 ? string.Join(" ", args, 1, args.Length - 1) : null;

                    switch (what)
                    {
                        case "":
                            runtime.SaveNow();
                            console.Print(runtime.SavePath);
                            return;

                        case "liste":
                            var all = SaveSlots.List();
                            if (all.Count == 0)
                            {
                                console.Print("Kein Spielstand in " + SaveSlots.Folder);
                                return;
                            }

                            foreach (var slot in all)
                                console.Print((slot.Name == runtime.Slot ? "> " : "  ") + slot.Name +
                                              "   " + (slot.Readable
                                                  ? slot.Money + ", " + slot.Played + ", " + slot.Date
                                                  : "nicht lesbar"));
                            return;

                        case "laden":
                            if (name == null)
                            {
                                console.Print("save laden <name>");
                                return;
                            }

                            if (!runtime.LoadSlot(name))
                            {
                                console.Print("Nicht lesbar: " + name);
                                return;
                            }

                            Bootstrap.Rebuild();
                            console.Print("Geladen: " + runtime.Slot);
                            return;

                        case "neu":
                            string made = runtime.StartFresh(name ?? "Werkstatt");
                            Bootstrap.Rebuild();
                            console.Print("Neues Spiel in " + made);
                            return;

                        case "loeschen":
                            if (name == null)
                            {
                                console.Print("save loeschen <name>");
                                return;
                            }

                            string gone = SaveSlots.Discard(name);
                            console.Print(gone == null ? "Da war keine Datei" : "Im Papierkorb: " + gone);
                            return;

                        default:
                            console.Print("save, save liste, save laden <name>, save neu <name>, save loeschen <name>");
                            return;
                    }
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

            CommandRegistry.Add("stapel", "stapel [anzahl]",
                "Zeigt den Holzstapel im Hof oder legt Staemme ins Lager", (args, console) =>
            {
                var stack = Object.FindFirstObjectByType<LogPile>();
                if (stack == null)
                {
                    console.Print("Kein Holzstapel in der Welt");
                    return;
                }

                var company = Company(console);
                if (company == null) return;

                if (args.Length > 0)
                {
                    int many;
                    if (!int.TryParse(args[0], out many) || many < 0)
                    {
                        console.Print("stapel <anzahl>");
                        return;
                    }

                    // Only the logs go. Whatever else the firm owns stays where it is.
                    var lying = new System.Collections.Generic.List<InventorySlot>();

                    foreach (var slot in company.Store.Used())
                        if (slot.Key.ItemId == "log") lying.Add(slot);

                    foreach (var slot in lying) company.Store.Remove(slot.Key, slot.Count);

                    if (many > 0) company.Store.Add(new ItemKey("log", "spruce"), many);
                    console.Print(many + " Staemme ins Lager gelegt");
                }

                console.Print("Stapel: " + stack.Lying + " von " + stack.Holds + " Plaetzen belegt");
            });

            CommandRegistry.Add("rand", "rand", "Setzt den Spieler an die unsichtbare Weltgrenze",
                (args, console) =>
            {
                if (Bootstrap.Player == null) return;

                var body = Bootstrap.Player.GetComponent<CharacterController>();
                if (body != null) body.enabled = false;

                // Kurz vor der Wand, damit man im Schritt dagegenlaeuft.
                Bootstrap.Player.transform.position =
                    new Vector3(0f, 1f, -(WorldBuilder.WorldEdge - 3f));

                if (body != null) body.enabled = true;
                console.Print("Weltrand bei " + WorldBuilder.WorldEdge + " Metern, du stehst davor");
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
        /// <summary>Which sections of transport the content knows.</summary>
        static string BeltKinds(GameRuntime runtime)
        {
            var text = new System.Text.StringBuilder();

            foreach (var pair in runtime.Content.Belts)
            {
                if (text.Length > 0) text.Append(", ");
                text.Append(pair.Key);
            }

            return text.ToString();
        }

        /// <summary>Which machines the content knows, for the console's own help.</summary>
        static string Kinds(GameRuntime runtime)
        {
            var text = new System.Text.StringBuilder();

            foreach (var pair in runtime.Content.Machines)
            {
                if (text.Length > 0) text.Append(", ");
                text.Append(pair.Key);
            }

            return text.ToString();
        }

        /// <summary>
        /// Puts four cycles of every input into the machine, out of thin air. The wood is
        /// spruce, because the console is for trying things and not for playing.
        /// </summary>
        static int Feed(GameRuntime runtime, Core.Production.Machine machine,
                        Core.Content.MachineDef def)
        {
            if (def == null || machine.Input == null) return 0;

            int put = 0;

            for (int r = 0; r < def.Recipes.Count; r++)
            {
                var recipe = runtime.Content.Recipe(def.Recipes[r]);
                if (recipe == null) continue;

                for (int i = 0; i < recipe.Input.Count; i++)
                {
                    var amount = recipe.Input[i];
                    var item = runtime.Content.Item(amount.Item);
                    var key = new ItemKey(amount.Item, item != null && item.HasWood ? "spruce" : null);

                    int wanted = amount.Count * 4;
                    put += wanted - machine.Input.Add(key, wanted);
                }

                break;
            }

            return put;
        }

        /// <summary>
        /// One of the two boxes in the hall by name, because both of them are a Crate and both
        /// of them are the same store.
        /// </summary>
        static Crate Box(string id)
        {
            foreach (var found in Object.FindObjectsByType<Crate>(FindObjectsSortMode.None))
                if (found.Id == id) return found;

            return null;
        }
    }
}
