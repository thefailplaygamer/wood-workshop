using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The bodies of the hired hands. One manager with one Update for all of them, because a
    /// person is data in the core and only a shape here: the core says where somebody is, this
    /// walks a body there and swings its legs on the way.
    /// </summary>
    public sealed class Crewmates : MonoBehaviour
    {
        public static Crewmates Instance { get; private set; }

        readonly Dictionary<string, Body> _bodies = new Dictionary<string, Body>();
        readonly List<string> _gone = new List<string>();

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            var hands = runtime.Company.Hands.All;

            for (int i = 0; i < hands.Count; i++)
            {
                var hand = hands[i];

                Body body;
                if (!_bodies.TryGetValue(hand.Id, out body))
                {
                    body = Body.Build(transform, hand);
                    _bodies.Add(hand.Id, body);
                }

                body.Follow(hand, runtime);
            }

            // Anybody the core no longer knows has left the firm.
            _gone.Clear();
            foreach (var pair in _bodies)
            {
                bool there = false;
                for (int i = 0; i < hands.Count; i++) if (hands[i].Id == pair.Key) { there = true; break; }

                if (!there) _gone.Add(pair.Key);
            }

            for (int i = 0; i < _gone.Count; i++)
            {
                var body = _bodies[_gone[i]];
                if (body.Figure != null && body.Figure.Root != null) Destroy(body.Figure.Root.gameObject);

                _bodies.Remove(_gone[i]);
            }
        }

        /// <summary>One hired hand as something you can see.</summary>
        sealed class Body
        {
            public Figure Figure;
            public Transform Load;
            ItemKey _loaded;
            int _many;

            Vector3 _was;
            float _walked;

            public static Body Build(Transform parent, Apprentice hand)
            {
                var body = new Body();

                body.Figure = Figure.Build(parent, "Hand " + hand.Id, Materials.Apron, Materials.Skin);
                body.Figure.Root.position =
                    new Vector3(hand.X, WorldBuilder.LevelHeight(hand.Level), hand.Z);
                body._was = body.Figure.Root.position;

                // What they carry, a few pieces of it, because twenty dowels in two hands are
                // one armful.
                body.Load = new GameObject("Fracht").transform;
                body.Load.SetParent(body.Figure.Hold, false);
                body.Load.gameObject.SetActive(false);

                People.Join(body.Figure.Root);

                Nameplate.Hang(body.Figure.Root, new Vector3(0f, 1.95f, 0f), 12f,
                               new Color(0.92f, 0.88f, 0.76f)).text = hand.Name;

                return body;
            }

            /// <summary>
            /// Walks the body to where the core says the person is. Ten steps a second in the
            /// simulation, sixty frames on screen, so the gap is walked and not jumped.
            /// </summary>
            public void Follow(Apprentice hand, GameRuntime runtime)
            {
                var root = Figure.Root;
                var want = new Vector3(hand.X, WorldBuilder.LevelHeight(hand.Level), hand.Z);

                // A body that is suddenly somewhere else was just hired or just loaded.
                if ((root.position - want).sqrMagnitude > 25f) root.position = want;

                root.position = Vector3.MoveTowards(root.position, want, Time.deltaTime * 4f);

                var moved = root.position - _was;
                _was = root.position;

                float step = new Vector2(moved.x, moved.z).magnitude;
                _walked += step;

                if (step > 0.0015f)
                {
                    var look = Quaternion.LookRotation(new Vector3(moved.x, 0f, moved.z));
                    root.rotation = Quaternion.RotateTowards(root.rotation, look, Time.deltaTime * 420f);
                }
                else if (hand.AtPost && hand.Post >= 0 && hand.Post < runtime.Company.Factory.Count)
                {
                    // Standing at a machine means facing it.
                    var machine = runtime.Company.Factory.At(hand.Post);
                    var toward = new Vector3(machine.X - root.position.x, 0f, machine.Z - root.position.z);

                    if (toward.sqrMagnitude > 0.01f)
                        root.rotation = Quaternion.RotateTowards(root.rotation,
                                                                 Quaternion.LookRotation(toward),
                                                                 Time.deltaTime * 240f);
                }


                bool carrying = hand.Carried > 0;
                bool working = hand.AtPost && !carrying;

                Figure.Pose(_walked, carrying, working, Time.time);

                if (Load.gameObject.activeSelf != carrying) Load.gameObject.SetActive(carrying);

                if (carrying) Pack(hand.Load, Mathf.Min(hand.Carried, 6));
            }

            /// <summary>Rebuilds the armful, but only when it is a different one.</summary>
            void Pack(ItemKey key, int many)
            {
                if (_loaded.Equals(key) && _many == many) return;

                _loaded = key;
                _many = many;

                for (int i = Load.childCount - 1; i >= 0; i--) Object.Destroy(Load.GetChild(i).gameObject);
                Load.localPosition = Figure.Grip(ItemFactory.Armful(key, many, Load), false);
            }
        }
    }
}
