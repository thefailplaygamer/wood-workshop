using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The trader in the yard, and with him everything that costs money. A purchase is one
    /// short line of text, whoever makes it: the host carries it out, a guest sends the same
    /// line over the wire and the host carries it out for him. So there is one place where the
    /// money is taken, and nobody can buy something on one computer that the other forbids.
    /// </summary>
    public sealed class Shop : MonoBehaviour, IInteractable, INetThing, ILocalWindow
    {
        public string NetId => "board";

        public static Shop Open { get; private set; }
        public static string Notice { get; private set; }

        /// <summary>Which page the catalogue was left on, so it opens there again.</summary>
        public static int Tab;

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

        // What an order starts with, and what follows behind it. An order without one of these
        // names an upgrade. No two of them may be the same.

        /// <summary>A machine, by kind. Delivered into the yard.</summary>
        public const string MachineMark = "m:";
        /// <summary>One section of transport, by kind.</summary>
        public const string BeltMark = "b:";
        /// <summary>A whole run: the kind, where it starts and where it ends, in centimetres.</summary>
        public const string RunMark = "r:";
        /// <summary>A delivery of logs, by wood.</summary>
        public const string WoodMark = "w:";
        /// <summary>Taking somebody on, by kind, and letting somebody go, by name in the list.</summary>
        public const string HireMark = "h:";
        public const string FireMark = "f:";
        /// <summary>A collection point in a patch of wood, and a harvester on it.</summary>
        public const string LandMark = "n:";
        public const string HarvestMark = "x:";
        /// <summary>A step on one upgrade line of one machine: the machine, then the line.</summary>
        public const string LineMark = "l:";
        /// <summary>A roof and a lamp carry the spot they go up on. Neither gets delivered.</summary>
        public const string RoofMark = "d:";
        public const string LampMark = "k:";
        /// <summary>Who stands at which machine, and which size a machine turns. Both are free.</summary>
        public const string PostMark = "p:";
        public const string SizeMark = "z:";

        public static readonly string[] Marks =
        {
            MachineMark, BeltMark, RunMark, WoodMark, HireMark, FireMark, LandMark, HarvestMark,
            LineMark, RoofMark, LampMark, PostMark, SizeMark
        };

        /// <summary>The machine the last purchase put in the factory, on the host.</summary>
        public static Core.Production.Machine Bought { get; private set; }

        /// <summary>
        /// Places an order for whoever sits here. The host gets his answer at once, a guest
        /// gets it over the wire a moment later, through <see cref="Answered"/>.
        /// </summary>
        public static bool Order(string order)
        {
            var runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Company == null) return false;

            Bought = null;
            Notice = null;

            if (NetGame.IsGuest)
            {
                NetGame.Ask(IntentKind.Buy, order);
                return true;
            }

            string said;
            bool done = Carry(runtime, runtime.Company.Crew.Me, order, out said);
            if (!string.IsNullOrEmpty(said)) Notice = Lang.Unpack(said);

            return done;
        }

        /// <summary>The host's answer to an order this guest placed.</summary>
        public static void Answered(string said)
        {
            Notice = Lang.Unpack(said);

            if (Open == null) Remark.Say(Notice);
            if (BuildMenu.Open) BuildMenu.Say(Notice);
            if (MachineThing.Open != null) MachineThing.Say(Notice);
        }

        static bool Is(string order, string mark, out string rest)
        {
            bool yes = order.StartsWith(mark, System.StringComparison.Ordinal);
            rest = yes ? order.Substring(mark.Length) : "";
            return yes;
        }

        /// <summary>
        /// Carries an order out. Runs on the host only, for whoever placed it. Said is the
        /// answer for that person, packed, and everybody else reads who spent the money.
        /// </summary>
        public static bool Carry(GameRuntime runtime, CrewMember who, string order, out string said)
        {
            said = null;
            if (runtime == null || runtime.Company == null || string.IsNullOrEmpty(order)) return false;

            var company = runtime.Company;
            var content = runtime.Content;

            string what = null;
            string did = "did.bought";
            string rest, note = null;
            bool done;

            if (Is(order, MachineMark, out rest))
            {
                Bought = company.TryBuyMachine(content.Machine(rest), Machines.Delivery.x,
                                               Machines.Delivery.y, 0f, out note);
                done = Bought != null;
                what = "@machine." + rest;
                if (done) said = Lang.Pack("shop.inyard.machine", what);
            }
            else if (Is(order, BeltMark, out rest))
            {
                done = company.TryBuyBelt(content.Belt(rest), Belts.Delivery.x, Belts.Delivery.y, 0f,
                                          Belts.TableHeight, out note) != null;
                what = "@belt." + rest;
                if (done) said = Lang.Pack("shop.inyard.belt", what);
            }
            else if (Is(order, RunMark, out rest))
            {
                int placed = Pull(company, content, rest, out note);
                done = placed > 0;
                what = "@belt." + rest.Split('|')[0];
                did = "did.built";
                said = done ? Lang.Pack("run.built", placed) : note ?? "run.nothing";
            }
            else if (Is(order, WoodMark, out rest))
            {
                done = Deliver(runtime, rest);
                what = "@wood." + rest;
                if (done) said = Lang.Pack("shop.inyard.wood", what);
            }
            else if (Is(order, HireMark, out rest))
            {
                var hand = company.Hands.Hire(content.Crew(rest), company);
                done = hand != null;
                did = "did.hired";
                what = done ? hand.Name : "";
                if (done) said = Lang.Pack("shop.hired", hand.Name);
            }
            else if (Is(order, FireMark, out rest))
            {
                var hand = company.Hands.Find(rest);
                did = "did.fired";
                what = hand != null ? hand.Name : "";
                done = company.Hands.Fire(rest, company);
                note = "hand.gone";
            }
            else if (Is(order, LandMark, out rest))
            {
                done = company.BuildLanding(rest, out note);
                what = "@shop.forest.landing";
                did = "did.built";
                if (done) said = "shop.forest.built";
            }
            else if (Is(order, HarvestMark, out rest))
            {
                done = company.BuyHarvester(rest, out note);
                what = "@shop.forest.machine";
                if (done) said = "shop.forest.harvester";
            }
            else if (Is(order, LineMark, out rest))
            {
                var parts = rest.Split('|');
                var machine = parts.Length == 2 ? NetGame.MachineOf(parts[0]) : null;
                var line = machine != null ? content.MachineLine(parts[1]) : null;

                done = line != null && company.Raise(machine, parts[1], out note);
                what = line != null ? "@line." + line.Id : "";

                if (done)
                    said = Lang.Pack("line.raised", what,
                                     Core.Production.Upgrades.StepOf(machine, line.Id));
            }
            else if (Is(order, RoofMark, out rest) || Is(order, LampMark, out rest))
            {
                bool roof = order.StartsWith(RoofMark, System.StringComparison.Ordinal);
                var parts = rest.Split('|');
                float x = 0f, z = 0f;

                done = parts.Length == 2 && BeltRun.Spot(parts[1], out x, out z);
                if (done)
                    done = roof ? company.Roof(parts[0], x, z, 0f, out note) != null
                                : company.Light(parts[0], x, z, out note) != null;

                what = (roof ? "@canopy." : "@lamp.") + parts[0];
                did = "did.built";
                if (done) said = Lang.Pack(roof ? "canopy.up" : "lamp.up", what);
            }
            else if (Is(order, PostMark, out rest))
            {
                int cut = rest.LastIndexOf(':'), machine;
                return cut > 0 && int.TryParse(rest.Substring(cut + 1), out machine) &&
                       company.Hands.Post(rest.Substring(0, cut), machine, company);
            }
            else if (Is(order, SizeMark, out rest))
            {
                int cut = rest.IndexOf(':'), machine;
                return cut > 0 && int.TryParse(rest.Substring(0, cut), out machine) &&
                       Turn(company, content, machine, rest.Substring(cut + 1));
            }
            else
            {
                var def = content.Upgrade(order);
                done = def != null && company.TryBuyUpgrade(def, who);
                what = "@upgrade." + order;

                if (done)
                {
                    said = Lang.Pack("shop.done", what);
                    runtime.Note(Lang.T("note.shop", def.Display));
                }
            }

            if (!done)
            {
                if (said == null) said = string.IsNullOrEmpty(note) ? "shop.short" : note;
                return false;
            }

            // Some purchases are not a number but a thing standing in the hall.
            WorldBuilder.Fit(runtime);
            NetGame.Announce(who, Lang.Pack(did, who != null ? who.Name : "", what));
            NetGame.Touch();
            return true;
        }

        static int Pull(CompanyState company, Core.Content.ContentDatabase content, string run,
                        out string note)
        {
            note = null;
            var parts = run.Split('|');

            float fx, fz, tx, tz;
            if (parts.Length != 3 || !BeltRun.Spot(parts[1], out fx, out fz) ||
                !BeltRun.Spot(parts[2], out tx, out tz))
                return 0;

            return company.TryBuyBeltRun(content.Belt(parts[0]), fx, fz, tx, tz, Belts.TableHeight,
                                         BeltRun.Taps(new Vector3(fx, 0f, fz)), out note);
        }

        /// <summary>
        /// Buys a machine. It is put down in the yard beside the door, and from there somebody
        /// pushes it to where it belongs.
        /// </summary>
        public static bool BuyMachine(string kindId) => Order(MachineMark + kindId);

        /// <summary>
        /// The same purchase from the build menu, where the point is that it is built and not
        /// delivered: the machine lands in the hands of whoever pressed the button, and they
        /// put it down where they want it. A guest fetches his from the yard.
        /// </summary>
        public static bool BuildMachine(string kindId)
        {
            if (!BuyMachine(kindId)) return false;
            if (Bought == null) return true;

            Machines.Awaited = Bought;

            var def = GameRuntime.Instance.Content.Machine(kindId);
            if (def != null) Notice = Lang.T("shop.inhands", def.Display);

            return true;
        }

        public static bool BuyBelt(string kindId) => Order(BeltMark + kindId);

        /// <summary>
        /// Puts a canopy up a few steps in front of whoever pressed the button. There is no
        /// delivery for a roof: it stands where you were looking, snapped onto the grid every
        /// other roof is on.
        /// </summary>
        public static bool BuyCanopy(string kindId)
        {
            var runtime = GameRuntime.Instance;
            var def = runtime != null ? runtime.Content.Canopy(kindId) : null;

            return def != null &&
                   Order(RoofMark + kindId + "|" + Ahead(Mathf.Max(def.SizeX, def.SizeZ) / 2f + 1f));
        }

        /// <summary>
        /// Puts a lamp up a step in front of whoever pressed the button, so it lights the spot
        /// they are standing at and not the one behind them.
        /// </summary>
        public static bool BuyLamp(string kindId) => Order(LampMark + kindId + "|" + Ahead(1.2f));

        static string Ahead(float steps)
        {
            var player = Bootstrap.Player;
            var at = player != null ? player.transform.position : Vector3.zero;
            var head = player != null ? player.transform.forward : Vector3.forward;

            head.y = 0f;
            if (head.sqrMagnitude < 0.01f) head = Vector3.forward;

            return BeltRun.Spot(at + head.normalized * steps);
        }

        public static bool BuildLanding(string standId) => Order(LandMark + standId);

        public static bool BuyHarvester(string standId) => Order(HarvestMark + standId);

        /// <summary>
        /// Takes somebody on. They stand around until they are put at a machine, and the wage
        /// runs from the hour they start, not from the hour they are useful.
        /// </summary>
        public static bool Hire(string kindId) => Order(HireMark + kindId);

        /// <summary>Lets somebody go, on the spot.</summary>
        public static bool Fire(string id) => Order(FireMark + id);

        /// <summary>
        /// Puts somebody at a machine, or takes them off it with a post below zero. The index
        /// is the machine's place in the list, which is what the host and the guest agree on.
        /// </summary>
        public static bool PostHand(string id, int machine) => Order(PostMark + id + ":" + machine);

        /// <summary>Changes a machine over to another dowel size.</summary>
        public static bool SetSize(int machine, string sizeId) => Order(SizeMark + machine + ":" + sizeId);

        public static bool Buy(string upgradeId) => Order(upgradeId);

        /// <summary>
        /// Orders five logs into the yard. The expensive way to get wood, and that is the
        /// point: it buys time on a day when nobody wants to walk.
        /// </summary>
        public static bool BuyWood(string woodId) => Order(WoodMark + woodId);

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

        /// <summary>Takes the money and puts the logs down in the lane south of the yard.</summary>
        static bool Deliver(GameRuntime runtime, string woodId)
        {
            var wood = runtime.Content.Wood(woodId);
            if (wood == null || !runtime.Company.UnlockedWoods.Contains(woodId)) return false;

            var price = Core.Economy.Pricing.Delivery(woodId, runtime.Content);
            if (!runtime.Company.Wallet.TrySpend(price)) return false;

            for (int i = 0; i < Core.Economy.Pricing.LogsPerDelivery(runtime.Content); i++)
                Grounds.Drop(new ItemKey("log", woodId), 1,
                             Grounds.Below(new Vector3(-2.2f + i * 1.1f, 0.4f, -8.6f)),
                             Vector3.zero, Random.insideUnitSphere * 0.8f);

            return true;
        }
    }
}
