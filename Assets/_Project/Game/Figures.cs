using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// A person made of boxes, and the few poses one needs: standing, walking, carrying,
    /// working. Built from code like everything else, so a change to the shape shows up in the
    /// diff and not in a file nobody can read.
    ///
    /// There is no animation system behind this. Legs and arms are turned by an angle that
    /// comes out of how far the figure has walked, which is enough to read as walking and
    /// cannot drift out of step with the simulation.
    /// </summary>
    public sealed class Figure
    {
        public Transform Root;
        public Transform Hip;
        public Transform Torso;
        public Transform Head;
        public Transform ArmLeft;
        public Transform ArmRight;
        public Transform LegLeft;
        public Transform LegRight;

        /// <summary>Where something carried is held, in front of the chest.</summary>
        public Transform Hold;

        /// <summary>How far this figure has walked, in metres. Drives the legs.</summary>
        public float Walked;

        /// <summary>
        /// Builds one. The parent decides where it stands, this only decides what it looks
        /// like.
        /// </summary>
        public static Figure Build(Transform parent, string name, Material cloth, Material skin)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);

            var figure = new Figure { Root = root };

            // Everything above the knees hangs off the hip, so one bob moves the whole body.
            figure.Hip = new GameObject("Huefte").transform;
            figure.Hip.SetParent(root, false);
            figure.Hip.localPosition = new Vector3(0f, 0.9f, 0f);

            figure.Torso = Part(figure.Hip, "Rumpf", new Vector3(0f, 0.12f, 0f),
                                new Vector3(0.44f, 0.56f, 0.26f), cloth);

            figure.Head = new GameObject("Kopf").transform;
            figure.Head.SetParent(figure.Hip, false);
            figure.Head.localPosition = new Vector3(0f, 0.52f, 0f);

            Part(figure.Head, "Schaedel", Vector3.zero, new Vector3(0.24f, 0.26f, 0.24f), skin);
            Part(figure.Head, "Haar", new Vector3(0f, 0.1f, -0.01f), new Vector3(0.26f, 0.08f, 0.26f),
                 Materials.Hair);

            figure.ArmLeft = Limb(figure.Hip, "Arm links", new Vector3(-0.28f, 0.3f, 0f), cloth, 0.46f);
            figure.ArmRight = Limb(figure.Hip, "Arm rechts", new Vector3(0.28f, 0.3f, 0f), cloth, 0.46f);

            figure.LegLeft = Limb(root, "Bein links", new Vector3(-0.12f, 0.86f, 0f), Materials.Denim, 0.86f);
            figure.LegRight = Limb(root, "Bein rechts", new Vector3(0.12f, 0.86f, 0f), Materials.Denim, 0.86f);

            figure.Hold = new GameObject("Haende").transform;
            figure.Hold.SetParent(figure.Hip, false);
            figure.Hold.localPosition = new Vector3(0f, 0.18f, 0.38f);

            return figure;
        }

        /// <summary>
        /// The same figure, but as somebody chose to look. Build and colours come out of the
        /// look, the apron and the hat out of what the firm has earned.
        /// </summary>
        public static Figure Build(Transform parent, string name, Core.Look look)
        {
            if (look == null) look = new Core.Look();

            var shirt = Materials.FromHex("shirt" + look.Shirt, look.ShirtHex);
            var skin = Materials.FromHex("skin" + look.Skin, look.SkinHex);

            var figure = Build(parent, name, shirt, skin);

            figure.Root.localScale = new Vector3(look.Width, look.Height, look.Width);

            var trousers = Materials.FromHex("trousers" + look.Trousers, look.TrousersHex);
            Paint(figure.LegLeft, trousers);
            Paint(figure.LegRight, trousers);

            Hair(figure, look);
            Wear(figure, look, shirt);

            return figure;
        }

        /// <summary>
        /// The hair, out of the cut and the colour. The box that Build put on the head is
        /// thrown away first, because a cut is not a colour of that one box.
        /// </summary>
        static void Hair(Figure figure, Core.Look look)
        {
            var old = figure.Head.Find("Haar");
            if (old != null) Object.Destroy(old.gameObject);

            var colour = Materials.FromHex("hair" + look.Hair, look.HairHex);

            switch (look.HairCut)
            {
                case 0:
                    // Short, lying on the skull.
                    Part(figure.Head, "Haar", new Vector3(0f, 0.1f, -0.01f),
                         new Vector3(0.26f, 0.08f, 0.26f), colour);
                    break;

                case 1:
                    // Longer, down over the neck.
                    Part(figure.Head, "Haar", new Vector3(0f, 0.08f, 0f),
                         new Vector3(0.27f, 0.14f, 0.27f), colour);
                    Part(figure.Head, "Haar hinten", new Vector3(0f, -0.06f, -0.12f),
                         new Vector3(0.24f, 0.2f, 0.06f), colour);
                    break;

                case 2:
                    // Tied back.
                    Part(figure.Head, "Haar", new Vector3(0f, 0.1f, -0.01f),
                         new Vector3(0.26f, 0.09f, 0.26f), colour);
                    Part(figure.Head, "Zopf", new Vector3(0f, 0.02f, -0.18f),
                         new Vector3(0.08f, 0.22f, 0.08f), colour);
                    break;

                default:
                    // Nothing on top. A shaved head needs no box at all.
                    break;
            }

            if (look.Beard > 0)
            {
                float deep = look.Beard == 1 ? 0.06f : 0.14f;
                Part(figure.Head, "Bart", new Vector3(0f, -0.09f - deep * 0.3f, 0.1f),
                     new Vector3(0.2f, deep, 0.09f), colour);
            }
        }

        /// <summary>What is worn over the shirt and on the head.</summary>
        static void Wear(Figure figure, Core.Look look, Material shirt)
        {
            if (!string.IsNullOrEmpty(look.Apron))
            {
                var cloth = look.Apron == "apron_leather" ? Materials.FromHex("apron_leather", "#6B4A2E")
                            : look.Apron == "apron_master" ? Materials.FromHex("apron_master", "#2E3340")
                            : Materials.FromHex("apron_canvas", "#C9B28A");

                Part(figure.Torso, "Schuerze", new Vector3(0f, -0.06f, 0.56f),
                     new Vector3(0.82f, 0.9f, 0.12f), cloth);
            }

            if (string.IsNullOrEmpty(look.Hat)) return;

            switch (look.Hat)
            {
                case "cap_ear":
                    var shell = Materials.FromHex("ear_shell", "#C8381F");
                    Part(figure.Head, "Buegel", new Vector3(0f, 0.14f, 0f),
                         new Vector3(0.3f, 0.04f, 0.06f), shell);
                    Part(figure.Head, "Kapsel links", new Vector3(-0.15f, 0.02f, 0f),
                         new Vector3(0.06f, 0.14f, 0.12f), shell);
                    Part(figure.Head, "Kapsel rechts", new Vector3(0.15f, 0.02f, 0f),
                         new Vector3(0.06f, 0.14f, 0.12f), shell);
                    break;

                case "cap_hard":
                    var hard = Materials.FromHex("hard_hat", "#E3B505");
                    Part(figure.Head, "Helm", new Vector3(0f, 0.16f, 0f),
                         new Vector3(0.3f, 0.12f, 0.3f), hard);
                    Part(figure.Head, "Schirm", new Vector3(0f, 0.12f, 0.17f),
                         new Vector3(0.3f, 0.03f, 0.1f), hard);
                    break;

                case "cap_straw":
                    var straw = Materials.FromHex("straw_hat", "#D9C07A");
                    Part(figure.Head, "Hut", new Vector3(0f, 0.17f, 0f),
                         new Vector3(0.26f, 0.12f, 0.26f), straw);
                    Part(figure.Head, "Krempe", new Vector3(0f, 0.12f, 0f),
                         new Vector3(0.48f, 0.02f, 0.48f), straw);
                    break;

                default:
                    Part(figure.Head, "Muetze", new Vector3(0f, 0.15f, 0f),
                         new Vector3(0.28f, 0.1f, 0.28f), shirt);
                    break;
            }
        }

        /// <summary>Repaints a limb and everything hanging off it.</summary>
        static void Paint(Transform part, Material material)
        {
            if (part == null) return;

            var renderers = part.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterial = material;
        }

        /// <summary>
        /// Your own body, seen from inside your own head. The boxes stay, but only their
        /// shadow is drawn: looking down at a torso hanging under your chin is worse than
        /// seeing nothing, and a shadow on the floor still says where you stand.
        /// </summary>
        public static void OnlyShadow(Figure figure)
        {
            if (figure == null || figure.Root == null) return;

            var renderers = figure.Root.GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < renderers.Length; i++)
                renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        /// <summary>One box, without a collider: nobody bumps into these.</summary>
        public static Transform Part(Transform parent, string name, Vector3 at, Vector3 size,
                                     Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = at;
            box.transform.localScale = size;

            Object.Destroy(box.GetComponent<Collider>());
            box.GetComponent<Renderer>().sharedMaterial = material;

            // Cloth on a person is a close weave, not a wall's worth of it.
            Materials.Tile(box, size, 4f);

            return box.transform;
        }

        /// <summary>
        /// An arm or a leg: a joint at the top and the limb hanging off it, so turning the
        /// joint swings the limb instead of sliding it.
        /// </summary>
        static Transform Limb(Transform parent, string name, Vector3 joint, Material material,
                              float length)
        {
            var hinge = new GameObject(name).transform;
            hinge.SetParent(parent, false);
            hinge.localPosition = joint;

            Part(hinge, "Glied", new Vector3(0f, -length / 2f, 0f),
                 new Vector3(0.14f, length, 0.14f), material);

            return hinge;
        }

        /// <summary>
        /// Puts the figure into the pose that goes with what it is doing. Walked is in metres,
        /// so the legs keep step with the ground and not with the frame rate.
        /// </summary>
        public void Pose(float walked, bool carrying, bool working, float time)
        {
            Walked = walked;

            // Two steps per metre and a bit, which looks like walking at a walking pace.
            float phase = walked * 2.6f;
            float swing = Mathf.Sin(phase) * 34f;

            LegLeft.localRotation = Quaternion.Euler(swing, 0f, 0f);
            LegRight.localRotation = Quaternion.Euler(-swing, 0f, 0f);

            // The hip rides up and down with the step, a centimetre, no more.
            Hip.localPosition = new Vector3(0f, 0.9f + Mathf.Abs(Mathf.Cos(phase)) * 0.012f, 0f);

            if (carrying)
            {
                // Both arms forward, holding whatever it is.
                ArmLeft.localRotation = Quaternion.Euler(-72f, 0f, 0f);
                ArmRight.localRotation = Quaternion.Euler(-72f, 0f, 0f);
                return;
            }

            if (working)
            {
                // A short back and forth, as if feeding something in.
                float push = Mathf.Sin(time * 4.2f) * 22f - 48f;

                ArmLeft.localRotation = Quaternion.Euler(push, 0f, 0f);
                ArmRight.localRotation = Quaternion.Euler(push - 8f, 0f, 0f);
                return;
            }

            ArmLeft.localRotation = Quaternion.Euler(-swing * 0.6f, 0f, 0f);
            ArmRight.localRotation = Quaternion.Euler(swing * 0.6f, 0f, 0f);
        }
    }
}
