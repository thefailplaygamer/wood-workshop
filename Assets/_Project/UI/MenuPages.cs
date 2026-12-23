using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WoodWorkshop.Core;
using WoodWorkshop.Game;
using WoodWorkshop.Net;

namespace WoodWorkshop.UI
{
    /// <summary>The pages of the menu, one method each, built once and then only written into.</summary>
    public sealed partial class MenuSheet
    {
        Label _titleLine, _titleSlot, _titleTrouble;
        Button _titleStart;

        VisualElement Title()
        {
            var page = Bits.Box("sheet");

            var band = Bits.Box("menu-band");
            page.Add(band);

            var title = new Label(Lang.T("menu.title"));
            title.AddToClassList("t");
            title.AddToClassList("t--title");
            band.Add(title);

            _titleLine = Bits.Text("", "t--accent");
            _titleLine.style.marginBottom = 24f;
            band.Add(_titleLine);

            _titleSlot = Bits.Dim();
            band.Add(_titleSlot);

            _titleStart = Wide(band, Lang.T("menu.start"), Begin, true);
            Wide(band, Lang.T("menu.new"), () => Show(Page.Fresh));
            Wide(band, Lang.T("menu.slots"), () => Show(Page.Slots));
            Wide(band, Lang.T("menu.host"), () => Show(Page.Host));
            Wide(band, Lang.T("menu.join"), () => Show(Page.Join));
            Wide(band, Lang.T("menu.options"), () => Show(Page.Options));
            Wide(band, Lang.T("menu.quit"), Quit);

            band.Add(Bits.Grow());
            _titleTrouble = Bits.Text("", "t--accent");
            _titleTrouble.style.maxWidth = 420f;
            _titleTrouble.style.whiteSpace = WhiteSpace.Normal;
            band.Add(_titleTrouble);

            band.Add(Bits.Dim(Lang.T("menu.milestone", Application.version)));

            return page;
        }

        void PaintTitle()
        {
            Bits.Say(_titleLine, Lang.T(_saying));

            // What was said on the way here counts too: a host that shut the workshop sends
            // everybody back to this page, and they want to know why.
            var runtime = GameRuntime.Instance;
            var net = NetGame.Instance;
            string trouble = !string.IsNullOrEmpty(_note) ? _note
                             : net != null && !string.IsNullOrEmpty(net.Farewell) ? net.Farewell
                             : runtime != null ? runtime.Trouble : null;

            Bits.Only(_titleTrouble, !string.IsNullOrEmpty(trouble));
            Bits.Say(_titleTrouble, trouble ?? "");

            Bits.Only(_titleSlot, _again);

            if (_again)
                Bits.Say(_titleSlot, Lang.T("menu.slot.summary", _current.Company, _current.Played,
                                            _current.Date));

            _titleStart.text = _again ? Lang.T("menu.resume") : Lang.T("menu.start");
        }

        /// <summary>
        /// A button the width of the column, which is how the title reads as a list. One of
        /// them carries the accent, the one that is meant: the rest are quiet.
        /// </summary>
        static Button Wide(VisualElement into, string text, System.Action hit, bool strong = false)
        {
            var knob = Bits.Knob(text, hit, strong ? "knob--strong" : null);
            knob.style.marginTop = 8f;
            into.Add(knob);
            return knob;
        }

        Button _pauseCrew;

        VisualElement Pause()
        {
            VisualElement body;
            var page = Card(Lang.T("menu.pause"), Lang.T("menu.pause.note"), 420f, out body);

            Wide(body, Lang.T("menu.back.game"), Hide, true);
            Wide(body, Lang.T("menu.book"), () => Show(Page.Book));
            Wide(body, Lang.T("menu.options"), () => Show(Page.Options));
            _pauseCrew = Wide(body, Lang.T("menu.host"), Crew);
            Wide(body, Lang.T("menu.mainmenu"), ToTitle);
            Wide(body, Lang.T("menu.quit"), Quit);

            return page;
        }

        void PaintPause()
        {
            bool guest = NetGame.Online && !NetGame.IsHost;

            _pauseCrew.text = !NetGame.Online ? Lang.T("menu.host")
                              : guest ? Lang.T("menu.connection") : Lang.T("menu.lobby");
        }

        void Crew()
        {
            bool guest = NetGame.Online && !NetGame.IsHost;
            Show(guest ? Page.Join : Page.Host);
        }

        Slider _volume, _tools, _signals, _mouse, _angle, _far;
        Label _volumeSays, _toolsSays, _signalsSays, _mouseSays, _angleSays, _farSays;
        Button _full, _invert, _sync, _size, _guide;
        readonly List<Button> _quality = new List<Button>();
        readonly List<Button> _tongues = new List<Button>();

        VisualElement Options()
        {
            VisualElement body;
            var page = Card(Lang.T("menu.options"), Lang.T("menu.options.note"), 660f, out body);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.maxHeight = 640f;
            body.Add(scroll);
            body = scroll.contentContainer;

            Group(body, Lang.T("menu.sound"));
            _volume = Bar(body, Lang.T("menu.volume"), 0f, 1f, out _volumeSays);
            _tools = Bar(body, Lang.T("menu.tools"), 0f, 1f, out _toolsSays);
            _signals = Bar(body, Lang.T("menu.signals"), 0f, 1f, out _signalsSays);

            Group(body, Lang.T("menu.control"));
            _mouse = Bar(body, Lang.T("menu.mouse"), 0.4f, 8f, out _mouseSays);
            _invert = Switch(body, () => Settings.Invert = !Settings.Invert);

            Group(body, Lang.T("menu.picture"));

            var steps = Bits.Row();
            string[] names = { Lang.T("menu.picture.low"), Lang.T("menu.picture.mid"),
                               Lang.T("menu.picture.high") };

            for (int i = 0; i < names.Length; i++)
            {
                int step = i;
                var knob = Bits.Knob(names[i], () =>
                {
                    Settings.Quality = step;
                    Settings.Picture();
                });

                knob.style.flexGrow = 1f;
                steps.Add(knob);
                _quality.Add(knob);
            }

            body.Add(steps);

            _full = Switch(body, () => Settings.Fullscreen = !Settings.Fullscreen);
            _size = Switch(body, Settings.NextSize);
            _sync = Switch(body, () => Settings.Sync = !Settings.Sync);

            _angle = Bar(body, Lang.T("menu.view.angle"), 55f, 100f, out _angleSays);
            _far = Bar(body, Lang.T("menu.view.far"), 60f, 300f, out _farSays);

            Group(body, Lang.T("menu.guide"));
            _guide = Switch(body, () =>
            {
                var game = GameRuntime.Instance;
                if (game != null && game.Company != null)
                    game.Company.Guide.Off = !game.Company.Guide.Off;
            });

            Tongue(body);

            var row = Bits.Row();
            row.style.marginTop = 16f;
            row.Add(Bits.Knob(Lang.T("menu.keys"), () => { Keep(); Show(Page.Keys); }));
            row.Add(Bits.Knob(Lang.T("menu.looks"), () => { Keep(); Show(Page.Looks); }));
            body.Add(row);

            var foot = Foot(page);
            foot.Add(Note());
            foot.Add(Bits.Grow());
            foot.Add(Bits.Knob(Lang.T("menu.keep"), Keep, "knob--quiet"));
            foot.Add(Bits.Knob(Lang.T("ui.back"), Back));

            return page;
        }

        /// <summary>A knob that goes through its few settings and says which one it is on.</summary>
        static Button Switch(VisualElement into, System.Action hit)
        {
            var knob = Bits.Knob("", () =>
            {
                hit();
                Settings.Apply();
            });

            knob.style.marginTop = 8f;
            into.Add(knob);
            return knob;
        }

        /// <summary>
        /// The sliders take their place from the settings when the page opens. After that the
        /// player owns them, and what they are pulled to is what counts.
        /// </summary>
        void FillOptions()
        {
            if (_volume == null) return;

            _volume.value = Settings.Volume;
            _tools.value = Settings.Tools;
            _signals.value = Settings.Signals;
            _mouse.value = Settings.MouseSpeed;
            _angle.value = Settings.Angle;
            _far.value = Settings.ViewDistance;
        }

        void PaintOptions()
        {
            bool pulled = false;

            Settings.Volume = Read(_volume, Settings.Volume, _volumeSays,
                                   Settings.Volume <= 0.001f ? Lang.T("menu.volume.off")
                                                             : Percent(Settings.Volume), ref pulled);
            Settings.Tools = Read(_tools, Settings.Tools, _toolsSays, Percent(Settings.Tools),
                                  ref pulled);
            Settings.Signals = Read(_signals, Settings.Signals, _signalsSays,
                                    Percent(Settings.Signals), ref pulled);
            Settings.MouseSpeed = Read(_mouse, Settings.MouseSpeed, _mouseSays,
                                       Settings.MouseSpeed > 6.5f ? Lang.T("menu.mouse.fast")
                                                                  : Settings.MouseSpeed.ToString("0.0"),
                                       ref pulled);
            Settings.Angle = Read(_angle, Settings.Angle, _angleSays,
                                  Lang.T("menu.degrees", Mathf.RoundToInt(Settings.Angle)), ref pulled);
            Settings.ViewDistance = Read(_far, Settings.ViewDistance, _farSays,
                                         Lang.T("menu.metres", Mathf.RoundToInt(Settings.ViewDistance)),
                                         ref pulled);

            // After the numbers are in, not before. The other way round every pull was heard
            // one pull late.
            if (pulled) Settings.Apply();

            _invert.text = Lang.T(Settings.Invert ? "menu.invert.on" : "menu.invert.off");
            _sync.text = Lang.T(Settings.Sync ? "menu.vsync.on" : "menu.vsync.off");
            _size.text = Settings.Wide > 0 ? Lang.T("menu.size.of", Settings.Wide, Settings.High)
                                           : Lang.T("menu.size.own");

            var runtime = GameRuntime.Instance;
            var guide = runtime != null && runtime.Company != null ? runtime.Company.Guide : null;
            _guide.text = Lang.T(guide != null && guide.Off ? "menu.guide.off" : "menu.guide.on");

            for (int i = 0; i < _quality.Count; i++)
                _quality[i].EnableInClassList("knob--lit", Settings.Quality == i);

            _full.text = Settings.Fullscreen ? Lang.T("menu.full.on") : Lang.T("menu.full.off");

            foreach (var knob in _tongues)
                knob.EnableInClassList("knob--lit", (string)knob.userData == Lang.Current);
        }

        /// <summary>
        /// A slider is the one thing here that is read rather than written. What the player
        /// pulled is taken over, and only a real change goes to the sound.
        /// </summary>
        static float Read(Slider bar, float value, Label says, string text, ref bool pulled)
        {
            Bits.Say(says, text);

            if (Mathf.Approximately(bar.value, value)) return value;

            pulled = true;
            return bar.value;
        }

        static void Group(VisualElement into, string title)
        {
            var row = Bits.Row("group");
            row.Add(Bits.Text(title, "t--accent"));
            into.Add(row);
        }

        static Slider Bar(VisualElement into, string label, float min, float max, out Label says)
        {
            var row = Bits.Row();
            row.Add(Bits.Text(label));
            row.Add(Bits.Grow());

            says = Bits.Dim();
            row.Add(says);
            into.Add(row);

            var bar = new Slider(min, max);
            bar.AddToClassList("slide");
            into.Add(bar);

            return bar;
        }

        void Tongue(VisualElement into)
        {
            var runtime = GameRuntime.Instance;
            var codes = runtime != null ? runtime.Tongues : null;
            if (codes == null || codes.Count < 2) return;

            Group(into, Lang.T("menu.language"));

            var row = Bits.Row();

            foreach (string code in codes)
            {
                string pick = code;
                var knob = Bits.Knob(Lang.T("language." + code), () =>
                {
                    if (pick == Lang.Current) return;

                    Settings.Language = pick;
                    Settings.Save();

                    var game = GameRuntime.Instance;
                    if (game != null) game.Speak(pick);
                    if (Ui.Instance != null) Ui.Instance.Again();
                });

                knob.userData = code;
                row.Add(knob);
                _tongues.Add(knob);
            }

            into.Add(row);
        }

        VisualElement _keyList;

        VisualElement Binding()
        {
            VisualElement body;
            var page = Card(Lang.T("menu.keys"), Lang.T("menu.keys.note"), 620f, out body);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.maxHeight = 520f;
            _keyList = scroll.contentContainer;
            body.Add(scroll);

            var foot = Foot(page);
            foot.Add(Bits.Knob(Lang.T("menu.keys.reset"), () =>
            {
                Keys.Reset();
                _catching = null;
                FillKeys();
            }, "knob--quiet"));
            foot.Add(Bits.Grow());
            foot.Add(Bits.Knob(Lang.T("ui.back"), () => { _catching = null; Show(Page.Options); }));

            return page;
        }

        /// <summary>
        /// One line per thing the player can do. A key that was already taken is given up by
        /// whoever had it, because two actions on one key means one of them is gone.
        /// </summary>
        void FillKeys()
        {
            if (_keyList == null) return;

            _keyList.Clear();

            foreach (var bind in Keys.Bindings)
            {
                string id = bind.Id;

                var row = Bits.Row("line");
                row.Add(Bits.Text(bind.Display));
                row.Add(Bits.Grow());

                var knob = Bits.Knob(Keys.Name(bind.Key), () =>
                {
                    _catching = _catching == id ? null : id;
                    FillKeys();
                });

                knob.userData = id;
                if (_catching == id)
                {
                    knob.text = Lang.T("menu.keys.press");
                    knob.AddToClassList("knob--lit");
                }

                row.Add(knob);
                _keyList.Add(row);
            }
        }

        int _caught = -1;

        /// <summary>While a line is waiting, the next key that goes down lands on it.</summary>
        void Catch()
        {
            if (_catching == null || !Input.anyKeyDown) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                _caught = Time.frameCount;
                _catching = null;
                FillKeys();
                return;
            }

            for (int code = (int)KeyCode.Backspace; code < (int)KeyCode.Joystick1Button0; code++)
            {
                var key = (KeyCode)code;
                if (!System.Enum.IsDefined(typeof(KeyCode), key)) continue;
                if (!Input.GetKeyDown(key) || Keys.Forbidden(key)) continue;

                Keys.Set(_catching, key);
                _catching = null;
                FillKeys();
                return;
            }
        }

        Image _mirror;
        VisualElement _lookRows;

        VisualElement Looks()
        {
            VisualElement body;
            var page = Card(Lang.T("menu.looks"), Lang.T("menu.looks.note"), 800f, out body);

            var row = Bits.Row();
            row.style.alignItems = Align.FlexStart;

            _mirror = new Image();
            _mirror.AddToClassList("mirror");
            _mirror.style.width = 260f;
            _mirror.style.height = 400f;
            row.Add(_mirror);

            _lookRows = Bits.Box();
            _lookRows.style.flexGrow = 1f;
            _lookRows.style.marginLeft = 24f;
            row.Add(_lookRows);

            body.Add(row);

            var foot = Foot(page);
            foot.Add(Bits.Grow());
            foot.Add(Bits.Knob(Lang.T("menu.keep"), () => { Keep(); Wear(); }, "knob--quiet"));
            foot.Add(Bits.Knob(Lang.T("ui.back"), Back));

            return page;
        }

        /// <summary>
        /// Build, face and clothes, with a figure turning next to it so nobody has to guess
        /// what a number means. Clothes only go round what the firm has earned.
        /// </summary>
        void FillLooks()
        {
            if (_lookRows == null) return;

            var look = Settings.Look;
            if (look == null) look = Settings.Look = new Look();

            var mirror = LookMirror.Show(look, true);
            if (mirror != null) _mirror.image = mirror;

            _lookRows.Clear();

            Pick(Lang.T("look.build"), Look.Builds, look.Build,
                 v => look.Build = v, Lang.T("look.build." + look.Build));
            Pick(Lang.T("look.skin"), Look.Skins.Length, look.Skin,
                 v => look.Skin = v, Number(look.Skin));
            Pick(Lang.T("look.cut"), Look.Cuts, look.HairCut,
                 v => look.HairCut = v, Lang.T("look.cut." + look.HairCut));
            Pick(Lang.T("look.hair"), Look.Hairs.Length, look.Hair,
                 v => look.Hair = v, Number(look.Hair));
            Pick(Lang.T("look.beard"), Look.Beards, look.Beard,
                 v => look.Beard = v, Lang.T("look.beard." + look.Beard));
            Pick(Lang.T("look.shirt"), Look.Cloths.Length, look.Shirt,
                 v => look.Shirt = v, Number(look.Shirt));
            Pick(Lang.T("look.trousers"), Look.Cloths.Length, look.Trousers,
                 v => look.Trousers = v, Number(look.Trousers));

            var runtime = GameRuntime.Instance;
            var content = runtime != null ? runtime.Content : null;
            var company = runtime != null ? runtime.Company : null;

            Worn(Lang.T("look.apron"), look.Apron, "apron", content, company, v => look.Apron = v);
            Worn(Lang.T("look.hat"), look.Hat, "hat", content, company, v => look.Hat = v);

            Templates(content, company);
            Places();
        }

        /// <summary>
        /// The ready made figures out of the content files. One tap puts a whole person on,
        /// clothes and all, and what this workshop has not earned stays off.
        /// </summary>
        void Templates(Core.Content.ContentDatabase content, CompanyState company)
        {
            if (content == null || content.Presets.Count == 0) return;

            var row = Bits.Row("line");
            row.Add(Bits.Text(Lang.T("look.presets")));
            row.Add(Bits.Grow());

            var knobs = Bits.Row();
            knobs.style.flexWrap = Wrap.Wrap;
            knobs.style.justifyContent = Justify.FlexEnd;
            row.Add(knobs);

            foreach (var pair in content.Presets)
            {
                var def = pair.Value;
                knobs.Add(Bits.Knob(def.Display, () =>
                {
                    Settings.Look = Core.Content.Cosmetics.Of(content, company, def);
                    Wear();
                    FillLooks();
                }, "knob--quiet"));
            }

            _lookRows.Add(row);
        }

        /// <summary>
        /// Three places to keep a figure in. They sit in the preferences of this computer, so
        /// somebody who built a face once has it in every workshop they visit.
        /// </summary>
        void Places()
        {
            for (int i = 0; i < Settings.Places; i++)
            {
                int place = i;
                var kept = Settings.Stored(place);

                var row = Bits.Row("line");
                row.Add(Bits.Text(Lang.T("look.place", place + 1)));
                row.Add(Bits.Grow());
                row.Add(Bits.Dim(Lang.T(kept == null ? "look.place.empty" : "look.place.full")));

                row.Add(Bits.Knob(Lang.T("look.store"), () =>
                {
                    Settings.Store(place);
                    FillLooks();
                }, "knob--quiet"));

                if (kept != null)
                    row.Add(Bits.Knob(Lang.T("look.recall"), () =>
                    {
                        var runtime = GameRuntime.Instance;
                        Settings.Look = Core.Content.Cosmetics.Fit(
                            runtime != null ? runtime.Content : null,
                            runtime != null ? runtime.Company : null, kept);
                        Wear();
                        FillLooks();
                    }, "knob--quiet"));

                _lookRows.Add(row);
            }
        }

        /// <summary>One line with an arrow either side, for something there are a few of.</summary>
        void Pick(string label, int many, int value, System.Action<int> set, string says)
        {
            var row = Bits.Row("line");
            row.Add(Bits.Text(label));
            row.Add(Bits.Grow());
            row.Add(Bits.Dim(says));

            row.Add(Bits.Knob("<", () =>
            {
                set((value + many - 1) % many);
                Wear();
                FillLooks();
            }, "knob--quiet"));

            row.Add(Bits.Knob(">", () =>
            {
                set((value + 1) % many);
                Wear();
                FillLooks();
            }, "knob--quiet"));

            _lookRows.Add(row);
        }

        /// <summary>
        /// The same line for clothes. What is still locked says how much of it there is,
        /// because a list of nothing teaches nobody anything.
        /// </summary>
        void Worn(string label, string worn, string kind, Core.Content.ContentDatabase content,
                  CompanyState company, System.Action<string> set)
        {
            var open = Core.Content.Cosmetics.Open(content, company, kind);

            // Nothing is a choice too, and the first one.
            var ids = new List<string> { "" };
            for (int i = 0; i < open.Count; i++) ids.Add(open[i].Id);

            int at = ids.IndexOf(worn ?? "");
            if (at < 0) at = 0;

            string says = Lang.T("look.nothing");

            if (at > 0)
            {
                says = open[at - 1].Display;

                // What it does, next to its name, because a garment that works has to say so.
                string does = open[at - 1].Says;
                if (!string.IsNullOrEmpty(does)) says = says + "   " + does;
            }

            int locked = Core.Content.Cosmetics.Locked(content, company, kind).Count;
            if (locked > 0) says = says + "   " + Lang.T("look.locked", locked);

            Pick(label, ids.Count, at, v => set(ids[v]), says);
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

        Button _invite;
        VisualElement _friends;
        readonly System.Collections.Generic.List<Net.OpenWorkshop> _open_shops =
            new System.Collections.Generic.List<Net.OpenWorkshop>();
        float _lookedForFriends;

        TextField _hostName, _joinName, _code, _newName;
        VisualElement _open, _shut;
        Label _hostWhere, _hostCode, _hostStatus, _joinStatus;
        Button _joinDo, _joinBack, _leave;

        VisualElement Host()
        {
            VisualElement body;
            var page = Card(Lang.T("menu.host"), Lang.T("menu.host.note"), 620f, out body);

            _hostName = Field(body, Lang.T("menu.name.over"), Settings.PlayerName, 16);

            _open = Bits.Box();
            _hostWhere = Bits.Text();
            _open.Add(_hostWhere);

            _hostCode = Bits.Number();
            _hostCode.AddToClassList("t--accent");
            _open.Add(_hostCode);

            var copy = Bits.Row();
            copy.Add(Bits.Knob(Lang.T("menu.copy"), () =>
            {
                var net = NetGame.Instance;
                if (net == null) return;

                GUIUtility.systemCopyBuffer = net.Code;
                _note = Lang.T("menu.copied");
            }, "knob--quiet"));
            copy.Add(Bits.Knob(Lang.T("menu.back.game"), Begin));
            copy.Add(Bits.Knob(Lang.T("menu.host.stop"), () =>
            {
                var net = NetGame.Instance;
                if (net != null) net.Close();
            }, "knob--quiet"));
            _open.Add(copy);

            // Steam has the friends list the player knows, so the button opens Valve's own
            // window instead of a worse copy of it.
            _invite = Bits.Knob(Lang.T("menu.invite"), () =>
            {
                var net = NetGame.Instance;
                ulong lobby = net != null ? net.SteamLobby : 0UL;

                _note = Net.SteamFriendly.Invite(lobby)
                        ? Lang.T("menu.invite.open")
                        : Lang.T("menu.invite.none");
            }, "knob--quiet");

            var inviteRow = Bits.Row();
            inviteRow.Add(_invite);
            _open.Add(inviteRow);

            _hostStatus = Bits.Dim();
            _open.Add(_hostStatus);
            body.Add(_open);

            _shut = Bits.Box();
            Wide(_shut, Lang.T("menu.host.local"), () => OpenShop(false));
            Wide(_shut, Lang.T("menu.host.steam"), () => OpenShop(true));
            var hint = Bits.Dim(Lang.T("menu.host.hint"));
            hint.style.marginTop = 8f;
            _shut.Add(hint);
            body.Add(_shut);

            var foot = Foot(page);
            foot.Add(Note());
            foot.Add(Bits.Grow());
            foot.Add(Bits.Knob(Lang.T("ui.back"), Back));

            return page;
        }

        void PaintHost()
        {
            var net = NetGame.Instance;
            bool open = net != null && NetGame.Online && NetGame.IsHost;

            Bits.Only(_open, open);
            Bits.Only(_shut, !open);

            Settings.PlayerName = _hostName.value;

            if (!open)
            {
                // Steam says no a moment after the button, so it is asked for every frame.
                if (net != null && net.Trouble != null) _note = net.Trouble;
                return;
            }

            Bits.Say(_hostWhere, Lang.T("menu.open.for", net.Where));
            Bits.Only(_hostCode, !string.IsNullOrEmpty(net.Code));
            Bits.Say(_hostCode, net.Code ?? "");
            Bits.Say(_hostStatus, net.Status());

            // Only a Steam lobby can be invited into. A direct game has a code and no friends
            // list behind it.
            Bits.Only(_invite, net.SteamLobby != 0UL);
        }

        VisualElement Join()
        {
            VisualElement body;
            var page = Card(Lang.T("menu.join"), Lang.T("menu.join.note"), 620f, out body);

            _joinName = Field(body, Lang.T("menu.name.over"), Settings.PlayerName, 16);
            _code = Field(body, Lang.T("menu.code"), Settings.LastCode ?? "", 32);

            var row = Bits.Row();
            row.style.marginTop = 8f;
            _joinDo = Bits.Knob(Lang.T("menu.join.do"), Hire, "knob--strong");
            row.Add(_joinDo);
            _joinBack = Bits.Knob(Lang.T("menu.back.game"), Begin);
            row.Add(_joinBack);
            _leave = Bits.Knob(Lang.T("menu.leave"), () =>
            {
                var net = NetGame.Instance;
                if (net != null) net.Close();
                _note = Lang.T("menu.left");
            }, "knob--quiet");
            row.Add(_leave);
            body.Add(row);

            _joinStatus = Bits.Dim();
            _joinStatus.style.marginTop = 8f;
            body.Add(_joinStatus);

            // Whoever is in the friends list with a workshop open needs no code at all.
            _friends = Bits.Box();
            _friends.style.marginTop = 10f;
            body.Add(_friends);

            var foot = Foot(page);
            foot.Add(Note());
            foot.Add(Bits.Grow());
            foot.Add(Bits.Knob(Lang.T("ui.back"), Back));

            return page;
        }

        void PaintJoin()
        {
            Settings.PlayerName = _joinName.value;
            Settings.LastCode = _code.value;

            Friends();

            bool inside = NetGame.Online && !NetGame.IsHost;

            _joinDo.text = inside ? Lang.T("menu.reconnect") : Lang.T("menu.join.do");
            Bits.Only(_joinBack, inside);
            Bits.Only(_leave, inside);

            var net = NetGame.Instance;
            bool says = net != null && (NetGame.Online || NetGame.Knocking || net.Trouble != null);
            Bits.Only(_joinStatus, says);
            if (says) Bits.Say(_joinStatus, net.Status());
        }

        /// <summary>
        /// The friends who have a workshop open. Asked of Steam twice a second at most, because
        /// this runs every frame the page is up and the answer does not change that fast.
        /// </summary>
        void Friends()
        {
            if (_friends == null) return;

            bool steam = Net.SteamFriendly.Available;
            Bits.Only(_friends, steam);
            if (!steam) return;

            if (Time.unscaledTime - _lookedForFriends < 2f) return;
            _lookedForFriends = Time.unscaledTime;

            Net.SteamFriendly.Workshops(_open_shops);

            _friends.Clear();
            _friends.Add(Bits.Head(Lang.T("menu.friends")));

            if (_open_shops.Count == 0)
            {
                _friends.Add(Bits.Dim(Lang.T("menu.friends.none")));
                return;
            }

            for (int i = 0; i < _open_shops.Count; i++)
            {
                var shop = _open_shops[i];
                ulong lobby = shop.Lobby;

                var row = Bits.Row("line");
                row.Add(Bits.Text(shop.Who));
                row.Add(Bits.Grow());
                row.Add(Bits.Knob(Lang.T("menu.friends.join"), () =>
                {
                    Keep();

                    var net = NetGame.Instance;
                    if (net == null) return;

                    _note = null;
                    net.JoinAt(Net.SteamFriendly.Target(lobby), Settings.PlayerName);
                }, "knob--strong"));

                _friends.Add(row);
            }
        }

        VisualElement _bookList;

        /// <summary>
        /// The book: what the workshop has done, in numbers, and what it has achieved. Both on
        /// one page, because an award without the number behind it is a riddle and a number
        /// without an award is a column of digits.
        /// </summary>
        VisualElement Book()
        {
            VisualElement body;
            var page = Card(Lang.T("menu.book"), Lang.T("menu.book.note"), 620f, out body);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.maxHeight = 520f;
            _bookList = scroll.contentContainer;
            body.Add(scroll);

            var foot = Foot(page);
            foot.Add(Bits.Grow());
            foot.Add(Bits.Knob(Lang.T("ui.back"), () => Show(Page.Pause)));

            return page;
        }

        void FillBook()
        {
            if (_bookList == null) return;

            _bookList.Clear();

            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return;

            var company = runtime.Company;
            var awards = runtime.Content != null ? runtime.Content.Awards : null;

            int got = company.Awards.Count;
            int all = awards != null ? awards.Count : 0;

            Group(_bookList, Lang.T("book.numbers"));

            var names = Core.Progress.Scores.All;
            for (int i = 0; i < names.Length; i++)
                Line(_bookList, Lang.T("score." + names[i]),
                     Figure(company, names[i]));

            Group(_bookList, Lang.T("book.awards", got, all));

            for (int i = 0; awards != null && i < awards.Count; i++)
            {
                var def = awards[i];
                if (def == null) continue;

                bool earned = company.Awards.Has(def.Id);

                var row = Bits.Row("line");
                if (earned) row.AddToClassList("line--lit");

                var words = Bits.Box();
                words.style.flexGrow = 1f;
                words.Add(Bits.Text(def.Display, earned ? "t--accent" : null));
                words.Add(Bits.Dim(def.Says));
                row.Add(words);

                row.Add(Bits.Dim(earned
                    ? Lang.T("book.earned")
                    : Lang.T("book.towards", Count(Core.Progress.Scores.Of(company, def.Need)),
                             Count(def.Amount))));

                _bookList.Add(row);
            }
        }

        /// <summary>One line of the book: what it is on the left, how much of it on the right.</summary>
        static void Line(VisualElement into, string label, string value)
        {
            var row = Bits.Row();
            row.Add(Bits.Text(label));
            row.Add(Bits.Grow());
            row.Add(Bits.Dim(value));
            into.Add(row);
        }

        /// <summary>
        /// One number, written the way it is meant: money as money, the clock as hours, and
        /// everything else as a count.
        /// </summary>
        static string Figure(CompanyState company, string name)
        {
            long value = Core.Progress.Scores.Of(company, name);

            if (Core.Progress.Scores.IsMoney(name))
                return new Core.Economy.Money(value).ToString();

            if (name == Core.Progress.Scores.Ticks)
            {
                long minutes = value / (10 * 60);
                return Lang.T("book.time", minutes / 60, minutes % 60);
            }

            return Count(value);
        }

        /// <summary>
        /// A count with a dot every three digits, built by hand like the money, so no culture
        /// setting can turn a hundred thousand dowels into something else.
        /// </summary>
        static string Count(long value)
        {
            string digits = System.Math.Abs(value)
                .ToString(System.Globalization.CultureInfo.InvariantCulture);

            var sb = new System.Text.StringBuilder();
            if (value < 0) sb.Append('-');

            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) sb.Append('.');
                sb.Append(digits[i]);
            }

            return sb.ToString();
        }

        Label _freshText;

        /// <summary>
        /// The question before the workshop is emptied. It says what goes and where the old
        /// save ends up, because this is the one button in the menu that cannot be taken back.
        /// </summary>
        VisualElement Fresh()
        {
            VisualElement body;
            var page = Card(Lang.T("menu.new"), Lang.T("menu.fresh.note"), 620f, out body);

            _newName = Field(body, Lang.T("menu.slot.name"), Lang.T("save.default"), 24);

            _freshText = Bits.Text();
            _freshText.style.marginTop = 12f;
            _freshText.style.whiteSpace = WhiteSpace.Normal;
            body.Add(_freshText);

            var foot = Foot(page);
            foot.Add(Bits.Grow());
            foot.Add(Bits.Knob(Lang.T("menu.fresh.start"), StartOver, "knob--strong"));
            foot.Add(Bits.Knob(Lang.T("menu.cancel"), Back));

            return page;
        }

        void PaintFresh()
        {
            string name = _newName.value;
            string free = SaveSlots.FreeName(name);
            string text = Lang.T("menu.fresh.text");

            if (free != SaveSlots.Clean(name)) text += "\n\n" + Lang.T("menu.fresh.taken", free);
            if (NetGame.Online) text += "\n\n" + Lang.T("menu.fresh.cuts");

            Bits.Say(_freshText, text);
        }

        VisualElement _saveList;
        Label _noSaves;

        /// <summary>
        /// The saves as a list. Loading one swaps the company and builds the workshop again,
        /// the same way a new game does, because a loaded company in an old world would keep
        /// the trees and the dropped planks of somebody else's game.
        /// </summary>
        VisualElement Saves()
        {
            VisualElement body;
            var page = Card(Lang.T("menu.slots"), Lang.T("menu.slots.note"), 820f, out body);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.maxHeight = 480f;
            _saveList = scroll.contentContainer;
            body.Add(scroll);

            _noSaves = Bits.Dim(Lang.T("menu.slots.none"));
            body.Add(_noSaves);

            var foot = Foot(page);
            foot.Add(Note());
            foot.Add(Bits.Grow());
            foot.Add(Bits.Knob(Lang.T("menu.new"), () => Show(Page.Fresh), "knob--quiet"));
            foot.Add(Bits.Knob(Lang.T("ui.back"), Back));

            return page;
        }

        void FillSaves()
        {
            if (_saveList == null) return;

            _saveList.Clear();
            Bits.Only(_noSaves, _slots.Count == 0);

            var runtime = GameRuntime.Instance;

            foreach (var slot in _slots)
            {
                string name = slot.Name;
                bool here = runtime != null && name == runtime.Slot;

                var row = Bits.Row("line");
                if (here) row.AddToClassList("line--lit");

                var words = Bits.Box();
                words.style.flexGrow = 1f;
                words.Add(Bits.Text(slot.Company));
                words.Add(Bits.Dim(slot.Readable
                    ? Lang.T("menu.slot.line", slot.Money, slot.Dowels, slot.Played, slot.Date)
                    : Lang.T("menu.slot.broken", slot.Date)));
                row.Add(words);

                if (_askDiscard == name)
                {
                    row.Add(Bits.Text(Lang.T("menu.sure"), "t--accent"));
                    row.Add(Bits.Knob(Lang.T("menu.yes"), () => Discard(name), "knob--strong"));
                    row.Add(Bits.Knob(Lang.T("menu.no"), () => { _askDiscard = null; FillSaves(); },
                                      "knob--quiet"));
                }
                else
                {
                    if (here) row.Add(Bits.Text(Lang.T("menu.slot.open"), "t--accent"));
                    else if (slot.Readable) row.Add(Bits.Knob(Lang.T("menu.load"), () => Open(name)));

                    row.Add(Bits.Knob(Lang.T("menu.delete"), () =>
                    {
                        _askDiscard = name;
                        FillSaves();
                    }, "knob--quiet"));
                }

                _saveList.Add(row);
            }
        }

        /// <summary>A line with a word over it, for the few places something is typed in.</summary>
        static TextField Field(VisualElement into, string label, string value, int length)
        {
            var says = Bits.Dim(label);
            says.style.marginTop = 8f;
            into.Add(says);

            var field = new TextField { maxLength = length, value = value ?? "" };
            field.AddToClassList("field");
            into.Add(field);

            return field;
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

            // The one that was open is gone. What stands behind the title is the next one, or
            // an empty workshop, and not a company that would write its file again.
            if (runtime != null && gone != null && SaveSlots.Clean(name) == runtime.Slot)
            {
                Release();
                runtime.Forgotten();
                Bootstrap.Rebuild();
                Park();
            }

            _again = runtime != null && runtime.HasSave;
            if (_again) _current = SaveSlots.Peek(runtime.Slot);

            FillSaves();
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
            if (runtime != null) runtime.StartFresh(_newName != null ? _newName.value : null);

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

            _note = null;
            net.JoinAt(code.Trim(), Settings.PlayerName);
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

            if (_hostName != null) _hostName.value = Settings.PlayerName;
            if (_joinName != null) _joinName.value = Settings.PlayerName;
        }

        static string Percent(float value) =>
            Lang.T("menu.percent", Mathf.RoundToInt(Mathf.Clamp01(value) * 100f));
    }
}
