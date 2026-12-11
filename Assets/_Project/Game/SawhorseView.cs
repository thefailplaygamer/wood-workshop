using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The saw on the sawhorse. It lies still until somebody works, then it goes with the
    /// strokes: back on a pull, forward on a push, and as far as the stroke was worth. A
    /// station where nothing moves gives the player no answer at all about whether the last
    /// click counted.
    /// </summary>
    public sealed class SawhorseView : MonoBehaviour
    {
        public HandStation Station;
        public Transform Saw;

        /// <summary>How far the blade travels from the middle, in metres.</summary>
        public float Reach = 0.17f;

        Vector3 _rest;
        float _at;
        bool _known;

        void Start()
        {
            if (Saw == null) return;
            _rest = Saw.localPosition;
            _known = true;
        }

        void Update()
        {
            if (!_known || Saw == null) return;

            float want = 0f;
            bool working = Station != null && Station.Working;

            if (working)
            {
                // NextSide says which way the saw has to go next, so the side it came from is
                // where it is now. A weak stroke moves it less than a full one.
                float worth = Mathf.Clamp(Station.LastStroke, 0.25f, 1f);
                want = -Station.NextSide * Reach * worth;
            }

            _at = Mathf.MoveTowards(_at, want, (working ? 2.2f : 0.5f) * Time.deltaTime);

            // The blade sits a little deeper in the cut the longer the work goes on, which is
            // the cheapest way to show that something is happening at all.
            float sunk = working ? Mathf.Clamp01(Station.Progress) * 0.05f : 0f;

            Saw.localPosition = _rest + new Vector3(0f, -sunk, _at);
        }
    }
}
