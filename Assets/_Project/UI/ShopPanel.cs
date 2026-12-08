using UnityEngine;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>The catalogue. One row per tool, buy on the right.</summary>
    public sealed class ShopPanel : MonoBehaviour
    {
        GUIStyle _line;
        GUIStyle _small;
        GUIStyle _head;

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

            var panel = new Rect(Screen.width * 0.5f - 300f, Screen.height * 0.5f - 210f, 600f, 420f);
            Draw.Fill(panel, new Color(0.07f, 0.07f, 0.08f, 0.94f));
            Draw.Frame(panel, new Color(1f, 1f, 1f, 0.25f));

            GUI.Label(new Rect(panel.x + 20f, panel.y + 14f, 300f, 26f), "Werkzeugkatalog", _head);
            GUI.Label(new Rect(panel.xMax - 220f, panel.y + 18f, 200f, 24f),
                      runtime.Company.Wallet.Balance.ToString(), _line);

            float y = panel.y + 56f;
            foreach (var pair in runtime.Content.Upgrades)
            {
                var def = pair.Value;
                var row = new Rect(panel.x + 16f, y, panel.width - 32f, 60f);
                Draw.Fill(row, new Color(1f, 1f, 1f, 0.04f));

                GUI.Label(new Rect(row.x + 10f, row.y + 6f, 330f, 22f), def.Name, _line);
                GUI.Label(new Rect(row.x + 10f, row.y + 28f, 380f, 20f), def.Note, _small);

                bool owned = runtime.Company.IsUnlocked(def.Id);
                string missing = Missing(runtime, def);

                var button = new Rect(row.xMax - 150f, row.y + 14f, 140f, 32f);
                if (owned)
                {
                    GUI.Label(new Rect(button.x, button.y + 6f, 140f, 22f), "gekauft", _small);
                }
                else if (missing != null)
                {
                    GUI.Label(new Rect(button.x - 40f, button.y + 6f, 180f, 22f), "braucht " + missing, _small);
                }
                else
                {
                    var price = new Core.Economy.Money(def.PriceCents);
                    bool affordable = runtime.Company.Wallet.Balance.Cents >= def.PriceCents;
                    GUI.enabled = affordable;
                    if (GUI.Button(button, price.ToString())) Shop.Buy(def.Id);
                    GUI.enabled = true;
                }

                y += 68f;
            }

            if (Shop.Notice != null)
                GUI.Label(new Rect(panel.x + 20f, panel.yMax - 62f, 400f, 22f), Shop.Notice, _small);

            if (GUI.Button(new Rect(panel.xMax - 130f, panel.yMax - 46f, 110f, 30f), "Schließen"))
                shop.Close();
        }

        static string Missing(GameRuntime runtime, Core.Content.UpgradeDef def)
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
