namespace JSZW1000A.Tests
{
    [TestClass]
    public class IoProcessStepMapTests
    {
        [TestMethod]
        public void Entries_UseUniqueIndexesWithinHmiArray()
        {
            int[] indexes = IoProcessStepMap.Entries.Select(entry => entry.HmiIndex).ToArray();

            Assert.AreEqual(indexes.Length, indexes.Distinct().Count());
            Assert.IsTrue(indexes.All(index => index >= 0 && index < 300));
        }

        [TestMethod]
        public void Entries_ContainAllMirroredProcessSteps()
        {
            int[] mirroredIndexes = IoProcessStepMap.Entries
                .Where(entry => entry.HmiIndex >= 200)
                .Select(entry => entry.HmiIndex)
                .ToArray();

            CollectionAssert.AreEqual(Enumerable.Range(200, 22).ToArray(), mirroredIndexes);
        }

        [TestMethod]
        public void Jszw1000BEntries_ExcludeJszw400OnlyDiagnostics()
        {
            int[] indexes = IoProcessStepMap.GetEntries(IoMachineVariant.Jszw1000B)
                .Where(entry => entry.HmiIndex >= 200)
                .Select(entry => entry.HmiIndex)
                .ToArray();

            CollectionAssert.AreEqual(Enumerable.Range(200, 15).Append(241).ToArray(), indexes);
        }
    }
}
