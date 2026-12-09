using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// A grid of inventory slots you can drag things between. Press on a stack to lift it, let
    /// go over another slot to put it there. A click that lifts and a click that drops work too,
    /// because a mouse that has to be held across a window is tiring.
    ///
    /// Everything about where a thing goes is decided here, not in the stations, so the crate,
    /// the stand and later the machine boxes all behave the same way.
    /// </summary>
    public static class Slots
    {
        /// <summary>What the cursor is carrying right now.</summary>
        public static ItemKey Held;
        public static int HeldCount;
        static Inventory _from;

        /// <summary>Where the stack on the cursor came from, for the message to the host.</summary>
        static int _fromWhere = -1;
        static int _fromSlot = -1;

        public static bool Dragging => HeldCount > 0 && !Held.IsEmpty;

        /// <summary>
        /// Anything in the air goes back where it came from, and if that is full, into the store.
        /// Nothing may quietly disappear because a window was closed.
        /// </summary>
        public static void PutBack()
        {
            if (!Dragging) { Clear(); return; }

            int left = HeldCount;
            if (_from != null) left = _from.Add(Held, left);

            var runtime = Game.GameRuntime.Instance;
            if (left > 0 && runtime != null && runtime.Company != null)
                left = runtime.Company.Store.Add(Held, left);

            Clear();
        }

        static void Clear()
        {
            Held = default;
            HeldCount = 0;
            _from = null;
            _fromWhere = -1;
            _fromSlot = -1;
        }

        /// <summary>
        /// As a guest the move only looks as if it happened here. The same move goes to the
        /// host, and its answer a tenth of a second later is the one that counts.
        /// </summary>
        /// <summary>
        /// Which thing the open window belongs to, for the holders that need a name. Two boxes
        /// of the same kind look alike on the wire, so the machine says which one it is.
        /// </summary>
        public static string Named;

        static void Tell(int where, int slot, int count)
        {
            if (!Game.NetGame.IsGuest) return;
            if (_fromWhere < 0 || where < 0 || _fromSlot < 0) return;

            int move = ((_fromWhere & 0xF) << 24) | ((_fromSlot & 0xFF) << 16)
                     | ((where & 0xF) << 8) | (slot & 0xFF);
            Game.NetGame.Ask(Net.IntentKind.Shift, Named, move, count);
        }

        /// <summary>
        /// Draws one grid and runs the moves. A limit above zero means the target is weighed,
        /// which is how the pack refuses a stack that is too heavy.
        /// </summary>
        public static void Grid(Rect area, Inventory inventory, int columns, float cell,
                                ContentDatabase content, float weightLimit = 0f,
                                PlayerPack pack = null, int selected = -1, int where = -1)
        {
            _where = where;
            if (inventory == null) return;

            var e = Event.current;
            float gap = 4f;

            for (int i = 0; i < inventory.SlotCount; i++)
            {
                int row = i / columns;
                int column = i % columns;
                var box = new Rect(area.x + column * (cell + gap), area.y + row * (cell + gap), cell, cell);
                if (box.yMax > area.yMax + 1f) break;

                var slot = inventory.Slot(i);
                bool over = box.Contains(e.mousePosition);
                bool picked = i == selected;

                Draw.Fill(box, picked
                    ? new Color(0.16f, 0.15f, 0.11f, 0.9f)
                    : new Color(1f, 1f, 1f, over ? 0.12f : 0.05f));
                Draw.Frame(box, picked
                    ? new Color(1f, 0.85f, 0.45f, 0.95f)
                    : new Color(1f, 1f, 1f, over ? 0.45f : 0.16f), picked ? 2f : 1f);

                if (!slot.IsEmpty)
                {
                    ItemIcon.Paint(new Rect(box.x + 4f, box.y + 4f, box.width - 8f, box.height - 14f),
                                   slot.Key, content);
                    if (slot.Count > 1)
                        GUI.Label(new Rect(box.x, box.y + box.height - 20f, box.width - 4f, 18f),
                                  "x" + slot.Count, Count());
                }

                if (!over) continue;

                if (e.type == EventType.MouseDown && e.button == 0)
                {
                    if (Dragging) Place(inventory, i, weightLimit, pack);
                    else Lift(inventory, i, false);
                    e.Use();
                }
                else if (e.type == EventType.MouseDown && e.button == 1)
                {
                    // Right hand side of the job: single pieces.
                    if (Dragging) PlaceOne(inventory, i, weightLimit, pack);
                    else Lift(inventory, i, true);
                    e.Use();
                }
                else if (e.type == EventType.MouseUp && e.button == 0 && Dragging && _from != inventory)
                {
                    Place(inventory, i, weightLimit, pack);
                    e.Use();
                }
            }
        }

        /// <summary>Which grid is being drawn right now. Set by Grid, read by Lift and Place.</summary>
        static int _where = -1;

        static void Lift(Inventory inventory, int index, bool single)
        {
            var slot = inventory.Slot(index);
            if (slot.IsEmpty) return;

            int want = single ? 1 : slot.Count;
            int taken = inventory.RemoveAt(index, want);
            if (taken <= 0) return;

            Held = slot.Key;
            HeldCount = taken;
            _from = inventory;
            _fromWhere = _where;
            _fromSlot = index;
        }

        static void Place(Inventory inventory, int index, float weightLimit, PlayerPack pack)
        {
            int allowed = Allowed(HeldCount, weightLimit, pack);
            if (allowed <= 0) return;

            var slot = inventory.Slot(index);

            // A slot with something else in it trades places, the usual way round.
            if (!slot.IsEmpty && slot.Key != Held && allowed >= HeldCount)
            {
                inventory.RemoveAt(index, slot.Count);
                int over = inventory.AddAt(index, Held, HeldCount);
                if (over > 0)
                {
                    // Would not fit, so put the slot back the way it was.
                    inventory.RemoveAt(index, HeldCount - over);
                    inventory.AddAt(index, slot.Key, slot.Count);
                    return;
                }

                Tell(_where, index, 0);

                Held = slot.Key;
                HeldCount = slot.Count;
                _from = inventory;
                _fromWhere = _where;
                _fromSlot = index;
                return;
            }

            int leftover = inventory.AddAt(index, Held, allowed);
            int moved = allowed - leftover;
            if (moved > 0) Tell(_where, index, moved);

            HeldCount -= moved;
            if (HeldCount <= 0) Clear();
        }

        static void PlaceOne(Inventory inventory, int index, float weightLimit, PlayerPack pack)
        {
            if (Allowed(1, weightLimit, pack) <= 0) return;

            int leftover = inventory.AddAt(index, Held, 1);
            if (leftover > 0) return;

            Tell(_where, index, 1);

            HeldCount--;
            if (HeldCount <= 0) Clear();
        }

        /// <summary>A weighed target takes only what the carrier can still bear.</summary>
        static int Allowed(int count, float weightLimit, PlayerPack pack)
        {
            if (weightLimit <= 0f || pack == null) return count;

            int room = pack.RoomFor(Held, weightLimit);
            return room < count ? room : count;
        }

        /// <summary>The stack hanging on the cursor, drawn over everything else.</summary>
        public static void PaintHeld(ContentDatabase content)
        {
            if (!Dragging) return;

            var at = Event.current.mousePosition;
            var box = new Rect(at.x - 26f, at.y - 26f, 52f, 52f);
            Draw.Fill(box, new Color(0.1f, 0.1f, 0.1f, 0.75f));
            Draw.Frame(box, new Color(1f, 0.9f, 0.6f, 0.8f));
            ItemIcon.Paint(new Rect(box.x + 3f, box.y + 3f, 46f, 36f), Held, content);
            if (HeldCount > 1)
                GUI.Label(new Rect(box.x, box.y + 32f, box.width - 4f, 18f), "x" + HeldCount, Count());
        }

        static GUIStyle _count;

        static GUIStyle Count()
        {
            if (_count == null)
                _count = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    alignment = TextAnchor.LowerRight,
                    normal = { textColor = Color.white }
                };
            return _count;
        }
    }
}
