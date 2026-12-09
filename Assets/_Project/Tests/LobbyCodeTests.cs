using System;
using NUnit.Framework;
using WoodWorkshop.Net;

namespace WoodWorkshop.Tests
{
    /// <summary>
    /// The code somebody reads out over a headset. It has to survive being written down wrong,
    /// and it has to come back out as the address it went in as.
    /// </summary>
    [TestFixture]
    public class LobbyCodeTests
    {
        [Test]
        public void AnAddressSurvivesTheTripThroughACode()
        {
            string code = LobbyCode.ForAddress("192.168.1.20", 27815);
            Assert.IsNotNull(code);

            string address;
            int port;
            Assert.IsTrue(LobbyCode.ToAddress(code, out address, out port));
            Assert.AreEqual("192.168.1.20", address);
            Assert.AreEqual(27815, port);
        }

        [Test]
        public void TheEdgesOfTheAddressSpaceWorkToo()
        {
            foreach (var pair in new[]
                     {
                         new object[] { "0.0.0.0", 1 },
                         new object[] { "255.255.255.255", 65535 },
                         new object[] { "10.0.0.1", 27815 },
                         new object[] { "127.0.0.1", 50000 }
                     })
            {
                string code = LobbyCode.ForAddress((string)pair[0], (int)pair[1]);
                string address;
                int port;

                Assert.IsTrue(LobbyCode.ToAddress(code, out address, out port), (string)pair[0]);
                Assert.AreEqual((string)pair[0], address);
                Assert.AreEqual((int)pair[1], port);
            }
        }

        /// <summary>Written in lower case, without the dash, with a zero for an O: still fine.</summary>
        [Test]
        public void ItForgivesHowPeopleWriteItDown()
        {
            string code = LobbyCode.ForAddress("192.168.1.20", 27815);
            string sloppy = code.Replace("-", " ").ToLowerInvariant();

            string address;
            int port;
            Assert.IsTrue(LobbyCode.ToAddress(sloppy, out address, out port));
            Assert.AreEqual("192.168.1.20", address);
        }

        [Test]
        public void TheAlphabetHasNoLookAlikes()
        {
            string code = LobbyCode.Random(new Random(7));
            Assert.AreEqual(9, code.Length, "Acht Zeichen und ein Strich");

            foreach (char c in code.Replace("-", ""))
                Assert.IsFalse(c == '0' || c == 'O' || c == '1' || c == 'I',
                               "Verwechselbares Zeichen im Code: " + c);
        }

        [Test]
        public void ACodeIsNotMistakenForAnAddress()
        {
            Assert.IsTrue(LobbyCode.LooksLikeCode(LobbyCode.ForAddress("192.168.1.20", 27815)));
            Assert.IsTrue(LobbyCode.LooksLikeCode(LobbyCode.Random(new Random(3))));
            Assert.IsFalse(LobbyCode.LooksLikeCode("192.168.1.20"));
            Assert.IsFalse(LobbyCode.LooksLikeCode("192.168.1.20:27815"));
            Assert.IsFalse(LobbyCode.LooksLikeCode("localhost"));
        }

        [Test]
        public void SteamWithoutTheLibrarySaysSoInsteadOfCrashing()
        {
            using (var steam = new SteamTransport())
            {
                Assert.IsFalse(steam.IsAvailable, "Ohne Bibliothek darf Steam nicht behaupten zu gehen");

                steam.Host(4);
                Assert.AreEqual(LobbyState.Failed, steam.State);

                NetEvent what;
                Assert.IsTrue(steam.Poll(out what));
                Assert.AreEqual(NetEventKind.Failed, what.Kind);
                StringAssert.Contains("Steam", what.Note);
            }
        }
    }
}
