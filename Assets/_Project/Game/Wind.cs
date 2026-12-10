using System.Collections.Generic;
using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Moves the crowns of the trees. One manager for the whole wood, because two hundred
    /// trees with an Update each would cost more than the rest of the game together.
    ///
    /// Nothing here touches the simulation. A tree leans in the wind and still stands exactly
    /// where the data says it stands.
    /// </summary>
    public sealed class Wind : MonoBehaviour
    {
        public static Wind Instance { get; private set; }

        sealed class Leaning
        {
            public Transform Tree;
            public Quaternion Rest;
            public float Own;
            public float Strength;
        }

        readonly List<Leaning> _trees = new List<Leaning>();

        /// <summary>How far out from the camera a tree still gets moved, in metres.</summary>
        public float Reach = 34f;

        float _gust;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>
        /// Takes a tree into the wind. Called when one is built or grown, so a sapling that
        /// comes up later sways like everything around it.
        /// </summary>
        public static void Take(Transform tree, float height)
        {
            if (Instance == null || tree == null) return;

            Instance._trees.Add(new Leaning
            {
                Tree = tree,
                Rest = tree.localRotation,

                // Out of the position, so every tree has its own beat and the wood does not
                // breathe as one animal.
                Own = Mathf.Abs(tree.position.x * 0.7f + tree.position.z * 1.3f) % 6.283f,
                Strength = Mathf.Clamp(height / 7f, 0.4f, 1.3f)
            });
        }

        void Update()
        {
            var eye = Camera.main;
            var from = eye != null ? eye.transform.position : Vector3.zero;

            float reach = Reach * Reach;
            float now = Time.time;

            // The wind comes and goes rather than blowing on one note.
            _gust = 0.6f + Mathf.Sin(now * 0.23f) * 0.25f + Mathf.Sin(now * 0.07f) * 0.15f;

            for (int i = _trees.Count - 1; i >= 0; i--)
            {
                var tree = _trees[i];
                if (tree.Tree == null) { _trees.RemoveAt(i); continue; }

                if ((tree.Tree.position - from).sqrMagnitude > reach) continue;

                float sway = Mathf.Sin(now * 1.1f + tree.Own) * 1.5f +
                             Mathf.Sin(now * 2.7f + tree.Own * 2f) * 0.5f;

                sway *= _gust * tree.Strength;

                tree.Tree.localRotation = tree.Rest * Quaternion.Euler(sway * 0.4f, 0f, sway);
            }
        }

        /// <summary>
        /// Lets go of one tree. A tree that is falling, or being carried, moves on its own and
        /// two things turning the same transform fight each other.
        /// </summary>
        public static void Let(Transform tree)
        {
            if (Instance == null || tree == null) return;

            for (int i = Instance._trees.Count - 1; i >= 0; i--)
                if (Instance._trees[i].Tree == tree) Instance._trees.RemoveAt(i);
        }

        /// <summary>Lets go of everything, for a world that is being rebuilt.</summary>
        public static void Clear()
        {
            if (Instance != null) Instance._trees.Clear();
        }
    }
}
