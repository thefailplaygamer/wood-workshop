using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Game;
using WoodWorkshop.Net;

namespace WoodWorkshop.UI
{
    /// <summary>
    /// The front door. Title, settings, hosting and hiring, and the same card again as a pause
    /// menu once somebody is inside.
    ///
    /// Drawn with IMGUI like the rest of the interface, so it needs no asset and no scene file.
    /// The world behind it is already built and running, the menu only parks the camera in the
    /// roof corner and holds the player still.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        public enum Page { None, Title, Pause, Options, Keys, Looks, Host, Join, Fresh, Slots }

        public static Page Where { get; private set; }

        /// <summary>True while the menu has the mouse.</summary>
        public static bool Blocking => Where != Page.None;

        /// <summary>True while the title is up, which is when nothing else may draw.</summary>
        public static bool AtTitle => Where != Page.None && !GameFlow.Started;

        static readonly Color Wood = new Color(0.13f, 0.095f, 0.065f, 0.94f);
        static readonly Color Grain = new Color(0f, 0f, 0f, 0.18f);
        static readonly Color Accent = new Color(0.85f, 0.62f, 0.25f);
        static readonly Color Cream = new Color(0.96f, 0.91f, 0.80f);
        static readonly Color Quiet = new Color(0.68f, 0.62f, 0.54f);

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
        Page _back = Page.Title;
        string _note;

        /// <summary>Whether there is a save to carry on with. Checked when a page opens.</summary>
        bool _again;

        /// <summary>The save on the title screen, read when a page opens and not every frame.</summary>
        SlotInfo _current;

        /// <summary>The saves on the list page, likewise.</summary>
        List<SlotInfo> _slots = new List<SlotInfo>();

        /// <summary>The name typed in for a new game.</summary>
        string _newName = Lang.T("save.default");

        /// <summary>Which save has been asked about before it goes into the bin.</summary>
        string _askDiscard;

        Transform _camera;
        Transform _cameraHome;
        float _drift;

        GUIStyle _title, _sub, _label, _small, _button, _field, _bar, _knob;

        void Start()
        {
            Settings.Load();
            Keys.Load();
            GameFlow.Dismiss = Hide;
            GameFlow.OpenPage = ByName;

            if (!GameFlow.Started) Show(Page.Title);
        }

        void OnDestroy()
        {
            if (GameFlow.Dismiss == (System.Action)Hide) GameFlow.Dismiss = null;
            GameFlow.OpenPage = null;
            Release();
        }

        /// <summary>The pages by the names the console uses.</summary>
        bool ByName(string page)
        {
            switch (page)
            {
                case "titel": Show(Page.Title); return true;
                case "pause": Show(Page.Pause); return true;
                case "einstellungen": Show(Page.Options); return true;
                case "tasten": Show(Page.Keys); return true;
                case "aussehen": Show(Page.Looks); return true;
                case "hosten": Show(Page.Host); return true;
                case "anheuern": Show(Page.Join); return true;
                case "neu": Show(Page.Fresh); return true;
                case "staende": Show(Page.Slots); return true;
                case "zu": Begin(); return true;
                default: return false;
            }
        }

        void Update()
        {
            if (Where == Page.None)
            {
                // Escape only belongs to the menu while nothing else has the mouse. The lathe
                // and the console use it for their own way out.
                if (Input.GetKeyDown(KeyCode.Escape) && InputGate.Mode == InputGate.State.Play)
                    Show(Page.Pause);
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Where == Page.Pause) Hide();
                else if (Where != Page.Title) Show(_back);
            }

            Drift();
        }

        /// <summary>
        /// Opens a page. Public because the title is also where a test starts, and because
        /// going to the title means by definition that nobody is working.
        /// </summary>
        public void Show(Page page)
        {
            if (page == Page.Title) GameFlow.BackToTitle();

            if (page == Page.Options || page == Page.Host || page == Page.Join)
                _back = GameFlow.Started ? Page.Pause : Page.Title;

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
            Release();
            GameFlow.Begin();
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

        void OnGUI()
        {
            if (Where == Page.None) return;

            Styles();

            float w = Screen.width;
            float h = Screen.height;

            switch (Where)
            {
                case Page.Title: Title(w, h); break;
                case Page.Pause: Pause(w, h); break;
                case Page.Options: Options(w, h); break;
                case Page.Keys: Binding(w, h); break;
                case Page.Looks: Looks(w, h); break;
                case Page.Host: Host(w, h); break;
                case Page.Join: Join(w, h); break;
                case Page.Fresh: Fresh(w, h); break;
                case Page.Slots: Slots(w, h); break;
            }
        }

        void Title(float w, float h)
        {
            // A band over the left side, so white letters stay readable over a lit workshop.
            Draw.Fill(new Rect(0f, 0f, Mathf.Min(620f, w * 0.52f), h), new Color(0.08f, 0.06f, 0.04f, 0.72f));

            float x = 72f;
            GUI.color = Cream;
            GUI.Label(new Rect(x, h * 0.16f, 620f, 90f), Lang.T("menu.title"), _title);
            GUI.color = Accent;
            GUI.Label(new Rect(x + 4f, h * 0.16f + 84f, 560f, 30f), Lang.T(_saying), _sub);
            GUI.color = Color.white;

            float y = h * 0.16f + 130f;

            if (_again)
            {
                GUI.color = Quiet;
                GUI.Label(new Rect(x + 2f, y, 520f, 22f),
                          Lang.T("menu.slot.summary", _current.Company, _current.Played,
                                 _current.Date), _small);
                GUI.color = Color.white;
            }

            y += 26f;
            if (Button(new Rect(x, y, 360f, 46f), _again ? Lang.T("menu.resume") : Lang.T("menu.start"))) Begin();
            y += 54f;
            if (Button(new Rect(x, y, 360f, 46f), Lang.T("menu.new"))) Show(Page.Fresh);
            y += 54f;
            if (Button(new Rect(x, y, 360f, 46f), Lang.T("menu.slots"))) Show(Page.Slots);
            y += 54f;
            if (Button(new Rect(x, y, 360f, 46f), Lang.T("menu.host"))) Show(Page.Host);
            y += 54f;
            if (Button(new Rect(x, y, 360f, 46f), Lang.T("menu.join"))) Show(Page.Join);
            y += 54f;
            if (Button(new Rect(x, y, 360f, 46f), Lang.T("menu.options"))) Show(Page.Options);
            y += 54f;
            if (Button(new Rect(x, y, 360f, 46f), Lang.T("menu.quit"))) Quit();

            GUI.color = Quiet;
            GUI.Label(new Rect(x, h - 56f, 560f, 24f), Lang.T("menu.milestone"), _small);
            GUI.color = Color.white;
        }

        void Pause(float w, float h)
        {
            var card = Card(w, h, 420f, 400f, Lang.T("menu.pause"), Lang.T("menu.pause.note"));

            float y = card.y + 92f;
            if (Button(new Rect(card.x + 30f, y, card.width - 60f, 50f), Lang.T("menu.back.game"))) Hide();
            y += 58f;
            if (Button(new Rect(card.x + 30f, y, card.width - 60f, 50f), Lang.T("menu.options"))) Show(Page.Options);
            y += 58f;
            bool guest = NetGame.Online && !NetGame.IsHost;
            string crew = !NetGame.Online ? Lang.T("menu.host")
                          : guest ? Lang.T("menu.connection") : Lang.T("menu.lobby");
            if (Button(new Rect(card.x + 30f, y, card.width - 60f, 50f), crew))
                Show(guest ? Page.Join : Page.Host);
            y += 58f;
            if (Button(new Rect(card.x + 30f, y, card.width - 60f, 50f), Lang.T("menu.mainmenu"))) ToTitle();
            y += 58f;
            if (Button(new Rect(card.x + 30f, y, card.width - 60f, 50f), Lang.T("menu.quit"))) Quit();
        }

        void Options(float w, float h)
        {
            // Everything on this page has to fit on the card, and the card has to fit on a
            // screen that is only seven hundred and sixty eight high.
            var card = Card(w, h, 560f, Mathf.Min(700f, h - 20f), Lang.T("menu.options"),
                            Lang.T("menu.options.note"));

            float x = card.x + 34f;
            float width = card.width - 68f;
            float y = card.y + 92f;

            y = Heading(x, y, width, Lang.T("menu.sound"));

            Settings.Volume = Row(x, ref y, width, Lang.T("menu.volume"), Settings.Volume, 0f, 1f,
                                  Settings.Volume <= 0.001f ? Lang.T("menu.volume.off")
                                                            : Percent(Settings.Volume));
            Settings.Tools = Row(x, ref y, width, Lang.T("menu.tools"), Settings.Tools, 0f, 1f, Percent(Settings.Tools));
            Settings.Signals = Row(x, ref y, width, Lang.T("menu.signals"), Settings.Signals, 0f, 1f, Percent(Settings.Signals));

            y += 8f;
            y = Heading(x, y, width, Lang.T("menu.control"));

            Settings.MouseSpeed = Row(x, ref y, width, Lang.T("menu.mouse"), Settings.MouseSpeed, 0.4f, 8f,
                                      Settings.MouseSpeed > 6.5f ? Lang.T("menu.mouse.fast")
                                                                 : Settings.MouseSpeed.ToString("0.0"));

            y += 8f;

            // The picture. Three steps, because a list of twenty switches is a list nobody
            // reads, and these three are what a weak machine actually chokes on.
            GUI.color = Quiet;
            GUI.Label(new Rect(x, y, width, 22f), Lang.T("menu.picture"), _small);
            GUI.color = Color.white;
            y += 26f;

            string[] steps = { Lang.T("menu.picture.low"), Lang.T("menu.picture.mid"),
                               Lang.T("menu.picture.high") };

            // Three across the whole width. At a hundred and ten the longest word broke in
            // two and stood out over the button under it.
            float wide = (width - 12f) / 3f;

            for (int i = 0; i < steps.Length; i++)
            {
                var step = new Rect(x + i * (wide + 6f), y, wide, 34f);

                bool on = Settings.Quality == i;
                if (on) Draw.Fill(step, new Color(1f, 1f, 1f, 0.12f));

                if (Middle(step, steps[i]))
                {
                    Settings.Quality = i;
                    Settings.Picture();
                }
            }

            y += 44f;

            if (Button(new Rect(x, y, 240f, 34f),
                       Settings.Fullscreen ? Lang.T("menu.full.on") : Lang.T("menu.full.off")))
            {
                Settings.Fullscreen = !Settings.Fullscreen;
                Settings.Picture();
            }

            y += 50f;

            y = Tongue(x, y, width);

            if (Button(new Rect(x, y, 240f, 46f), Lang.T("menu.keys")))
            {
                Keep();
                Show(Page.Keys);
            }

            if (Button(new Rect(x + 252f, y, 240f, 46f), Lang.T("menu.looks")))
            {
                Keep();
                Show(Page.Looks);
            }

            y += 54f;

            if (Button(new Rect(x, y, 200f, 46f), Lang.T("menu.keep"))) Keep();
            if (Button(new Rect(x + 212f, y, 160f, 46f), Lang.T("ui.back")))
            {
                Keep();
                Show(_back);
            }
        }

        /// <summary>Which action is waiting for a key right now.</summary>
        string _catching;

        /// <summary>
        /// The keys. One line per thing the player can do, and pressing the button next to it
        /// puts the next key on that line. A key that was already taken is given up by
        /// whoever had it, because two actions on one key means one of them is gone.
        /// </summary>
        void Binding(float w, float h)
        {
            var card = Card(w, h, 560f, 620f, Lang.T("menu.keys"), Lang.T("menu.keys.note"));

            float x = card.x + 34f;
            float width = card.width - 68f;
            float y = card.y + 96f;

            // While a line is waiting, the next key press lands on it.
            if (_catching != null && Event.current.type == EventType.KeyDown)
            {
                var pressed = Event.current.keyCode;

                if (pressed == KeyCode.Escape) _catching = null;
                else if (pressed != KeyCode.None && !Keys.Forbidden(pressed))
                {
                    Keys.Set(_catching, pressed);
                    _catching = null;
                }

                Event.current.Use();
            }

            var binds = Keys.Bindings;

            for (int i = 0; i < binds.Count; i++)
            {
                var bind = binds[i];

                GUI.color = Quiet;
                GUI.Label(new Rect(x, y + 8f, width - 180f, 24f), bind.Display, _small);
                GUI.color = Color.white;

                string says = _catching == bind.Id ? Lang.T("menu.keys.press") : Keys.Name(bind.Key);

                if (Button(new Rect(x + width - 170f, y, 170f, 36f), says))
                    _catching = _catching == bind.Id ? null : bind.Id;

                y += 42f;
            }

            y += 10f;

            if (Button(new Rect(x, y, 200f, 46f), Lang.T("menu.keys.reset")))
            {
                Keys.Reset();
                _catching = null;
            }

            if (Button(new Rect(x + 212f, y, 160f, 46f), Lang.T("ui.back")))
            {
                _catching = null;
                Show(Page.Options);
            }
        }

        /// <summary>
        /// Who you are. Build, face and clothes, with a figure turning next to it so nobody has
        /// to guess what a number means. What the firm has earned is in the two bottom rows.
        /// </summary>
        void Looks(float w, float h)
        {
            var card = Card(w, h, 720f, 560f, Lang.T("menu.looks"), Lang.T("menu.looks.note"));

            var look = Settings.Look;
            if (look == null) look = Settings.Look = new Core.Look();

            // The mirror. Without graphics there is no picture, and the rows still work.
            var mirror = LookMirror.Show(look, true);
            var frame = new Rect(card.x + 34f, card.y + 100f, 260f, 400f);

            Draw.Fill(frame, new Color(0.08f, 0.07f, 0.06f, 1f));
            if (mirror != null) GUI.DrawTexture(frame, mirror, ScaleMode.ScaleAndCrop, false);
            Draw.Frame(frame, new Color(0.42f, 0.31f, 0.19f), 2f);

            float x = card.x + 324f;
            float width = card.width - 358f;
            float y = card.y + 100f;

            look.Build = Pick(x, ref y, width, Lang.T("look.build"),
                              look.Build, Core.Look.Builds, Lang.T("look.build." + look.Build));
            look.Skin = Pick(x, ref y, width, Lang.T("look.skin"),
                             look.Skin, Core.Look.Skins.Length, Number(look.Skin));
            look.HairCut = Pick(x, ref y, width, Lang.T("look.cut"),
                                look.HairCut, Core.Look.Cuts, Lang.T("look.cut." + look.HairCut));
            look.Hair = Pick(x, ref y, width, Lang.T("look.hair"),
                             look.Hair, Core.Look.Hairs.Length, Number(look.Hair));
            look.Beard = Pick(x, ref y, width, Lang.T("look.beard"),
                              look.Beard, Core.Look.Beards, Lang.T("look.beard." + look.Beard));
            look.Shirt = Pick(x, ref y, width, Lang.T("look.shirt"),
                              look.Shirt, Core.Look.Cloths.Length, Number(look.Shirt));
            look.Trousers = Pick(x, ref y, width, Lang.T("look.trousers"),
                                 look.Trousers, Core.Look.Cloths.Length, Number(look.Trousers));

            var runtime = GameRuntime.Instance;
            var content = runtime != null ? runtime.Content : null;
            var company = runtime != null ? runtime.Company : null;

            look.Apron = Worn(x, ref y, width, Lang.T("look.apron"), look.Apron, "apron", content, company);
            look.Hat = Worn(x, ref y, width, Lang.T("look.hat"), look.Hat, "hat", content, company);

            y = card.y + card.height - 66f;

            if (Button(new Rect(x, y, 170f, 46f), Lang.T("menu.keep")))
            {
                Keep();
                Wear();
            }

            if (Button(new Rect(x + 182f, y, 170f, 46f), Lang.T("ui.back")))
            {
                Keep();
                Wear();
                Show(Page.Options);
            }
        }

        /// <summary>One line with an arrow either side, for something there are a few of.</summary>
        int Pick(float x, ref float y, float width, string label, int value, int many, string says)
        {
            GUI.color = Cream;
            GUI.Label(new Rect(x, y + 6f, 150f, 24f), label, _label);
            GUI.color = Quiet;
            GUI.Label(new Rect(x + 150f, y + 6f, width - 240f, 24f), says, _small);
            GUI.color = Color.white;

            if (Button(new Rect(x + width - 84f, y, 38f, 34f), "<")) value = (value + many - 1) % many;
            if (Button(new Rect(x + width - 40f, y, 38f, 34f), ">")) value = (value + 1) % many;

            y += 40f;
            return value;
        }

        /// <summary>
        /// The same line for clothes, which only go round what the firm has earned. What is
        /// still locked says what it takes, because a list of nothing teaches nobody anything.
        /// </summary>
        string Worn(float x, ref float y, float width, string label, string worn, string kind,
                    Core.Content.ContentDatabase content, Core.CompanyState company)
        {
            var open = Core.Content.Cosmetics.Open(content, company, kind);

            // Nothing is a choice too, and the first one.
            var ids = new System.Collections.Generic.List<string> { "" };
            for (int i = 0; i < open.Count; i++) ids.Add(open[i].Id);

            int at = ids.IndexOf(worn ?? "");
            if (at < 0) at = 0;

            string says = at == 0 ? Lang.T("look.nothing") : open[at - 1].Display;

            int locked = Core.Content.Cosmetics.Locked(content, company, kind).Count;
            if (locked > 0) says = says + "   " + Lang.T("look.locked", locked);

            at = Pick(x, ref y, width, label, at, ids.Count, says);
            return ids[at];
        }

        static string Number(int value) => (value + 1).ToString();

        /// <summary>
        /// Puts the look on the body that is already walking around, and on the crew member, so
        /// everybody else sees it too.
        /// </summary>
        void Wear()
        {
            var runtime = GameRuntime.Instance;
            if (runtime != null && runtime.Company != null && runtime.Company.Crew.Me != null)
                runtime.Company.Crew.Me.Appearance = Settings.Look.Pack();

            var player = Bootstrap.Player;
            if (player != null) player.Rebuild(Settings.Look);
        }

        void Host(float w, float h)
        {
            var card = Card(w, h, 560f, 470f, Lang.T("menu.host"),
                            Lang.T("menu.host.note"));

            float x = card.x + 34f;
            float width = card.width - 68f;
            float y = card.y + 100f;

            GUI.color = Quiet;
            GUI.Label(new Rect(x, y, width, 22f), Lang.T("menu.name.over"), _small);
            GUI.color = Color.white;
            y += 24f;
            Settings.PlayerName = GUI.TextField(new Rect(x, y, 260f, 34f),
                                                Settings.CleanName(Settings.PlayerName), 16, _field);
            y += 50f;

            var net = NetGame.Instance;

            if (net != null && NetGame.Online && NetGame.IsHost)
            {
                GUI.color = Cream;
                GUI.Label(new Rect(x, y, width, 26f), Lang.T("menu.open.for", net.Where), _label);
                y += 30f;

                if (!string.IsNullOrEmpty(net.Code))
                {
                    GUI.color = Accent;
                    GUI.Label(new Rect(x, y, width, 40f), net.Code, _title2);
                    GUI.color = Color.white;
                    y += 46f;

                    if (Button(new Rect(x, y, 220f, 42f), Lang.T("menu.copy")))
                    {
                        GUIUtility.systemCopyBuffer = net.Code;
                        _note = Lang.T("menu.copied");
                    }
                    y += 50f;
                }

                GUI.color = Quiet;
                GUI.Label(new Rect(x, y, width, 22f), net.Status(), _small);
                GUI.color = Color.white;
                y += 30f;

                if (Button(new Rect(x, y, 240f, 46f), Lang.T("menu.back.game"))) Begin();
                if (Button(new Rect(x + 252f, y, 170f, 46f), Lang.T("menu.host.stop"))) net.Close();
            }
            else
            {
                if (Button(new Rect(x, y, 280f, 46f), Lang.T("menu.host.local"))) OpenShop(false);
                y += 54f;
                if (Button(new Rect(x, y, 280f, 46f), Lang.T("menu.host.steam"))) OpenShop(true);
                y += 54f;

                GUI.color = Quiet;
                GUI.Label(new Rect(x, y, width, 40f),
                          Lang.T("menu.host.hint"), _small);
                GUI.color = Color.white;
                y += 48f;
            }

            Note(x, y, width);
            if (Button(new Rect(card.xMax - 194f, card.yMax - 60f, 160f, 46f), Lang.T("ui.back"))) Show(_back);
        }

        void Join(float w, float h)
        {
            var card = Card(w, h, 560f, 450f, Lang.T("menu.join"),
                            Lang.T("menu.join.note"));

            float x = card.x + 34f;
            float width = card.width - 68f;
            float y = card.y + 100f;

            GUI.color = Quiet;
            GUI.Label(new Rect(x, y, width, 22f), Lang.T("menu.name.over"), _small);
            GUI.color = Color.white;
            y += 24f;
            Settings.PlayerName = GUI.TextField(new Rect(x, y, 260f, 34f),
                                                Settings.CleanName(Settings.PlayerName), 16, _field);
            y += 48f;

            GUI.color = Quiet;
            GUI.Label(new Rect(x, y, width, 22f), Lang.T("menu.code"), _small);
            GUI.color = Color.white;
            y += 24f;
            Settings.LastCode = GUI.TextField(new Rect(x, y, 320f, 34f), Settings.LastCode ?? "", 32, _field);
            y += 50f;

            bool inside = NetGame.Online && !NetGame.IsHost;

            if (Button(new Rect(x, y, 220f, 46f), inside ? Lang.T("menu.reconnect") : Lang.T("menu.join.do"))) Hire();
            if (inside && Button(new Rect(x + 232f, y, 220f, 46f), Lang.T("menu.back.game"))) Begin();
            y += 54f;

            if (inside && Button(new Rect(x, y, 240f, 46f), Lang.T("menu.leave")))
            {
                var leave = NetGame.Instance;
                if (leave != null) leave.Close();
                _note = Lang.T("menu.left");
            }
            if (inside) y += 54f;

            var net = NetGame.Instance;
            if (net != null && NetGame.Online)
            {
                GUI.color = Quiet;
                GUI.Label(new Rect(x, y, width, 22f), net.Status(), _small);
                GUI.color = Color.white;
                y += 26f;
            }

            Note(x, y, width);
            if (Button(new Rect(card.xMax - 194f, card.yMax - 60f, 160f, 46f), Lang.T("ui.back"))) Show(_back);
        }

        /// <summary>
        /// The question before the workshop is emptied. It says what goes and where the old
        /// save ends up, because this is the one button in the menu that cannot be taken back.
        /// </summary>
        void Fresh(float w, float h)
        {
            var card = Card(w, h, 580f, 430f, Lang.T("menu.new"), Lang.T("menu.fresh.note"));

            float x = card.x + 34f;
            float width = card.width - 68f;
            float y = card.y + 104f;

            GUI.color = Quiet;
            GUI.Label(new Rect(x, y, width, 22f), Lang.T("menu.slot.name"), _small);
            GUI.color = Color.white;
            y += 24f;
            _newName = GUI.TextField(new Rect(x, y, 320f, 34f), _newName ?? "", 24, _field);
            y += 46f;

            string free = SaveSlots.FreeName(_newName);
            string text = Lang.T("menu.fresh.text");

            if (free != SaveSlots.Clean(_newName))
                text += "\n\n" + Lang.T("menu.fresh.taken", free);

            if (NetGame.Online)
                text += "\n\n" + Lang.T("menu.fresh.cuts");

            GUI.color = Cream;
            GUI.Label(new Rect(x, y, width, 120f), text, _small);
            GUI.color = Color.white;

            y = card.yMax - 70f;
            if (Button(new Rect(x, y, 260f, 46f), Lang.T("menu.fresh.start"))) StartOver();
            if (Button(new Rect(x + 272f, y, 200f, 46f), Lang.T("menu.cancel"))) Show(_back);
        }

        /// <summary>
        /// The saves as a list. Loading one swaps the company and builds the workshop again,
        /// the same way a new game does, because a loaded company in an old world would keep
        /// the trees and the dropped planks of somebody else's game.
        /// </summary>
        void Slots(float w, float h)
        {
            var card = Card(w, h, 740f, 560f, Lang.T("menu.slots"),
                            Lang.T("menu.slots.note"));

            float x = card.x + 34f;
            float width = card.width - 68f;
            float y = card.y + 104f;

            var runtime = GameRuntime.Instance;

            if (_slots.Count == 0)
            {
                GUI.color = Quiet;
                GUI.Label(new Rect(x, y, width, 40f), Lang.T("menu.slots.none"), _small);
                GUI.color = Color.white;
            }

            for (int i = 0; i < _slots.Count && i < 6; i++)
            {
                var slot = _slots[i];
                bool here = runtime != null && slot.Name == runtime.Slot;

                var row = new Rect(x, y, width, 60f);
                Draw.Fill(row, here ? new Color(0.22f, 0.17f, 0.10f, 0.9f) : new Color(0.09f, 0.07f, 0.05f, 0.8f));
                if (here) Draw.Fill(new Rect(row.x, row.y, 3f, row.height), Accent);

                GUI.color = Cream;
                GUI.Label(new Rect(x + 14f, y + 6f, 300f, 24f), slot.Company, _label);
                GUI.color = Quiet;
                GUI.Label(new Rect(x + 14f, y + 30f, 420f, 22f),
                          slot.Readable
                              ? Lang.T("menu.slot.line", slot.Money, slot.Dowels, slot.Played,
                                       slot.Date)
                              : Lang.T("menu.slot.broken", slot.Date),
                          _small);
                GUI.color = Color.white;

                if (_askDiscard == slot.Name)
                {
                    GUI.color = Accent;
                    GUI.Label(new Rect(x + 430f, y + 18f, 120f, 24f), Lang.T("menu.sure"), _label);
                    GUI.color = Color.white;

                    if (Button(new Rect(x + width - 196f, y + 9f, 90f, 42f), Lang.T("menu.yes"))) Discard(slot.Name);
                    if (Button(new Rect(x + width - 100f, y + 9f, 90f, 42f), Lang.T("menu.no"))) _askDiscard = null;
                }
                else
                {
                    if (slot.Readable && !here &&
                        Button(new Rect(x + width - 196f, y + 9f, 90f, 42f), Lang.T("menu.load"))) Open(slot.Name);

                    if (here)
                    {
                        GUI.color = Accent;
                        GUI.Label(new Rect(x + width - 190f, y + 18f, 90f, 24f), Lang.T("menu.slot.open"), _label);
                        GUI.color = Color.white;
                    }

                    if (Button(new Rect(x + width - 100f, y + 9f, 90f, 42f), Lang.T("menu.delete")))
                        _askDiscard = slot.Name;
                }

                y += 66f;
            }

            Note(x, card.yMax - 118f, width);

            if (Button(new Rect(x, card.yMax - 62f, 220f, 46f), Lang.T("menu.new"))) Show(Page.Fresh);
            if (Button(new Rect(card.xMax - 194f, card.yMax - 62f, 160f, 46f), Lang.T("ui.back"))) Show(_back);
        }

        /// <summary>Another save into the game, world and all.</summary>
        void Open(string name)
        {
            var net = NetGame.Instance;
            if (net != null) net.Close();

            Release();

            var runtime = GameRuntime.Instance;
            if (runtime == null) return;

            if (!runtime.LoadSlot(name))
            {
                _note = Lang.T("menu.slot.unreadable", name);
                if (!GameFlow.Started) Park();
                return;
            }

            Bootstrap.Rebuild();
            Settings.Apply();
            Begin();
        }

        void Discard(string name)
        {
            _askDiscard = null;

            string gone = SaveSlots.Discard(name);
            _note = gone == null
                ? Lang.T("menu.slot.gone")
                : Lang.T("menu.slot.binned", name);

            _slots = SaveSlots.List();

            var runtime = GameRuntime.Instance;
            _again = runtime != null && runtime.HasSave;
        }

        /// <summary>
        /// Everything down and up again. The company is replaced before the world is rebuilt,
        /// so the player is handed the new crew instead of the old one.
        /// </summary>
        public void StartOver()
        {
            var net = NetGame.Instance;
            if (net != null) net.Close();

            // The camera has to be back on the old head before that head is destroyed.
            Release();

            var runtime = GameRuntime.Instance;
            if (runtime != null) runtime.StartFresh(_newName);

            Bootstrap.Rebuild();
            Settings.Apply();

            Begin();
        }

        void OpenShop(bool steam)
        {
            Keep();

            var net = NetGame.Instance;
            if (net == null)
            {
                _note = Lang.T("menu.net.missing");
                return;
            }

            if (steam) net.StartHostingOnSteam(Settings.PlayerName);
            else net.StartHosting(Settings.PlayerName);

            _note = net.Trouble;
        }

        void Hire()
        {
            Keep();

            var net = NetGame.Instance;
            if (net == null) return;

            string code = Settings.LastCode;
            if (string.IsNullOrEmpty(code) || code.Trim().Length == 0)
            {
                _note = Lang.T("menu.join.nocode");
                return;
            }

            net.JoinAt(code.Trim(), Settings.PlayerName);
            _note = net.Trouble;
        }

        void ToTitle()
        {
            var net = NetGame.Instance;
            if (net != null) net.Close();

            var runtime = GameRuntime.Instance;
            if (runtime != null && runtime.Persistence) runtime.SaveNow();

            Show(Page.Title);
        }

        void Quit()
        {
            var net = NetGame.Instance;
            if (net != null) net.Close();

            var runtime = GameRuntime.Instance;
            if (runtime != null && runtime.Persistence) runtime.SaveNow();

            Keep();
            Application.Quit();
        }

        void Keep()
        {
            Settings.PlayerName = Settings.CleanName(Settings.PlayerName);
            Settings.Save();
        }

        void Note(float x, float y, float width)
        {
            if (string.IsNullOrEmpty(_note)) return;

            GUI.color = Accent;
            GUI.Label(new Rect(x, y, width, 44f), _note, _small);
            GUI.color = Color.white;
        }

        /// <summary>A panel with a heading, a line of explanation and a bit of grain.</summary>
        Rect Card(float w, float h, float width, float height, string heading, string under)
        {
            Draw.Fill(new Rect(0f, 0f, w, h), new Color(0.04f, 0.03f, 0.02f, 0.62f));

            var card = new Rect((w - width) / 2f, (h - height) / 2f, width, height);
            Draw.Fill(card, Wood);

            // Sawn boards, four of them, so the panel does not look like a sheet of metal.
            for (int i = 1; i < 4; i++)
                Draw.Fill(new Rect(card.x, card.y + card.height * i / 4f, card.width, 1f), Grain);

            Draw.Frame(card, new Color(0.45f, 0.33f, 0.20f), 2f);
            Draw.Fill(new Rect(card.x, card.y, card.width, 3f), Accent);

            GUI.color = Cream;
            GUI.Label(new Rect(card.x + 30f, card.y + 20f, card.width - 60f, 36f), heading, _label2);
            GUI.color = Quiet;
            GUI.Label(new Rect(card.x + 30f, card.y + 56f, card.width - 60f, 40f), under, _small);
            GUI.color = Color.white;

            return card;
        }

        /// <summary>A line over a group, so a slider says what it turns.</summary>
        float Heading(float x, float y, float width, string text)
        {
            GUI.color = Accent;
            GUI.Label(new Rect(x, y, width, 22f), text, _group);
            GUI.color = Color.white;
            Draw.Fill(new Rect(x, y + 22f, width, 1f), new Color(0.45f, 0.33f, 0.20f, 0.6f));
            return y + 28f;
        }

        float Row(float x, ref float y, float width, string label, float value, float min, float max, string note)
        {
            GUI.color = Cream;
            GUI.Label(new Rect(x, y, 160f, 24f), label, _label);
            GUI.color = Quiet;
            GUI.Label(new Rect(x + width - 200f, y, 200f, 24f), note, _right);
            GUI.color = Color.white;

            y += 26f;
            float next = GUI.HorizontalSlider(new Rect(x, y, width, 20f), value, min, max, _bar, _knob);
            y += 32f;

            if (!Mathf.Approximately(next, value)) Settings.Apply();
            return next;
        }

        /// <summary>A button whose word sits in the middle, for the short ones in a row.</summary>
        bool Middle(Rect rect, string label)
        {
            bool over = rect.Contains(Event.current.mousePosition);
            Draw.Fill(rect, over ? new Color(0.30f, 0.22f, 0.13f, 0.96f) : new Color(0.20f, 0.15f, 0.10f, 0.92f));
            Draw.Frame(rect, over ? Accent : new Color(0.42f, 0.31f, 0.19f), 1f);

            return GUI.Button(rect, label, _middle);
        }

        bool Button(Rect rect, string label)
        {
            bool over = rect.Contains(Event.current.mousePosition);
            Draw.Fill(rect, over ? new Color(0.30f, 0.22f, 0.13f, 0.96f) : new Color(0.20f, 0.15f, 0.10f, 0.92f));
            Draw.Frame(rect, over ? Accent : new Color(0.42f, 0.31f, 0.19f), 1f);
            Draw.Fill(new Rect(rect.x, rect.y, 4f, rect.height), over ? Accent : new Color(0.42f, 0.31f, 0.19f));

            return GUI.Button(rect, label, _button);
        }

        /// <summary>
        /// One button per language that lies in the content folder. Switching reloads the
        /// tables right away, because a menu that keeps the old words would be a riddle.
        /// </summary>
        float Tongue(float x, float y, float width)
        {
            var runtime = GameRuntime.Instance;
            var codes = runtime != null ? runtime.Tongues : null;
            if (codes == null || codes.Count < 2) return y;

            GUI.Label(new Rect(x, y, width, 22f), Lang.T("menu.language"), _small);
            y += 26f;

            float left = x;
            for (int i = 0; i < codes.Count; i++)
            {
                string code = codes[i];
                bool on = code == Lang.Current;
                var box = new Rect(left, y, 110f, 38f);

                if (on) Draw.Fill(box, new Color(1f, 1f, 1f, 0.12f));

                if (Middle(box, Lang.T("language." + code)) && !on)
                {
                    Settings.Language = code;
                    Settings.Save();
                    runtime.Speak(code);
                }

                left += 118f;
            }

            return y + 48f;
        }

        static string Percent(float value) =>
            Lang.T("menu.percent", Mathf.RoundToInt(Mathf.Clamp01(value) * 100f));

        GUIStyle _title2, _label2, _right, _group, _middle;

        void Styles()
        {
            if (_title != null) return;

            _title = new GUIStyle(GUI.skin.label)
            {
                fontSize = 54,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Cream }
            };
            _title2 = new GUIStyle(_title) { fontSize = 32 };
            _sub = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Italic };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 17 };
            _label2 = new GUIStyle(_label) { fontSize = 26, fontStyle = FontStyle.Bold };
            _right = new GUIStyle(_label) { alignment = TextAnchor.MiddleRight };
            _group = new GUIStyle(_label) { fontSize = 15, fontStyle = FontStyle.Bold };
            _small = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };

            _button = new GUIStyle(GUI.skin.label)
            {
                fontSize = 19,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(20, 10, 0, 0),
                normal = { textColor = Cream },
                hover = { textColor = Color.white },
                active = { textColor = Accent }
            };

            _middle = new GUIStyle(_button)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(4, 4, 0, 0)
            };

            _field = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 17,
                normal = { background = Flat(new Color(0.07f, 0.05f, 0.04f, 0.95f)), textColor = Cream },
                focused = { background = Flat(new Color(0.10f, 0.08f, 0.05f, 0.98f)), textColor = Color.white },
                padding = new RectOffset(10, 10, 6, 6)
            };

            _bar = new GUIStyle(GUI.skin.horizontalSlider)
            {
                fixedHeight = 10f,
                border = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0),
                overflow = new RectOffset(0, 0, 0, 0),
                normal = { background = Flat(new Color(0.07f, 0.05f, 0.04f, 0.95f)) }
            };

            _knob = new GUIStyle(GUI.skin.horizontalSliderThumb)
            {
                fixedWidth = 14f,
                fixedHeight = 22f,
                border = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0),
                overflow = new RectOffset(0, 0, 0, 0),
                normal = { background = Flat(Cream) },
                hover = { background = Flat(Color.white) },
                active = { background = Flat(Accent) }
            };
        }

        /// <summary>One pixel of colour. IMGUI wants textures, not colours.</summary>
        static Texture2D Flat(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
        }
    }
}
