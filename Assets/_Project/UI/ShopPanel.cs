using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The catalogue. One row per thing, buy on the right. Machines stand on top, because from
    /// here on they are what the money is for.
    /// </summary>
    public sealed class ShopPanel : MonoBehaviour
    {
        GUIStyle _line;
        GUIStyle _small;
        GUIStyle _head;
        Vector2 _scroll;

        void OnGUI()
        {
            var shop = Shop.Open;
            if (shop == null) return;

            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            if (_line == null)
            {
                _line = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
                _small = new GUIStyle(_line) { fontSize = 13, normal = { textColor = new Color(0.72f, 0.72f, 0.72f) } };
                _head = new GUIStyle(_line) { fontSize = 19 };
            }

            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                shop.Close();
                return;
            }

            var panel = new Rect(Screen.width * 0.5f - 330f, Screen.height * 0.5f - 300f, 660f, 600f);
            Draw.Fill(panel, new Color(0.07f, 0.07f, 0.08f, 0.94f));
            Draw.Frame(panel, new Color(1f, 1f, 1f, 0.25f));

            GUI.Label(new Rect(panel.x + 20f, panel.y + 14f, 300f, 26f), Lang.T("shop.board"), _head);
            GUI.Label(new Rect(panel.xMax - 220f, panel.y + 18f, 200f, 24f),
                      runtime.Company.Wallet.Balance.ToString(), _line);

            // More rows than fit, so the list scrolls instead of growing out of the screen.
            var view = new Rect(panel.x + 8f, panel.y + 48f, panel.width - 16f, panel.height - 118f);
            var inside = new Rect(0f, 0f, view.width - 20f, Height(runtime));

            _scroll = GUI.BeginScrollView(view, _scroll, inside);

            float y = 0f;
            y = MachineRows(runtime, inside.width, y);
            y = BeltRows(runtime, inside.width, y);
            y = WoodRows(runtime, inside.width, y);
            y = HandRows(runtime, inside.width, y);
            y = ForestRows(runtime, inside.width, y);
            y = Section(runtime, inside.width, y, "tool", Lang.T("shop.tools"), Lang.T("shop.tools.note"));
            y = Section(runtime, inside.width, y, "crew", Lang.T("shop.crew"), Lang.T("shop.crew.note"));
            Section(runtime, inside.width, y, "perk", Lang.T("shop.perks"), Lang.T("shop.perks.note"));

            GUI.EndScrollView();

            if (Shop.Notice != null)
                GUI.Label(new Rect(panel.x + 20f, panel.yMax - 62f, 460f, 22f), Shop.Notice, _small);

            if (GUI.Button(new Rect(panel.xMax - 130f, panel.yMax - 46f, 110f, 30f), Lang.T("ui.close")))
                shop.Close();
        }

        float Height(GameRuntime runtime)
        {
            int machines = 0;
            foreach (var pair in runtime.Content.Machines)
                if (pair.Value.PriceCents > 0) machines++;

            foreach (var pair in runtime.Content.Belts)
                if (pair.Value.PriceCents > 0) machines++;

            int tools = 0;
            int crew = 0;
            foreach (var pair in runtime.Content.Upgrades)
                if (pair.Value.IsCrew) crew++; else tools++;

            int patches = runtime.Company != null ? runtime.Company.Forest.Count : 0;

            return 5f * 48f + (machines + tools + crew + patches) * 60f + 30f;
        }

        /// <summary>
        /// The machines. Buying one has it put down in the yard, and the same one can be bought
        /// again, because a machine is a thing and not an unlock.
        /// </summary>
        float MachineRows(GameRuntime runtime, float width, float y)
        {
            GUI.Label(new Rect(16f, y, 300f, 24f), Lang.T("shop.machines"), _line);
            GUI.Label(new Rect(140f, y + 2f, 440f, 22f),
                      Lang.T("shop.machines.note"), _small);
            y += 28f;

            foreach (var pair in runtime.Content.Machines)
            {
                var def = pair.Value;
                if (def.PriceCents <= 0) continue;

                var row = new Rect(12f, y, width - 24f, 54f);
                Draw.Fill(row, new Color(1f, 1f, 1f, 0.04f));

                GUI.Label(new Rect(row.x + 10f, row.y + 4f, 360f, 22f), def.Display, _line);
                GUI.Label(new Rect(row.x + 10f, row.y + 26f, 400f, 20f), Says(def), _small);

                int standing = Standing(runtime, def.Id);
                if (standing > 0)
                    GUI.Label(new Rect(row.xMax - 290f, row.y + 16f, 130f, 22f),
                              standing == 1 ? Lang.T("shop.standing.one") : Lang.T("shop.standing.many", standing), _small);

                var button = new Rect(row.xMax - 150f, row.y + 11f, 140f, 32f);
                var price = new Core.Economy.Money(def.PriceCents);

                GUI.enabled = runtime.Company.Wallet.Balance.Cents >= def.PriceCents;
                if (GUI.Button(button, price.ToString())) Shop.BuyMachine(def.Id);
                GUI.enabled = true;

                y += 60f;
            }

            return y + 20f;
        }

        /// <summary>
        /// Transport, section by section. The same section is bought again and again, that is
        /// how a line gets longer.
        /// </summary>
        float BeltRows(GameRuntime runtime, float width, float y)
        {
            GUI.Label(new Rect(16f, y, 300f, 24f), Lang.T("shop.transport"), _line);
            GUI.Label(new Rect(140f, y + 2f, 460f, 22f),
                      Lang.T("shop.transport.note"), _small);
            y += 28f;

            foreach (var pair in runtime.Content.Belts)
            {
                var def = pair.Value;
                if (def.PriceCents <= 0) continue;

                var row = new Rect(12f, y, width - 24f, 54f);
                Draw.Fill(row, new Color(1f, 1f, 1f, 0.04f));

                GUI.Label(new Rect(row.x + 10f, row.y + 4f, 360f, 22f), def.Display, _line);
                GUI.Label(new Rect(row.x + 10f, row.y + 26f, 420f, 20f), def.Says, _small);

                int lying = 0;
                foreach (var belt in runtime.Company.Conveyors.All)
                    if (belt.KindId == def.Id) lying++;

                if (lying > 0)
                    GUI.Label(new Rect(row.xMax - 290f, row.y + 16f, 130f, 22f),
                              lying == 1 ? Lang.T("shop.lying.one") : Lang.T("shop.lying.many", lying), _small);

                var button = new Rect(row.xMax - 150f, row.y + 11f, 140f, 32f);
                var price = new Core.Economy.Money(def.PriceCents);

                GUI.enabled = runtime.Company.Wallet.Balance.Cents >= def.PriceCents;
                if (GUI.Button(button, price.ToString())) Shop.BuyBelt(def.Id);
                GUI.enabled = true;

                y += 60f;
            }

            return y + 20f;
        }

        /// <summary>
        /// Wood out of the yard instead of out of the forest. One row per wood the firm is
        /// allowed to work, and every row says what the walk would have saved.
        /// </summary>
        float WoodRows(GameRuntime runtime, float width, float y)
        {
            GUI.Label(new Rect(16f, y, 300f, 24f), Lang.T("shop.wood"), _line);
            GUI.Label(new Rect(140f, y + 2f, 460f, 22f), Lang.T("shop.wood.note"), _small);
            y += 28f;

            foreach (var pair in runtime.Content.Woods)
            {
                var def = pair.Value;
                if (!runtime.Company.UnlockedWoods.Contains(def.Id)) continue;

                var row = new Rect(12f, y, width - 24f, 42f);
                Draw.Fill(row, new Color(1f, 1f, 1f, 0.04f));

                GUI.Label(new Rect(row.x + 10f, row.y + 10f, 360f, 22f),
                          Lang.T("shop.wood.logs", Core.Economy.Pricing.LogsPerDelivery, def.Display),
                          _line);

                var price = Core.Economy.Pricing.Delivery(def.Id, runtime.Content);
                var button = new Rect(row.xMax - 150f, row.y + 5f, 140f, 32f);

                GUI.enabled = runtime.Company.Wallet.Balance.Cents >= price.Cents;
                if (GUI.Button(button, price.ToString())) Shop.BuyWood(def.Id);
                GUI.enabled = true;

                y += 48f;
            }

            return y + 20f;
        }

        /// <summary>
        /// Hiring, and the list of who already works here. Where somebody stands is set at the
        /// machine itself, so here it is only shown.
        /// </summary>
        /// <summary>
        /// The wood, patch by patch. Each one takes a collection point, and once that stands a
        /// harvester can go on it. Together with a belt back to the hall that is the whole
        /// chain, and the point at which wood arrives without anybody walking.
        /// </summary>
        float ForestRows(GameRuntime runtime, float width, float y)
        {
            var company = runtime.Company;
            if (company == null) return y;

            GUI.Label(new Rect(16f, y, 300f, 24f), Lang.T("shop.forest"), _line);
            GUI.Label(new Rect(140f, y + 2f, 460f, 22f), Lang.T("shop.forest.note"), _small);
            y += 28f;

            var landingDef = runtime.Content.Upgrade(Core.Production.Forestry.LandingUpgrade);
            var harvesterDef = runtime.Content.Upgrade(Core.Production.Forestry.HarvesterUpgrade);

            long landPrice = landingDef != null ? landingDef.PriceCents : 0L;
            long harvPrice = harvesterDef != null ? harvesterDef.PriceCents : 0L;

            var stands = company.Forest.Stands;

            for (int i = 0; i < stands.Count; i++)
            {
                var stand = stands[i];

                bool mine = string.IsNullOrEmpty(stand.Right) || company.IsUnlocked(stand.Right);
                var landing = company.Landings.Of(stand.Id);

                var row = new Rect(12f, y, width - 24f, 42f);
                Draw.Fill(row, new Color(1f, 1f, 1f, landing != null ? 0.06f : 0.03f));

                var sector = runtime.Content.Sector(stand.SectorId);
                string name = sector != null ? sector.Display : stand.SectorId;

                GUI.Label(new Rect(row.x + 10f, row.y + 3f, 400f, 22f),
                          name + " " + (i + 1), _line);

                string says;

                if (!mine) says = Lang.T("shop.forest.noright");
                else if (landing == null) says = Lang.T("shop.forest.empty", (int)stand.Away);
                else if (!landing.Harvester)
                    says = Lang.T("shop.forest.stacked", landing.Store.TotalItems);
                else says = Lang.T("shop.forest.working", landing.Store.TotalItems);

                GUI.Label(new Rect(row.x + 10f, row.y + 21f, 400f, 20f), says, _small);

                var button = new Rect(row.xMax - 150f, row.y + 5f, 140f, 32f);

                if (!mine)
                {
                    GUI.enabled = false;
                    GUI.Button(button, Lang.T("shop.forest.locked"));
                    GUI.enabled = true;
                }
                else if (landing == null)
                {
                    GUI.enabled = company.Wallet.Balance.Cents >= landPrice;
                    if (GUI.Button(button, new Core.Economy.Money(landPrice).ToString()))
                        Shop.BuildLanding(stand.Id);
                    GUI.enabled = true;
                }
                else if (!landing.Harvester)
                {
                    GUI.enabled = company.Wallet.Balance.Cents >= harvPrice;
                    if (GUI.Button(button, new Core.Economy.Money(harvPrice).ToString()))
                        Shop.BuyHarvester(stand.Id);
                    GUI.enabled = true;
                }
                else
                {
                    GUI.enabled = false;
                    GUI.Button(button, Lang.T("shop.forest.done"));
                    GUI.enabled = true;
                }

                y += 48f;
            }

            return y + 20f;
        }

        float HandRows(GameRuntime runtime, float width, float y)
        {
            GUI.Label(new Rect(16f, y, 300f, 24f), Lang.T("shop.hands"), _line);
            GUI.Label(new Rect(140f, y + 2f, 460f, 22f), Lang.T("shop.hands.note"), _small);
            y += 28f;

            foreach (var pair in runtime.Content.CrewKinds)
            {
                var def = pair.Value;
                if (runtime.Company.Reputation < def.MinReputation)
                {
                    var locked = new Rect(12f, y, width - 24f, 42f);
                    GUI.Label(new Rect(locked.x + 10f, locked.y + 10f, 460f, 22f),
                              Lang.T("shop.hands.locked", def.Display, def.MinReputation), _small);
                    y += 48f;
                    continue;
                }

                var row = new Rect(12f, y, width - 24f, 42f);
                Draw.Fill(row, new Color(1f, 1f, 1f, 0.04f));

                GUI.Label(new Rect(row.x + 10f, row.y + 3f, 420f, 22f), def.Display, _line);
                GUI.Label(new Rect(row.x + 10f, row.y + 21f, 420f, 20f),
                          def.Says + ", " + Lang.T("shop.hands.wage",
                                                   new Core.Economy.Money(def.WageCentsPerHour)), _small);

                var button = new Rect(row.xMax - 150f, row.y + 5f, 140f, 32f);

                GUI.enabled = runtime.Company.Wallet.Balance.Cents >= def.HirePriceCents;
                if (GUI.Button(button, new Core.Economy.Money(def.HirePriceCents).ToString()))
                    Shop.Hire(def.Id);
                GUI.enabled = true;

                y += 48f;
            }

            foreach (var hand in runtime.Company.Hands.All)
            {
                var row = new Rect(12f, y, width - 24f, 38f);
                Draw.Fill(row, new Color(1f, 1f, 1f, 0.02f));

                string where = hand.Posted
                               ? Lang.T("shop.hands.at", Where(runtime, hand.Post))
                               : Lang.T("shop.hands.idle");

                GUI.Label(new Rect(row.x + 10f, row.y + 8f, 420f, 22f), hand.Name + ", " + where, _line);
                GUI.Label(new Rect(row.xMax - 300f, row.y + 9f, 150f, 20f),
                          Lang.T("shop.hands.spoiled", hand.Spoiled), _small);

                if (GUI.Button(new Rect(row.xMax - 150f, row.y + 3f, 140f, 30f), Lang.T("shop.hands.go")))
                    Shop.Fire(hand.Id);

                y += 44f;
            }

            if (runtime.Company.Unpaid > 0)
            {
                GUI.Label(new Rect(16f, y, 600f, 22f), Lang.T("shop.hands.unpaid", runtime.Company.Unpaid),
                          _small);
                y += 26f;
            }

            return y + 20f;
        }

        /// <summary>The name of the machine somebody stands at.</summary>
        static string Where(GameRuntime runtime, int index)
        {
            if (index < 0 || index >= runtime.Company.Factory.Count) return "";

            var machine = runtime.Company.Factory.At(index);
            var def = runtime.Content.Machine(machine.KindId);

            return def != null ? def.Display : machine.KindId;
        }

        static int Standing(GameRuntime runtime, string kindId)
        {
            int found = 0;
            foreach (var machine in runtime.Company.Factory.All)
                if (machine.KindId == kindId) found++;

            return found;
        }

        static string Says(MachineDef def)
        {
            string text = def.Level >= AutomationLevel.FullAuto
                          ? Lang.T("shop.says.auto")
                          : Lang.T("shop.says.attend");

            if (def.PowerKw > 0f) text += ", " + Lang.T("shop.says.power", def.PowerKw.ToString("0.0"));
            if (def.ServiceHours > 0f) text += ", " + Lang.T("shop.says.service", (int)def.ServiceHours);

            return text;
        }

        /// <summary>
        /// One block of the board: tools, what the crew learns, and what the trade grants a name
        /// it knows. Same rows, because they are all bought with money.
        /// </summary>
        float Section(GameRuntime runtime, float width, float y, string kind, string title, string note)
        {
            GUI.Label(new Rect(16f, y, 300f, 24f), title, _line);
            GUI.Label(new Rect(140f, y + 2f, 440f, 22f), note, _small);
            y += 28f;

            foreach (var pair in runtime.Content.Upgrades)
            {
                var def = pair.Value;
                if (def.Kind != kind) continue;

                var row = new Rect(12f, y, width - 24f, 54f);
                Draw.Fill(row, new Color(1f, 1f, 1f, 0.04f));

                GUI.Label(new Rect(row.x + 10f, row.y + 4f, 330f, 22f), def.Display, _line);
                GUI.Label(new Rect(row.x + 10f, row.y + 26f, 400f, 20f), def.Says, _small);

                bool owned = def.IsItem ? runtime.Company.Owns(def.Item)
                                        : runtime.Company.IsUnlocked(def.Id);
                string missing = Missing(runtime, def);

                var button = new Rect(row.xMax - 150f, row.y + 11f, 140f, 32f);
                if (owned)
                {
                    GUI.Label(new Rect(button.x, button.y + 6f, 140f, 22f), Where(runtime, def), _small);
                }
                else if (def.MinReputation > runtime.Company.Reputation)
                {
                    GUI.Label(new Rect(button.x - 60f, button.y + 6f, 200f, 22f),
                              Lang.T("shop.needs.name", def.MinReputation), _small);
                }
                else if (missing != null)
                {
                    GUI.Label(new Rect(button.x - 40f, button.y + 6f, 180f, 22f), Lang.T("shop.needs", missing), _small);
                }
                else
                {
                    var price = new Core.Economy.Money(def.PriceCents);
                    GUI.enabled = runtime.Company.Wallet.Balance.Cents >= def.PriceCents;
                    if (GUI.Button(button, price.ToString())) Shop.Buy(def.Id);
                    GUI.enabled = true;
                }

                y += 60f;
            }

            return y + 20f;
        }

        /// <summary>Where a bought tool is, because that decides whether it is doing anything.</summary>
        static string Where(GameRuntime runtime, UpgradeDef def)
        {
            if (!def.IsItem) return Lang.T("shop.bought");

            var pack = runtime.Company.Pack;
            if (pack.SelectedKey.ItemId == def.Item) return Lang.T("shop.inhand");

            foreach (var slot in pack.Items.Used())
                if (slot.Key.ItemId == def.Item) return Lang.T("shop.inpack");

            return Lang.T("shop.instore");
        }

        static string Missing(GameRuntime runtime, UpgradeDef def)
        {
            foreach (var need in def.Requires)
            {
                if (runtime.Company.IsUnlocked(need)) continue;
                var other = runtime.Content.Upgrade(need);
                return other != null ? other.Name : need;
            }
            return null;
        }
    }
}
