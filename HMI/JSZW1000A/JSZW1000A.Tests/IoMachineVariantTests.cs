namespace JSZW1000A.Tests
{
    [TestClass]
    public class IoMachineVariantTests
    {
        [TestMethod]
        public void FromConfiguredMachine_400_SelectsJszw400()
        {
            Assert.AreEqual(
                IoMachineVariant.Jszw400,
                IoMachineVariantResolver.FromConfiguredMachine(400));
        }

        [TestMethod]
        public void FromConfiguredMachine_1000_SelectsJszw1000B()
        {
            Assert.AreEqual(
                IoMachineVariant.Jszw1000B,
                IoMachineVariantResolver.FromConfiguredMachine(1000));
        }
    }
}
