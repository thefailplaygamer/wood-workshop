using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Content;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Pulling a run of conveyor: pick a kind in the build menu, click where it starts, walk,
    /// click where it ends. Everything between is bought and stands in a line, which is the
    /// one thing that placing section by section never got right.
    ///
    /// The ghosts are boxes and nothing else. What the run costs and whether it may stand there
    /// is the company's answer, asked once when the second click comes.
    /// </summary>
    public static class BeltRun
    {
        /// <summary>The kind being pulled, or empty when nobody is pulling anything.</summary>
        public static string Kind { get; private set; } = "";

        /// <summary>Whether the start is set and the run is being drawn.</summary>
        public static bool Drawing { get; private set; }

        public static bool Busy => !string.IsNullOrEmpty(Kind);

        static Vector3 _from;
        static Vector3 _to;
        static string _notice;

        static readonly List<Transform> Ghosts = new List<Transform>();
        static Transform _parent;

        /// <summary>How far from the player a click may land.</summary>
        const float Reach = 14f;

        /// <summary>What the display says while a run is being pulled.</summary>
        public static string Hint
        {
            get
            {
                if (!Busy) return null;
                if (_notice != null) return _notice;

                return Lang.T(Drawing ? "run.end" : "run.start");
            }
        }

        /// <summary>Starts pulling a run of this kind. The build menu closes behind it.</summary>
        public static void Arm(string kindId)
        {
            Kind = kindId ?? "";
            Drawing = false;
            _notice = null;
            Clear();
        }

        public static void Stop()
        {
            Kind = "";
            Drawing = false;
            _notice = null;
            Clear();
        }

        /// <summary>
        /// Everything that happens while a run is being pulled. Called by the belt manager, so
        /// the keys are read in one place with the rest of the transport.
        /// </summary>
        public static void Watch(GameRuntime runtime)
        {
            if (!Busy) return;

            if (runtime == null || InputGate.Blocked || Machines.Hauling || Belts.Hauling)
            {
                Stop();
                return;
            }

            var def = runtime.Content.Belt(Kind);
            if (def == null) { Stop(); return; }

            if (Input.GetKeyDown(Keys.Cancel) || Input.GetKeyDown(KeyCode.Escape))
            {
                Stop();
                return;
            }

            Vector3 aim;
            bool found = Aim(out aim);

            if (!Drawing)
            {
                if (found) Show(def, aim, aim);

                if (found && Input.GetKeyDown(Keys.Use))
                {
                    _from = aim;
                    _to = aim;
                    Drawing = true;
                    _notice = null;
                }

                return;
            }

            if (found) _to = aim;
            Show(def, _from, _to);

            if (!Input.GetKeyDown(Keys.Use)) return;

            // The second click buys the run. A guest asks the host for it.
            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, Shop.RunMark + Kind + "|" + Spot(_from) + "|" + Spot(_to));
                Stop();
                return;
            }

            string note;
            int placed = runtime.Company.TryBuyBeltRun(def, _from.x, _from.z, _to.x, _to.z,
                                                       Belts.TableHeight, out note);

            if (placed <= 0)
            {
                _notice = note ?? Lang.T("run.nothing");
                Drawing = false;
                Clear();
                return;
            }

            Belts.Say(Lang.T("run.built", placed));
            Sounds.Play(Sounds.Clunk, _from, 0.7f);
            Stop();
        }

        /// <summary>A spot in centimetres, so it travels as two whole numbers.</summary>
        static string Spot(Vector3 at) =>
            Mathf.RoundToInt(at.x * 100f) + "," + Mathf.RoundToInt(at.z * 100f);

        /// <summary>Reads a spot back off the wire.</summary>
        public static bool Spot(string text, out float x, out float z)
        {
            x = 0f;
            z = 0f;

            if (string.IsNullOrEmpty(text)) return false;

            var parts = text.Split(',');
            if (parts.Length != 2) return false;

            int cx, cz;
            if (!int.TryParse(parts[0], out cx) || !int.TryParse(parts[1], out cz)) return false;

            x = cx / 100f;
            z = cz / 100f;
            return true;
        }

        /// <summary>Where the player is looking on the floor.</summary>
        static bool Aim(out Vector3 at)
        {
            at = Vector3.zero;

            var player = Bootstrap.Player;
            if (player == null) return false;

            var head = player.Head != null ? player.Head : player.transform;

            RaycastHit hit;
            if (!Physics.Raycast(head.position, head.forward, out hit, Reach)) return false;

            at = hit.point;
            at.y = 0f;
            return true;
        }

        /// <summary>
        /// The ghosts along the line. One box per section, the width and length of the kind,
        /// green where the line still has room and red where it has not.
        /// </summary>
        static void Show(BeltDef def, Vector3 from, Vector3 to)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            float dx = to.x - from.x;
            float dz = to.z - from.z;

            bool alongZ = Mathf.Abs(dz) >= Mathf.Abs(dx);
            float span = alongZ ? Mathf.Abs(dz) : Mathf.Abs(dx);

            int many = Mathf.Clamp((int)(span / def.Length), 1,
                                   Core.Production.Conveyors.MostInARun);
            float step = alongZ ? (dz < 0f ? -def.Length : def.Length)
                                : (dx < 0f ? -def.Length : def.Length);

            float yaw = alongZ ? (dz < 0f ? 180f : 0f) : (dx < 0f ? 270f : 90f);

            Keep(many);

            for (int i = 0; i < many; i++)
            {
                float along = (i + 0.5f) * step;
                float x = alongZ ? from.x : from.x + along;
                float z = alongZ ? from.z + along : from.z;

                var ghost = Ghosts[i];
                ghost.gameObject.SetActive(true);
                ghost.localPosition = new Vector3(x, Belts.TableHeight, z);
                ghost.localRotation = Quaternion.Euler(0f, yaw, 0f);
                ghost.localScale = new Vector3(def.Width, 0.1f, def.Length);

                bool fits = runtime.Company.Conveyors.Free(runtime.Content, runtime.Company.Factory,
                                                           def, x, z, yaw, Belts.TableHeight, null);

                var paint = ghost.GetComponent<Renderer>();
                if (paint != null) paint.sharedMaterial = Materials.Ghost(fits);
            }

            for (int i = many; i < Ghosts.Count; i++)
                if (Ghosts[i] != null) Ghosts[i].gameObject.SetActive(false);
        }

        static void Keep(int many)
        {
            // A new world took the old ghosts with it.
            for (int i = Ghosts.Count - 1; i >= 0; i--)
                if (Ghosts[i] == null) Ghosts.RemoveAt(i);

            if (_parent == null)
            {
                var go = new GameObject("Bandvorschau");
                go.transform.SetParent(Bootstrap.WorldRoot, false);
                _parent = go.transform;
            }

            while (Ghosts.Count < many)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = "Vorschau";
                box.transform.SetParent(_parent, false);

                Object.Destroy(box.GetComponent<Collider>());
                Ghosts.Add(box.transform);
            }
        }

        static void Clear()
        {
            for (int i = 0; i < Ghosts.Count; i++)
                if (Ghosts[i] != null) Ghosts[i].gameObject.SetActive(false);
        }
    }
}
