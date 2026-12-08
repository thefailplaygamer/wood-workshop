using System;
using System.Globalization;
using System.Text;

namespace WoodWorkshop.Core.Economy
{
    /// <summary>
    /// Money in cents. Never floating point, because a factory adds up millions of small amounts
    /// and float drift would show up in the books after an hour.
    /// </summary>
    public readonly struct Money : IEquatable<Money>, IComparable<Money>
    {
        public readonly long Cents;

        public Money(long cents) { Cents = cents; }

        public static Money Zero => new Money(0);
        public static Money FromEuro(double euro) => new Money((long)Math.Round(euro * 100.0));
        public static Money FromEuro(long euro) => new Money(euro * 100);

        public double Euro => Cents / 100.0;

        public static Money operator +(Money a, Money b) => new Money(a.Cents + b.Cents);
        public static Money operator -(Money a, Money b) => new Money(a.Cents - b.Cents);
        public static Money operator *(Money a, int factor) => new Money(a.Cents * factor);
        public static Money operator *(Money a, double factor) => new Money((long)Math.Round(a.Cents * factor));
        public static bool operator >(Money a, Money b) => a.Cents > b.Cents;
        public static bool operator <(Money a, Money b) => a.Cents < b.Cents;
        public static bool operator >=(Money a, Money b) => a.Cents >= b.Cents;
        public static bool operator <=(Money a, Money b) => a.Cents <= b.Cents;
        public static bool operator ==(Money a, Money b) => a.Cents == b.Cents;
        public static bool operator !=(Money a, Money b) => a.Cents != b.Cents;

        public bool Equals(Money other) => Cents == other.Cents;
        public override bool Equals(object obj) => obj is Money m && Equals(m);
        public override int GetHashCode() => Cents.GetHashCode();
        public int CompareTo(Money other) => Cents.CompareTo(other.Cents);

        /// <summary>German formatting, built by hand so no culture setting can change the books.</summary>
        public override string ToString()
        {
            long abs = Math.Abs(Cents);
            string digits = (abs / 100).ToString(CultureInfo.InvariantCulture);
            var sb = new StringBuilder();
            if (Cents < 0) sb.Append('-');
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) sb.Append('.');
                sb.Append(digits[i]);
            }
            sb.Append(',');
            sb.Append((abs % 100).ToString("00", CultureInfo.InvariantCulture));
            sb.Append(" Euro");
            return sb.ToString();
        }
    }
}
