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
            if (item == null || runtime == null) return false;

            int left = runtime.Company.PickUp(Member, item.Key, 1);
            if (left > 0)
            {
                // Said where the hands are, not in the log. Somebody who just pressed a key
                // and saw nothing happen is owed an answer.
                Remark.Say(Lang.T("hand.heavy.much"));
                Sounds.Play(Sounds.Clunk, item.transform.position, 0.35f, 0.8f);
                return false;
            }

            Sounds.Play(Sounds.Tap, item.transform.position, 0.6f, Random.Range(0.95f, 1.15f));
            Destroy(item.gameObject);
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
            var item = ItemFactory.Spawn(key, at, null);
            item.MakePhysical(HoldPoint.forward * 1.6f, Random.insideUnitSphere * 2f);
            Sounds.Play(Sounds.Clunk, at, 0.4f, 1.3f);

            Refresh(true);
        }

        /// <summary>Used when a station takes the held piece away.</summary>
        public void Consume()
        {
            var pack = Pack;
            if (pack == null) return;
            pack.TakeOne();
            Refresh(true);
        }

        public void Select(int index)
        {
            var pack = Pack;
            if (pack == null) return;
            pack.Selected = index;
            Refresh(true);
        }

        void Update()
        {
            var pack = Pack;
            if (pack == null) return;

            if (!InputGate.Blocked)
            {
                for (int i = 0; i < PlayerPack.SlotCount; i++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Select(i);

                float wheel = Input.GetAxisRaw("Mouse ScrollWheel");
                if (wheel > 0.01f) Select(pack.Selected - 1);
                else if (wheel < -0.01f) Select(pack.Selected + 1);
            }

            Refresh(false);
            Tuck();
            Load(pack);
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

            float radius = Mathf.Clamp(_shown.Girth, 0.08f, 0.55f);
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

            float keep = Mathf.Clamp(room, 0.12f, reach);
            HoldPoint.localPosition = _holdHome * (keep / reach);
        }

        void Load(PlayerPack pack)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || Controller == null) return;

            float load = pack.Load(runtime.Company.CarryLimit);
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
            _shown.OnHeld(HoldPoint);
        }
    }
}
