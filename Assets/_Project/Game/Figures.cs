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

        /// <summary>When the arms last came down on something.</summary>
        public float SwungAt = -10f;

        /// <summary>
        /// Where a swing is after so many seconds: minus one is all the way up, one is in the
        /// wood, nought is at rest. The way down is short, because the sound is already there.
        /// </summary>
        public static float Swing(float since, float stuck = 0f)
        {
            const float up = 0.07f, down = 0.15f, rest = 0.2f, back = 0.42f;

            if (since < 0f) return 0f;
            if (since < up) return -Mathf.SmoothStep(0f, 1f, since / up);
            if (since < down)
            {
                float part = (since - up) / (down - up);
                return Mathf.Lerp(-1f, 1f, part * part);
            }

            if (since < rest + stuck) return 1f;
            return 1f - Mathf.SmoothStep(0f, 1f, (since - rest - stuck) / (back - rest));
        }

        /// <summary>How far that lifts the arms of a figure, in degrees.</summary>
        public static float Raise(float swing) => swing < 0f ? swing * 105f : swing * 18f;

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
            Part(figure.Head, "Haar", new Vector3(0f, 0.105f, -0.005f), new Vector3(0.265f, 0.08f, 0.275f),
                 Materials.Hair);
            Face(figure.Head, skin, Materials.Hair);

            figure.ArmLeft = Limb(figure.Hip, "Arm links", new Vector3(-0.28f, 0.3f, 0f), cloth, 0.46f);
            figure.ArmRight = Limb(figure.Hip, "Arm rechts", new Vector3(0.28f, 0.3f, 0f), cloth, 0.46f);

            figure.LegLeft = Limb(root, "Bein links", new Vector3(-0.12f, 0.86f, 0f), Materials.Denim, 0.86f);
            figure.LegRight = Limb(root, "Bein rechts", new Vector3(0.12f, 0.86f, 0f), Materials.Denim, 0.86f);

            // Hands and boots, so an arm ends in something that can hold and a leg in
            // something that can stand.
            foreach (var arm in new[] { figure.ArmLeft, figure.ArmRight })
                Part(arm, "Hand", new Vector3(0f, -0.49f, 0f), new Vector3(0.11f, 0.1f, 0.12f), skin);

            foreach (var leg in new[] { figure.LegLeft, figure.LegRight })
                Part(leg, "Schuh", new Vector3(0f, -0.81f, 0.04f), new Vector3(0.16f, 0.1f, 0.25f),
                     Materials.Boot);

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

            var shirt = Materials.Woven("shirt" + look.Shirt, look.ShirtHex);
            var skin = Materials.Plain("skin" + look.Skin, look.SkinHex);

            var figure = Build(parent, name, shirt, skin);

            figure.Root.localScale = new Vector3(look.Width, look.Height, look.Width);

            var trousers = Materials.Woven("trousers" + look.Trousers, look.TrousersHex);
            Paint(figure.LegLeft, trousers);
            Paint(figure.LegRight, trousers);

            Hair(figure, look);
            Wear(figure, look, shirt);

            return figure;
        }

        /// <summary>
        /// Two eyes, brows, a nose, a mouth and ears. Flat boxes on the front of the head, and
        /// they turn with it, so from across the hall you can see where somebody is looking.
        /// </summary>
        static void Face(Transform head, Material skin, Material hair)
        {
            var white = Materials.Flat("eye_white", new Color(0.95f, 0.94f, 0.9f), 0.4f);
            var dark = Materials.Flat("eye_dark", new Color(0.12f, 0.09f, 0.08f), 0.5f);
            var lips = Materials.Flat("lips", new Color(0.5f, 0.25f, 0.21f), 0.15f);

            foreach (var side in new[] { -1f, 1f })
            {
                Part(head, "Auge " + side, new Vector3(side * 0.055f, 0.012f, 0.119f),
                     new Vector3(0.052f, 0.036f, 0.01f), white);
                Part(head, "Pupille " + side, new Vector3(side * 0.053f, 0.012f, 0.123f),
                     new Vector3(0.024f, 0.032f, 0.01f), dark);
                Part(head, "Braue " + side, new Vector3(side * 0.056f, 0.047f, 0.122f),
                     new Vector3(0.064f, 0.013f, 0.014f), hair);
                Part(head, "Ohr " + side, new Vector3(side * 0.128f, 0f, -0.005f),
                     new Vector3(0.026f, 0.06f, 0.045f), skin);
            }

            Part(head, "Nase", new Vector3(0f, -0.018f, 0.132f), new Vector3(0.034f, 0.05f, 0.036f), skin);
            Part(head, "Mund", new Vector3(0f, -0.068f, 0.119f), new Vector3(0.066f, 0.013f, 0.01f), lips);

            // The corners a little higher, or the whole crew looks as if the pay were late.
            foreach (var side in new[] { -1f, 1f })
                Part(head, "Mundwinkel " + side, new Vector3(side * 0.038f, -0.061f, 0.119f),
                     new Vector3(0.016f, 0.013f, 0.01f), lips);
        }

        /// <summary>
        /// The hair, out of the cut and the colour. The box that Build put on the head is
        /// thrown away first, because a cut is not a colour of that one box.
        /// </summary>
        static void Hair(Figure figure, Core.Look look)
        {
            var old = figure.Head.Find("Haar");
            if (old != null)
            {
                // Destroy waits for the end of the frame, and a portrait is taken before that.
                old.gameObject.SetActive(false);
                Object.Destroy(old.gameObject);
            }

            var colour = Materials.Plain("hair" + look.Hair, look.HairHex);

            foreach (Transform part in figure.Head)
                if (part.name.StartsWith("Braue")) part.GetComponent<Renderer>().sharedMaterial = colour;

            switch (look.HairCut)
            {
                case 0:
                    // Short, lying on the skull.
                    Part(figure.Head, "Haar", new Vector3(0f, 0.105f, -0.005f),
                         new Vector3(0.265f, 0.08f, 0.275f), colour);
                    break;

                case 1:
                    // Longer, down over the neck.
                    Part(figure.Head, "Haar", new Vector3(0f, 0.105f, 0f),
                         new Vector3(0.27f, 0.09f, 0.27f), colour);
                    Part(figure.Head, "Haar hinten", new Vector3(0f, -0.04f, -0.12f),
                         new Vector3(0.27f, 0.24f, 0.06f), colour);
                    foreach (var side in new[] { -1f, 1f })
                        Part(figure.Head, "Haar " + side, new Vector3(side * 0.132f, -0.02f, -0.045f),
                             new Vector3(0.03f, 0.22f, 0.13f), colour);
                    break;

                case 2:
                    // Tied back.
                    Part(figure.Head, "Haar", new Vector3(0f, 0.1f, -0.01f),
                         new Vector3(0.265f, 0.09f, 0.275f), colour);
                    Part(figure.Head, "Haar hinten", new Vector3(0f, 0.03f, -0.12f),
                         new Vector3(0.25f, 0.14f, 0.05f), colour);
                    Part(figure.Head, "Zopf", new Vector3(0f, 0.02f, -0.18f),
                         new Vector3(0.08f, 0.22f, 0.08f), colour);
                    break;

                default:
                    // Nothing on top. A shaved head needs no box at all.
                    break;
            }

            if (look.Beard > 0)
            {
                // Starts under the mouth and runs up the cheeks, so the mouth stays to be seen.
                float deep = look.Beard == 1 ? 0.05f : 0.13f;
                Part(figure.Head, "Bart", new Vector3(0f, -0.08f - deep * 0.5f, 0.085f),
                     new Vector3(0.22f, deep, 0.09f), colour);

                foreach (var side in new[] { -1f, 1f })
                    Part(figure.Head, "Bart " + side, new Vector3(side * 0.09f, -0.075f, 0.09f),
                         new Vector3(0.066f, 0.05f, 0.075f), colour);

                if (look.Beard > 1)
                    Part(figure.Head, "Schnurrbart", new Vector3(0f, -0.05f, 0.122f),
                         new Vector3(0.1f, 0.016f, 0.016f), colour);
            }
        }

        /// <summary>What is worn over the shirt and on the head.</summary>
        static void Wear(Figure figure, Core.Look look, Material shirt)
        {
            if (!string.IsNullOrEmpty(look.Apron))
            {
                var cloth = look.Apron == "apron_leather" ? Materials.Woven("apron_leather", "#6B4A2E")
                            : look.Apron == "apron_master" ? Materials.Woven("apron_master", "#2E3340")
                            : Materials.Woven("apron_canvas", "#C9B28A");

                Part(figure.Torso, "Schuerze", new Vector3(0f, -0.06f, 0.56f),
                     new Vector3(0.82f, 0.9f, 0.12f), cloth);
            }

            if (string.IsNullOrEmpty(look.Hat)) return;

            switch (look.Hat)
            {
                case "cap_ear":
                    var shell = Materials.Plain("ear_shell", "#C8381F");
                    Part(figure.Head, "Buegel", new Vector3(0f, 0.14f, 0f),
                         new Vector3(0.3f, 0.04f, 0.06f), shell);
                    Part(figure.Head, "Kapsel links", new Vector3(-0.15f, 0.02f, 0f),
                         new Vector3(0.06f, 0.14f, 0.12f), shell);
                    Part(figure.Head, "Kapsel rechts", new Vector3(0.15f, 0.02f, 0f),
                         new Vector3(0.06f, 0.14f, 0.12f), shell);
                    break;

                case "cap_hard":
                    var hard = Materials.Plain("hard_hat", "#E3B505");
                    Part(figure.Head, "Helm", new Vector3(0f, 0.16f, 0f),
                         new Vector3(0.3f, 0.12f, 0.3f), hard);
                    Part(figure.Head, "Schirm", new Vector3(0f, 0.12f, 0.17f),
                         new Vector3(0.3f, 0.03f, 0.1f), hard);
                    break;

                case "cap_straw":
                    var straw = Materials.Woven("straw_hat", "#D9C07A");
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
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i].name == "Glied") renderers[i].sharedMaterial = material;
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

        /// <summary>One arm on its own, for somebody who sees their own fist fly at a tree.</summary>
        public static Transform Fist(Transform parent, Core.Look look)
        {
            var arm = new GameObject("Faust").transform;
            arm.SetParent(parent, false);

            Part(arm, "Aermel", new Vector3(0f, 0f, -0.2f), new Vector3(0.12f, 0.12f, 0.34f),
                 Materials.Woven("shirt" + look.Shirt, look.ShirtHex));
            Part(arm, "Hand", new Vector3(0f, 0f, 0.03f), new Vector3(0.11f, 0.12f, 0.13f),
                 Materials.Plain("skin" + look.Skin, look.SkinHex));

            return arm;
        }

        /// <summary>How the thing in the arms wants to be held.</summary>
        enum Holding { Across, OneHand }

        Holding _holding = Holding.Across;
        float _spread;

        /// <summary>How far the arms are lifted while they carry something.</summary>
        const float Lifted = 50f;

        /// <summary>
        /// Takes hold of something of this size and says where it sits, seen from the hands.
        /// The bigger it is the further it is held from the chest, so nothing a person carries
        /// ever goes through that person. Wide things lie on both arms, a tool is held by one.
        /// </summary>
        public Vector3 Grip(Vector3 size, bool oneHand)
        {
            _holding = oneHand ? Holding.OneHand : Holding.Across;

            float down = Mathf.Cos(Lifted * Mathf.Deg2Rad);
            float ahead = Mathf.Sin(Lifted * Mathf.Deg2Rad);

            if (oneHand)
            {
                // Gripped near the back end, so a blade points away and not into the ribs.
                var fist = new Vector3(0.28f, 0.3f - 0.49f * down, 0.49f * ahead);
                fist.z += Mathf.Max(0f, size.z * 0.5f - 0.12f);
                return fist - Hold.localPosition;
            }

            // The hands go as far apart as the thing is wide, and never past the shoulders.
            float reach = Mathf.Clamp(size.x * 0.5f - 0.05f, 0.06f, 0.28f);
            _spread = Mathf.Asin(Mathf.Clamp01((0.28f - reach) / (0.49f * ahead))) * Mathf.Rad2Deg;

            // On the palms, and in front of the chest and whatever is worn on it, with a
            // hand's width of air between.
            float palms = 0.49f * ahead * Mathf.Cos(_spread * Mathf.Deg2Rad);
            float away = Mathf.Max(palms, 0.22f + size.z * 0.5f);

            return new Vector3(0f, 0.3f - 0.49f * down + 0.07f + size.y * 0.5f, away) - Hold.localPosition;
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

            float chop = Swing(Time.time - SwungAt);
            if (chop != 0f)
            {
                // Both fists on the handle, over the head and down.
                float high = -Lifted + Raise(chop);
                ArmLeft.localRotation = Quaternion.Euler(high, 34f, 0f);
                ArmRight.localRotation = Quaternion.Euler(high, 0f, 0f);
                return;
            }

            if (carrying)
            {
                if (_holding == Holding.OneHand)
                {
                    // One arm holds, the other one goes on swinging.
                    ArmLeft.localRotation = Quaternion.Euler(-swing * 0.6f, 0f, 0f);
                    ArmRight.localRotation = Quaternion.Euler(-Lifted, 0f, 0f);
                    return;
                }

                // Both arms forward and turned in far enough to meet what lies on them.
                ArmLeft.localRotation = Quaternion.Euler(-Lifted, _spread, 0f);
                ArmRight.localRotation = Quaternion.Euler(-Lifted, -_spread, 0f);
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
