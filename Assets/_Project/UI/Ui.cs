using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WoodWorkshop.Game;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The one panel the whole interface lives in. Built from code like everything else: a
    /// UIDocument, a theme, the skin, and a list of sheets that are shown when they ask to be.
    ///
    /// Layers from back to front: the heads up display, which never takes a click, then the
    /// windows, then whatever hangs on the cursor.
    /// </summary>
    public sealed class Ui : MonoBehaviour
    {
        public static Ui Instance { get; private set; }

        /// <summary>The reference screen everything is laid out on.</summary>
        public static readonly Vector2Int Reference = new Vector2Int(1920, 1080);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Instance != null) return;

            var holder = new GameObject("Oberflaeche");
            Instance = holder.AddComponent<Ui>();
            Object.DontDestroyOnLoad(holder);
        }

        UIDocument _document;
        PanelSettings _settings;

        readonly List<Sheet> _sheets = new List<Sheet>();

        public VisualElement Root => _document != null ? _document.rootVisualElement : null;

        /// <summary>Where the heads up display hangs, behind every window.</summary>
        public VisualElement Quiet { get; private set; }

        /// <summary>Where windows hang.</summary>
        public VisualElement Windows { get; private set; }

        /// <summary>Over everything, for the stack on the cursor.</summary>
        public VisualElement Cursor { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }

            Instance = this;
            Raise();
            Fill();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_settings != null) Destroy(_settings);
        }

        void Raise()
        {
            _settings = ScriptableObject.CreateInstance<PanelSettings>();
            _settings.name = "WW Oberflaeche";
            _settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("ui_theme");
            _settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _settings.referenceResolution = Reference;
            _settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            _settings.match = 0.5f;

            if (_settings.themeStyleSheet == null)
                Debug.LogWarning("[Oberflaeche] ui_theme fehlt in Resources, die Fenster bleiben ungestaltet");

            _document = gameObject.AddComponent<UIDocument>();
            _document.panelSettings = _settings;

            var root = Root;
            if (root == null)
            {
                Debug.LogWarning("[Oberflaeche] kein Wurzelelement, die Oberflaeche bleibt leer");
                return;
            }

            var skin = Resources.Load<StyleSheet>("ui_skin");
            if (skin != null) root.styleSheets.Add(skin);
            else Debug.LogWarning("[Oberflaeche] ui_skin fehlt in Resources");

            root.pickingMode = PickingMode.Ignore;
            root.style.position = Position.Absolute;
            root.style.left = 0;
            root.style.top = 0;
            root.style.right = 0;
            root.style.bottom = 0;

            root.RegisterCallback<PointerMoveEvent>(e => HandSheet.At = e.position, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerUpEvent>(SlotGrid.Missed);

            Quiet = Layer("Anzeige", false);
            Windows = Layer("Fenster", true);
            Cursor = Layer("Hand", false);
        }

        VisualElement Layer(string name, bool takesClicks)
        {
            var layer = new VisualElement { name = name };
            layer.AddToClassList("sheet");
            layer.pickingMode = takesClicks ? PickingMode.Position : PickingMode.Ignore;
            Root.Add(layer);
            return layer;
        }

        /// <summary>Everything the game can show, back to front.</summary>
        void Fill()
        {
            if (Root == null) return;

            Add(new HudSheet());
            Add(new HotbarSheet());
            Add(new LatheSheet());

            Add(new BoardSheet());
            Add(new CrateSheet());
            Add(new StandSheet());
            Add(new RampSheet());
            Add(new MachineSheet());
            Add(new OrderSheet());
            Add(new ShopSheet());
            Add(new BuildSheet());
            Add(new MenuSheet());

            Add(new RemarkSheet());
            Add(new HandSheet());
            Add(new TipSheet());
        }

        /// <summary>
        /// Builds every window again with the next frame. The words are written into them when
        /// they are raised, so another language needs other windows.
        /// </summary>
        public void Again() => _again = true;

        bool _again;

        void Repaint()
        {
            _again = false;
            _sheets.Clear();

            Quiet.Clear();
            Windows.Clear();
            Cursor.Clear();

            Fill();
        }

        void Add(Sheet sheet)
        {
            sheet.Hang(sheet.OnTop ? Cursor : (sheet.Quietly ? Quiet : Windows));
            _sheets.Add(sheet);
        }

        /// <summary>
        /// Points the whole interface at a texture instead of at the screen, so a test can
        /// take a picture of it. Null puts it back on the screen.
        /// </summary>
        public void Aim(RenderTexture target)
        {
            if (_settings == null) return;

            _settings.targetTexture = target;
            _settings.clearColor = target != null;
            _settings.colorClearValue = new Color(0.07f, 0.07f, 0.08f, 1f);
        }

        void Update()
        {
            if (Root == null) return;
            if (_again) Repaint();

            if (!MenuSheet.Blocking)
            {
                Board.Watch();
                BuildMenu.Watch();
                Signs.Watch();
            }

            bool away = Input.GetKeyDown(KeyCode.Escape);

            for (int i = 0; i < _sheets.Count; i++) _sheets[i].Tick();

            if (!away) return;

            // Topmost first, so Escape closes the window in front and not the one behind it.
            for (int i = _sheets.Count - 1; i >= 0; i--)
                if (_sheets[i].Showing && _sheets[i].Away()) return;

            // Nothing was open, so Escape is the way to the pause menu.
            if (Game.InputGate.Mode == Game.InputGate.State.Play && MenuSheet.Instance != null)
                MenuSheet.Instance.Show(MenuSheet.Page.Pause);
        }
    }
}
