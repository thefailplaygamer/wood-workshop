using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// What the workshop builds for itself: machines, conveyors and the chain out in the wood.
    /// Opens on its own key wherever the player stands, because a line is laid out while
    /// walking it. Everything in here comes out of the firm's one purse.
    /// </summary>
    public sealed class BuildPanel : MonoBehaviour
    {
        GUIStyle _line;
        GUIStyle _small;
        GUIStyle _head;
        Vector2 _scroll;

        void Update()
        {
            if (MainMenu.Blocking) return;

            BuildMenu.Watch();
        }

        void OnGUI()
        {
            if (!BuildMenu.Open) return;

            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            if (_line == null)
            {
                _line = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
                _small = new GUIStyle(_line) { fontSize = 13, normal = { textColor = new Color(0.72f, 0.72f, 0.72f) } };
                _head = new GUIStyle(_line) { fontSize = 19 };
            }

            if (Event.current.type == EventType.KeyDown &&
                (Event.current.keyCode == KeyCode.Escape || Event.current.keyCode == Keys.Build))
            {
                BuildMenu.Close();
                return;
            }

            var panel = new Rect(Screen.width * 0.5f - 330f, Screen.height * 0.5f - 300f, 660f, 600f);
            Draw.Fill(panel, new Color(0.07f, 0.07f, 0.08f, 0.94f));
            Draw.Frame(panel, new Color(1f, 1f, 1f, 0.25f));

            GUI.Label(new Rect(panel.x + 20f, panel.y + 14f, 300f, 26f), Lang.T("build.title"), _head);
            GUI.Label(new Rect(panel.xMax - 220f, panel.y + 18f, 200f, 24f),
                      Lang.T("hud.money", runtime.Company.Wallet.Balance), _line);

            var view = new Rect(panel.x + 8f, panel.y + 48f, panel.width - 16f, panel.height - 118f);
            var inside = new Rect(0f, 0f, view.width - 20f, Height(runtime));

            _scroll = GUI.BeginScrollView(view, _scroll, inside);

            float y = 0f;
            y = MachineRows(runtime, inside.width, y);
            y = BeltRows(runtime, inside.width, y);
            ForestRows(runtime, inside.width, y);

            GUI.EndScrollView();

            if (BuildMenu.Notice != null)
                GUI.Label(new Rect(panel.x + 20f, panel.yMax - 62f, 460f, 22f), BuildMenu.Notice, _small);

            if (GUI.Button(new Rect(panel.xMax - 130f, panel.yMax - 46f, 110f, 30f), Lang.T("ui.close")))
                BuildMenu.Close();
        }

        float Height(GameRuntime runtime)
        {
            int rows = 0;

            foreach (var pair in runtime.Content.Machines)
                if (pair.Value.PriceCents > 0) rows++;

            foreach (var pair in runtime.Content.Belts)
                if (pair.Value.PriceCents > 0) rows++;

            rows += runtime.Company != null ? runtime.Company.Forest.Count : 0;

            return 3f * 48f + rows * 60f + 30f;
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
                if (GUI.Button(button, price.ToString()))
                {
                    Shop.BuildMachine(def.Id);
                    BuildMenu.Say(Shop.Notice);
                    if (Machines.Awaited != null) BuildMenu.Close();
                }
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

                // One section, or a whole line of it pulled through the hall. Two buttons, one
                // above the other, so the count of what already lies there keeps its place.
                var button = new Rect(row.xMax - 150f, row.y + 2f, 140f, 24f);
                var price = new Core.Economy.Money(def.PriceCents);

                GUI.enabled = runtime.Company.Wallet.Balance.Cents >= def.PriceCents;

                if (GUI.Button(button, price.ToString()))
                {
                    Shop.BuyBelt(def.Id);
                    BuildMenu.Say(Shop.Notice);
                }

                if (GUI.Button(new Rect(button.x, button.y + 26f, 140f, 24f), Lang.T("run.pull")))
                {
                    BeltRun.Arm(def.Id);
                    BuildMenu.Close();
                }

                GUI.enabled = true;

                y += 60f;
            }

            return y + 20f;
        }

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
                        BuildMenu.Say(Shop.Notice);
                    GUI.enabled = true;
                }
                else if (!landing.Harvester)
                {
                    GUI.enabled = company.Wallet.Balance.Cents >= harvPrice;
                    if (GUI.Button(button, new Core.Economy.Money(harvPrice).ToString()))
                        Shop.BuyHarvester(stand.Id);
                        BuildMenu.Say(Shop.Notice);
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
    }
}
