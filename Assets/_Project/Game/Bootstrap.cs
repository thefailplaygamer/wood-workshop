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

            // One component for all machines and one for all transport, so nothing down there
            // gets an Update of its own.
            root.gameObject.AddComponent<Machines>();
            root.gameObject.AddComponent<Belts>();
            root.gameObject.AddComponent<Crewmates>();

            // The lobby rides along from the start. Alone it costs nothing and does nothing.
            root.gameObject.AddComponent<NetGame>();
            NetThings.Forget();

            runtime.Note("[Start] Werkstatt gebaut, Spieler steht in der Garage");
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
            Lathe.Forget();
            Machines.Clear();
            Belts.Clear();
            NetThings.Forget();

            if (Player != null) Object.DestroyImmediate(Player.gameObject);
            if (WorldRoot != null) Object.DestroyImmediate(WorldRoot.gameObject);

            var root = runtime.transform;
            WorldRoot = new GameObject("Welt").transform;
            WorldRoot.SetParent(root, false);
            var spawn = WorldBuilder.Build(WorldRoot);

            EnsureSun();
            Player = CreatePlayer(root, spawn);
            NetThings.Forget();

            runtime.Note("[Start] Werkstatt neu gebaut, Spieler steht in der Garage");
        }

        static void EnsureSun()
        {
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) return;

            var go = new GameObject("Sonne");
            go.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
            var sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.shadows = LightShadows.Soft;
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
            camera.fieldOfView = 72f;

            // Placeholder body. Enough to see that you have legs when you look down.
            Visual(go.transform, PrimitiveType.Capsule, "Oberkoerper", new Vector3(0f, 1.02f, 0f),
                new Vector3(0.42f, 0.4f, 0.3f), Materials.Cloth);
            Visual(go.transform, PrimitiveType.Capsule, "Bein links", new Vector3(-0.12f, 0.38f, 0f),
                new Vector3(0.2f, 0.4f, 0.2f), Materials.DarkWood);
            Visual(go.transform, PrimitiveType.Capsule, "Bein rechts", new Vector3(0.12f, 0.38f, 0f),
                new Vector3(0.2f, 0.4f, 0.2f), Materials.DarkWood);
            Visual(head, PrimitiveType.Cube, "Arm links", new Vector3(-0.26f, -0.3f, 0.42f),
                new Vector3(0.1f, 0.1f, 0.5f), Materials.Skin);
            Visual(head, PrimitiveType.Cube, "Arm rechts", new Vector3(0.26f, -0.3f, 0.42f),
                new Vector3(0.1f, 0.1f, 0.5f), Materials.Skin);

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

            // Visuals must never block the interaction ray or the character controller.
            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
        }
    }
}
