using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// Nine slots along the bottom edge. The lit one is in your hand. The bar on the right is
    /// how loaded you are, which is what decides your walking speed.
    /// </summary>
    public sealed class Hotbar : MonoBehaviour
    {
        const float SlotSize = 74f;
        const float Gap = 6f;

        GUIStyle _name;
        GUIStyle _count;
        GUIStyle _index;

        void OnGUI()
        {
            if (MainMenu.AtTitle) return;

            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;
            if (Lathe.Active != null) return;

            if (_name == null)
            {
                _name = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    alignment = TextAnchor.UpperCenter,
                    wordWrap = true,
                    normal = { textColor = Color.white }
                };
                _count = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    alignment = TextAnchor.LowerRight,
                    normal = { textColor = Color.white }
                };
                _index = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    normal = { textColor = new Color(0.65f, 0.65f, 0.65f) }
                };
            }

            var pack = runtime.Company.Pack;
            float total = PlayerPack.SlotCount * SlotSize + (PlayerPack.SlotCount - 1) * Gap;
            float x = Screen.width / 2f - total / 2f;
            float y = Screen.height - SlotSize - 54f;

            for (int i = 0; i < PlayerPack.SlotCount; i++)
            {
                var box = new Rect(x + i * (SlotSize + Gap), y, SlotSize, SlotSize);
                var slot = pack.Items.Slot(i);
                bool picked = i == pack.Selected;

                Draw.Fill(box, picked ? new Color(0.15f, 0.14f, 0.11f, 0.85f) : new Color(0f, 0f, 0f, 0.55f));
                Draw.Frame(box, picked ? new Color(1f, 0.85f, 0.45f, 0.95f) : new Color(1f, 1f, 1f, 0.22f),
                           picked ? 2f : 1f);

                GUI.Label(new Rect(box.x + 4f, box.y + 1f, 20f, 16f), (i + 1).ToString(), _index);
                if (slot.IsEmpty) continue;

                ItemIcon.Paint(new Rect(box.x + 6f, box.y + 8f, box.width - 12f, box.height - 28f),
                               slot.Key, runtime.Content);

                // The name only on the slot in hand. Nine names at once is a wall of text.
                if (picked)
                    GUI.Label(new Rect(box.x - 20f, box.yMax + 2f, box.width + 40f, 30f),
                              runtime.Content.DisplayName(slot.Key), _name);

                if (slot.Count > 1)
                    GUI.Label(new Rect(box.x, box.y, box.width - 5f, box.height - 2f), "x" + slot.Count, _count);
            }

            float limit = runtime.Company.CarryLimit;
            var load = new Rect(x + total + 14f, y + SlotSize - 18f, 120f, 12f);
            Draw.Bar(load, pack.Load(limit), Loaded(pack.Load(limit)));
            GUI.Label(new Rect(load.x, load.y - 18f, 160f, 18f),
                      Lang.T("ui.pack.load", Mathf.RoundToInt(pack.Weight), Mathf.RoundToInt(limit)), _index);
        }

        static Color Loaded(float load) =>
            load < 0.6f ? new Color(0.55f, 0.75f, 0.45f)
                        : (load < 0.95f ? new Color(0.85f, 0.7f, 0.3f) : new Color(0.85f, 0.4f, 0.35f));
    }
}
