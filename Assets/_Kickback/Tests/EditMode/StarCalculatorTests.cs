using Kickback.Save;
using NUnit.Framework;

namespace Kickback.Tests.EditMode
{
    public class StarCalculatorTests
    {
        [Test]
        public void ExactGoldAndSilverBoundaries()
        {
            const float gold = 10.0f;
            const float silver = 16.0f;

            Assert.AreEqual(3, StarCalculator.CalculateStars(9.99f, gold, silver));
            Assert.AreEqual(3, StarCalculator.CalculateStars(10.0f, gold, silver));
            Assert.AreEqual(2, StarCalculator.CalculateStars(10.01f, gold, silver));
            Assert.AreEqual(2, StarCalculator.CalculateStars(16.0f, gold, silver));
            Assert.AreEqual(1, StarCalculator.CalculateStars(16.01f, gold, silver));
        }

        [Test]
        public void AssistDoesNotLockStars()
        {
            // Rule takes only clearTime, goldTime, silverTime regardless of assist state
            int stars = StarCalculator.CalculateStars(8.5f, 10.0f, 16.0f);
            Assert.AreEqual(3, stars);
        }
    }
}
