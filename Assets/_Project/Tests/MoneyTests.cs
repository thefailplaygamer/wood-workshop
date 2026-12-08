using NUnit.Framework;
using WoodWorkshop.Core.Economy;

namespace WoodWorkshop.Tests
{
    public class MoneyTests
    {
        [Test]
        public void FormatsGermanWithThousands()
        {
            Assert.AreEqual("12.345,67 Euro", new Money(1234567).ToString());
            Assert.AreEqual("0,00 Euro", Money.Zero.ToString());
            Assert.AreEqual("7,05 Euro", new Money(705).ToString());
            Assert.AreEqual("-3,50 Euro", new Money(-350).ToString());
        }

        [Test]
        public void AddsWithoutDrift()
        {
            var sum = Money.Zero;
            for (int i = 0; i < 10000; i++) sum += Money.FromEuro(0.07);
            Assert.AreEqual(70000, sum.Cents);
        }

        [Test]
        public void WalletRefusesWhatItCannotPay()
        {
            var wallet = new Wallet(Money.FromEuro(10));
            Assert.IsFalse(wallet.TrySpend(Money.FromEuro(10.01)));
            Assert.IsTrue(wallet.TrySpend(Money.FromEuro(10)));
            Assert.AreEqual(0, wallet.Balance.Cents);
            Assert.AreEqual(1000, wallet.TotalSpent.Cents);
        }
    }
}
