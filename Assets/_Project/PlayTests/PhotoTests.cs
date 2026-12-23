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

            company.Store.Add(new ItemKey("log", "spruce"), 12);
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

            yield return Face("11_oberflaeche");

            Board.Show();
            yield return Face("12_zielbrett");
            Board.Close();

            BuildMenu.Show();
            yield return Face("13_baumenue");
            BuildMenu.Close();

            yield return Window<Shop>("14_katalog");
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
