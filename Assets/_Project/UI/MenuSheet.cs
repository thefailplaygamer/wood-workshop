using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Game;
using WoodWorkshop.Net;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The front door and everything behind it: title, pause, settings, keys, how you look,
    /// hosting, hiring on, a new game and the saves. One sheet with pages, because they share
    /// the card, the way back and the line at the bottom that says what just happened.
    ///
    /// While the title is up the camera is parked in the roof corner and drifts, so the first
    /// thing anybody sees is the workshop and not a menu over a black screen.
    /// </summary>
    public sealed partial class MenuSheet : Sheet
    {
        public enum Page { None, Title, Pause, Options, Keys, Looks, Book, Host, Join, Fresh, Slots }

        public static MenuSheet Instance { get; private set; }

        public static Page Where { get; private set; }

        /// <summary>True while the menu has the mouse.</summary>
        public static bool Blocking => Where != Page.None;

        /// <summary>True while the title is up, which is when nothing else may draw.</summary>
        public static bool AtTitle => Where != Page.None && !GameFlow.Started;

        protected override bool Wanted => Where != Page.None;

        /// <summary>
        /// The line under the title. One per start, so the workshop sounds like a place where
        /// people have been working for a while.
        /// </summary>
        static readonly string[] Sayings =
        {
            "tagline.1", "tagline.2", "tagline.3", "tagline.4",
            "tagline.5", "tagline.6", "tagline.7", "tagline.8"
        };

        string _saying;
        string _note;
        string _catching;
        string _askDiscard;

        bool _again;
        SlotInfo _current;
        List<SlotInfo> _slots = new List<SlotInfo>();

        Transform _camera;
        Transform _cameraHome;
        float _drift;

        readonly Dictionary<Page, VisualElement> _pages = new Dictionary<Page, VisualElement>();

        public MenuSheet()
        {
            Instance = this;

            Settings.Load();
            Keys.Load();
            GameFlow.Dismiss = Hide;
            GameFlow.OpenPage = ByName;

            // Built again in another language: the page that was up stays up.
            if (Where != Page.None) Show(Where);
            else if (!GameFlow.Started) Show(Page.Title);
        }

        /// <summary>Where the way back leads. Every page has one parent, however it was reached.</summary>
        static Page Above(Page page)
        {
            switch (page)
            {
                case Page.Keys:
                case Page.Looks: return Page.Options;
                case Page.Book: return Page.Pause;
                case Page.Fresh:
                case Page.Slots: return Page.Title;
                default: return GameFlow.Started ? Page.Pause : Page.Title;
            }
        }

        /// <summary>One page back, with whatever was changed on this one kept.</summary>
        void Back()
        {
            if (Where == Page.Options || Where == Page.Host || Where == Page.Join) Keep();

            if (Where == Page.Looks)
            {
                Keep();
                Wear();
            }

            Show(Above(Where));
        }

        /// <summary>The pages by the names the console uses.</summary>
        public bool ByName(string page)
        {
            switch (page)
            {
                case "titel": Show(Page.Title); return true;
                case "pause": Show(Page.Pause); return true;
                case "einstellungen": Show(Page.Options); return true;
                case "tasten": Show(Page.Keys); return true;
                case "aussehen": Show(Page.Looks); return true;
                case "buch": Show(Page.Book); return true;
                case "hosten": Show(Page.Host); return true;
                case "anheuern": Show(Page.Join); return true;
                case "neu": Show(Page.Fresh); return true;
                case "staende": Show(Page.Slots); return true;
                case "zu": Begin(); return true;
                default: return false;
            }
        }

        /// <summary>
        /// Opens a page. Public because the title is also where a test starts, and because
        /// going to the title means by definition that nobody is working.
        /// </summary>
        public void Show(Page page)
        {
            if (page == Page.Title) GameFlow.BackToTitle();

            if (page != Page.Keys) _catching = null;
            if (page != Page.Looks) LookMirror.Away();

            Where = page;
            InputGate.Mode = InputGate.State.Menu;

            var runtime = GameRuntime.Instance;
            _again = runtime != null && runtime.HasSave;
            if (_again) _current = SaveSlots.Peek(runtime.Slot);

            _askDiscard = null;
            if (page == Page.Slots) _slots = SaveSlots.List();

            if (string.IsNullOrEmpty(_saying))
                _saying = Sayings[Random.Range(0, Sayings.Length)];

            if (!GameFlow.Started) Park();
            else Release();

            Turn();
        }

        void Hide()
        {
            Where = Page.None;
            _note = null;
            InputGate.Mode = InputGate.State.Play;
            Release();
        }

        /// <summary>Into the workshop for the first time, or back to work after a break.</summary>
        void Begin()
        {
            // A save that could not be read is not played on. Whoever wants to go on picks
            // another one or starts a new game.
            var runtime = GameRuntime.Instance;
            if (runtime != null && !GameFlow.Started && !string.IsNullOrEmpty(runtime.Trouble))
            {
                Show(Page.Slots);
                _note = runtime.Trouble;
                return;
            }

            Release();
            GameFlow.Begin();
        }

        public override bool Away()
        {
            if (Where == Page.Pause) { Hide(); return true; }
            if (Where == Page.Title) return true;

            // The key that was meant for a line in the list is not also the way out.
            if (_caught == Time.frameCount) return true;

            Back();
            return true;
        }

        // The view while the title is up: the roof corner, looking across the workshop, with a
        // slow drift so the picture is not a photograph.
        void Park()
        {
            if (_camera != null) return;

            var cam = Camera.main;
            if (cam == null) return;

            _camera = cam.transform;
            _cameraHome = _camera.parent;
            _camera.SetParent(null, true);
        }

        void Release()
        {
            if (_camera == null) return;

            // The head the camera came from can be gone, when the world was rebuilt while the
            // menu held the view. Then it goes to whoever is the player now.
            var home = _cameraHome != null
                ? _cameraHome
                : Bootstrap.Player != null ? Bootstrap.Player.Head : null;

            _camera.SetParent(home, false);
            _camera.localPosition = Vector3.zero;
            _camera.localRotation = Quaternion.identity;
            _camera = null;
            _cameraHome = null;
        }

        void Drift()
        {
            if (_camera == null) return;

            _drift += Time.unscaledDeltaTime * 0.12f;
            float swing = Mathf.Sin(_drift) * 0.55f;

            var eye = new Vector3(2.3f + swing * 0.2f, 2.25f, -2.3f);
            var look = new Vector3(-0.9f + swing, 0.95f, 1.1f);

            _camera.position = eye;
            _camera.rotation = Quaternion.LookRotation(look - eye);
        }

        protected override VisualElement Raise()
        {
            var sheet = Bits.Box("sheet");

            _pages[Page.Title] = Title();
            _pages[Page.Pause] = Pause();
            _pages[Page.Options] = Options();
            _pages[Page.Keys] = Binding();
            _pages[Page.Looks] = Looks();
            _pages[Page.Book] = Book();
            _pages[Page.Host] = Host();
            _pages[Page.Join] = Join();
            _pages[Page.Fresh] = Fresh();
            _pages[Page.Slots] = Saves();

            foreach (var pair in _pages)
            {
                pair.Value.style.display = DisplayStyle.None;
                sheet.Add(pair.Value);
            }

            return sheet;
        }

        protected override void Opened() => Turn();

        /// <summary>Only the page that is on stays, the rest is out of the way.</summary>
        void Turn()
        {
            if (_pages.Count == 0) return;

            foreach (var pair in _pages) Bits.Only(pair.Value, pair.Key == Where);

            if (Where == Page.Slots) FillSaves();
            if (Where == Page.Keys) FillKeys();
            if (Where == Page.Looks) FillLooks();
            if (Where == Page.Options) FillOptions();
            if (Where == Page.Book) FillBook();
        }

        protected override void Paint()
        {
            Drift();
            Catch();

            switch (Where)
            {
                case Page.Title: PaintTitle(); break;
                case Page.Pause: PaintPause(); break;
                case Page.Options: PaintOptions(); break;
                case Page.Host: PaintHost(); break;
                case Page.Join: PaintJoin(); break;
                case Page.Fresh: PaintFresh(); break;
            }

            foreach (var note in _notes) Says(note);
        }

        readonly List<Label> _notes = new List<Label>();

        void Says(Label label)
        {
            bool shown = !string.IsNullOrEmpty(_note);
            Bits.Only(label, shown);
            if (shown) Bits.Say(label, _note);
        }

        /// <summary>The line at the bottom of a card that says what just happened.</summary>
        Label Note()
        {
            var label = Bits.Text("", "t--accent");
            label.style.marginTop = 8f;
            _notes.Add(label);
            return label;
        }

        /// <summary>A card in the middle with a heading and a line under it.</summary>
        VisualElement Card(string heading, string under, float width, out VisualElement body)
        {
            var veil = Bits.Box("veil");
            var card = Bits.Box("card");
            card.style.width = width;
            veil.Add(card);

            card.Add(Bits.Head(heading));
            if (!string.IsNullOrEmpty(under))
            {
                var says = Bits.Dim(under);
                says.style.marginBottom = 12f;
                card.Add(says);
            }

            body = Bits.Box();
            body.style.flexGrow = 1f;
            card.Add(body);

            return veil;
        }

        /// <summary>The row at the foot of a card. The way back is always the last thing in it.</summary>
        static VisualElement Foot(VisualElement card)
        {
            var row = Bits.Row("bar-bottom");
            ((VisualElement)card[0]).Add(row);
            return row;
        }
    }
}
