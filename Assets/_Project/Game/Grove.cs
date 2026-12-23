using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core.World;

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
    /// The wood, drawn. Where the trees stand comes from the seed and which of them are down
    /// comes from the firm, so this only has to look at both: a tree that came down falls over,
    /// a sapling takes its place, and once that has grown up it can be felled again. A guest
    /// runs the same code over the same list and sees the same wood.
    /// </summary>
    public sealed class Grove : MonoBehaviour
    {
        public static Grove Instance { get; private set; }

        sealed class Place
        {
            public TreeSpot Spot;
            public Transform Tree;

            /// <summary>The tree that can be felled, or null while a sapling stands here.</summary>
            public FellableTree Grown;
        }

        readonly List<Place> _places = new List<Place>();

        public int Growing
        {
            get
            {
                var runtime = GameRuntime.Instance;
                return runtime != null && runtime.Company != null ? runtime.Company.Trees.Count : 0;
            }
        }

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Puts a tree on its spot, as big as it is at this moment.</summary>
        public void Plant(TreeSpot spot)
        {
            var place = new Place { Spot = spot };
            _places.Add(place);

            var runtime = GameRuntime.Instance;
            Raise(place, runtime.Company.Trees.Of(spot.Id) == null);
        }

        void Raise(Place place, bool grown)
        {
            var spot = place.Spot;

            // Every tree is drawn from numbers of its own, and they come from its name. The
            // same tree looks the same tomorrow, and the same to everybody.
            var was = Random.state;
            Random.InitState(Number(spot.Id));
            place.Tree = WorldBuilder.Tree(transform, new Vector3(spot.X, 0f, spot.Z), spot.Height,
                                           spot.WoodId, spot.SectorId, spot.StandId);
            Random.state = was;

            place.Grown = grown ? WorldBuilder.MakeFellable(place.Tree, spot.Id) : null;
            if (!grown) Show(place, 0f);
        }

        static int Number(string id)
        {
            int number = 17;
            for (int i = 0; i < id.Length; i++) number = unchecked(number * 31 + id[i]);
            return number;
        }

        void Update()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            var trees = runtime.Company.Trees;
            long now = runtime.Company.Clock.Tick;

            for (int i = 0; i < _places.Count; i++)
            {
                var place = _places[i];
                bool down = trees.Count > 0 && trees.Of(place.Spot.Id) != null;

                // The tree that fell takes itself away once it lies.
                if (place.Tree == null)
                {
                    Raise(place, !down);
                    continue;
                }

                if (place.Grown != null)
                {
                    if (down) place.Grown.Topple();
                    continue;
                }

                if (down)
                {
                    Show(place, trees.Grown(place.Spot.Id, now));
                    continue;
                }

                Show(place, 1f);
                place.Grown = WorldBuilder.MakeFellable(place.Tree, place.Spot.Id);
            }
        }

        /// <summary>A sapling starts at a sixth of its height and gets there steadily.</summary>
        static void Show(Place place, float grown)
        {
            float scale = Mathf.Lerp(0.16f, 1f, Mathf.Clamp01(grown));
            if (Mathf.Abs(place.Tree.localScale.x - scale) > 0.002f)
                place.Tree.localScale = Vector3.one * scale;
        }

        /// <summary>Grows everything at once. For the console, so nobody waits in a test.</summary>
        public int RushAll()
        {
            var runtime = GameRuntime.Instance;
            return runtime != null && runtime.Company != null ? runtime.Company.Trees.Clear() : 0;
        }
    }
}
