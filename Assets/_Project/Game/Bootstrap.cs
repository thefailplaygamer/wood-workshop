using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Entry point. Starts without anything prepared in the scene file, so the scene stays a
    /// nearly empty shell and the whole setup is readable as code.
    /// </summary>
    public static class Bootstrap
    {
        public static Transform WorldRoot { get; private set; }
        public static PlayerActor Player { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Run()
        {
            if (GameRuntime.Instance != null) return;

            var root = new GameObject("WoodWorkshop").transform;
            var runtime = root.gameObject.AddComponent<GameRuntime>();

            WorldRoot = new GameObject("Welt").transform;
            WorldRoot.SetParent(root, false);
            var spawn = WorldBuilder.Build(WorldRoot);

            EnsureSun();
            Player = CreatePlayer(root, spawn);

            // Mouse, angle and distance hang on the player and the camera, so they can only be
            // set once both are there.
            Settings.Apply();

            // One component for all machines and one for all transport, so nothing down there
            // gets an Update of its own.
            root.gameObject.AddComponent<Machines>();
            root.gameObject.AddComponent<Belts>();
            root.gameObject.AddComponent<Crewmates>();
            root.gameObject.AddComponent<Signs>();
            root.gameObject.AddComponent<Grounds>();

            // The air. One component for the whole workshop, and it outlives a rebuild.
            root.gameObject.AddComponent<Ambience>();

            // The lobby rides along from the start. Alone it costs nothing and does nothing.
            root.gameObject.AddComponent<NetGame>();
            NetThings.Forget();
            Belts.ForgetEnds();

            runtime.Overnight();
            runtime.Note("[Start] workshop built");
        }

        /// <summary>
        /// Tears the workshop down and puts a fresh one up, for a new game. The company is
        /// replaced first by whoever calls this, so the player is handed the new crew.
        ///
        /// Destroyed immediately and not at the end of the frame, because two workshops in one
        /// frame means two players, two of every station and a camera that belongs to nobody.
        /// </summary>
        public static void Rebuild()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            // Windows and stations hold on to things in statics.
            if (Crate.Open != null) Crate.Open.Close();
            if (SalesStand.Open != null) SalesStand.Open.Close();
            if (Shop.Open != null) Shop.Open.Close();
            if (ShippingRamp.Open != null) ShippingRamp.Open.Close();
            if (Noticeboard.Open != null) Noticeboard.Open.Close();
            if (MachineThing.Open != null) MachineThing.Open.Close();
            if (BuildMenu.Open) BuildMenu.Close();
            if (BeltRun.Busy) BeltRun.Stop();
            Lathe.Forget();
            Machines.Clear();
            Belts.Clear();
            NetThings.Forget();
            Belts.ForgetEnds();

            // The camera sits in the head of the player, and it is the one from the scene with
            // the colour grading on it. Going down with the body would leave a bare one.
            var eye = Camera.main;
            if (eye != null) eye.transform.SetParent(null, false);

            if (Player != null) Object.DestroyImmediate(Player.gameObject);
            if (WorldRoot != null) Object.DestroyImmediate(WorldRoot.gameObject);

            var root = runtime.transform;
            WorldRoot = new GameObject("Welt").transform;
            WorldRoot.SetParent(root, false);
            var spawn = WorldBuilder.Build(WorldRoot);

            EnsureSun();
            Player = CreatePlayer(root, spawn);
            Settings.Apply();
            NetThings.Forget();
            Belts.ForgetEnds();

            runtime.Overnight();
            runtime.Note("[Start] workshop built again");
        }

        static void EnsureSun()
        {
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) return;

            var go = new GameObject("Sonne");

            // Low enough in the sky that everything casts a shadow with a direction to it.
            go.transform.rotation = Quaternion.Euler(38f, 28f, 0f);

            var sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.35f;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.2f;

            Air();
        }

        /// <summary>
        /// The light that is not the sun: sky above, ground below, and a haze in the distance
        /// so the far trees stand back instead of being cut out of paper.
        /// </summary>
        static void Air()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.40f, 0.40f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.27f, 0.25f, 0.21f);
            RenderSettings.ambientIntensity = 1f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.fogColor = new Color(0.73f, 0.79f, 0.86f);
        }

        static PlayerActor CreatePlayer(Transform parent, Vector3 spawn)
        {
            var go = new GameObject("Spieler");
            go.transform.SetParent(parent, false);
            go.transform.position = spawn;

            var body = go.AddComponent<CharacterController>();
            body.height = 1.75f;
            body.radius = 0.33f;
            body.center = new Vector3(0f, 0.9f, 0f);
            body.slopeLimit = 50f;
            body.stepOffset = 0.4f;

            var controller = go.AddComponent<FirstPersonController>();

            var head = new GameObject("Kopf").transform;
            head.SetParent(go.transform, false);
            head.localPosition = new Vector3(0f, 1.62f, 0f);
            controller.Head = head;

            var camera = Camera.main;
            if (camera == null)
            {
                var cameraGo = new GameObject("Kamera");

                // The tag is what makes Camera.main find it. Without it the lathe and the menu
                // reach for the view and quietly get nothing.
                cameraGo.tag = "MainCamera";
                camera = cameraGo.AddComponent<Camera>();
                cameraGo.AddComponent<AudioListener>();
            }
            camera.transform.SetParent(head, false);
            camera.transform.localPosition = Vector3.zero;
            camera.transform.localRotation = Quaternion.identity;
            camera.nearClipPlane = 0.05f;

            // The same body everybody else sees of you, but from in here only its shadow is
            // drawn. The head stays off: the camera is in it.
            var figure = Figure.Build(go.transform, "Koerper", Settings.Look);
            figure.Head.gameObject.SetActive(false);
            Figure.OnlyShadow(figure);
            controller.Body = figure;

            var hold = new GameObject("Haende").transform;
            hold.SetParent(head, false);
            hold.localPosition = new Vector3(0.3f, -0.3f, 0.75f);

            var carry = go.AddComponent<PlayerCarry>();
            carry.HoldPoint = hold;
            carry.Controller = controller;

            // These hands belong to whoever sits here, and that is a crew member like any other.
            var runtime = GameRuntime.Instance;
            if (runtime != null && runtime.Company != null) carry.Member = runtime.Company.Crew.Me;

            var actor = go.AddComponent<PlayerActor>();
            actor.Controller = controller;
            actor.Carry = carry;
            actor.Head = head;

            var interactor = head.gameObject.AddComponent<Interactor>();
            interactor.Actor = actor;

            return actor;
        }

        static void Visual(Transform parent, PrimitiveType type, string name, Vector3 at,
            Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Materials.Tile(go, size);

            // Visuals must never block the interaction ray or the character controller.
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
        }
    }
}
