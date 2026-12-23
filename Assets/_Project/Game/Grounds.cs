using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.World;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Draws what lies on the floor. The list of it belongs to the firm, this puts a body to
    /// every entry and takes the body away with it. One component for all of them.
    ///
    /// On the host the bodies fall and roll, and where they end up is written back. A guest
    /// only sees them slide to where the host says they are.
    /// </summary>
    public sealed class Grounds : MonoBehaviour
    {
        public static Grounds Instance { get; private set; }

        /// <summary>What a piece on the floor is called on the wire.</summary>
        public const string Mark = "loose_";

        const float WriteEvery = 0.2f;

        readonly Dictionary<int, CarryableItem> _bodies = new Dictionary<int, CarryableItem>();
        readonly List<int> _gone = new List<int>();
        float _next;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        static Ground Floor
        {
            get
            {
                var runtime = GameRuntime.Instance;
                return runtime != null && runtime.Company != null ? runtime.Company.Ground : null;
            }
        }

        /// <summary>Puts something into the world and gives it a push. Only the host does.</summary>
        public static CarryableItem Drop(ItemKey key, int count, Vector3 at, Vector3 push, Vector3 spin,
                                         Quaternion? turn = null)
        {
            var floor = Floor;
            if (floor == null || Instance == null || NetGame.Away) return null;

            var thing = floor.Put(key, count, at.x, at.y, at.z);
            if (thing == null) return null;

            Turn(thing, turn ?? Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

            var body = Instance.Body(thing);
            body.MakePhysical(push, spin);
            NetGame.Touch();
            return body;
        }

        /// <summary>
        /// Lets something fall straight down onto whatever is below, on top of the heap that
        /// may already lie there.
        /// </summary>
        public static void Spill(ItemKey key, int count, Vector3 around)
        {
            var floor = Floor;
            if (floor == null || Instance == null || NetGame.Away) return;

            int before = floor.Count;
            var at = Below(around);
            var thing = floor.Spill(key, count, at.x, at.y, at.z);

            if (thing != null && floor.Count > before)
                Turn(thing, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

            NetGame.Touch();
        }

        /// <summary>The spot a hand's width over the floor, so nothing hangs in the air.</summary>
        public static Vector3 Below(Vector3 around)
        {
            RaycastHit hit;
            return Physics.Raycast(around + Vector3.up * 2f, Vector3.down, out hit, 6f)
                ? hit.point + Vector3.up * 0.25f
                : around;
        }

        static void Turn(Loose thing, Quaternion turn)
        {
            var angles = turn.eulerAngles;
            thing.Pitch = angles.x;
            thing.Yaw = angles.y;
            thing.Roll = angles.z;
        }

        CarryableItem Body(Loose thing)
        {
            CarryableItem body;
            if (_bodies.TryGetValue(thing.Id, out body) && body != null)
            {
                if (ReferenceEquals(body.Lies, thing)) return body;
                Destroy(body.gameObject);
            }

            body = ItemFactory.Spawn(thing.Key, new Vector3(thing.X, thing.Y, thing.Z), Bootstrap.WorldRoot);
            body.transform.rotation = Quaternion.Euler(thing.Pitch, thing.Yaw, thing.Roll);
            body.Lies = thing;

            _bodies[thing.Id] = body;
            return body;
        }

        void Update()
        {
            var floor = Floor;
            if (floor == null || Bootstrap.WorldRoot == null) return;

            bool guest = NetGame.Away;

            bool write = !guest && Time.time >= _next;
            if (write) _next = Time.time + WriteEvery;

            var all = floor.All;

            for (int i = 0; i < all.Count; i++)
            {
                var thing = all[i];

                CarryableItem body;
                bool there = _bodies.TryGetValue(thing.Id, out body) && body != null &&
                             ReferenceEquals(body.Lies, thing);

                if (!there)
                {
                    body = Body(thing);
                    if (!guest) body.MakePhysical(Vector3.zero, Vector3.zero);
                }

                if (guest) Follow(body, thing);
                else if (write) Report(body, thing);
            }

            Clear(floor);
        }

        static void Follow(CarryableItem body, Loose thing)
        {
            float part = 1f - Mathf.Exp(-10f * Time.deltaTime);

            body.transform.position = Vector3.Lerp(body.transform.position,
                                                   new Vector3(thing.X, thing.Y, thing.Z), part);
            body.transform.rotation = Quaternion.Slerp(body.transform.rotation,
                                                       Quaternion.Euler(thing.Pitch, thing.Yaw, thing.Roll),
                                                       part);
        }

        static void Report(CarryableItem body, Loose thing)
        {
            var at = body.transform.position;

            // Whatever got pushed through the floor comes back up in the drive.
            if (at.y < -3f)
            {
                at = new Vector3(0f, 0.6f, -8f);
                body.transform.position = at;
                body.MakePhysical(Vector3.zero, Vector3.zero);
            }

            if (Mathf.Abs(at.x - thing.X) + Mathf.Abs(at.y - thing.Y) + Mathf.Abs(at.z - thing.Z) < 0.01f)
                return;

            thing.X = at.x;
            thing.Y = at.y;
            thing.Z = at.z;
            Turn(thing, body.transform.rotation);
            NetGame.Touch();
        }

        void Clear(Ground floor)
        {
            if (_bodies.Count == floor.Count) return;

            _gone.Clear();
            foreach (var pair in _bodies)
                if (floor.Find(pair.Key) == null) _gone.Add(pair.Key);

            for (int i = 0; i < _gone.Count; i++)
            {
                var body = _bodies[_gone[i]];
                if (body != null) Destroy(body.gameObject);
                _bodies.Remove(_gone[i]);
            }
        }
    }
}
