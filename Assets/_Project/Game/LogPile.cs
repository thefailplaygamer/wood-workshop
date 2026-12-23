using System.Collections.Generic;
using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The stack of logs in the yard. It is a store of its own, for logs and nothing else, and
    /// what lies on the frame is what is in it: put five logs down and five logs lie there.
    ///
    /// The logs are built once and switched on and off. Building and destroying them as the
    /// store changes would be a world rebuild every time somebody carries wood in.
    /// </summary>
    public sealed class LogPile : MonoBehaviour
    {
        readonly List<GameObject> _slots = new List<GameObject>();
        readonly List<string> _woods = new List<string>();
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
            _woods.Add("");
        }

        void Update()
        {
            // Four times a second is faster than anybody can carry a log in.
            if (Time.time < _next) return;
            _next = Time.time + 0.25f;

            Show(Counted());
            Bark();
        }

        /// <summary>
        /// Gives every log on the frame the bark and the cut of the wood it is, so a birch in
        /// the pile looks like the birch that was felled for it.
        /// </summary>
        void Bark()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            int at = 0;
            foreach (var slot in runtime.Company.Pile.Used())
                for (int i = 0; i < slot.Count && at < _slots.Count; i++, at++)
                {
                    if (_woods[at] == slot.Key.WoodId || _slots[at] == null) continue;
                    _woods[at] = slot.Key.WoodId;

                    var wood = runtime.Content.Wood(slot.Key.WoodId);
                    foreach (var part in _slots[at].GetComponentsInChildren<Renderer>(true))
                        part.sharedMaterial = part.name == "Holz" || wood == null
                            ? Materials.BarkFor(slot.Key.WoodId)
                            : Materials.FromHex("wood_" + wood.Id, wood.ColorHex);
                }
        }

        /// <summary>Every log on it, whatever it is cut from.</summary>
        int Counted()
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return 0;

            return runtime.Company.Pile.TotalItems;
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
