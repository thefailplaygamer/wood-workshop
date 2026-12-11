using System.Collections.Generic;
using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The stack of logs in the yard. It reaches into the same store as the box and the
    /// shelves, and what lies on the frame is what the firm owns: put ten logs away and ten
    /// logs lie out there, sell them and the frame stands empty.
    ///
    /// The logs are built once and switched on and off. Building and destroying them as the
    /// store changes would be a world rebuild every time somebody carries wood in.
    /// </summary>
    public sealed class LogPile : MonoBehaviour
    {
        readonly List<GameObject> _slots = new List<GameObject>();
        float _next;
        int _shown = -1;

        /// <summary>How many logs the frame holds.</summary>
        public int Holds => _slots.Count;

        /// <summary>How many are lying there right now.</summary>
        public int Lying { get; private set; }

        /// <summary>One place on the frame, hidden until there is a log for it.</summary>
        public void Slot(GameObject log)
        {
            if (log == null) return;

            log.SetActive(false);
            _slots.Add(log);
        }

        void Update()
        {
            // Four times a second is faster than anybody can carry a log in.
            if (Time.time < _next) return;
            _next = Time.time + 0.25f;

            Show(Counted());
        }

        /// <summary>Every log in the store, whatever it is cut from.</summary>
        int Counted()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return 0;

            int many = 0;
            foreach (var slot in runtime.Company.Store.Used())
                if (slot.Key.ItemId == "log") many += slot.Count;

            return many;
        }

        /// <summary>Lays out as many as there are, up to as many as fit.</summary>
        public void Show(int many)
        {
            Lying = many < 0 ? 0 : many;
            int lying = Lying > _slots.Count ? _slots.Count : Lying;
            if (lying == _shown) return;

            _shown = lying;
            for (int i = 0; i < _slots.Count; i++)
                if (_slots[i] != null) _slots[i].SetActive(i < lying);
        }
    }
}
