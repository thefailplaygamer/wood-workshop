using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Core;
using WoodWorkshop.Core.World;
using WoodWorkshop.Game;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// Walks the works after every purchase and looks whether somebody on foot gets into what
    /// was just paid for. The rooms once had doorways in the walls and boards across the
    /// doorways, and no test noticed, because all of them asked the plan and not the floor.
    /// </summary>
    public sealed class ReachTests
    {
        const float Cell = 0.2f;
        const float West = -20f;
        const float South = -16f;
        const int Wide = 220;
        const int Deep = 220;

        static readonly string[] Order =
        {
            "", "shelves", "second_lathe", "third_lathe", "shipping_ramp", "annex", "barn",
            "big_hall", "yard_paved", "ground_north", "hall_two", "ground_east", "hall_three",
            "steel_deck", "sawmill"
        };

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return null;
            yield return null;

            var runtime = GameRuntime.Instance;
            Assert.IsNotNull(runtime, "Das Spiel ist nicht gestartet");

            // An empty workshop, not whatever the owner of this machine saved last.
            runtime.Persistence = false;
            runtime.StartFresh("Test");
            Bootstrap.Rebuild();
            yield return null;
        }

        static bool Free(float x, float z)
        {
            var hits = Physics.OverlapCapsule(new Vector3(x, 0.78f, z), new Vector3(x, 1.42f, z), 0.33f,
                                              ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits.Length; i++)
                if (hits[i].GetComponentInParent<CharacterController>() == null) return false;

            return true;
        }

        [UnityTest]
        public IEnumerator JederGekaufteRaumIstZuFussErreichbar()
        {
            var runtime = GameRuntime.Instance;

            foreach (var step in Order)
            {
                if (step.Length > 0) runtime.Company.UnlockedUpgrades.Add(step);
                runtime.Company.Fitting();
                WorldBuilder.Fit(runtime);

                for (int i = 0; i < 4; i++) yield return null;
                Physics.SyncTransforms();

                var free = new bool[Wide, Deep];
                var seen = new bool[Wide, Deep];

                for (int i = 0; i < Wide; i++)
                    for (int j = 0; j < Deep; j++)
                        free[i, j] = Free(West + i * Cell, South + j * Cell);

                var player = Bootstrap.Player.transform.position;
                var start = new Vector2Int(Mathf.RoundToInt((player.x - West) / Cell),
                                           Mathf.RoundToInt((player.z - South) / Cell));

                var open = new Queue<Vector2Int>();
                open.Enqueue(start);
                seen[start.x, start.y] = true;

                while (open.Count > 0)
                {
                    var at = open.Dequeue();

                    foreach (var way in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        var next = at + way;
                        if (next.x < 0 || next.y < 0 || next.x >= Wide || next.y >= Deep) continue;
                        if (seen[next.x, next.y] || !free[next.x, next.y]) continue;

                        seen[next.x, next.y] = true;
                        open.Enqueue(next);
                    }
                }

                foreach (var place in WorldBuilder.Places)
                {
                    if (!WorldBuilder.Owns(runtime, place)) continue;

                    int room = 0, walked = 0;

                    for (int i = 0; i < Wide; i++)
                        for (int j = 0; j < Deep; j++)
                        {
                            float x = West + i * Cell, z = South + j * Cell;
                            if (Mathf.Abs(x - place.Area.x) > place.Area.z / 2f) continue;
                            if (Mathf.Abs(z - place.Area.y) > place.Area.w / 2f) continue;
                            if (!free[i, j]) continue;

                            room++;
                            if (seen[i, j]) walked++;
                        }

                    Assert.Greater(walked, room * 0.9f,
                                   "Nach " + (step.Length > 0 ? step : "dem Start") + " kommt man nicht auf " +
                                   (place.Needs ?? "den Hof") + " " + place.Area + ": " + walked + " von " + room);
                }
            }
        }

        /// <summary>The wood keeps clear of the works, and it knows them from its own list.</summary>
        [Test]
        public void DerWaldKenntDasGelaende()
        {
            foreach (var place in WorldBuilder.Places)
                Assert.IsTrue(Plots.Covers(place.Area.x, place.Area.y, 0.5f),
                              "Der Wald weiß nichts von " + place.Needs + " " + place.Area);
        }

        /// <summary>A collection point stands where it was bought, not after the next start.</summary>
        [UnityTest]
        public IEnumerator EinSammelplatzStehtSofort()
        {
            var runtime = GameRuntime.Instance;
            var stand = runtime.Company.Forest.Stands[0];

            runtime.Company.Landings.Add(stand.Id, runtime.Content);
            WorldBuilder.Fit(runtime);
            yield return null;

            Assert.IsNotNull(Bootstrap.WorldRoot.Find("Wald/Sammelplatz " + stand.Id),
                             "Der Sammelplatz fehlt bis zum nächsten Start");
        }
    }
}
