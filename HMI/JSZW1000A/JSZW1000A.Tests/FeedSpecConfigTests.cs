namespace JSZW1000A.Tests
{
    [TestClass]
    public class FeedSpecConfigTests
    {
        [TestMethod]
        [DataRow(0.0)]
        [DataRow(1250.0)]
        public void IsWidthWithinRange_AcceptsConfiguredBoundaries(double width)
        {
            Assert.IsTrue(FeedSpecConfig.IsWidthWithinRange(width));
        }

        [TestMethod]
        [DataRow(-0.01)]
        [DataRow(1250.01)]
        public void IsWidthWithinRange_RejectsValuesOutsideConfiguredBoundaries(double width)
        {
            Assert.IsFalse(FeedSpecConfig.IsWidthWithinRange(width));
        }
    }
}
