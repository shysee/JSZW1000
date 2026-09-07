namespace JSZW1000A.Tests
{
    [TestClass]
    public class RuntimeDiagnosticProtocolTests
    {
        [TestMethod]
        public void TryRead_RejectsMissingOrInactiveProtocol()
        {
            short[] values = new short[300];

            Assert.IsFalse(RuntimeDiagnosticProtocol.TryRead(values, out _));

            values[RuntimeDiagnosticProtocol.ProtocolVersionIndex] = RuntimeDiagnosticProtocol.ProtocolVersion;
            values[RuntimeDiagnosticProtocol.PlcStepIndex] = 121;
            Assert.IsFalse(RuntimeDiagnosticProtocol.TryRead(values, out _));
        }

        [TestMethod]
        public void TryRead_PreservesUnsignedPlcWords()
        {
            short[] values = BuildActiveSnapshot();
            values[RuntimeDiagnosticProtocol.MissingMask1Index] = unchecked((short)0x4001);

            Assert.IsTrue(RuntimeDiagnosticProtocol.TryRead(values, out RuntimeDiagnosticSnapshot snapshot));
            Assert.AreEqual(0x4001, snapshot.MissingMask1);
            Assert.AreEqual(121, snapshot.PlcStep);
            Assert.AreEqual(3, snapshot.JobNumber);
        }

        [TestMethod]
        public void MissingConditions_ReportsEveryActiveCondition()
        {
            short[] values = BuildActiveSnapshot();
            values[RuntimeDiagnosticProtocol.MissingMask1Index] = 0x0003;
            values[RuntimeDiagnosticProtocol.MissingMask2Index] = 0x0008;

            Assert.IsTrue(RuntimeDiagnosticProtocol.TryRead(values, out RuntimeDiagnosticSnapshot snapshot));
            List<string> conditions = RuntimeDiagnosticProtocol.GetMissingConditionNames(snapshot);

            Assert.AreEqual(3, conditions.Count);
            Assert.IsTrue(conditions.All(condition => !string.IsNullOrWhiteSpace(condition)));
        }

        [TestMethod]
        public void TryRead_UsesStepMirrorForSelectedProcess()
        {
            short[] values = BuildActiveSnapshot();
            values[RuntimeDiagnosticProtocol.ProcessIdIndex] = 2;
            values[RuntimeDiagnosticProtocol.PlcStepIndex] = 700;
            values[RuntimeDiagnosticProtocol.PlcStepIndex + 1] = 51;

            Assert.IsTrue(RuntimeDiagnosticProtocol.TryRead(values, out RuntimeDiagnosticSnapshot snapshot));
            Assert.AreEqual(2, snapshot.ProcessId);
            Assert.AreEqual(51, snapshot.PlcStep);
        }

        [TestMethod]
        public void MissingConditions_RecognizesHighBitRopeResetCondition()
        {
            short[] values = BuildActiveSnapshot();
            values[RuntimeDiagnosticProtocol.MissingMask2Index] = unchecked((short)0x8000);

            Assert.IsTrue(RuntimeDiagnosticProtocol.TryRead(values, out RuntimeDiagnosticSnapshot snapshot));

            List<string> conditions = RuntimeDiagnosticProtocol.GetMissingConditionNames(snapshot);
            Assert.AreEqual(1, conditions.Count);
            Assert.IsFalse(string.IsNullOrWhiteSpace(conditions[0]));
        }

        [TestMethod]
        public void BuildEventText_OmitsChangingElapsedTime()
        {
            short[] values = BuildActiveSnapshot();
            values[RuntimeDiagnosticProtocol.MissingMask1Index] = 0x0001;
            Assert.IsTrue(RuntimeDiagnosticProtocol.TryRead(values, out RuntimeDiagnosticSnapshot snapshot));

            string eventText = RuntimeDiagnosticProtocol.BuildEventText(snapshot);
            string firstTimedText = RuntimeDiagnosticProtocol.BuildDisplayText(snapshot, TimeSpan.FromSeconds(1));
            string laterTimedText = RuntimeDiagnosticProtocol.BuildDisplayText(snapshot, TimeSpan.FromSeconds(10));

            Assert.IsFalse(string.IsNullOrWhiteSpace(eventText));
            Assert.AreNotEqual(firstTimedText, laterTimedText);
            Assert.IsTrue(firstTimedText.StartsWith(eventText, StringComparison.Ordinal));
            Assert.IsTrue(laterTimedText.StartsWith(eventText, StringComparison.Ordinal));
        }

        [TestMethod]
        public void EventTracker_IgnoresNormalStateAndDeduplicatesSameFault()
        {
            RuntimeDiagnosticEventTracker tracker = new();
            RuntimeDiagnosticSnapshot normal = new(1, 121, 3, 15, 130, 0, 0, 1);
            RuntimeDiagnosticSnapshot waiting = normal with { MissingMask1 = 1, Severity = 2 };

            Assert.IsFalse(tracker.ShouldPublish(normal));
            Assert.IsTrue(tracker.ShouldPublish(waiting));
            Assert.IsFalse(tracker.ShouldPublish(waiting));

            Assert.IsFalse(tracker.ShouldPublish(normal));
            Assert.IsTrue(tracker.ShouldPublish(waiting));
        }

        private static short[] BuildActiveSnapshot()
        {
            short[] values = new short[300];
            values[RuntimeDiagnosticProtocol.ProtocolVersionIndex] = RuntimeDiagnosticProtocol.ProtocolVersion;
            values[RuntimeDiagnosticProtocol.ProcessIdIndex] = 1;
            values[RuntimeDiagnosticProtocol.PlcStepIndex] = 121;
            values[RuntimeDiagnosticProtocol.CurrentJobIndex] = 2;
            values[RuntimeDiagnosticProtocol.ActionCodeIndex] = 15;
            values[RuntimeDiagnosticProtocol.NextStepIndex] = 130;
            values[RuntimeDiagnosticProtocol.SeverityIndex] = 2;
            return values;
        }
    }
}
