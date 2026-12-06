using BillionBananas.Core;
using NUnit.Framework;

namespace BillionBananas.Tests
{
    [TestFixture]
    public class NumberFormatTests
    {
        [Test] public void Grouped_Billion() => Assert.AreEqual("1.000.000.000", NumberFormat.Grouped(1_000_000_000));
        [Test] public void Grouped_Zero() => Assert.AreEqual("0", NumberFormat.Grouped(0));
        [Test] public void Grouped_Negative() => Assert.AreEqual("-1.234", NumberFormat.Grouped(-1234));
        [Test] public void Short_Small() => Assert.AreEqual("999", NumberFormat.Short(999));
        [Test] public void Short_Thousands() => Assert.AreEqual("1,5K", NumberFormat.Short(1_500));
        [Test] public void Short_Millions() => Assert.AreEqual("2M", NumberFormat.Short(2_000_000));
        [Test] public void Short_Billions() => Assert.AreEqual("1,25B", NumberFormat.Short(1_250_000_000));
        [Test] public void Money_Small() => Assert.AreEqual("12,50 MC", NumberFormat.Money(12.5));
        [Test] public void Money_Whole() => Assert.AreEqual("40 MC", NumberFormat.Money(40));
        [Test] public void Money_Thousands() => Assert.AreEqual("1,5K MC", NumberFormat.Money(1_500));
        [Test] public void Money_Negative() => Assert.AreEqual("-3 MC", NumberFormat.Money(-3));
        [Test] public void Rate_Small() => Assert.AreEqual("0,5/sn", NumberFormat.Rate(0.5));
        [Test] public void Rate_Large() => Assert.AreEqual("2K/sn", NumberFormat.Rate(2000));
    }
}
