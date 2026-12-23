using UnityEngine;
using WoodWorkshop.Core;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The hands and the pack. Nine slots, the selected one is what you hold, and weight is what
    /// slows you down. Picking something up destroys the object in the world and adds it to the
    /// pack, dropping does the opposite.
    /// </summary>
    public sealed class PlayerCarry : MonoBehaviour
    {
        public Transform HoldPoint;
        public FirstPersonController Controller;

        /// <summary>The body these hands belong to, for somebody seen from outside.</summary>
        public Figure Body;

        /// <summary>
        /// Whose hands these are. The local player holds the crew member sitting here, a remote
        /// body on the host holds the one it belongs to, which is how a guest's work lands in a
        /// guest's pack.
        /// </summary>
        public CrewMember Member;

        CarryableItem _shown;
        ItemKey _shownKey;
        int _shownSlot = -1;

        /// <summary>Where the hands sit when nothing is in the way.</summary>
        Vector3 _holdHome;
        bool _knowsHome;
        static readonly RaycastHit[] _hits = new RaycastHit[8];

        public PlayerPack Pack
        {
            get
            {
                if (Member != null) return Member.Pack;
                var runtime = GameRuntime.Instance;
                return runtime != null && runtime.Company != null ? runtime.Company.Pack : null;
            }
        }

        public bool IsCarrying => Pack != null && Pack.HasSelection;

        /// <summary>The piece in the hand, there to be looked at. Null when the slot is empty.</summary>
        public CarryableItem Held => _shown;

        public bool TryPickUp(CarryableItem item)
        {
            var runtime = GameRuntime.Instance;
            if (item == null || item.Lies == null || runtime == null) return false;

            // As much of the heap as the arms take, the rest stays where it is.
            int there = item.Lies.Count;
            int took = there - runtime.Company.PickUp(Member, item.Key, there);
            if (took <= 0)
            {
                // Said where the hands are, not in the log. Somebody who just pressed a key
                // and saw nothing happen is owed an answer.
                NetGame.Tell(Member, "hand.heavy.much");
                Sounds.Play(Sounds.Clunk, item.transform.position, 0.35f, 0.8f);
                return false;
            }

            Sounds.Play(Sounds.Tap, item.transform.position, 0.6f, Random.Range(0.95f, 1.15f));
            runtime.Company.Ground.Take(item.Lies.Id, took);
            Pack.SelectFilled();
            Refresh(true);
            return true;
        }

        /// <summary>Takes in what a station made. Returns what did not fit.</summary>
        public int Add(ItemKey key, int count)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return count;

            int left = runtime.Company.PickUp(Member, key, count);
            Pack.SelectFilled();
            Refresh(true);
            return left;
        }

        /// <summary>Puts one piece of the held stack back into the world, in front of the player.</summary>
        public void Drop()
        {
            var pack = Pack;
            if (pack == null || !pack.HasSelection) return;

            var key = pack.SelectedKey;
            if (!pack.TakeOne()) return;

            Vector3 at = HoldPoint.position + HoldPoint.forward * 0.45f;
            Grounds.Drop(key, 1, at, HoldPoint.forward * 1.6f, Random.insideUnitSphere * 2f,
                         HoldPoint.rotation);
            Sounds.Play(Sounds.Clunk, at, 0.4f, 1.3f);

            Refresh(true);
        }

        /// <summary>Used when a station takes the held piece away.</summary>
        public void Consume(int count = 1)
        {
            var pack = Pack;
            if (pack == null) return;
            for (int i = 0; i < count; i++) pack.TakeOne();
            Refresh(true);
        }

        public void Select(int index)
        {
            var pack = Pack;
            if (pack == null) return;
            pack.Selected = index;
            Refresh(true);

            // What a guest holds is work for the host, so the host has to know which slot.
            if (Mine) NetGame.Pick(pack.Selected);
        }

        /// <summary>
        /// Whether these are the hands of whoever sits at this computer. Every body in the
        /// workshop has a pair, and the number keys belong to exactly one of them.
        /// </summary>
        bool Mine => Bootstrap.Player != null && ReferenceEquals(Bootstrap.Player.Carry, this);

        void Update()
        {
            var pack = Pack;
            if (pack == null) return;

            if (Mine && !InputGate.Blocked)
            {
                for (int i = 0; i < PlayerPack.SlotCount; i++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Select(i);

                float wheel = Input.GetAxisRaw("Mouse ScrollWheel");
                if (wheel > 0.01f) Select(pack.Selected - 1);
                else if (wheel < -0.01f) Select(pack.Selected + 1);
            }

            Refresh(false);
            if (Body == null) Tuck();
            Chop();
            Load(pack);
        }

        PlayerActor _actor;
        Transform _fist;

        /// <summary>Whether what is in the hand is made for felling.</summary>
        bool Fells
        {
            get
            {
                var runtime = GameRuntime.Instance;
                if (_shown == null || runtime == null) return false;

                var def = runtime.Content.Item(_shownKey.ItemId);
                return def != null && def.Tool == "fell_speed";
            }
        }

        /// <summary>
        /// Lets the hand follow a swing. The axe goes up and comes down into the wood, the
        /// chainsaw is pushed in and shakes, and whoever has neither sees their own fist.
        /// </summary>
        void Chop()
        {
            if (HoldPoint == null) return;
            if (_actor == null) _actor = GetComponent<PlayerActor>();
            if (_actor == null) return;

            if (Body != null)
            {
                if (!_knowsHome)
                {
                    _holdHome = HoldPoint.localPosition;
                    _knowsHome = true;
                }

                HoldPoint.localPosition = _holdHome;
            }

            HoldPoint.localRotation = Quaternion.identity;

            float since = Time.time - _actor.SwungAt;
            float swing = Figure.Swing(since, _actor.Stuck);
            bool fells = Fells;

            if (Body != null)
            {
                // The thing in the hands turns around the shoulder, together with the arms.
                if (swing == 0f || !fells) return;

                var turn = Quaternion.Euler(Figure.Raise(swing), 0f, 0f);
                var shoulder = new Vector3(0f, 0.3f, 0f);
                HoldPoint.localPosition = shoulder + turn * (_holdHome - shoulder);
                HoldPoint.localRotation = turn;
                return;
            }

            Punch(fells ? 0f : swing);
            if (swing == 0f || !fells) return;

            // A swing needs the room it needs, whatever stands in front of the hand.
            var rest = Vector3.Lerp(HoldPoint.localPosition, _holdHome, Mathf.Abs(swing));

            if (_shownKey.ItemId == "chainsaw")
            {
                float bite = Mathf.Max(0f, swing);
                HoldPoint.localPosition = rest + new Vector3(-0.14f, 0.06f, 0.2f) * bite +
                                          Random.insideUnitSphere * (0.012f * bite);
                HoldPoint.localRotation = Quaternion.Euler(0f, -14f * bite, 0f);
                return;
            }

            // Around the fist at the end of the handle: back over the right shoulder, then
            // down and across into the middle of the picture, where the tree is.
            var way = swing < 0f
                ? Quaternion.Euler(62f * swing, -16f * swing, 0f)
                : Quaternion.Euler(34f * swing, -30f * swing, 0f);
            var shift = swing < 0f
                ? new Vector3(-0.02f, -0.16f, 0.04f) * swing
                : new Vector3(-0.12f, 0.1f, 0.16f) * swing;
            var grip = new Vector3(0f, 0f, -0.26f);

            HoldPoint.localPosition = rest + grip - way * grip + shift;
            HoldPoint.localRotation = way;
        }

        /// <summary>The bare fist, for whoever goes at a tree without anything.</summary>
        void Punch(float swing)
        {
            if (swing == 0f)
            {
                if (_fist != null && _fist.gameObject.activeSelf) _fist.gameObject.SetActive(false);
                return;
            }

            if (_fist == null) _fist = Figure.Fist(HoldPoint.parent, Settings.Look);

            _fist.gameObject.SetActive(true);
            float reach = swing < 0f ? swing * 0.12f : swing * 0.3f;
            _fist.localPosition = new Vector3(-0.24f + 0.12f * Mathf.Max(0f, swing), -0.26f, 0.42f + reach);
        }

        /// <summary>
        /// Pulls the hands in when a wall is closer than arm's length, so a carried trunk no
        /// longer pokes through the workshop. The piece itself has no collider while it is
        /// held, because one that pushed against the world would shove the player around.
        /// </summary>
        void Tuck()
        {
            if (HoldPoint == null) return;

            if (!_knowsHome)
            {
                _holdHome = HoldPoint.localPosition;
                _knowsHome = true;
            }

            if (_shown == null)
            {
                HoldPoint.localPosition = _holdHome;
                return;
            }

            var arm = HoldPoint.parent;
            if (arm == null) return;

            Vector3 from = arm.position;
            Vector3 target = arm.TransformPoint(_holdHome);
            Vector3 way = target - from;
            float reach = way.magnitude;
            if (reach < 0.01f) return;

            // A tool points forward and is thin. Measured by its length it would jump into the
            // face of whoever steps up to a tree.
            float radius = _shown.OneHand ? 0.1f : Mathf.Clamp(_shown.Girth, 0.08f, 0.55f);
            float room = reach;

            int found = Physics.SphereCastNonAlloc(from, radius, way / reach, _hits, reach,
                                                   ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < found; i++)
            {
                // Our own body and whatever we carry are not obstacles.
                if (_hits[i].collider == null) continue;
                if (_hits[i].collider.transform.IsChildOf(transform)) continue;
                if (_hits[i].distance < room) room = _hits[i].distance;
            }

            // Nobody gets a trunk through the chest because they stood in front of one.
            room = Mathf.Min(room, People.Ahead(from, way / reach, reach, radius));

            float keep = Mathf.Clamp(room, 0.12f, reach);
            HoldPoint.localPosition = _holdHome * (keep / reach);
        }

        void Load(PlayerPack pack)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || Controller == null) return;

            float load = pack.Load(Member != null ? runtime.Company.LimitFor(Member) : runtime.Company.CarryLimit);
            float legs = runtime.Company.Multiplier("walk_speed", runtime.Content);
            Controller.SpeedFactor = Mathf.Lerp(1f, 0.42f, load) * legs;
            Controller.CanJump = load < 0.6f;
        }

        /// <summary>Keeps the thing in the hand in step with the selected slot.</summary>
        void Refresh(bool force)
        {
            var pack = Pack;
            if (pack == null) return;

            var slot = pack.Slot;
            bool same = _shownSlot == pack.Selected && _shownKey.Equals(slot.Key);
            if (!force && same && (_shown != null) == !slot.IsEmpty) return;
            if (same && !force) return;

            if (_shown != null) Destroy(_shown.gameObject);
            _shown = null;
            _shownSlot = pack.Selected;
            _shownKey = slot.Key;

            if (slot.IsEmpty || HoldPoint == null) return;

            _shown = ItemFactory.Spawn(slot.Key, HoldPoint.position, HoldPoint);
            _shown.OnHeld(HoldPoint, Body);
        }
    }
}
