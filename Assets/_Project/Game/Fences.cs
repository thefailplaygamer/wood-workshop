using System.Collections.Generic;
using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The fence round the ground the firm has bought. Worked out from the same table the
    /// walls come from: a stretch that would run through a room, along another piece of the
    /// firm's own ground or across a gate is left out, so a fence never stands in the way of
    /// the people who paid for it.
    /// </summary>
    public static class Fences
    {
        const string Node = "Zaeune";

        /// <summary>How much of the edge is looked at in one go, in metres.</summary>
        const float Step = 0.5f;

        /// <summary>How close to a room a fence may come before it is only in the way.</summary>
        const float Margin = 0.95f;

        const float GateHalf = 1.5f;

        /// <summary>The gates: where somebody walks up to the ground from.</summary>
        static readonly Vector2[] Gates =
        {
            new Vector2(-11.05f, 12.5f),
            new Vector2(11.05f, 10.5f),
            new Vector2(10.45f, -5.5f),
            new Vector2(18.55f, 3f)
        };

        static int _builtFor = -1;

        /// <summary>Puts the fences up again whenever the firm owns something new.</summary>
        public static void Fit(Transform root, GameRuntime runtime)
        {
            int owned = Owned(runtime);
            var had = root.Find(Node);

            if (had != null && _builtFor == owned) return;
            if (had != null) Object.DestroyImmediate(had.gameObject);

            _builtFor = owned;

            var all = new GameObject(Node).transform;
            all.SetParent(root, false);

            if (runtime.Company.IsUnlocked(WorldBuilder.YardPaved))
                Round(all, runtime, WorldBuilder.YardWide, false);

            if (runtime.Company.IsUnlocked(WorldBuilder.GroundNorth))
                Round(all, runtime, WorldBuilder.GroundN, true);

            if (runtime.Company.IsUnlocked(WorldBuilder.GroundEast))
                Round(all, runtime, WorldBuilder.GroundE, true);
        }

        /// <summary>One bit per piece of floor, so any purchase changes the number.</summary>
        static int Owned(GameRuntime runtime)
        {
            int bits = 0;

            for (int i = 0; i < WorldBuilder.Places.Length; i++)
                if (WorldBuilder.Owns(runtime, WorldBuilder.Places[i])) bits |= 1 << i;

            return bits;
        }

        static void Round(Transform all, GameRuntime runtime, Vector4 area, bool fenced)
        {
            foreach (var along in new[] { true, false })
                foreach (var side in new[] { -1f, 1f })
                {
                    float run = along ? area.w : area.z;
                    float across = (along ? area.z : area.w) / 2f + 0.05f;
                    int count = Mathf.RoundToInt(run / Step);

                    Vector3 At(float at) => along
                        ? new Vector3(area.x + across * side, 0f, area.y + at)
                        : new Vector3(area.x + at, 0f, area.y + across * side);

                    // The kerb runs through where a fence has a gate, the rail does not.
                    Stretch(count, run, at => Clear(runtime, area, At(at)),
                            (from, to) => Kerb(all, At((from + to) / 2f), along, to - from));

                    if (!fenced) continue;

                    Stretch(count, run,
                            at => Clear(runtime, area, At(at)) && !AtGate(At(at)),
                            (from, to) => Rail(all, At(from), At(to), along));
                }
        }

        /// <summary>Walks one edge and hands over every unbroken stretch of it.</summary>
        static void Stretch(int count, float run, System.Func<float, bool> stands,
                            System.Action<float, float> build)
        {
            float from = 0f;
            bool open = false;

            for (int i = 0; i <= count; i++)
            {
                float left = -run / 2f + i * run / count;
                bool here = i < count && stands(left + run / count / 2f);

                if (here && !open) { from = left; open = true; }

                if (!here && open)
                {
                    open = false;
                    if (left - from > 0.4f) build(from, left);
                }
            }
        }

        static bool AtGate(Vector3 at)
        {
            for (int i = 0; i < Gates.Length; i++)
                if (Mathf.Abs(Gates[i].x - at.x) < GateHalf && Mathf.Abs(Gates[i].y - at.z) < GateHalf)
                    return true;

            return false;
        }

        /// <summary>Whether nothing else of the firm's lies here.</summary>
        static bool Clear(GameRuntime runtime, Vector4 mine, Vector3 at)
        {
            for (int i = 0; i < WorldBuilder.Places.Length; i++)
            {
                var place = WorldBuilder.Places[i];
                if (place.Area == mine || !WorldBuilder.Owns(runtime, place)) continue;

                var area = place.Area;
                if (Mathf.Abs(at.x - area.x) < area.z / 2f + Margin &&
                    Mathf.Abs(at.z - area.y) < area.w / 2f + Margin)
                    return false;
            }

            return true;
        }

        static void Kerb(Transform all, Vector3 middle, bool along, float run)
        {
            WorldBuilder.Box(all, "Kante", middle + new Vector3(0f, 0.07f, 0f),
                             along ? new Vector3(0.1f, 0.1f, run) : new Vector3(run, 0.1f, 0.1f),
                             Materials.Weathered);
        }

        static void Rail(Transform all, Vector3 from, Vector3 to, bool along)
        {
            float run = (to - from).magnitude;
            int fields = Mathf.Max(1, Mathf.RoundToInt(run / 2.4f));

            for (int i = 0; i <= fields; i++)
                WorldBuilder.Box(all, "Pfosten",
                                 Vector3.Lerp(from, to, i / (float)fields) + new Vector3(0f, 0.6f, 0f),
                                 new Vector3(0.1f, 1.2f, 0.1f), Materials.DarkWood);

            foreach (float up in new[] { 0.55f, 1.05f })
                WorldBuilder.Box(all, "Zaunlatte", (from + to) / 2f + new Vector3(0f, up, 0f),
                                 along ? new Vector3(0.06f, 0.1f, run) : new Vector3(run, 0.1f, 0.06f),
                                 Materials.Planks);
        }
    }
}
