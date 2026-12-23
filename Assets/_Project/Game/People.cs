using System.Collections.Generic;
using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Everybody in the workshop who is not you. Nobody has a collider, because ten people and
    /// their apprentices would sooner or later wedge each other into a doorway. This is what
    /// stands in for it: you walk around people, and what you carry does not go through them.
    /// </summary>
    public static class People
    {
        /// <summary>How much room one person takes up, measured from the middle.</summary>
        const float Room = 0.62f;
        const float Body = 0.24f;

        static readonly List<Transform> All = new List<Transform>();

        public static void Join(Transform body)
        {
            if (body != null && !All.Contains(body)) All.Add(body);
        }

        /// <summary>
        /// Bends a step around whoever is in the way. A quarter of it always gets through, so
        /// somebody standing in a door slows you down and never locks you in.
        /// </summary>
        public static Vector3 Around(Vector3 at, Vector3 wish)
        {
            if (wish.sqrMagnitude < 0.0001f) return wish;

            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (All[i] == null) { All.RemoveAt(i); continue; }

                var toward = All[i].position - at;
                if (Mathf.Abs(toward.y) > 1.2f) continue;

                toward.y = 0f;
                float away = toward.magnitude;
                if (away > Room || away < 0.01f) continue;

                toward /= away;
                float into = Vector3.Dot(wish, toward);
                if (into > 0f) wish -= toward * into * 0.75f;
            }

            return wish;
        }

        /// <summary>
        /// How far something this thick can be held out before it meets somebody. Seen from
        /// above, because a person is as good as a post.
        /// </summary>
        public static float Ahead(Vector3 from, Vector3 way, float reach, float thick)
        {
            var flat = new Vector2(way.x, way.z);
            if (flat.sqrMagnitude < 0.01f) return reach;

            float round = Body + Mathf.Min(thick, 0.3f);
            float free = reach;

            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (All[i] == null) { All.RemoveAt(i); continue; }

                float up = from.y - All[i].position.y;
                if (up < -0.2f || up > 2.2f) continue;

                var middle = new Vector2(All[i].position.x - from.x, All[i].position.z - from.z);
                float along = Vector2.Dot(middle, flat) / flat.sqrMagnitude;
                if (along <= 0f) continue;

                float past = (middle - flat * along).sqrMagnitude;
                if (past >= round * round) continue;

                float meets = along - Mathf.Sqrt((round * round - past) / flat.sqrMagnitude);
                if (meets < free) free = Mathf.Max(0f, meets);
            }

            return free;
        }
    }
}
