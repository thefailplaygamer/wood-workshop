using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Production;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Everything a belt can be tied to: the outlet and the inlet of every machine, the boxes,
    /// the stand, the ramp, and a landing out in the wood. A line snaps to these marks, which
    /// is the whole difference between a belt that looks connected and one that is. Nobody has
    /// to guess any more which side of a saw hands the billets out.
    /// </summary>
    public static class Ports
    {
        public enum Kind { None, Outlet, Inlet, Store }

        public struct Port
        {
            public Kind What;
            public Vector3 At;

            /// <summary>Which way the goods travel at the mark, in quarter turns.</summary>
            public float Yaw;

            public string Name;

            public bool Known => What != Kind.None;
        }

        /// <summary>How far from a mark a click still counts as that mark.</summary>
        public const float Snap = 1.3f;

        static Crate[] _crates;
        static SalesStand _stand;
        static ShippingRamp _ramp;
        static float _looked = -99f;

        /// <summary>
        /// The mark nearest a spot. A line looking for its start wants outlets and stores, one
        /// looking for its end wants inlets and stores, and a store is good for either.
        /// </summary>
        public static bool Nearest(Vector3 aim, bool source, out Port port)
        {
            port = new Port();

            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return false;

            float best = Snap * Snap;

            var factory = runtime.Company.Factory;

            for (int i = 0; i < factory.Count; i++)
            {
                var machine = factory.At(i);
                var def = runtime.Content.Machine(machine.KindId);
                if (def == null) continue;

                float x, z;
                if (source) machine.Outlet(def, out x, out z);
                else machine.Inlet(def, out x, out z);

                float away = Flat(aim, x, z);
                if (away > best) continue;

                best = away;
                port = new Port
                {
                    What = source ? Kind.Outlet : Kind.Inlet,
                    At = new Vector3(x, 0f, z),
                    Yaw = Core.Production.Factory.Quarter(machine.Yaw),
                    Name = def.Display
                };
            }

            Look();

            if (_crates != null)
                for (int i = 0; i < _crates.Length; i++)
                    Store(_crates[i], Name(_crates[i]), aim, ref best, ref port);

            Store(_stand, Lang.T("ui.stand.title"), aim, ref best, ref port);
            Store(_ramp, Lang.T("ui.ramp.title"), aim, ref best, ref port);

            var stand = runtime.Company.Forest.Around(aim.x, aim.z);
            if (stand != null && runtime.Company.Landings.Of(stand.Id) != null)
            {
                float away = Flat(aim, stand.X, stand.Z);

                if (away <= Snap * Snap * 2f && away <= best)
                {
                    best = away;
                    port = new Port
                    {
                        What = Kind.Store,
                        At = new Vector3(stand.X, 0f, stand.Z),
                        Yaw = 0f,
                        Name = Lang.T("port.landing")
                    };
                }
            }

            return port.Known;
        }

        /// <summary>
        /// Both marks of a machine, for the eye. The game draws a chute at the outlet and a
        /// tray at the inlet, and the same numbers decide where a belt may tie on.
        /// </summary>
        public static bool Of(Machine machine, bool outlet, out Vector3 at)
        {
            at = Vector3.zero;

            var runtime = GameRuntime.Instance;
            var def = runtime != null && machine != null ? runtime.Content.Machine(machine.KindId) : null;
            if (def == null) return false;

            float x, z;
            if (outlet) machine.Outlet(def, out x, out z);
            else machine.Inlet(def, out x, out z);

            at = new Vector3(x, 0f, z);
            return true;
        }

        static void Store(Component thing, string name, Vector3 aim, ref float best, ref Port port)
        {
            if (thing == null) return;

            var at = thing.transform.position;
            float away = Flat(aim, at.x, at.z);

            if (away > best) return;

            best = away;
            port = new Port
            {
                What = Kind.Store,
                At = new Vector3(at.x, 0f, at.z),
                Yaw = 0f,
                Name = name
            };
        }

        /// <summary>What a box calls itself, so the hint says shelves when it is the shelves.</summary>
        static string Name(Crate crate)
        {
            if (crate == null) return "";
            if (!string.IsNullOrEmpty(crate.Label)) return Lang.T(crate.Label);

            return Lang.T("station.crate");
        }

        static float Flat(Vector3 aim, float x, float z)
        {
            float dx = aim.x - x;
            float dz = aim.z - z;
            return dx * dx + dz * dz;
        }

        /// <summary>
        /// Looks the world over again, but not every frame. Boxes come and go with the hall,
        /// so a list that is a second old is new enough for a hand holding a belt.
        /// </summary>
        static void Look()
        {
            if (Time.unscaledTime - _looked < 1f && _crates != null) return;

            _looked = Time.unscaledTime;
            _crates = Object.FindObjectsByType<Crate>(FindObjectsSortMode.None);
            _stand = Object.FindAnyObjectByType<SalesStand>();
            _ramp = Object.FindAnyObjectByType<ShippingRamp>();
        }

        /// <summary>Forgets the world. For a new scene, where nothing is what it was.</summary>
        public static void Forget()
        {
            _crates = null;
            _stand = null;
            _ramp = null;
            _looked = -99f;
        }
    }
}
