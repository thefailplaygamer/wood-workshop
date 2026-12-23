using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The catalogue on the wall. Buying happens in the panel, this only holds the state of
    /// being open and keeps the purchase in one place.
    /// </summary>
    public sealed class Shop : MonoBehaviour, IInteractable, INetThing, ILocalWindow
    {
        public string NetId => "board";

        public static Shop Open { get; private set; }
        public static string Notice { get; private set; }

        public string Prompt(PlayerActor actor) => Open == this ? null : Lang.T("prompt.trader");

        public bool CanInteract(PlayerActor actor) => Open == null;

        public void Interact(PlayerActor actor)
        {
            // The board is a window, and a window belongs to the person who pressed the key.
            if (actor != null && !actor.IsLocal) return;

            Open = this;
            Notice = null;
            InputGate.Mode = InputGate.State.Menu;
        }

        public void Close()
        {
            Open = null;
            Notice = null;
            InputGate.Mode = InputGate.State.Play;
        }

        /// <summary>
        /// Marks a machine on the wire. The buy wish carries one name, and a machine is not an
        /// upgrade, so it says so.
        /// </summary>
        public const string MachineMark = "m:";

        /// <summary>
        /// Buys a machine. It is put down in the yard beside the door, and from there somebody
        /// pushes it to where it belongs. Delivered and not conjured onto the spot, because the
        /// workshop has no building mode.
        /// </summary>
        public static bool BuyMachine(string kindId)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            var def = runtime.Content.Machine(kindId);
            if (def == null) return false;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, MachineMark + kindId);
                Notice = null;
                return true;
            }

            string note;
            var machine = runtime.Company.TryBuyMachine(def, Machines.Delivery.x, Machines.Delivery.y,
                                                        0f, out note);

            if (machine == null)
            {
                Notice = note ?? Lang.T("shop.short");
                return false;
            }

            Bought = machine;
            Notice = Lang.T("shop.inyard.machine", def.Display);
            return true;
        }

        /// <summary>The machine the last purchase put in the factory, on the host.</summary>
        public static Core.Production.Machine Bought { get; private set; }

        /// <summary>
        /// The same purchase from the build menu, where the point is that it is built and not
        /// delivered: the machine lands in the hands of whoever pressed the button, and they
        /// put it down where they want it.
        /// </summary>
        public static bool BuildMachine(string kindId)
        {
            Bought = null;
            if (!BuyMachine(kindId)) return false;

            var runtime = GameRuntime.Instance;
            if (runtime == null || NetGame.IsGuest || Bought == null) return true;

            Machines.Awaited = Bought;

            var def = runtime.Content.Machine(kindId);
            if (def != null) Notice = Lang.T("shop.inhands", def.Display);

            return true;
        }

        /// <summary>Marks a section of transport on the wire.</summary>
        public const string BeltMark = "b:";

        /// <summary>
        /// A whole run of sections, pulled in the world: the kind, then where it starts and
        /// where it ends, in centimetres.
        /// </summary>
        public const string RunMark = "r:";

        /// <summary>Marks a delivery of wood on the wire.</summary>
        public const string WoodMark = "w:";

        /// <summary>Marks taking somebody on, and letting somebody go, on the wire.</summary>
        public const string HireMark = "h:";
        public const string FireMark = "f:";

        /// <summary>Marks building a collection point in a patch of wood.</summary>
        public const string LandMark = "n:";

        /// <summary>Marks putting a harvester on one.</summary>
        public const string HarvestMark = "x:";

        /// <summary>
        /// A step on one upgrade line of one machine. The mark carries the machine and the
        /// line, because this is the one purchase that belongs to a single thing.
        /// </summary>
        public const string LineMark = "l:";

        /// <summary>A roof carries the spot it goes up on, because it does not get delivered.</summary>
        public const string RoofMark = "d:";

        /// <summary>A lamp carries its spot the same way, for the same reason.</summary>
        public const string LampMark = "f:";

        /// <summary>
        /// Puts a canopy up a few steps in front of whoever pressed the button. There is no
        /// delivery for a roof: it stands where you were looking, snapped onto the grid every
        /// other roof is on.
        /// </summary>
        public static bool BuyCanopy(string kindId)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            var def = runtime.Content.Canopy(kindId);
            if (def == null) return false;

            var player = Bootstrap.Player;
            var at = player != null ? player.transform.position : Vector3.zero;
            var head = player != null ? player.transform.forward : Vector3.forward;

            head.y = 0f;
            if (head.sqrMagnitude < 0.01f) head = Vector3.forward;
            head.Normalize();

            var spot = at + head * (Mathf.Max(def.SizeX, def.SizeZ) / 2f + 1f);

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, RoofMark + kindId + "|" +
                            Mathf.RoundToInt(spot.x * 100f) + "," + Mathf.RoundToInt(spot.z * 100f));
                Notice = null;
                return true;
            }

            string note;
            var canopy = runtime.Company.Roof(kindId, spot.x, spot.z, 0f, out note);

            if (canopy == null)
            {
                Notice = note != null ? Lang.T(note) : Lang.T("shop.short");
                return false;
            }

            WorldBuilder.Fit(runtime);
            Notice = Lang.T("canopy.up", def.Display);
            return true;
        }

        /// <summary>
        /// Puts a lamp up a step in front of whoever pressed the button, so it lights the spot
        /// they are standing at and not the one behind them.
        /// </summary>
        public static bool BuyLamp(string kindId)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            var def = runtime.Content.Lamp(kindId);
            if (def == null) return false;

            var player = Bootstrap.Player;
            var at = player != null ? player.transform.position : Vector3.zero;
            var head = player != null ? player.transform.forward : Vector3.forward;

            head.y = 0f;
            if (head.sqrMagnitude < 0.01f) head = Vector3.forward;
            head.Normalize();

            var spot = at + head * 1.2f;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, LampMark + kindId + "|" +
                            Mathf.RoundToInt(spot.x * 100f) + "," + Mathf.RoundToInt(spot.z * 100f));
                Notice = null;
                return true;
            }

            string note;
            var lamp = runtime.Company.Light(kindId, spot.x, spot.z, out note);

            if (lamp == null)
            {
                Notice = note != null ? Lang.T(note) : Lang.T("shop.short");
                return false;
            }

            WorldBuilder.Fit(runtime);
            Notice = Lang.T("lamp.up", def.Display);
            return true;
        }

        /// <summary>Builds a collection point out in the wood, if the right is there.</summary>
        public static bool BuildLanding(string standId)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, LandMark + standId);
                Notice = null;
                return true;
            }

            string note;
            bool built = runtime.Company.BuildLanding(standId, out note);

            Notice = built ? Lang.T("shop.forest.built") : Lang.T(note);
            if (built) WorldBuilder.Fit(runtime);

            return built;
        }

        /// <summary>Puts a harvester on a collection point.</summary>
        public static bool BuyHarvester(string standId)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, HarvestMark + standId);
                Notice = null;
                return true;
            }

            string note;
            bool bought = runtime.Company.BuyHarvester(standId, out note);

            Notice = bought ? Lang.T("shop.forest.harvester") : Lang.T(note);
            if (bought) WorldBuilder.Fit(runtime);

            return bought;
        }

        /// <summary>
        /// Takes somebody on. They stand around until they are put at a machine, and the wage
        /// runs from the hour they start, not from the hour they are useful.
        /// </summary>
        public static bool Hire(string kindId)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            var def = runtime.Content.Crew(kindId);
            if (def == null) return false;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, HireMark + kindId);
                Notice = null;
                return true;
            }

            var hand = runtime.Company.Hands.Hire(def, runtime.Company);
            if (hand == null)
            {
                Notice = Lang.T("shop.short");
                return false;
            }

            Notice = Lang.T("shop.hired", hand.Name);
            return true;
        }

        /// <summary>Lets somebody go, on the spot.</summary>
        public static bool Fire(string id)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, FireMark + id);
                return true;
            }

            return runtime.Company.Hands.Fire(id, runtime.Company);
        }

        /// <summary>
        /// Puts somebody at a machine, or takes them off it with a post below zero. The index
        /// is the machine's place in the list, which is what the host and the guest agree on.
        /// </summary>
        public static bool PostHand(string id, int machine)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, PostMark + id + ":" + machine);
                return true;
            }

            return runtime.Company.Hands.Post(id, machine, runtime.Company);
        }

        /// <summary>Marks a post on the wire.</summary>
        public const string PostMark = "p:";

        /// <summary>Marks a changeover on the wire.</summary>
        public const string SizeMark = "z:";

        /// <summary>
        /// Changes a machine over to another dowel size. A guest asks, the host writes, which
        /// is the path every other button on a machine takes.
        /// </summary>
        public static bool SetSize(int machine, string sizeId)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, SizeMark + machine + ":" + sizeId);
                return true;
            }

            return Turn(runtime.Company, runtime.Content, machine, sizeId);
        }

        /// <summary>
        /// Writes the size onto the machine. Refuses a size this machine cannot turn, because
        /// a hand lathe does not do twenty millimetres however often the button is pressed.
        /// </summary>
        public static bool Turn(CompanyState company, Core.Content.ContentDatabase content, int index, string sizeId)
        {
            if (company == null || content == null) return false;
            if (index < 0 || index >= company.Factory.Count) return false;

            var machine = company.Factory.At(index);
            if (machine == null) return false;

            if (!Core.Production.Factory.Allows(content, content.Machine(machine.KindId), sizeId))
                return false;

            machine.SizeId = sizeId;
            return true;
        }

        /// <summary>
        /// Orders five logs into the yard. The expensive way to get wood, and that is the
        /// point: it buys time on a day when nobody wants to walk.
        /// </summary>
        public static bool BuyWood(string woodId)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            var wood = runtime.Content.Wood(woodId);
            if (wood == null) return false;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, WoodMark + woodId);
                Notice = null;
                return true;
            }

            if (!Deliver(runtime, woodId))
            {
                Notice = Lang.T("shop.short");
                return false;
            }

            Notice = Lang.T("shop.inyard.wood", wood.Display);
            return true;
        }

        /// <summary>
        /// Takes the money and puts the logs down in the lane south of the yard. Used by the
        /// host, whether the order came from here or over the wire.
        /// </summary>
        public static bool Deliver(GameRuntime runtime, string woodId)
        {
            if (runtime == null || runtime.Company == null) return false;

            var wood = runtime.Content.Wood(woodId);
            if (wood == null || !runtime.Company.UnlockedWoods.Contains(woodId)) return false;

            var price = Core.Economy.Pricing.Delivery(woodId, runtime.Content);
            if (!runtime.Company.Wallet.TrySpend(price)) return false;

            for (int i = 0; i < Core.Economy.Pricing.LogsPerDelivery(runtime.Content); i++)
            {
                var at = new Vector3(-2.2f + i * 1.1f, 0.4f, -8.6f);
                ItemFactory.SpawnOnGround(new ItemKey("log", woodId), at, Bootstrap.WorldRoot);
            }

            return true;
        }

        /// <summary>
        /// Buys one section of transport. Delivered into the yard like a machine, carried into
        /// place by hand, because transport is pulled and not painted.
        /// </summary>
        public static bool BuyBelt(string kindId)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            var def = runtime.Content.Belt(kindId);
            if (def == null) return false;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, BeltMark + kindId);
                Notice = null;
                return true;
            }

            string note;
            var belt = runtime.Company.TryBuyBelt(def, Belts.Delivery.x, Belts.Delivery.y, 0f,
                                                  Belts.TableHeight, out note);

            if (belt == null)
            {
                Notice = note ?? Lang.T("shop.short");
                return false;
            }

            Notice = Lang.T("shop.inyard.belt", def.Display);
            return true;
        }

        public static bool Buy(string upgradeId)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null) return false;

            var def = runtime.Content.Upgrade(upgradeId);
            if (def == null) return false;

            // A guest asks and the answer comes with the next picture of the workshop.
            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, upgradeId);
                Notice = null;
                return true;
            }

            if (!runtime.Company.TryBuyUpgrade(def))
            {
                Notice = Lang.T("shop.short");
                return false;
            }

            string what = def.Display;
            Notice = Lang.T("shop.done", what);
            runtime.Note(Lang.T("note.shop", what));

            // Some purchases are not a number but a thing standing in the hall.
            WorldBuilder.Fit(runtime);
            return true;
        }
    }
}
