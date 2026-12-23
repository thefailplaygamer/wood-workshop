using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Game;
using WoodWorkshop.Net;

namespace WoodWorkshop.PlayTests
{
    /// <summary>
    /// The running game as a guest. The host here is a company on its own behind a real socket,
    /// so everything that arrives came over the wire.
    /// </summary>
    public sealed class GuestTests
    {
        /// <summary>A host without a world around it. Keeps books and writes down what is asked.</summary>
        sealed class Office : IHostWorld
        {
            public CompanyState Company;
            public readonly List<NetIntent> Asked = new List<NetIntent>();
            public string Key;
            public int Gone;

            public string ContentHash => GameRuntime.Instance.Content.Fingerprint;
            public string CompanyName => Company.CompanyName;

            public void Accept(int player, string key, string name, string look)
            {
                Key = key;
                Company.Crew.Seat(player, "key:" + key, name);
            }

            public void Forget(int player) { Company.Crew.Clear(player); Gone++; }
            public void Apply(int player, NetIntent intent) => Asked.Add(intent);
            public void Place(int player, PlayerFrame frame) { }

            public void CollectFrames(List<PlayerFrame> into) =>
                into.Add(new PlayerFrame { Id = 0, X = 1f, Z = 1f });

            public bool WorldChanged => true;

            public void WriteWorld(NetWriter writer)
            {
                writer.Byte(1);
                WorldState.Write(Company, writer);
            }

            // Nobody holds anything, no bench is busy, no lathe turns, no tree is chopped, no noise.
            public void WriteLive(NetWriter writer)
            {
                for (int i = 0; i < 5; i++) writer.Byte(0);
            }
        }

        GameRuntime Runtime => GameRuntime.Instance;
        NetGame Net => NetGame.Instance;

        Office _office;
        NetHost _host;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            yield return null;
            yield return null;
            GameFlow.Begin();
            Net.Close();

            _office = new Office { Company = new CompanyState(Runtime.Content, Money.FromEuro(77.0)) };
            _office.Company.CompanyName = "Fremde Werkstatt";
            _office.Company.WorldSeed = 4242;
            _host = new NetHost();
            _host.Start(new TcpTransport(), _office);
        }

        [UnityTearDown]
        public IEnumerator Pack()
        {
            if (Net != null) Net.Close();
            if (_host != null) _host.Stop();
            GameFlow.Begin();
            yield return null;
        }

        IEnumerator Wait(System.Func<bool> until, string what)
        {
            float end = Time.realtimeSinceStartup + 15f;
            while (!until())
            {
                _host.Update(Time.unscaledDeltaTime);
                if (Time.realtimeSinceStartup > end) Assert.Fail(what + ": " + Net.Status());
                yield return null;
            }
        }

        IEnumerator Join()
        {
            Net.JoinAt("127.0.0.1", "Jonas");
            yield return Wait(() => NetGame.IsGuest && Runtime.Company.WorldSeed == 4242, "Nicht angekommen");
            for (int i = 0; i < 20; i++) { _host.Update(0.1); yield return null; }
        }

        [UnityTest]
        public IEnumerator DieEigeneWerkstattBleibtWieSieWar()
        {
            var own = Runtime.Company;
            string name = own.CompanyName;
            own.Wallet.Earn(Money.FromEuro(12.5));
            long money = own.Wallet.Balance.Cents;
            own.Pack.Items.AddAt(2, new ItemKey("log", "spruce"), 1);
            int seed = own.WorldSeed;

            yield return Join();

            Assert.AreNotSame(own, Runtime.Company, "Der Host schreibt in die eigene Werkstatt");
            Assert.IsFalse(Runtime.Owned, "Die fremde Werkstatt wuerde gespeichert");
            Assert.AreEqual(7700, Runtime.Company.Wallet.Balance.Cents, "Das ist nicht die Kasse des Hosts");
            Assert.AreEqual(money, own.Wallet.Balance.Cents);
            Assert.AreSame(Runtime.Company.Crew.Me, Bootstrap.Player.Carry.Member,
                           "Der Gast hat die Haende des Hosts");
            Assert.AreEqual(0, Bootstrap.Player.Carry.Pack.Items.TotalItems, "Sein Rucksack kam mit");
            Assert.IsNotEmpty(_office.Key, "Der Host weiss nicht, wer das ist");

            Net.Close();
            yield return null;

            Assert.AreSame(own, Runtime.Company, "Zurueck, aber nicht zu Hause");
            Assert.AreEqual(name, Runtime.Company.CompanyName);
            Assert.AreEqual(money, Runtime.Company.Wallet.Balance.Cents);
            Assert.AreEqual(seed, Runtime.Company.WorldSeed);
            Assert.AreSame(own.Crew.Me, Bootstrap.Player.Carry.Member);
            Assert.AreEqual(1, own.Pack.Items.Slot(2).Count, "Der eigene Stamm ist weg");
            own.Pack.Items.Clear();
            yield return Wait(() => _office.Gone == 1, "Der Host merkt den Abschied nicht");
        }

        [UnityTest]
        public IEnumerator WennDerHostGehtStehtManVorDemTitel()
        {
            var own = Runtime.Company;
            yield return Join();

            _host.Stop();
            float end = Time.realtimeSinceStartup + 10f;
            while (NetGame.Away && Time.realtimeSinceStartup < end) yield return null;
            yield return null;

            Assert.IsFalse(NetGame.Away, "Der Gast steht noch in der leeren Werkstatt");
            Assert.AreSame(own, Runtime.Company);
            Assert.IsFalse(GameFlow.Started, "Der Titel steht nicht davor");
            Assert.AreEqual(Lang.T("net.closed"), Net.Farewell, "Niemand sagt warum");
        }

        [UnityTest]
        public IEnumerator BodenUndBaeumeKommenVomHost()
        {
            yield return Join();

            var log = _office.Company.Ground.Put(new ItemKey("log", "spruce"), 1, 1.5f, 0.2f, -6f);
            var spot = Runtime.Company.Forest.Spots[3];
            _office.Company.Trees.Fell(spot.Id, _office.Company.Clock.Tick, 100000);

            CarryableItem body = null;
            yield return Wait(() =>
            {
                body = NetThings.Find(Grounds.Mark + log.Id) as CarryableItem;
                return body != null;
            }, "Der Stamm liegt nicht beim Gast");

            Assert.Less((body.transform.position - new Vector3(1.5f, 0.2f, -6f)).magnitude, 0.5f);
            yield return Wait(() => !(NetThings.Find(spot.Id) is FellableTree), "Der Baum steht noch");

            _office.Company.Ground.Remove(log.Id);
            yield return Wait(() => NetThings.Find(Grounds.Mark + log.Id) == null, "Der Stamm bleibt liegen");
        }

        /// <summary>The slot in the hand is the guest's own, whatever an old picture says.</summary>
        [UnityTest]
        public IEnumerator DieHandBleibtWoSieIst()
        {
            yield return Join();

            Bootstrap.Player.Carry.Select(5);
            for (int i = 0; i < 20; i++)
            {
                _host.Update(0.1);
                yield return null;
                Assert.AreEqual(5, Runtime.Company.Pack.Selected, "Das Bild vom Host zieht die Hand weg");
            }

            yield return Wait(() => _office.Asked.Exists(a => a.Kind == IntentKind.Select && a.A == 5),
                              "Der Host weiss nichts davon");
        }

        [UnityTest]
        public IEnumerator EineTuerDieNiemandOeffnetSagtEs()
        {
            _host.Stop();
            var own = Runtime.Company;
            Net.JoinAt("127.0.0.1:1", "Jonas");

            float end = Time.realtimeSinceStartup + 20f;
            while (NetGame.Knocking && Time.realtimeSinceStartup < end) yield return null;
            yield return null;

            Assert.IsNotNull(Net.Trouble, "Der Gast erfaehrt nichts");
            Assert.AreSame(own, Runtime.Company);
        }
    }
}
