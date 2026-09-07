using System.Text;

namespace JSZW1000A
{
    internal readonly record struct RuntimeDiagnosticSnapshot(
        int ProcessId,
        int PlcStep,
        int JobNumber,
        int ActionCode,
        int NextStep,
        int MissingMask1,
        int MissingMask2,
        int Severity);

    internal sealed class RuntimeDiagnosticEventTracker
    {
        private RuntimeDiagnosticSnapshot? lastPublishedSnapshot;

        public bool ShouldPublish(RuntimeDiagnosticSnapshot snapshot)
        {
            bool requiresAttention = snapshot.Severity >= 2 ||
                snapshot.MissingMask1 != 0 ||
                snapshot.MissingMask2 != 0;
            if (!requiresAttention)
            {
                Reset();
                return false;
            }

            if (lastPublishedSnapshot == snapshot)
                return false;

            lastPublishedSnapshot = snapshot;
            return true;
        }

        public void Reset()
        {
            lastPublishedSnapshot = null;
        }
    }

    internal static class RuntimeDiagnosticProtocol
    {
        public const int PlcStepIndex = 200;
        public const int ProtocolVersionIndex = 215;
        public const int ProcessIdIndex = 216;
        public const int ActionCodeIndex = 217;
        public const int NextStepIndex = 218;
        public const int MissingMask1Index = 219;
        public const int MissingMask2Index = 220;
        public const int SeverityIndex = 221;
        public const int CurrentJobIndex = 61;
        public const int ProtocolVersion = 1;

        private static readonly string[] MissingMask1ResourceKeys =
        {
            "MainFrm.Diagnostic.Condition.BackGaugeTask",
            "MainFrm.Diagnostic.Condition.ClampTask",
            "MainFrm.Diagnostic.Condition.ApronTask",
            "MainFrm.Diagnostic.Condition.TableTask",
            "MainFrm.Diagnostic.Condition.SlitterTask",
            "MainFrm.Diagnostic.Condition.FoldPedal",
            "MainFrm.Diagnostic.Condition.GripperLocked",
            "MainFrm.Diagnostic.Condition.GripperUnlocked",
            "MainFrm.Diagnostic.Condition.ClampPressure",
            "MainFrm.Diagnostic.Condition.ClampBelowHalf",
            "MainFrm.Diagnostic.Condition.GaugingFront",
            "MainFrm.Diagnostic.Condition.GaugingMid",
            "MainFrm.Diagnostic.Condition.GaugingRear",
            "MainFrm.Diagnostic.Condition.BottomSlideWork",
            "MainFrm.Diagnostic.Condition.TopSlideWork"
        };

        private static readonly string[] MissingMask2ResourceKeys =
        {
            "MainFrm.Diagnostic.Condition.ClampHeight",
            "MainFrm.Diagnostic.Condition.BackGaugeSettled",
            "MainFrm.Diagnostic.Condition.ApronHome",
            "MainFrm.Diagnostic.Condition.ProcessRoute",
            "MainFrm.Diagnostic.Condition.FeedTask",
            "MainFrm.Diagnostic.Condition.FeedPosition",
            "MainFrm.Diagnostic.Condition.SuctionCup1On",
            "MainFrm.Diagnostic.Condition.SuctionCup2On",
            "MainFrm.Diagnostic.Condition.SuctionCup1Released",
            "MainFrm.Diagnostic.Condition.SuctionCup2Released",
            "MainFrm.Diagnostic.Condition.SheetDetect1",
            "MainFrm.Diagnostic.Condition.SheetDetect2",
            "MainFrm.Diagnostic.Condition.FeedEnabled",
            "MainFrm.Diagnostic.Condition.Delay",
            "MainFrm.Diagnostic.Condition.LoadMaterialSwitch",
            "MainFrm.Diagnostic.Condition.RopeReset"
        };

        public static bool TryRead(short[] source, out RuntimeDiagnosticSnapshot snapshot)
        {
            snapshot = default;
            if (source == null || source.Length <= SeverityIndex)
                return false;

            int version = ReadUnsigned(source, ProtocolVersionIndex);
            int processId = ReadUnsigned(source, ProcessIdIndex);
            if (version != ProtocolVersion || processId is < 1 or > 15)
                return false;

            int plcStep = ReadUnsigned(source, PlcStepIndex + processId - 1);
            if (plcStep == 0)
                return false;

            snapshot = new RuntimeDiagnosticSnapshot(
                processId,
                plcStep,
                ReadUnsigned(source, CurrentJobIndex) + 1,
                ReadUnsigned(source, ActionCodeIndex),
                ReadUnsigned(source, NextStepIndex),
                ReadUnsigned(source, MissingMask1Index),
                ReadUnsigned(source, MissingMask2Index),
                ReadUnsigned(source, SeverityIndex));
            return true;
        }

        public static string BuildDisplayText(RuntimeDiagnosticSnapshot snapshot, TimeSpan elapsed)
        {
            StringBuilder text = BuildDiagnosticText(snapshot);
            text.AppendLine();
            text.Append(Strings.Format(
                "MainFrm.Diagnostic.Footer",
                snapshot.NextStep,
                elapsed.TotalSeconds));
            return text.ToString();
        }

        public static string BuildEventText(RuntimeDiagnosticSnapshot snapshot)
        {
            return BuildDiagnosticText(snapshot).ToString();
        }

        private static StringBuilder BuildDiagnosticText(RuntimeDiagnosticSnapshot snapshot)
        {
            string processName = snapshot.ProcessId switch
            {
                1 => Strings.Get("MainFrm.Diagnostic.Process.SemiAuto"),
                2 => Strings.Get("MainFrm.Diagnostic.Process.FeedAuto"),
                3 => Strings.Get("MainFrm.Diagnostic.Process.SlitterAuto"),
                4 => Strings.Get("MainFrm.Diagnostic.Process.WholeReset"),
                5 => Strings.Get("MainFrm.Diagnostic.Process.RopeRecovery"),
                6 => Strings.Get("MainFrm.Diagnostic.Process.BackGauge"),
                7 => Strings.Get("MainFrm.Diagnostic.Process.Table"),
                8 => Strings.Get("MainFrm.Diagnostic.Process.FeedAxis"),
                9 => Strings.Get("MainFrm.Diagnostic.Process.BackGaugeHome"),
                10 => Strings.Get("MainFrm.Diagnostic.Process.Clamp"),
                11 => Strings.Get("MainFrm.Diagnostic.Process.Slitter"),
                12 => Strings.Get("MainFrm.Diagnostic.Process.TopSlide"),
                13 => Strings.Get("MainFrm.Diagnostic.Process.BottomSlide"),
                14 => Strings.Get("MainFrm.Diagnostic.Process.TopFold"),
                15 => Strings.Get("MainFrm.Diagnostic.Process.BottomFold"),
                _ => Strings.Get("MainFrm.Diagnostic.Process.Unknown")
            };
            string actionName = GetActionName(snapshot.ActionCode);
            List<string> missingConditions = GetMissingConditionNames(snapshot);

            StringBuilder text = new();
            text.AppendLine(Strings.Format(
                "MainFrm.Diagnostic.Header",
                processName,
                snapshot.JobNumber,
                snapshot.PlcStep));
            text.AppendLine(Strings.Format("MainFrm.Diagnostic.Action", actionName));
            text.AppendLine(
                missingConditions.Count == 0
                    ? Strings.Get("MainFrm.Diagnostic.Ready")
                    : Strings.Format(
                        "MainFrm.Diagnostic.Missing",
                        string.Join(Strings.Get("MainFrm.Diagnostic.ConditionSeparator"), missingConditions)));
            if (text.Length > 0)
                text.Length -= Environment.NewLine.Length;
            return text;
        }

        public static List<string> GetMissingConditionNames(RuntimeDiagnosticSnapshot snapshot)
        {
            List<string> result = new();
            AppendMaskNames(result, snapshot.MissingMask1, MissingMask1ResourceKeys);
            AppendMaskNames(result, snapshot.MissingMask2, MissingMask2ResourceKeys);
            return result;
        }

        private static int ReadUnsigned(short[] source, int index)
        {
            return unchecked((ushort)source[index]);
        }

        private static string GetActionName(int actionCode)
        {
            string key = actionCode switch
            {
                1 => "MainFrm.Diagnostic.Action.Initialize",
                2 => "MainFrm.Diagnostic.Action.PositionBackGauge",
                3 => "MainFrm.Diagnostic.Action.LockGripper",
                4 => "MainFrm.Diagnostic.Action.ClampWorkpiece",
                5 => "MainFrm.Diagnostic.Action.WaitFoldPedal",
                6 => "MainFrm.Diagnostic.Action.PositionApron",
                7 => "MainFrm.Diagnostic.Action.Fold",
                8 => "MainFrm.Diagnostic.Action.Squash",
                9 => "MainFrm.Diagnostic.Action.Slit",
                10 => "MainFrm.Diagnostic.Action.ReleaseGripper",
                11 => "MainFrm.Diagnostic.Action.ReleaseClamp",
                12 => "MainFrm.Diagnostic.Action.Flip",
                13 => "MainFrm.Diagnostic.Action.Complete",
                14 => "MainFrm.Diagnostic.Action.MoveTable",
                15 => "MainFrm.Diagnostic.Action.PositionClampGauge",
                16 => "MainFrm.Diagnostic.Action.LoadMaterial",
                17 => "MainFrm.Diagnostic.Action.PositionFeed",
                18 => "MainFrm.Diagnostic.Action.PickSheet",
                19 => "MainFrm.Diagnostic.Action.ReleaseSheet",
                20 => "MainFrm.Diagnostic.Action.WaitFeedStart",
                21 => "MainFrm.Diagnostic.Action.InitializeSlitter",
                22 => "MainFrm.Diagnostic.Action.ResetMachine",
                23 => "MainFrm.Diagnostic.Action.RopeRecovery",
                _ => "MainFrm.Diagnostic.Action.InternalTransition"
            };
            return Strings.Get(key);
        }

        private static void AppendMaskNames(List<string> result, int mask, string[] resourceKeys)
        {
            for (int bit = 0; bit < resourceKeys.Length; bit++)
            {
                if ((mask & (1 << bit)) != 0)
                    result.Add(Strings.Get(resourceKeys[bit]));
            }
        }
    }
}
