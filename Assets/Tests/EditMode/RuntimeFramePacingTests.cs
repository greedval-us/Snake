using NUnit.Framework;

namespace SnakeWords.Tests
{
    public sealed class RuntimeFramePacingTests
    {
        [TestCase(59.94d, 60)]
        [TestCase(60d, 60)]
        [TestCase(75.003d, 76)]
        [TestCase(90d, 90)]
        [TestCase(90.003d, 91)]
        [TestCase(119.88d, 120)]
        [TestCase(144d, 72)]
        [TestCase(144.1d, 73)]
        [TestCase(165d, 83)]
        [TestCase(240d, 120)]
        public void MobileBudgetFollowsRefreshDivisors(double refresh, int expected)
        {
            Assert.That(RuntimeFramePacing.MobileTarget(refresh), Is.EqualTo(expected));
        }

        [TestCase(0d)]
        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void MissingRefreshRateUsesSixty(double refresh)
        {
            Assert.That(RuntimeFramePacing.MobileTarget(refresh), Is.EqualTo(60));
        }
    }
}
