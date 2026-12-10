using System.Collections.Generic;
using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>What a tree is made of, so a sapling knows what it will become.</summary>
    public sealed class TreeShape : MonoBehaviour
    {
        public float Height = 6f;
        public string WoodId = "spruce";

        /// <summary>Which piece of forest this stands in, and whose right it needs.</summary>
        public string SectorId = "home";

        /// <summary>The patch out of the laid out wood, for the landing that takes its logs.</summary>
        public string StandId = "";
    }

    /// <summary>
    /// The wood keeps growing. A felled tree leaves a sapling on its spot that grows back to
    /// full size, and only then can it be felled again. Without this the forest runs out and
    /// the whole game ends with it.
    ///
    /// Growth runs on the simulation clock, not on frames, so it keeps time with production and
    /// survives a saved game.
    /// </summary>
    public sealed class Grove : MonoBehaviour
    {
        public static Grove Instance { get; private set; }

        sealed class Sapling
        {
            public Transform Tree;
            public float Height;
            public double Planted;
            public double Takes;
        }

        readonly List<Sapling> _growing = new List<Sapling>();

        public int Growing => _growing.Count;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Puts a sapling where a tree stood.</summary>
        public void Plant(Vector3 at, float height, string woodId, string sectorId = null)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            var wood = runtime.Content.Wood(woodId);
            double takes = wood != null ? wood.RegrowSeconds : 180f;

            var tree = WorldBuilder.Tree(transform, transform.InverseTransformPoint(at), height, woodId,
                                         sectorId);
            var sapling = new Sapling
            {
                Tree = tree,
                Height = height,
                Planted = runtime.Company.Clock.Seconds,
                Takes = takes < 1.0 ? 1.0 : takes
            };

            _growing.Add(sapling);
            Show(sapling, 0f);
        }

        void Update()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || _growing.Count == 0) return;

            double now = runtime.Company.Clock.Seconds;

            for (int i = _growing.Count - 1; i >= 0; i--)
            {
                var sapling = _growing[i];
                if (sapling.Tree == null)
                {
                    _growing.RemoveAt(i);
                    continue;
                }

                float grown = (float)((now - sapling.Planted) / sapling.Takes);
                if (grown < 1f)
                {
                    Show(sapling, grown);
                    continue;
                }

                Show(sapling, 1f);
                WorldBuilder.MakeFellable(sapling.Tree);
                _growing.RemoveAt(i);
            }
        }

        /// <summary>A sapling starts at a sixth of its height and gets there steadily.</summary>
        static void Show(Sapling sapling, float grown)
        {
            float scale = Mathf.Lerp(0.16f, 1f, Mathf.Clamp01(grown));
            sapling.Tree.localScale = Vector3.one * scale;
        }

        /// <summary>Grows everything at once. For the console, so nobody waits in a test.</summary>
        public int RushAll()
        {
            int count = _growing.Count;
            for (int i = _growing.Count - 1; i >= 0; i--)
            {
                var sapling = _growing[i];
                if (sapling.Tree == null) continue;

                Show(sapling, 1f);
                WorldBuilder.MakeFellable(sapling.Tree);
            }
            _growing.Clear();
            return count;
        }
    }
}
