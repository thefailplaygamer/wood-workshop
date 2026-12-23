using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Core;
using WoodWorkshop.Game;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// Takes pictures of the workshop and writes them out as files. Not a test of anything, a
    /// way to look at the world without starting the editor: run it on its own with
    /// -testFilter Photo.
    /// </summary>
    [Category("Photo")]
    public sealed class PhotoTests
    {
        GameRuntime Runtime => GameRuntime.Instance;

        static string Folder
        {
            get
            {
                string folder = System.Environment.GetEnvironmentVariable("WW_PHOTOS");
                return string.IsNullOrEmpty(folder) ? Application.temporaryCachePath : folder;
            }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // The gate runs the tests without a graphics device, and a camera needs one.
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Ohne Grafik keine Bilder");

            yield return null;
            yield return null;

            Assert.IsNotNull(Runtime, "Das Spiel ist nicht gestartet");

            // The pictures unlock every room and fill the works with machines. None of that
            // belongs in a save file, which the next run would read back in.
            Runtime.Persistence = false;
        }

        /// <summary>
        /// One picture from one spot. Renders through its own camera, so the player's camera
        /// and the heads up display stay out of the way.
        /// </summary>
        void Shoot(string name, Vector3 from, Vector3 look, int width = 1280, int height = 720,
                   float field = 60f)
        {
            // A copy of the player's eye, so the colours are the ones of the game.
            var go = Object.Instantiate(Camera.main.gameObject);
            go.name = "Fotokamera";
            go.tag = "Untagged";
            Object.DestroyImmediate(go.GetComponent<AudioListener>());
            var camera = go.GetComponent<Camera>();

            camera.transform.position = from;
            camera.transform.rotation = Quaternion.LookRotation(look - from);
            camera.fieldOfView = field;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 300f;

            foreach (var tag in Object.FindObjectsByType<Nameplate>(FindObjectsSortMode.None)) tag.Turn(camera);

            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            target.antiAliasing = 4;

            camera.targetTexture = target;
            camera.Render();

            var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
            var was = RenderTexture.active;
            RenderTexture.active = target;

            shot.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            shot.Apply();

            RenderTexture.active = was;
            camera.targetTexture = null;

            string path = System.IO.Path.Combine(Folder, name + ".png");
            System.IO.File.WriteAllBytes(path, shot.EncodeToPNG());

            TestContext.Out.WriteLine("Bild: " + path);

            Object.Destroy(go);
            Object.Destroy(target);
            Object.Destroy(shot);
        }

        [UnityTest]
        public IEnumerator Fotos()
        {
            // Out of the title and into the workshop, the way a player gets there.
            GameFlow.Begin();
            yield return null;

            var company = Runtime.Company;

            // A workshop worth looking at: machines, belts, people, the ramp, a full box.
            company.Cheated = true;
            company.Wallet.Earn(Core.Economy.Money.FromEuro(100000));

            foreach (var id in new[] { "shelves", "extraction", "shipping_ramp", "power_box",
                                       "grind_wheel", "power_strong", WorldBuilder.Annex,
                                       WorldBuilder.BarnRoom, WorldBuilder.BigHall,
                                       WorldBuilder.HallTwo, WorldBuilder.YardPaved,
                                       WorldBuilder.GroundNorth, WorldBuilder.GroundEast,
                                       WorldBuilder.HallThree, Core.Production.Upgrades.Deck,
                                       WorldBuilder.Sawmill, WorldBuilder.HallLights })
            {
                company.UnlockedUpgrades.Add(id);
            }

            company.Fitting();

            string note;
            company.Factory.Place(Runtime.Content, "bandsaw", -1.6f, 1.4f, 0f, out note);
            company.Factory.Place(Runtime.Content, "tablesaw", 0.6f, 1.4f, 0f, out note);
            company.Factory.Place(Runtime.Content, "belt_sander", 2.0f, -1.6f, 90f, out note);

            company.Factory.Place(Runtime.Content, "tablesaw", -9.3f, 0f, 0f, out note);

            // Two machines in the annex with a line between them, which is what the works
            // are supposed to look like once somebody has understood them.
            var feeds = company.Factory.Place(Runtime.Content, "bandsaw_feed", 6.3f, 2.2f, 180f, out note);
            var takes = company.Factory.Place(Runtime.Content, "flute_press", 6.3f, -2.2f, 180f, out note);

            if (feeds != null && takes != null)
            {
                var band = Runtime.Content.Belt("motor_belt");

                float fx, fz;
                feeds.Outlet(Runtime.Content.Machine(feeds.KindId), out fx, out fz);

                company.TryBuyBeltRun(band, fx, fz, fx, fz - 3f, Belts.TableHeight, false, out note);

                // Something to look at on the belt. Four slots of blanks, which is what a
                // line carries when it is running.
                int slot = 0;
                foreach (var belt in company.Conveyors.All)
                {
                    company.Conveyors.PutOn(Runtime.Content, belt,
                                            new ItemKey("blank", slot % 2 == 0 ? "beech" : "spruce"), 4);
                    slot++;
                }
            }

            company.Factory.Place(Runtime.Content, "thru_sander", 6.3f, 6.4f, 90f, out note);

            // The sawmill with the two machines that live in it, and a lathe upstairs on the
            // mezzanine, because an empty room says nothing about what it is for.
            var mill = WorldBuilder.MillArea;
            company.Factory.Place(Runtime.Content, "gang_saw",
                                  mill.x - 2.2f, mill.y + 0.2f, 0f, Core.Simulation.Walk.Ground, out note);
            company.Factory.Place(Runtime.Content, "log_bandsaw",
                                  mill.x + 2.8f, mill.y + 0.2f, 0f, Core.Simulation.Walk.Ground, out note);
            company.Factory.Place(Runtime.Content, "cnc_lathe",
                                  2f, WorldBuilder.DeckArea.y, 0f, Core.Simulation.Walk.Deck, out note);

            // The packing row in the third hall, with a pallet standing at the end of it.
            var third = WorldBuilder.HallThreeArea;
            company.Factory.Place(Runtime.Content, "counting_scale",
                                  third.x - 3.2f, third.y - 1.6f, 0f, out note);
            company.Factory.Place(Runtime.Content, "bundler",
                                  third.x - 0.8f, third.y - 1.6f, 0f, out note);
            var press = company.Factory.Place(Runtime.Content, "carton_press",
                                              third.x + 1.8f, third.y - 1.6f, 0f, out note);
            var stacker = company.Factory.Place(Runtime.Content, "palletizer",
                                                third.x + 4.8f, third.y - 1.6f, 0f, out note);

            if (press != null) press.Output.Add(new ItemKey("carton_8x40", "oak", Core.Content.Quality.Waxed), 3);
            if (stacker != null)
                stacker.Output.Add(new ItemKey("pallet_8x40", "oak", Core.Content.Quality.Waxed), 1);

            company.Pile.Add(new ItemKey("log", "spruce"), 12);
            company.Store.Add(new ItemKey("dowel_8x40", "oak"), 60);
            company.Store.Add(new ItemKey("dowel_20x80", "teak", Core.Content.Quality.Waxed), 300);
            company.Store.Add(new ItemKey("bundle_12x60", "beech", Core.Content.Quality.Sanded), 20);
            company.Ramp.Add(new ItemKey("dowel_8x40", "beech"), 14);

            // Two signs in the garage, so a picture shows what the key does.
            company.Marks.Put(company.Clock, Runtime.Content, "here",
                              company.Crew.Me.Key, 0.6f, 0.05f, 1.6f, 0);
            company.Marks.Put(company.Clock, Runtime.Content, "broken",
                              company.Crew.Me.Key, -1.4f, 0.05f, 2.2f, 0);

            var hand = company.Hands.Hire(Runtime.Content.Crew("apprentice"), company);
            if (hand != null)
            {
                company.Hands.Post(hand.Id, 2, company);
                hand.X = 1.2f;
                hand.Z = -0.6f;
            }

            WorldBuilder.Fit(Runtime);

            // Let the world settle: machines get their bodies from their own managers.
            for (int i = 0; i < 20; i++) yield return null;

            // Half a second of real time as well: what hangs on the store, like the stack in
            // the yard, looks at it a few times a second and not every frame.
            yield return new WaitForSeconds(0.5f);

            Shoot("01_halle", new Vector3(-2.6f, 1.7f, -2.6f), new Vector3(1.0f, 0.9f, 1.6f));
            Shoot("02_werkbank", new Vector3(1.4f, 1.6f, -0.2f), new Vector3(-1.6f, 0.9f, 1.4f));
            Shoot("03_hof", new Vector3(6.5f, 2.4f, -7.0f), new Vector3(1.5f, 1.0f, 0.0f));
            Shoot("04_wald", new Vector3(0f, 2.2f, -14f), new Vector3(0f, 1.2f, -24f));
            Shoot("05_oben", new Vector3(0f, 16f, -9f), new Vector3(0f, 0f, 1f), 1280, 720, 50f);
            Shoot("06_stapel", new Vector3(-2.2f, 1.7f, -7.4f), new Vector3(-4.9f, 0.9f, -5.4f));
            Shoot("07_berge", new Vector3(0f, 6f, -20f), new Vector3(0f, 14f, -90f), 1280, 720, 70f);
            Shoot("08_anbau", new Vector3(3.6f, 1.7f, -2.4f), new Vector3(7.5f, 1.0f, 2.0f));
            Shoot("09_halle", new Vector3(4.2f, 1.7f, 4.2f), new Vector3(8.5f, 1.0f, 8.0f));
            Shoot("10_werk", new Vector3(-6f, 19f, -14f), new Vector3(3.2f, 0f, 4.0f), 1280, 720, 55f);

            var sawmill = WorldBuilder.MillArea;
            Shoot("25_saegewerk_aussen", new Vector3(27f, 12f, 31f),
                  new Vector3(sawmill.x - 1f, 1.5f, sawmill.y), 1280, 720, 45f);
            Shoot("26_saegewerk_tor", new Vector3(4.6f, 1.7f, WorldBuilder.MillWay.y),
                  new Vector3(sawmill.x, 1.6f, WorldBuilder.MillWay.y + 0.4f));
            Shoot("27_saegewerk_innen", new Vector3(sawmill.x + 3.4f, 3.2f, sawmill.y + 4f),
                  new Vector3(sawmill.x - 2f, 0.9f, sawmill.y - 1f), 1280, 720, 65f);
            Shoot("28_saegewerk_weg", new Vector3(8.9f, 2.1f, 10.5f),
                  new Vector3(8.9f, 1.4f, 18.5f), 1280, 720, 60f);
            Shoot("29_zwischenboden", new Vector3(-7.5f, 4.4f, 15.5f),
                  new Vector3(4f, 2.9f, 18.5f), 1280, 720, 60f);
            Shoot("31_verpackung", new Vector3(-7f, 2.2f, 10.4f), new Vector3(1.5f, 1.0f, 12.8f));
            Shoot("32_zeichen", new Vector3(-2.2f, 1.7f, -1.2f), new Vector3(0.6f, 1.2f, 1.6f));
            Shoot("33_saege", new Vector3(-7.9f, 1.75f, -1.7f), new Vector3(-9.3f, 0.85f, 0f));
            Shoot("30_alles", new Vector3(36f, 30f, -14f), new Vector3(4f, 0f, 11f), 1600, 900, 50f);

            Stage();
            Shoot("34_leute", new Vector3(0f, 201.6f, 5.2f), new Vector3(0f, 201.0f, 0f), 1600, 700, 40f);
            Shoot("35_gesichter", new Vector3(-1.1f, 201.65f, 1.9f), new Vector3(-1.1f, 201.38f, 0f), 1600, 700, 40f);
            Shoot("36_tragen", new Vector3(5.6f, 201.7f, 2.4f), new Vector3(3.2f, 201.0f, 0.2f), 1280, 720, 45f);
            Shoot("37_baeume", new Vector3(0f, 206f, 46f), new Vector3(0f, 203.6f, 20f), 1800, 640, 38f);
            Shoot("38_rinde", new Vector3(0f, 201.7f, 31f), new Vector3(0f, 201.7f, 20f), 1800, 640, 66f);

            Remark.Say(Core.Lang.T("hand.together", "Jonas"));
            yield return Face("11_oberflaeche");

            Board.Show();
            yield return Face("12_zielbrett");
            Board.Close();

            BuildMenu.Show();
            for (BuildMenu.Tab = 0; BuildMenu.Tab < 7; BuildMenu.Tab++)
            {
                for (int i = 0; i < 16; i++) yield return null;
                yield return Face("13_baumenue_" + (BuildMenu.Tab + 1));
            }
            BuildMenu.Tab = 0;
            BuildMenu.Close();

            // The trader as somebody meets him early on, in German: a firm that owns three
            // things, so every page has something to sell.
            var owned = new System.Collections.Generic.List<string>(company.UnlockedUpgrades);
            company.UnlockedUpgrades.Clear();
            foreach (var id in new[] { "shelves", "power_box", "annex" }) company.UnlockedUpgrades.Add(id);

            string spoke = Settings.Language;
            Settings.Language = "de";
            GameRuntime.Instance.Speak("de");
            UI.Ui.Instance.Again();

            var trader = Object.FindFirstObjectByType<Shop>();
            trader.Interact(null);
            for (Shop.Tab = 0; Shop.Tab < 7; Shop.Tab++)
            {
                for (int i = 0; i < 16; i++) yield return null;
                yield return Face("14_katalog_" + (Shop.Tab + 1));
            }
            Shop.Tab = 0;
            trader.Close();

            company.UnlockedUpgrades.Clear();
            foreach (var id in owned) company.UnlockedUpgrades.Add(id);
            Settings.Language = spoke;
            GameRuntime.Instance.Speak(spoke);
            UI.Ui.Instance.Again();

            yield return Window<Crate>("15_lager");
            yield return Window<SalesStand>("16_stand");
            yield return Window<ShippingRamp>("17_rampe");
            yield return Window<Noticeboard>("18_auftraege");
            yield return Window<MachineThing>("19_maschine");

            // The menu last, because the title puts the workshop away again.
            var menu = UI.MenuSheet.Instance;
            if (menu != null)
            {
                menu.Show(UI.MenuSheet.Page.Options);
                yield return Face("20_einstellungen");

                menu.Show(UI.MenuSheet.Page.Keys);
                yield return Face("21_tasten");

                menu.Show(UI.MenuSheet.Page.Looks);
                yield return Face("22_aussehen");

                menu.Show(UI.MenuSheet.Page.Slots);
                yield return Face("23_staende");

                menu.Show(UI.MenuSheet.Page.Title);
                yield return Face("24_titel");
            }

            yield return null;
        }

        /// <summary>
        /// A floor far above the workshop with people and every kind of tree on it, side by
        /// side, so the pictures show whether they can be told apart.
        /// </summary>
        void Stage()
        {
            var stage = new GameObject("Buehne").transform;
            stage.position = new Vector3(0f, 200f, 0f);
            WorldBuilder.Box(stage, "Boden", new Vector3(0f, -0.1f, 0f), new Vector3(120f, 0.2f, 120f),
                             Materials.Flat("buehne", new Color(0.42f, 0.5f, 0.32f)));

            string[] loads = { "", "", "", "axe", "log", "billet", "dowel_8x40", "pallet_8x40" };
            for (int i = 0; i < loads.Length; i++)
            {
                var look = new Core.Look { HairCut = i % 4, Beard = i % 3, Hair = i, Shirt = i, Skin = i };
                if (i == 1) look.Hat = "cap_straw";
                if (i == 2) look.Hat = "cap_hard";
                if (i == 4) look.Apron = "apron_leather";

                var figure = Figure.Build(stage, "Figur " + i, look);
                figure.Root.localPosition = new Vector3((i - 3.5f) * 1.25f, 0f, 0f);

                if (loads[i] != "")
                    ItemFactory.Spawn(new ItemKey(loads[i], "spruce"), Vector3.zero).OnHeld(figure.Hold, figure);

                figure.Pose(0f, loads[i] != "", false, 0f);
            }

            int at = 0;
            foreach (var wood in Runtime.Content.Woods.Keys)
                WorldBuilder.Tree(stage, new Vector3((at++ - 3.5f) * 4.6f, 0f, 20f), 6f, wood);
        }

        /// <summary>
        /// What the hands do, the board on the wall, the stack in the yard and the slots with
        /// something under the mouse. On its own, because these are looked at more often.
        /// </summary>
        [UnityTest]
        public IEnumerator Haende()
        {
            GameFlow.Begin();
            yield return null;

            var company = Runtime.Company;
            company.Cheated = true;
            company.Pile.Add(new ItemKey("log", "oak"), 5);

            Settings.Language = "de";
            Runtime.Speak("de");
            UI.Ui.Instance.Again();
            yield return new WaitForSeconds(0.7f);

            Shoot("50_tafel_hof", new Vector3(-1.6f, 1.65f, -8.2f), new Vector3(-2.2f, 1.6f, -3.2f));
            Shoot("51_tafel_nah", new Vector3(-2.0f, 1.65f, -5.0f), new Vector3(-2.2f, 1.75f, -3.2f));
            Shoot("52_tafel_innen", new Vector3(-0.6f, 1.65f, 0.4f), new Vector3(-2.0f, 1.55f, -2.97f));
            Shoot("53_stapel", new Vector3(-0.6f, 1.7f, -5.4f), new Vector3(-4.5f, 0.6f, -4.2f));

            var player = Bootstrap.Player;
            var tree = (FellableTree)NetThings.Find(company.Forest.Spots[0].Id);
            var trunk = tree.transform.position;
            var body = player.GetComponent<CharacterController>();
            player.Controller.enabled = false;
            body.enabled = false;
            InputGate.Mode = InputGate.State.Menu;
            player.transform.position = trunk + new Vector3(0f, 0.05f, 1.5f);
            player.transform.rotation = Quaternion.LookRotation(Vector3.back);
            player.Head.localRotation = Quaternion.Euler(4f, 0f, 0f);

            foreach (var tool in new[] { "", "axe", "chainsaw" })
            {
                company.Pack.Items.Clear();
                if (tool != "") company.Pack.Items.Add(new ItemKey(tool), 1);
                player.Carry.Select(0);
                yield return new WaitForSeconds(0.6f);

                string name = "54_" + (tool == "" ? "faust" : tool);
                if (tool != "") Own(name + "_ruhe");

                player.Swing();
                yield return new WaitUntil(() => Time.time - player.SwungAt >= 0.055f);
                Own(name + "_hoch");
                yield return new WaitUntil(() => Time.time - player.SwungAt >= 0.15f);
                Own(name + "_drin");
            }

            // The same from outside, on somebody else.
            var mate = RemoteAvatar.Build(3, "Jonas", null, null);
            mate.Member = company.Crew.Seat(3, "bild", "Jonas");
            mate.Actor.Carry.Member = mate.Member;
            mate.Member.Pack.Items.AddAt(0, new ItemKey("axe"), 1);
            mate.Member.Pack.Selected = 0;
            mate.Aim(new Net.PlayerFrame { X = trunk.x + 1.1f, Z = trunk.z + 0.4f, Yaw = 250f });
            player.transform.position = trunk + new Vector3(6f, 0f, 6f);
            yield return new WaitForSeconds(0.4f);

            var eye = trunk + new Vector3(2.6f, 1.6f, 2.9f);
            var spot = trunk + new Vector3(0.7f, 1.2f, 0.3f);
            Shoot("55_mitspieler_ruhe", eye, spot, 1280, 720, 45f);
            mate.Actor.Swing();
            yield return new WaitUntil(() => Time.time - mate.Actor.SwungAt >= 0.055f);
            Shoot("55_mitspieler_hoch", eye, spot, 1280, 720, 45f);
            yield return new WaitUntil(() => Time.time - mate.Actor.SwungAt >= 0.15f);
            Shoot("55_mitspieler_drin", eye, spot, 1280, 720, 45f);
            Object.Destroy(mate.gameObject);
            InputGate.Mode = InputGate.State.Play;
            body.enabled = true;
            player.Controller.enabled = true;

            company.Pack.Items.Clear();
            company.Pack.Items.Add(new ItemKey("axe"), 1);
            company.Pack.Items.Add(new ItemKey("billet", "beech"), 2);
            company.Store.Add(new ItemKey("dowel_8x40", "oak", Core.Content.Quality.Sanded), 60);
            company.Store.Add(new ItemKey("log", "spruce"), 2);

            Crate crate = null;
            foreach (var one in Object.FindObjectsByType<Crate>(FindObjectsSortMode.None))
                if (one.Holds == Holder.Store) crate = one;

            crate.Interact(null);
            for (int i = 0; i < 4; i++) yield return null;
            UI.SlotGrid.Point(UI.Ui.Instance.Windows, 0);
            yield return Face("56_name");
            crate.Close();

            var menu = UI.MenuSheet.Instance;
            menu.Show(UI.MenuSheet.Page.Options);
            yield return Face("57_einstellungen");
            menu.Show(UI.MenuSheet.Page.Host);
            yield return Face("58_mitspieler");
            menu.Show(UI.MenuSheet.Page.Title);
            yield return Face("59_titel");
        }

        /// <summary>What the player sees, hands included.</summary>
        void Own(string name)
        {
            var eye = Camera.main.transform;
            Shoot(name, eye.position, eye.position + eye.forward, 1280, 720, Camera.main.fieldOfView);
        }

        /// <summary>
        /// Opens the window of the first thing of its kind that stands in the workshop, takes
        /// its picture and shuts it again.
        /// </summary>
        IEnumerator Window<T>(string name) where T : Object, IInteractable, ILocalWindow
        {
            var thing = Object.FindFirstObjectByType<T>();
            if (thing == null)
            {
                TestContext.Out.WriteLine("Nichts da: " + name);
                yield break;
            }

            thing.Interact(null);
            yield return Face(name);
            thing.Close();
        }

        /// <summary>
        /// A picture of the interface itself. The panel is pointed at a texture for a few
        /// frames, then read out of it.
        /// </summary>
        IEnumerator Face(string name, int width = 1600, int height = 900)
        {
            var ui = UI.Ui.Instance;
            if (ui == null)
            {
                TestContext.Out.WriteLine("Keine Oberflaeche");
                yield break;
            }

            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            ui.Aim(target);

            for (int i = 0; i < 4; i++) yield return null;

            var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
            var was = RenderTexture.active;
            RenderTexture.active = target;
            shot.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            shot.Apply();
            RenderTexture.active = was;

            ui.Aim(null);

            string path = System.IO.Path.Combine(Folder, name + ".png");
            System.IO.File.WriteAllBytes(path, shot.EncodeToPNG());
            TestContext.Out.WriteLine("Bild: " + path);

            Object.Destroy(target);
            Object.Destroy(shot);
        }
    }
}
