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

        /// <summary>What the line is tied to at either end, where it is tied to anything.</summary>
        static Ports.Port _source;
        static Ports.Port _sink;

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

                if (!Drawing)
                    return _source.Known ? Lang.T("run.at", _source.Name) : Lang.T("run.start");

                if (_source.Known && _sink.Known)
                    return Lang.T("run.between", _source.Name, _sink.Name);

                if (_sink.Known) return Lang.T("run.into", _sink.Name);

                return Lang.T("run.end");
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
            _source = new Ports.Port();
            _sink = new Ports.Port();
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
            Ports.Port port;
            bool found = Aim(out aim, !Drawing, out port);

            if (!Drawing)
            {
                _source = port;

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

            _sink = port;
            if (found) _to = aim;

            // The line is as long as a whole number of sections, and the preview shows exactly
            // what the second click buys. A line that stops a hand's width short of the inlet
            // is the oldest complaint about this build menu.
            var end = Show(def, _from, _to);

            if (!Input.GetKeyDown(Keys.Use)) return;

            // The second click buys the run. A guest asks the host for it.
            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, Shop.RunMark + Kind + "|" + Spot(_from) + "|" + Spot(end));
                Stop();
                return;
            }

            string note;
            int placed = runtime.Company.TryBuyBeltRun(def, _from.x, _from.z, end.x, end.z,
                                                       Belts.TableHeight,
                                                       Taps(_from), out note);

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

        /// <summary>
        /// Whether a line that starts here has to help itself. A machine hands its goods over
        /// on its own; a box, a shelf or a landing has to be tapped, and a player who had to
        /// find that switch with a wrench first had every right to be annoyed.
        /// </summary>
        public static bool Taps(Vector3 from) =>
            Belts.Ends != null && Belts.Ends.Giving(from.x, from.z, Belts.TableHeight) != null;

        /// <summary>
        /// Where the player is looking on the floor, and what stands there. A mark within
        /// reach of the spot pulls the end of the line onto itself, the way a belt in
        /// Satisfactory snaps onto a port.
        /// </summary>
        static bool Aim(out Vector3 at, bool source, out Ports.Port port)
        {
            at = Vector3.zero;
            port = new Ports.Port();

            var player = Bootstrap.Player;
            if (player == null) return false;

            var head = player.Head != null ? player.Head : player.transform;

            RaycastHit hit;
            if (!Physics.Raycast(head.position, head.forward, out hit, Reach)) return false;

            at = hit.point;
            at.y = 0f;

            if (Ports.Nearest(at, source, out port)) at = port.At;

            return true;
        }

        /// <summary>
        /// The ghosts along the line. One box per section, the width and length of the kind,
        /// green where the line still has room and red where it has not.
        /// </summary>
        /// <summary>
        /// The line, as it will be bought: one axis, a whole number of sections, and the end
        /// where the last section really stops. Returned so the click buys the drawing.
        /// </summary>
        static Vector3 Show(BeltDef def, Vector3 from, Vector3 to)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return to;

            float dx = to.x - from.x;
            float dz = to.z - from.z;

            bool alongZ = Mathf.Abs(dz) >= Mathf.Abs(dx);
            float span = alongZ ? Mathf.Abs(dz) : Mathf.Abs(dx);

            // Rounded, not cut off: the section the player is pointing at is the section he
            // gets, and the line reaches the mark it was drawn to.
            int many = Mathf.Clamp(Mathf.RoundToInt(span / def.Length), 1,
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

            float reach = many * def.Length;

            return alongZ
                ? new Vector3(from.x, 0f, from.z + (step < 0f ? -reach : reach))
                : new Vector3(from.x + (step < 0f ? -reach : reach), 0f, from.z);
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
