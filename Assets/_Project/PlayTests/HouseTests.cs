using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Game;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// The building itself: that you can get in and out. A board across the doorway at hip
    /// height is invisible in a screenshot and stops the game dead, so it gets a test.
    /// </summary>
    public sealed class HouseTests
    {
        GameRuntime Runtime => GameRuntime.Instance;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            yield return null;
            yield return null;

            GameFlow.Begin();
            Assert.IsNotNull(Runtime, "Kein GameRuntime, das Spiel startet nicht");
            Runtime.Persistence = false;

            yield return null;
        }

        /// <summary>
        /// The way in, walked as a capsule the size of the player, from the yard to the middle
        /// of the hall and back out again.
        /// </summary>
        [UnityTest]
        public IEnumerator DurchDieTuerKommtMan()
        {
            yield return null;

            var outside = new Vector3(0f, 1f, -5.5f);
            var inside = new Vector3(0f, 1f, 0f);

            Assert.IsNull(Hit(outside, inside), "etwas steht im Eingang");
            Assert.IsNull(Hit(inside, outside), "etwas steht im Ausgang");
        }

        /// <summary>Nothing may stand in the doorway itself, at any height a person needs.</summary>
        [UnityTest]
        public IEnumerator DerTuerrahmenIstFrei()
        {
            yield return null;

            float half = 3.3f;

            for (float up = 0.6f; up <= 1.8f; up += 0.4f)
            {
                var from = new Vector3(0f, up, -half - 1.2f);
                var to = new Vector3(0f, up, -half + 1.2f);

                Assert.IsNull(Hit(from, to), "bei " + up + " Meter steht etwas in der Tuer");
            }
        }

        /// <summary>
        /// What stands in the way between two points, or nothing. Whoever is walking is not in
        /// their own way, and the floor carries the walk instead of blocking it.
        /// </summary>
        static string Hit(Vector3 from, Vector3 to)
        {
            var way = to - from;

            var hits = Physics.CapsuleCastAll(from + Vector3.up * 0.2f, from - Vector3.up * 0.2f, 0.25f,
                                              way.normalized, way.magnitude);

            var player = Bootstrap.Player != null ? Bootstrap.Player.transform : null;

            for (int i = 0; i < hits.Length; i++)
            {
                var collider = hits[i].collider;
                if (collider == null) continue;

                if (player != null && collider.transform.IsChildOf(player)) continue;

                string name = collider.name;
                if (name == "Hallenboden" || name == "Boden" || name == "Hof" || name == "Spieler")
                    continue;

                return name;
            }

            return null;
        }
    }
}
