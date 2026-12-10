using UnityEngine;
using UnityEngine.Rendering;
using WoodWorkshop.Core;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The mirror in the editor: one figure standing on its own somewhere nobody walks, a
    /// camera on it, and the picture that comes out. Built once and rebuilt whenever the look
    /// changes, because a figure of boxes is cheap and keeping two in step is not.
    /// </summary>
    public sealed class LookMirror : MonoBehaviour
    {
        public static LookMirror Instance { get; private set; }

        /// <summary>Far enough away that nothing of the workshop reaches into the picture.</summary>
        static readonly Vector3 Elsewhere = new Vector3(0f, -400f, 0f);

        Camera _eye;
        RenderTexture _picture;
        Transform _stage;
        Figure _figure;
        string _showing;
        float _turn;

        /// <summary>
        /// The picture, or nothing at all when this machine has no graphics, which is how the
        /// tests run.
        /// </summary>
        public static RenderTexture Show(Look look, bool turning)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            if (look == null) return null;

            if (Instance == null)
            {
                var holder = new GameObject("Spiegel");
                Instance = holder.AddComponent<LookMirror>();
                Instance.Raise();
            }

            Instance.Keep(look, turning);
            return Instance._picture;
        }

        /// <summary>Takes the mirror down, so nothing of it hangs around in the workshop.</summary>
        public static void Away()
        {
            if (Instance == null) return;

            Destroy(Instance.gameObject);
            Instance = null;
        }

        void Raise()
        {
            transform.position = Elsewhere;

            _stage = new GameObject("Buehne").transform;
            _stage.SetParent(transform, false);

            _picture = new RenderTexture(260, 400, 24) { name = "WW_mirror" };
            _picture.Create();

            var eye = new GameObject("Spiegelauge");
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = new Vector3(0f, 1.1f, 2.6f);
            eye.transform.localRotation = Quaternion.Euler(4f, 180f, 0f);

            _eye = eye.AddComponent<Camera>();
            _eye.targetTexture = _picture;
            _eye.clearFlags = CameraClearFlags.SolidColor;
            _eye.backgroundColor = new Color(0.1f, 0.09f, 0.08f, 1f);
            _eye.fieldOfView = 42f;
            _eye.nearClipPlane = 0.1f;
            _eye.farClipPlane = 12f;

            // Its own light, because the workshop's sun is nowhere near here.
            var lamp = new GameObject("Spiegellicht");
            lamp.transform.SetParent(transform, false);
            lamp.transform.localRotation = Quaternion.Euler(26f, 200f, 0f);

            var light = lamp.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.5f;
            light.color = new Color(1f, 0.97f, 0.9f);
            light.shadows = LightShadows.None;

            // A floor, so the figure does not stand in a void.
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Boden";
            floor.transform.SetParent(transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            floor.transform.localScale = new Vector3(3f, 0.12f, 3f);
            Destroy(floor.GetComponent<Collider>());
            floor.GetComponent<Renderer>().sharedMaterial = Materials.Floorboards;
        }

        void Keep(Look look, bool turning)
        {
            string wanted = look.Pack();

            if (wanted != _showing)
            {
                _showing = wanted;

                if (_figure != null && _figure.Root != null) Destroy(_figure.Root.gameObject);

                _figure = Figure.Build(_stage, "Figur", look);
                _figure.Root.localPosition = Vector3.zero;
            }

            if (turning) _turn += Time.unscaledDeltaTime * 28f;

            _stage.localRotation = Quaternion.Euler(0f, _turn, 0f);

            if (_figure != null) _figure.Pose(0f, false, false, Time.unscaledTime);
        }

        void OnDestroy()
        {
            if (_picture != null)
            {
                if (_eye != null) _eye.targetTexture = null;
                _picture.Release();
                Destroy(_picture);
            }

            if (Instance == this) Instance = null;
        }
    }
}
