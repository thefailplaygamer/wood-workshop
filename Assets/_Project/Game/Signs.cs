using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The signs in the room, as bodies. One manager with one Update for all of them, the same
    /// way the hired hands are done: the core says where a sign stands and what it says, this
    /// puts a post there and takes it away again when its time is up.
    /// </summary>
    public sealed class Signs : MonoBehaviour
    {
        public static Signs Instance { get; private set; }

        /// <summary>How high the head of a sign floats over the floor.</summary>
        public const float Head = 1.35f;

        readonly Dictionary<Mark, GameObject> _posts = new Dictionary<Mark, GameObject>();
        readonly List<Mark> _gone = new List<Mark>();

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// The one key for the whole system: put one down, press again to say something else,
        /// and once more to take it away. A guest asks the host, like with everything else.
        /// </summary>
        public static void Watch()
        {
            if (!Input.GetKeyDown(Keys.Mark)) return;
            if (InputGate.Mode != InputGate.State.Play) return;

            var runtime = GameRuntime.Instance;
            var player = Bootstrap.Player;
            if (runtime == null || runtime.Company == null || player == null) return;

            var at = player.transform.position;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Mark, "", Mathf.RoundToInt(at.x * 100f),
                            Mathf.RoundToInt(at.z * 100f));
                return;
            }

            Leave(runtime, runtime.Company.Crew.Me, at);
        }

        /// <summary>
        /// What one press does, wherever it came from. The host runs this for everybody, so a
        /// guest and the host get the same answer out of the same spot.
        /// </summary>
        public static void Leave(GameRuntime runtime, CrewMember who, Vector3 at)
        {
            if (runtime == null || runtime.Company == null || who == null) return;

            var company = runtime.Company;
            int level = at.y > WorldBuilder.DeckTop - 1f
                        ? Core.Simulation.Walk.Deck : Core.Simulation.Walk.Ground;

            var standing = company.Marks.At(who.Key, at.x, at.z, level);

            if (standing != null)
            {
                var turned = company.Marks.Turn(company.Clock, runtime.Content, standing);
                Say(runtime, who, turned, at);
                return;
            }

            var put = company.Marks.Put(company.Clock, runtime.Content,
                                        runtime.Content.MarkKinds.Count > 0
                                        ? runtime.Content.MarkKinds[0].Id : null,
                                        who.Key, at.x, at.y, at.z, level);

            if (put == null)
            {
                NetGame.Tell(who, "mark.full");
                return;
            }

            Say(runtime, who, put, at);
        }

        static void Say(GameRuntime runtime, CrewMember who, Mark mark, Vector3 at)
        {
            if (mark == null)
            {
                NetGame.Tell(who, "mark.gone");
                Sounds.Play(Sounds.Tap, at, 0.3f, 1.3f);
                return;
            }

            var def = runtime.Content.Mark(mark.Kind);
            if (def != null) NetGame.Tell(who, Lang.Pack("mark.set", "@mark." + def.Id));
        }

        void Update()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            var marks = runtime.Company.Marks.All;

            for (int i = 0; i < marks.Count; i++)
            {
                var mark = marks[i];

                GameObject post;
                if (!_posts.TryGetValue(mark, out post) || post == null)
                {
                    post = Build(transform, runtime, mark);
                    _posts[mark] = post;
                }

                Dress(runtime, mark, post);
            }

            // Whatever the core dropped goes with it, so an old sign cannot stay standing.
            _gone.Clear();
            foreach (var pair in _posts)
            {
                bool there = false;
                for (int i = 0; i < marks.Count; i++) if (marks[i] == pair.Key) there = true;
                if (!there) _gone.Add(pair.Key);
            }

            for (int i = 0; i < _gone.Count; i++)
            {
                if (_posts[_gone[i]] != null) Destroy(_posts[_gone[i]]);
                _posts.Remove(_gone[i]);
            }
        }

        /// <summary>A thin post with a coloured head and the name of whoever put it there.</summary>
        static GameObject Build(Transform parent, GameRuntime runtime, Mark mark)
        {
            var root = new GameObject("Mark");
            root.transform.SetParent(parent, false);

            var stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stick.name = "Stiel";
            stick.transform.SetParent(root.transform, false);
            stick.transform.localPosition = new Vector3(0f, Head / 2f, 0f);
            stick.transform.localScale = new Vector3(0.04f, Head / 2f, 0.04f);
            Object.Destroy(stick.GetComponent<Collider>());
            stick.GetComponent<MeshRenderer>().sharedMaterial = Materials.Metal;

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Kopf";
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, Head, 0f);
            head.transform.localScale = new Vector3(0.18f, 0.18f, 0.18f);
            Object.Destroy(head.GetComponent<Collider>());

            var tag = new GameObject("Name").AddComponent<TextMesh>();
            tag.transform.SetParent(root.transform, false);
            tag.transform.localPosition = new Vector3(0f, Head + 0.26f, 0f);
            tag.characterSize = 0.06f;
            tag.fontSize = 64;
            tag.anchor = TextAnchor.LowerCenter;
            tag.alignment = TextAlignment.Center;
            tag.color = Color.white;

            return root;
        }

        /// <summary>The colour and the word, which both change when somebody presses again.</summary>
        static void Dress(GameRuntime runtime, Mark mark, GameObject post)
        {
            if (post == null) return;

            post.transform.position = new Vector3(mark.X, mark.Y, mark.Z);

            var def = runtime.Content.Mark(mark.Kind);
            var head = post.transform.Find("Kopf");
            var tag = post.GetComponentInChildren<TextMesh>();

            if (head != null && def != null)
            {
                var renderer = head.GetComponent<MeshRenderer>();
                if (renderer != null) renderer.sharedMaterial = Materials.FromHex("mark_" + def.Id, "#" + def.Colour);
            }

            if (tag != null)
            {
                var member = runtime.Company.Crew.Find(mark.By);
                string name = member != null ? member.Name : "";

                tag.text = def != null ? def.Display + (name.Length > 0 ? "\n" + name : "") : name;

                var camera = Camera.main;
                if (camera != null)
                    tag.transform.rotation =
                        Quaternion.LookRotation(tag.transform.position - camera.transform.position);
            }
        }

        /// <summary>Six hex digits out of the content file, as a colour.</summary>
        public static Color Tint(string hex)
        {
            Color colour;
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString("#" + hex, out colour))
                return colour;

            return Color.white;
        }
    }
}
