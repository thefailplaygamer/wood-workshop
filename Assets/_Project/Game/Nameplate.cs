using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Letters that hang in the world: the name over a head, the word on a sign. Unity draws
    /// them in front of every wall, so whether they may be seen is decided here. They turn to
    /// whoever reads them and stay about the same size on the screen, close by and far off.
    /// </summary>
    public sealed class Nameplate : MonoBehaviour
    {
        TextMesh _letters;
        Renderer _picture;
        float _far;
        float _next;
        bool _seen;

        string _key;
        float _half;

        /// <summary>
        /// Letters painted on a sign. They stay where they are and look the way their parent
        /// looks, and only somebody in front of the sign can read them.
        /// </summary>
        public static TextMesh Paint(Transform parent, Vector3 at, string key, float size, float half,
                                     float far, Color colour)
        {
            var letters = Hang(parent, at, far, colour, TextAnchor.MiddleCenter);
            letters.transform.localScale = Vector3.one * size;
            letters.fontStyle = FontStyle.Bold;

            var plate = letters.GetComponent<Nameplate>();
            plate._key = key;
            plate._half = half;
            letters.text = Core.Lang.T(key);
            return letters;
        }

        /// <summary>A tag under this parent, in the one size all of them have.</summary>
        public static TextMesh Hang(Transform parent, Vector3 at, float far, Color colour,
                                    TextAnchor anchor = TextAnchor.LowerCenter)
        {
            var go = new GameObject("Name");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;

            var letters = go.AddComponent<TextMesh>();
            letters.characterSize = 0.022f;
            letters.fontSize = 64;
            letters.anchor = anchor;
            letters.alignment = TextAlignment.Center;
            letters.color = colour;

            var plate = go.AddComponent<Nameplate>();
            plate._letters = letters;
            plate._picture = go.GetComponent<Renderer>();
            plate._far = far;
            plate._picture.enabled = false;
            return letters;
        }

        void LateUpdate()
        {
            var eye = Camera.main;
            if (eye == null) { _picture.enabled = false; return; }

            // Whether a wall stands in between does not have to be asked every frame.
            if (Time.unscaledTime >= _next)
            {
                _next = Time.unscaledTime + 0.12f;

                // Whoever changes the language gets another sign.
                if (_key != null)
                {
                    string says = Core.Lang.T(_key);
                    if (_letters.text != says) _letters.text = says;
                }

                _seen = Visible(eye);
            }

            _picture.enabled = _seen;
            if (_seen) Face(eye);
        }

        /// <summary>The same for a camera of its own, which is what the photos use.</summary>
        public void Turn(Camera eye)
        {
            _picture.enabled = Visible(eye);
            Face(eye);
        }

        bool Visible(Camera eye)
        {
            if (_letters.text.Length == 0) return false;

            var from = eye.transform.position;
            var away = transform.position - from;
            float distance = away.magnitude;

            if (distance > _far) return false;
            if (_key != null)
            {
                // Unity draws letters over everything, so half a sign behind a corner has to
                // go as a whole.
                if (Vector3.Dot(away, transform.forward) <= 0f) return false;
                return Free(from, transform.position - transform.right * _half) &&
                       Free(from, transform.position + transform.right * _half);
            }

            if (distance < 0.8f) return false;

            // The body the name belongs to does not stand in its own way.
            return !Physics.Raycast(from, away / distance, distance - 0.4f, ~0, QueryTriggerInteraction.Ignore);
        }

        static bool Free(Vector3 from, Vector3 to)
        {
            var away = to - from;
            float distance = away.magnitude;
            return distance < 0.3f || !Physics.Raycast(from, away / distance, distance - 0.12f, ~0,
                                                       QueryTriggerInteraction.Ignore);
        }

        void Face(Camera eye)
        {
            if (_key != null) return;

            var away = transform.position - eye.transform.position;
            transform.rotation = Quaternion.LookRotation(away);

            float scale = Mathf.Clamp(away.magnitude / 5f, 0.6f, 3.2f);
            var parent = transform.parent != null ? transform.parent.lossyScale.x : 1f;
            transform.localScale = Vector3.one * (scale / Mathf.Max(parent, 0.01f));
        }
    }
}
