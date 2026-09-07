namespace JSZW1000A
{
    public partial class MainFrm
    {
        public const int SemiAutoActionFold = 0;
        public const int SemiAutoActionSquash = 1;
        public const int SemiAutoActionOpenSquash = 2;
        public const int SemiAutoActionSlit = 3;
        /// <summary>显式翻面。历史配方曾用 8，加载时迁移到本值。</summary>
        public const int SemiAutoActionFlip = 9;
        public const int SemiAutoActionFlipLegacy = 8;

        // 首/尾挤压画图 Angle 编码（lengAngle[0]/[99].Angle）：
        // 0=无；1/2=压死上/下；3/4=压开上/下；5/6=外侧压死上/下；7/8=外侧压开上/下。
        public const int SquashEndAngleNone = 0;
        public const int SquashEndAngleClosedUp = 1;
        public const int SquashEndAngleClosedDown = 2;
        public const int SquashEndAngleOpenUp = 3;
        public const int SquashEndAngleOpenDown = 4;
        public const int SquashEndAngleOuterClosedUp = 5;
        public const int SquashEndAngleOuterClosedDown = 6;
        public const int SquashEndAngleOuterOpenUp = 7;
        public const int SquashEndAngleOuterOpenDown = 8;

        /// <summary>操作提示：2=外侧挤压折后需人工放钳口。</summary>
        public const int SemiAutoHintPlaceAtClamp = 2;
        /// <summary>双挤压二次后挡补偿：Hmi_rArray[130]；≤0 时用默认值。</summary>
        public const int DoubleSquashBackGaugeParamIndex = 130;
        public const double DefaultDoubleSquashBackGaugeOffset = 1.0;
        private const double MidSquashPlaceholderAngle = 3.5;
        public const short SemiAutoProtocolMagic = 19795;
        public const short SemiAutoProtocolVersion = 1;
        public const int SemiAutoProtocolHeaderLength = 4;
        public const int SemiAutoProtocolFieldsPerStep = 3;
        public const int SemiAutoProtocolMaxSteps = 100;
        public const int SemiAutoProtocolExtensionLength =
            SemiAutoProtocolHeaderLength + SemiAutoProtocolMaxSteps * SemiAutoProtocolFieldsPerStep;
        public const int SemiAutoProtocolStatusLength = 8;
        public const short SemiAutoProtocolModeLegacy = 0;
        public const short SemiAutoProtocolModeMidSquash = 1;
        public const short SemiAutoProtocolStageNone = 0;
        public const short SemiAutoProtocolStageMidPreform = 1;
        public const short SemiAutoProtocolStageMidSquash = 2;
        public const int SemiAutoGripPush = 0;
        public const int SemiAutoGripGrip = 1;
        public const int SemiAutoGripOvergrip = 2;
        public const int SemiAutoReleaseHeightMedium = 1;
        public const int SemiAutoReleaseHeightHigh = 2;
        // 折弯方向：0=向上折，1=向下折（与 SubOPManual 显示口径一致）。
        public const int SemiAutoFoldDirectionUp = 0;
        public const int SemiAutoFoldDirectionDown = 1;
        public const int DefaultSemiAutoGripConfigOffset = 10;
        public const string SemiAutoPlanOriginGeneratedSelected = "generated-selected";
        public const string SemiAutoPlanOriginCustomManual = "custom-manual";

        public readonly struct SemiAutoPlanValidationResult
        {
            public SemiAutoPlanValidationResult(bool isAccepted, bool requiresConfirmation, string message)
            {
                IsAccepted = isAccepted;
                RequiresConfirmation = requiresConfirmation;
                Message = message;
            }

            public bool IsAccepted { get; }
            public bool RequiresConfirmation { get; }
            public string Message { get; }
        }

        public int CurrentSemiAutoPlanIndex { get; private set; }
        public int CurrentSemiAutoPlanCount { get; private set; }
        public double CurrentSemiAutoPlanScore { get; private set; }
        private readonly List<FoldSequenceCandidate> previewableSemiAutoCandidates = new();
        private int currentPreviewableSemiAutoCandidateIndex = -1;
        private bool isPreviewCandidateBrowsingActive = false;
        private bool hasConfirmedSentPlan = false;

        private const double LegacySemiAutoHeadAngle = 3.001;
        private const double LegacySemiAutoTailAngle = 3.99;
        private const double InlineSlitWidthTolerance = 0.5;

        // 分条步在步骤表中的哨兵值(历史约定,PLC 侧按同样口径识别)。
        public const double SemiAutoSlitSentinelAngle = 888.0;
        public const double SemiAutoSlitSentinelSpringBack = 4.0;

        // PLC 打包时的动作角度编码(每步 10 个 short,角度域复用为动作编码)。
        private const short SemiAutoPlcSquashAngleCode = 10;
        private const short SemiAutoPlcFlipAngleCode = 80;
        private const short SemiAutoPlcLegacyPlaceholderAngleCode = 300;

        // 候选评分权重。硬碰撞直接拒绝;后挡超限/短抓风险为"软罚",数值上有意与硬罚同量级,
        // 以保证有风险的方案永远排在无风险方案之后,但仍可被预览浏览。
        private const double FoldHardCollisionPenalty = 1000000.0;
        private const double FoldSoftRiskPenalty = 1000000.0;
        private const double FoldNearCollisionCubicWeight = 1000.0;
        private const double FoldBackGaugeOverLimitDistanceWeight = 1000.0;
        private const double FoldFlipPenaltyWeight = 20000.0;
        // 翻面放置软偏好：翻面步应紧接向下折（为下一步推动折弯让位），挤压图形前的翻面除外。
        // 未接在向下折后的每个翻面各扣此分；软层，仅在同翻面数候选间打破并列，不越过近碰/可行性大额罚。
        private const double FoldFlipPlacementPenaltyWeight = 50000.0;
        private const double PostFlipBelowFeedHardLimitMm = 2.0;
        // 重新抓取是操作员外加步骤；生成器不写入、评分不计重抓罚。
        private const double FoldRegripPenaltyWeight = 0.0;
        private const double FoldShortGripRiskPenaltyWeight = 50000.0;
        private const double FoldBackGaugeTravelPenaltyWeight = 10.0;
        // 四种标准候选同为快路径；非 Standard 不再固定大额罚分，避免压过更优工艺序（见路线 B RULES）。
        private const double FoldNonStandardStrategyPenalty = 0.0;
        private const double FoldStandardStrategyHabitScore = 100.0;
        private const double FoldMixedDirectionLowFlipHabitScore = 40.0;
        private const double FoldSquashStepHabitScore = 5.0;
        // 末步后挡越大，通常意味着留下更长基准边（ATT 末端起始同族）；软偏好，不改硬校验。
        private const double FoldResidualBasePreferenceWeight = 2.0;
        // 有界逐步选边：标准/重排全硬失败，或最优可行方案软罚超阈时启用。
        private const int BoundedEdgeSearchMaxNodes = 2500;
        private const int BoundedEdgeSearchBeamWidth = 12;
        private const int BoundedEdgeSearchMaxCandidates = 6;
        private const int BoundedEdgeSearchPoorQualitySoftPenaltyThreshold = 1;

        private readonly struct InlineSlitPlan
        {
            public InlineSlitPlan(double offcutWidth, List<double> productWidths, bool offcutFirst)
            {
                OffcutWidth = offcutWidth;
                ProductWidths = productWidths;
                OffcutFirst = offcutFirst;
            }

            public double OffcutWidth { get; }
            public List<double> ProductWidths { get; }
            public bool OffcutFirst { get; }
        }

        private readonly struct SemiAutoGenerationContext
        {
            public SemiAutoGenerationContext(OrderType order)
            {
                Order = order;
                IsReverse = order.st逆序;
                IsColorDown = order.st色下;
                RequiresFlip = order.需翻面;
                IsTaper = false;
                IsSlitter = false;
                IsInlineSlitEnabled = false;
                HasHeadSquash = order.lengAngle[0].Angle > 0 && order.lengAngle[0].Length > 0;
                HasTailSquash = order.lengAngle[99].Angle > 0 && order.lengAngle[99].Length > 0;
            }

            public OrderType Order { get; }
            public bool IsReverse { get; }
            public bool IsColorDown { get; }
            /// <summary>盒形/闭合件显式标记：置位时允许生成器为避免闭合碰撞引入翻面；关闭时优先无翻面。</summary>
            public bool RequiresFlip { get; }
            public bool IsTaper { get; }
            public bool IsSlitter { get; }
            public bool IsInlineSlitEnabled { get; }
            public bool HasHeadSquash { get; }
            public bool HasTailSquash { get; }
        }

        private readonly struct SemiAutoGenerationResult
        {
            public SemiAutoGenerationResult(
                bool success,
                string strategyName,
                List<SemiAutoType> steps,
                string decisionSummary,
                string failureCode,
                string failureMessage)
            {
                Success = success;
                StrategyName = strategyName;
                Steps = steps;
                DecisionSummary = decisionSummary;
                FailureCode = failureCode;
                FailureMessage = failureMessage;
            }

            public bool Success { get; }
            public string StrategyName { get; }
            public List<SemiAutoType> Steps { get; }
            public string DecisionSummary { get; }
            public string FailureCode { get; }
            public string FailureMessage { get; }

            public static SemiAutoGenerationResult Ok(string strategyName, List<SemiAutoType> steps, string decisionSummary = "")
            {
                return new SemiAutoGenerationResult(true, strategyName, steps, decisionSummary, "", "");
            }

            public static SemiAutoGenerationResult Fail(string strategyName, string failureCode, string failureMessage)
            {
                return new SemiAutoGenerationResult(false, strategyName, new List<SemiAutoType>(), "", failureCode, failureMessage);
            }
        }

        private readonly struct FoldShapeProfile
        {
            public FoldShapeProfile(OrderType order, SemiAutoGenerationContext context)
            {
                FoldCount = 0;
                PositiveAngleCount = 0;
                NegativeAngleCount = 0;
                MaxFoldAngle = 0;
                for (int i = 1; i < order.lengAngle.Length - 1; i++)
                {
                    if (order.lengAngle[i].Length <= 0)
                        continue;

                    FoldCount++;
                    if (order.lengAngle[i].Angle > 0)
                        PositiveAngleCount++;
                    else if (order.lengAngle[i].Angle < 0)
                        NegativeAngleCount++;

                    MaxFoldAngle = Math.Max(MaxFoldAngle, Math.Abs(order.lengAngle[i].Angle));
                }

                Width = order.Width > 0 ? order.Width : CalculateOrderWidth(order.lengAngle);
                Thickness = order.Thickness;
                HasHeadSquash = context.HasHeadSquash;
                HasTailSquash = context.HasTailSquash;
                IsTaper = context.IsTaper;
                IsSlitter = context.IsSlitter;
                IsInlineSlitEnabled = context.IsInlineSlitEnabled;
                ShapeKey = string.Join(
                    "|",
                    FoldCount,
                    PositiveAngleCount,
                    NegativeAngleCount,
                    HasHeadSquash ? 1 : 0,
                    HasTailSquash ? 1 : 0,
                    IsTaper ? 1 : 0,
                    IsSlitter ? 1 : 0,
                    Math.Round(Width, 1),
                    Math.Round(Thickness, 2));
            }

            public int FoldCount { get; }
            public int PositiveAngleCount { get; }
            public int NegativeAngleCount { get; }
            public double MaxFoldAngle { get; }
            public double Width { get; }
            public double Thickness { get; }
            public bool HasHeadSquash { get; }
            public bool HasTailSquash { get; }
            public bool IsTaper { get; }
            public bool IsSlitter { get; }
            public bool IsInlineSlitEnabled { get; }
            public bool HasMixedFoldDirections => PositiveAngleCount > 0 && NegativeAngleCount > 0;
            public string ShapeKey { get; }
        }

        private readonly struct FoldStepSnapshot
        {
            public FoldStepSnapshot(
                int stepIndex,
                int actionType,
                bool isColorDown,
                int innerOuter,
                int coordinateIndex,
                double backGauge,
                bool hasFlipAfterStep,
                bool hasRegrip,
                bool hasShortGripRisk,
                double maxProfileHeight)
            {
                StepIndex = stepIndex;
                ActionType = actionType;
                IsColorDown = isColorDown;
                InnerOuter = innerOuter;
                CoordinateIndex = coordinateIndex;
                BackGauge = backGauge;
                HasFlipAfterStep = hasFlipAfterStep;
                HasRegrip = hasRegrip;
                HasShortGripRisk = hasShortGripRisk;
                MaxProfileHeight = maxProfileHeight;
            }

            public int StepIndex { get; }
            public int ActionType { get; }
            public bool IsColorDown { get; }
            public int InnerOuter { get; }
            public int CoordinateIndex { get; }
            public double BackGauge { get; }
            public bool HasFlipAfterStep { get; }
            public bool HasRegrip { get; }
            public bool HasShortGripRisk { get; }
            public double MaxProfileHeight { get; }
        }

        private readonly struct FoldCollisionEvaluation
        {
            public FoldCollisionEvaluation(
                string primaryCode,
                bool hardReject,
                int hardRejectCount,
                int softPenaltyCount,
                double penalty,
                string summary)
            {
                PrimaryCode = primaryCode;
                HardReject = hardReject;
                HardRejectCount = hardRejectCount;
                SoftPenaltyCount = softPenaltyCount;
                Penalty = penalty;
                Summary = summary;
            }

            public string PrimaryCode { get; }
            public bool HardReject { get; }
            public int HardRejectCount { get; }
            public int SoftPenaltyCount { get; }
            public double Penalty { get; }
            public string Summary { get; }
        }

        private readonly struct FoldScoreBreakdown
        {
            public FoldScoreBreakdown(
                double feasibilityPenalty,
                double strategyPenalty,
                double flipPenalty,
                double flipPlacementPenalty,
                double regripPenalty,
                double shortGripPenalty,
                double backGaugeTravelPenalty,
                double residualBaseBonus,
                double backGaugeTravel,
                double habitScore,
                double manualPreferenceScore)
            {
                FeasibilityPenalty = feasibilityPenalty;
                StrategyPenalty = strategyPenalty;
                FlipPenalty = flipPenalty;
                FlipPlacementPenalty = flipPlacementPenalty;
                RegripPenalty = regripPenalty;
                ShortGripPenalty = shortGripPenalty;
                BackGaugeTravelPenalty = backGaugeTravelPenalty;
                ResidualBaseBonus = residualBaseBonus;
                BackGaugeTravel = backGaugeTravel;
                HabitScore = habitScore;
                ManualPreferenceScore = manualPreferenceScore;
                TotalPenalty = feasibilityPenalty
                    + strategyPenalty
                    + flipPenalty
                    + flipPlacementPenalty
                    + regripPenalty
                    + shortGripPenalty
                    + backGaugeTravelPenalty
                    - residualBaseBonus
                    - habitScore
                    - manualPreferenceScore;
            }

            public double FeasibilityPenalty { get; }
            public double StrategyPenalty { get; }
            public double FlipPenalty { get; }
            public double FlipPlacementPenalty { get; }
            public double RegripPenalty { get; }
            public double ShortGripPenalty { get; }
            public double BackGaugeTravelPenalty { get; }
            public double ResidualBaseBonus { get; }
            public double BackGaugeTravel { get; }
            public double HabitScore { get; }
            public double ManualPreferenceScore { get; }
            public double TotalPenalty { get; }
            public double MotionPenalty => StrategyPenalty + FlipPenalty + FlipPlacementPenalty + RegripPenalty + ShortGripPenalty + BackGaugeTravelPenalty;
        }

        private sealed class FoldManualPreferenceSample
        {
            public FoldManualPreferenceSample(string signature)
            {
                Signature = signature;
                HitCount = 1;
            }

            public string Signature { get; }
            public int HitCount { get; private set; }

            public void Increment()
            {
                if (HitCount < 1000)
                    HitCount++;
            }
        }

        private sealed class FoldSequenceCandidate
        {
            public FoldSequenceCandidate(
                string strategyName,
                bool isReverse,
                bool isColorDown,
                FoldShapeProfile shape,
                List<SemiAutoType> steps)
            {
                StrategyName = strategyName;
                IsReverse = isReverse;
                IsColorDown = isColorDown;
                Shape = shape;
                Steps = steps;
                FailureCode = "";
                FailureMessage = "";
                CollisionSummary = "";
                DecisionSummary = "";
                Snapshots = new List<FoldStepSnapshot>();
            }

            public string StrategyName { get; }
            public bool IsReverse { get; }
            public bool IsColorDown { get; }
            public FoldShapeProfile Shape { get; }
            public List<SemiAutoType> Steps { get; }
            /// <summary>本候选包含的翻面步骤数量（用于「优先无翻面」并列打破）。</summary>
            public int FlipCount => Steps?.Count(step => step.行动类型 == SemiAutoActionFlip) ?? 0;
            public bool IsFeasible { get; private set; }
            public string FailureCode { get; private set; }
            public string FailureMessage { get; private set; }
            public string CollisionSummary { get; private set; }
            public string DecisionSummary { get; private set; }
            public double ScorePenalty { get; private set; }
            public int SoftPenaltyCount { get; private set; }
            public double HabitScore { get; private set; }
            public double ManualPreferenceScore { get; private set; }
            public List<FoldStepSnapshot> Snapshots { get; private set; }

            public void Reject(string failureCode, string failureMessage)
            {
                Reject(failureCode, failureMessage, "", scorePenalty: 0, habitScore: 0, manualPreferenceScore: 0, softPenaltyCount: 0);
            }

            public void Reject(string failureCode, string failureMessage, string decisionSummary)
            {
                Reject(failureCode, failureMessage, decisionSummary, scorePenalty: 0, habitScore: 0, manualPreferenceScore: 0, softPenaltyCount: 0);
            }

            public void Reject(
                string failureCode,
                string failureMessage,
                string decisionSummary,
                double scorePenalty,
                double habitScore,
                double manualPreferenceScore)
            {
                Reject(failureCode, failureMessage, decisionSummary, scorePenalty, habitScore, manualPreferenceScore, softPenaltyCount: 0);
            }

            public void Reject(
                string failureCode,
                string failureMessage,
                string decisionSummary,
                double scorePenalty,
                double habitScore,
                double manualPreferenceScore,
                int softPenaltyCount)
            {
                IsFeasible = false;
                FailureCode = failureCode;
                FailureMessage = failureMessage;
                ScorePenalty = scorePenalty;
                SoftPenaltyCount = softPenaltyCount;
                HabitScore = habitScore;
                ManualPreferenceScore = manualPreferenceScore;
                DecisionSummary = string.IsNullOrWhiteSpace(decisionSummary)
                    ? MainFrm.BuildRejectedCandidateSummary(this, failureCode, failureMessage)
                    : decisionSummary;
            }

            public void Accept(
                FoldScoreBreakdown scoreBreakdown,
                FoldCollisionEvaluation collision,
                List<FoldStepSnapshot> snapshots)
            {
                Accept(scoreBreakdown, collision, snapshots, "");
            }

            public void Accept(
                FoldScoreBreakdown scoreBreakdown,
                FoldCollisionEvaluation collision,
                List<FoldStepSnapshot> snapshots,
                string decisionSummary)
            {
                IsFeasible = true;
                ScorePenalty = scoreBreakdown.TotalPenalty;
                SoftPenaltyCount = collision.SoftPenaltyCount;
                HabitScore = scoreBreakdown.HabitScore;
                ManualPreferenceScore = scoreBreakdown.ManualPreferenceScore;
                CollisionSummary = collision.Summary;
                Snapshots = snapshots;
                DecisionSummary = string.IsNullOrWhiteSpace(decisionSummary)
                    ? MainFrm.BuildAcceptedCandidateSummary(this, snapshots, collision, scoreBreakdown)
                    : decisionSummary;
            }
        }

        private static readonly Dictionary<string, FoldManualPreferenceSample> FoldManualPreferenceSamples = new(StringComparer.Ordinal);

        public static bool IsSemiAutoSquashAction(int actionType)
        {
            return actionType == SemiAutoActionSquash || actionType == SemiAutoActionOpenSquash;
        }

        public static int NormalizeSemiAutoActionType(int actionType)
        {
            return actionType == SemiAutoActionFlipLegacy ? SemiAutoActionFlip : actionType;
        }

        public static bool IsSquashEndAngle(double angle)
        {
            int a = Convert.ToInt32(angle);
            return a >= SquashEndAngleClosedUp && a <= SquashEndAngleOuterOpenDown;
        }

        public static bool IsOuterSquashEndAngle(double angle)
        {
            int a = Convert.ToInt32(angle);
            return a >= SquashEndAngleOuterClosedUp && a <= SquashEndAngleOuterOpenDown;
        }

        public static bool IsClosedSquashEndAngle(double angle)
        {
            int a = Convert.ToInt32(angle);
            return a is SquashEndAngleClosedUp or SquashEndAngleClosedDown
                or SquashEndAngleOuterClosedUp or SquashEndAngleOuterClosedDown;
        }

        public static bool IsOpenSquashEndAngle(double angle)
        {
            int a = Convert.ToInt32(angle);
            return a is SquashEndAngleOpenUp or SquashEndAngleOpenDown
                or SquashEndAngleOuterOpenUp or SquashEndAngleOuterOpenDown;
        }

        /// <summary>将外侧 Angle 5–8 映射为常规 1–4，供方向/色面判定复用。</summary>
        public static int ToFamilySquashEndAngle(double angle)
        {
            int a = Convert.ToInt32(angle);
            if (a >= SquashEndAngleOuterClosedUp && a <= SquashEndAngleOuterOpenDown)
                return a - 4;
            return a;
        }

        public static bool IsMidSquashMode(SquashMode mode) => mode == SquashMode.Mid;

        public static bool IsDoubleSquashMode(SquashMode mode) => mode == SquashMode.Double;

        public static bool IsSpecialSquashMode(SquashMode mode)
            => mode == SquashMode.Mid || mode == SquashMode.Double;

        public static bool IsSpecialSquashEdge(LengAngle edge)
            => edge.Length > 0 && IsSpecialSquashMode(edge.挤压方式);

        private static bool IsDefinedSquashMode(SquashMode mode)
            => mode == SquashMode.None || mode == SquashMode.Mid || mode == SquashMode.Double;

        private static bool TryValidateSpecialSquashConfiguration(
            OrderType order,
            out string failureCode,
            out string failureMessage)
        {
            failureCode = "";
            failureMessage = "";

            if (order.lengAngle == null || order.lengAngle.Length < 100)
            {
                failureCode = "InvalidSquashConfiguration";
                failureMessage = Strings.Get("AutoView.Validation.Detail.SquashDataIncomplete");
                return false;
            }

            for (int edgeIndex = 0; edgeIndex < order.lengAngle.Length; edgeIndex++)
            {
                LengAngle edge = order.lengAngle[edgeIndex];
                if (!IsDefinedSquashMode(edge.挤压方式))
                {
                    failureCode = "InvalidSquashMode";
                    failureMessage = Strings.Format(
                        "AutoView.Validation.Detail.SquashModeUndefinedForEdge",
                        edgeIndex,
                        (int)edge.挤压方式);
                    return false;
                }

                if (edge.挤压方式 == SquashMode.None)
                {
                    if ((edgeIndex == 0 || edgeIndex == 99)
                        && edge.Length > 0
                        && Math.Abs(edge.Angle) > 0.001
                        && !IsSquashEndAngle(edge.Angle))
                    {
                        failureCode = "InvalidSquashEndAngle";
                        failureMessage = Strings.Format(
                            "AutoView.Validation.Detail.SquashEndAngleOutOfRange",
                            edgeIndex,
                            edge.Angle);
                        return false;
                    }

                    continue;
                }

                if (edge.Length <= 0)
                {
                    failureCode = "InvalidSquashConfiguration";
                    failureMessage = Strings.Format(
                        "AutoView.Validation.Detail.SquashEdgeLengthNotPositive",
                        edgeIndex,
                        edge.挤压方式);
                    return false;
                }

                bool isEnd = edgeIndex == 0 || edgeIndex == 99;
                if (isEnd)
                {
                    if (edge.挤压方式 != SquashMode.Double)
                    {
                        failureCode = "InvalidSquashConfiguration";
                        failureMessage = Strings.Format(
                            "AutoView.Validation.Detail.SquashEndModeUnsupported",
                            edgeIndex);
                        return false;
                    }

                    if (!IsSquashEndAngle(edge.Angle))
                    {
                        failureCode = "InvalidSquashEndAngle";
                        failureMessage = Strings.Format(
                            "AutoView.Validation.Detail.DoubleSquashEndAngleOutOfRange",
                            edgeIndex,
                            edge.Angle);
                        return false;
                    }

                    continue;
                }

                if (Math.Abs(Math.Abs(edge.Angle) - 180.0) > 0.001)
                {
                    failureCode = "InvalidSquashMiddleAngle";
                    failureMessage = Strings.Format(
                        "AutoView.Validation.Detail.SquashMiddleAngleInvalid",
                        edge.挤压方式,
                        edgeIndex,
                        edge.Angle);
                    return false;
                }
            }

            return true;
        }

        private static bool TryValidateSpecialSquashStepSequence(
            IReadOnlyList<SemiAutoType> steps,
            out string failureCode,
            out string failureMessage)
        {
            failureCode = "";
            failureMessage = "";

            for (int i = 0; i < steps.Count; i++)
            {
                SemiAutoType first = steps[i];
                if (!IsDefinedSquashMode(first.挤压方式))
                {
                    failureCode = "InvalidSquashMode";
                    failureMessage = Strings.Format(
                        "AutoView.Validation.Detail.SquashModeUndefinedForStep",
                        i + 1,
                        (int)first.挤压方式);
                    return false;
                }

                if (!IsSpecialSquashMode(first.挤压方式))
                    continue;

                int expectedCount = first.挤压方式 == SquashMode.Mid ? 2 : 3;
                if (i + expectedCount > steps.Count
                    || first.行动类型 != SemiAutoActionFold
                    || !IsLegacySemiAutoPlaceholder(first))
                {
                    failureCode = "InvalidSquashStepSequence";
                    failureMessage = Strings.Format(
                        "AutoView.Validation.Detail.SquashSequenceIncomplete",
                        i + 1,
                        first.挤压方式);
                    return false;
                }

                SemiAutoType primarySquash = steps[i + 1];
                if (primarySquash.挤压方式 != first.挤压方式
                    || primarySquash.长角序号 != first.长角序号
                    || !IsSemiAutoSquashAction(primarySquash.行动类型)
                    || (first.挤压方式 == SquashMode.Mid && primarySquash.行动类型 != SemiAutoActionSquash))
                {
                    failureCode = "InvalidSquashStepSequence";
                    failureMessage = Strings.Format(
                        "AutoView.Validation.Detail.SquashSequenceMismatch",
                        i + 1,
                        first.挤压方式);
                    return false;
                }

                if (first.挤压方式 == SquashMode.Double)
                {
                    SemiAutoType secondSquash = steps[i + 2];
                    if (secondSquash.挤压方式 != SquashMode.Double
                        || secondSquash.长角序号 != first.长角序号
                        || secondSquash.行动类型 != primarySquash.行动类型)
                    {
                        failureCode = "InvalidSquashStepSequence";
                        failureMessage = Strings.Format(
                            "AutoView.Validation.Detail.DoubleSquashSecondMissing",
                            i + 1);
                        return false;
                    }
                }

                int nextIndex = i + expectedCount;
                if (nextIndex < steps.Count
                    && steps[nextIndex].挤压方式 == first.挤压方式
                    && steps[nextIndex].长角序号 == first.长角序号)
                {
                    failureCode = "InvalidSquashStepSequence";
                    failureMessage = Strings.Format(
                        "AutoView.Validation.Detail.SquashSequenceTooLong",
                        i + 1,
                        first.挤压方式);
                    return false;
                }

                i += expectedCount - 1;
            }

            return true;
        }

        public static double GetDoubleSquashBackGaugeOffset()
        {
            float configured = Hmi_rArray[DoubleSquashBackGaugeParamIndex];
            return configured > 0 ? configured : DefaultDoubleSquashBackGaugeOffset;
        }

        /// <summary>中段 ±180 或端 Angle 族 → 折弯方向 0上/1下。</summary>
        public static int ResolveSquashDirectionFromEdge(LengAngle edge, bool isColorDown)
        {
            if (IsSquashEndAngle(edge.Angle))
            {
                int family = ToFamilySquashEndAngle(edge.Angle);
                if ((!isColorDown && (family == SquashEndAngleClosedDown || family == SquashEndAngleOpenDown))
                    || (isColorDown && (family == SquashEndAngleClosedUp || family == SquashEndAngleOpenUp)))
                    return 1;
                return 0;
            }

            // Mid/Double 中段：Angle 符号与普通折一致。
            return ((!isColorDown && edge.Angle > 0) || (isColorDown && edge.Angle < 0)) ? 0 : 1;
        }

        public static int ResolveSquashActionTypeFromEdge(LengAngle edge)
        {
            if (IsSquashEndAngle(edge.Angle) && IsOpenSquashEndAngle(edge.Angle))
                return SemiAutoActionOpenSquash;
            return SemiAutoActionSquash;
        }

        public static bool IsLegacySemiAutoPlaceholder(SemiAutoType step)
        {
            return step.行动类型 == SemiAutoActionFold
                && (IsLegacyAngle(step.折弯角度, LegacySemiAutoHeadAngle)
                    || IsLegacyAngle(step.折弯角度, LegacySemiAutoTailAngle)
                    || IsLegacyAngle(step.折弯角度, MidSquashPlaceholderAngle));
        }

        public static string GetSemiAutoActionDisplayName(SemiAutoType step, int displayIndex, int lang)
        {
            if (step.挤压方式 == SquashMode.Mid && IsLegacySemiAutoPlaceholder(step))
                return Strings.Get("SemiAuto.Action.MidPreformPrefix") + displayIndex.ToString("D2");
            if (step.挤压方式 == SquashMode.Mid && step.行动类型 == SemiAutoActionSquash)
                return Strings.Get("SemiAuto.Action.MidSquashPrefix") + displayIndex.ToString("D2");

            return step.行动类型 switch
            {
                SemiAutoActionSquash => Strings.Get("SemiAuto.Action.SquashPrefix") + displayIndex.ToString("D2"),
                SemiAutoActionOpenSquash => Strings.Get("SemiAuto.Action.OpenSquashPrefix") + displayIndex.ToString("D2"),
                SemiAutoActionSlit => Strings.Get("SemiAuto.Action.SlitPrefix") + displayIndex.ToString("D2"),
                SemiAutoActionFlip => Strings.Get("SemiAuto.Action.FlipPrefix") + displayIndex.ToString("D2"),
                _ => Strings.Get("SemiAuto.Action.FoldPrefix") + displayIndex.ToString("D2"),
            };
        }

        public void NormalizeGeneratedSemiAutoSequence()
        {
            if (CurtOrder.lstSemiAuto.Count <= 0)
            {
                return;
            }

            List<SemiAutoType> normalized = new List<SemiAutoType>(CurtOrder.lstSemiAuto);
            bool normalizeGeneratedDirections = !string.Equals(
                CurtOrder.SemiAutoPlanOrigin,
                SemiAutoPlanOriginCustomManual,
                StringComparison.Ordinal);
            NormalizeSemiAutoStepsForPreview(CurtOrder, normalized, normalizeGeneratedDirections);
            CurtOrder.lstSemiAuto = normalized;
        }

        public static void ReverseSemiAutoPhysicalDirections(List<SemiAutoType> steps)
        {
            if (steps == null)
                return;

            for (int i = 0; i < steps.Count; i++)
            {
                SemiAutoType step = steps[i];
                int actionType = NormalizeSemiAutoActionType(step.行动类型);
                if (actionType != SemiAutoActionFold && !IsSemiAutoSquashAction(actionType))
                    continue;

                step.折弯方向 = ReverseSemiAutoFoldDirection(step.折弯方向);
                steps[i] = step;
            }
        }

        public void ReverseCurrentSemiAutoPlanForColorSideChange()
        {
            if (CurtOrder.lstSemiAuto.Count <= 0)
                return;

            List<SemiAutoType> reversed = new(CurtOrder.lstSemiAuto);
            ReverseSemiAutoPhysicalDirections(reversed);
            // 现有方案没有可重选候选时，用户的色面切换必须直接镜像当前物理动作。
            // 此处只刷新步骤序号和逐步色面状态，不能再次按几何覆盖刚反转的方向。
            NormalizeSemiAutoStepsForPreview(CurtOrder, reversed, normalizeGeneratedDirections: false);
            CurtOrder.lstSemiAuto = reversed;
            RebuildSemiAutoDerivedState(ref CurtOrder);
        }

        private static int ReverseSemiAutoFoldDirection(int direction)
        {
            return direction == SemiAutoFoldDirectionUp
                ? SemiAutoFoldDirectionDown
                : SemiAutoFoldDirectionUp;
        }

        private static void NormalizeSemiAutoStepsForPreview(OrderType order, List<SemiAutoType> steps, bool normalizeGeneratedDirections)
        {
            bool currentColorDown = order.st色下;
            List<PointF>? canonical = normalizeGeneratedDirections && order.pxList.Count > 1
                ? CloneCurrentProfile(order.pxList)
                : null;
            for (int i = 0; i < steps.Count; i++)
            {
                SemiAutoType temp = steps[i];
                temp.折弯序号 = i + 1;
                temp.行动类型 = NormalizeSemiAutoActionType(temp.行动类型);
                temp.is色下 = currentColorDown;

                if (normalizeGeneratedDirections)
                {
                    // 端部挤压链先按执行时色面把预成型与显式挤压统一为同一设备方向；
                    // 其余真实折弯再进入几何/源角度方向归一化。
                    // 几何解先确定色面朝上时的物理方向；初始色面朝下时必须整体反向，
                    // 才能在换色面后保持相同的成品轮廓。流程中的显式翻面已通过 canonical
                    // 的 180° 翻转体现，因此这里只使用初始色面，不能再按逐步色面重复反转。
                    if (TryResolveGeneratedEndSquashDirection(order, temp, currentColorDown, out int endSquashDirection))
                    {
                        temp.折弯方向 = endSquashDirection;
                    }
                    else if (TryGetGeneratedFormalDirection(order, temp, currentColorDown, out int normalizedDirection))
                    {
                        // 原始物理折弯点的角度和当前色面是生成方向的唯一真值。
                        // 色面相反时，同一物理折弯点必须得到相反的 U/D。
                        temp.折弯方向 = normalizedDirection;
                    }
                    else if (canonical != null
                        && TryResolveGeneratedDirectionByGeometry(canonical, temp, out int geometryDirection))
                    {
                        // 仅在原始角度映射不可用时使用几何回退；翻面后必须使用当前色面。
                        temp.折弯方向 = currentColorDown
                            ? ReverseSemiAutoFoldDirection(geometryDirection)
                            : geometryDirection;
                    }
                }

                steps[i] = temp;

                if (canonical != null)
                {
                    int anchorIndex = GetValidAnchorIndex(temp.坐标序号, canonical.Count);
                    ApplyCanonicalGeometryStep(canonical, temp, anchorIndex);
                    if (temp.行动类型 != SemiAutoActionFlip && ShouldApplyCanonicalFlipAfterStep(steps, i))
                        FlipProfile(canonical);
                }

                if (DoesStepExecutePreviewFlip(steps, i))
                    currentColorDown = !currentColorDown;
            }
        }

        /// <summary>
        /// 在当前规范轮廓上分别试折弯方向 0/1，选择能使锚点处残余折角更小
        /// （即真正消耗设计折弯）的方向。两方向无差别（如 180 死边、占位预折）时
        /// 返回 false，由调用方回退到原有角度符号规则。
        /// </summary>
        private static bool TryResolveGeneratedDirectionByGeometry(
            IReadOnlyList<PointF> canonicalProfile,
            SemiAutoType step,
            out int direction)
        {
            direction = step.折弯方向;
            if (step.行动类型 != SemiAutoActionFold || IsLegacySemiAutoPlaceholder(step))
                return false;

            double foldAngle = step.折弯角度;
            if (foldAngle < 0.001)
                return false;

            int anchorIndex = GetValidAnchorIndex(step.坐标序号, canonicalProfile.Count);
            if (anchorIndex <= 0 || anchorIndex >= canonicalProfile.Count - 1)
                return false;

            double residualUp = SimulateResidualBendAngle(canonicalProfile, step, anchorIndex, 0);
            double residualDown = SimulateResidualBendAngle(canonicalProfile, step, anchorIndex, 1);
            if (double.IsNaN(residualUp) || double.IsNaN(residualDown)
                || Math.Abs(residualUp - residualDown) < 0.5)
            {
                return false;
            }

            direction = residualUp <= residualDown ? 0 : 1;
            return true;
        }

        private static double SimulateResidualBendAngle(
            IReadOnlyList<PointF> canonicalProfile,
            SemiAutoType step,
            int anchorIndex,
            int direction)
        {
            List<PointF> trial = CloneCurrentProfile(canonicalProfile);
            SemiAutoType trialStep = step;
            trialStep.折弯方向 = direction;
            ApplyCanonicalGeometryStep(trial, trialStep, anchorIndex);
            return GetVertexBendAngle(trial, anchorIndex);
        }

        /// <summary>顶点处折线转角的绝对值（度）；相邻段退化时返回 NaN。</summary>
        private static double GetVertexBendAngle(IReadOnlyList<PointF> profile, int vertexIndex)
        {
            if (vertexIndex <= 0 || vertexIndex >= profile.Count - 1)
                return double.NaN;

            double ax = profile[vertexIndex].X - profile[vertexIndex - 1].X;
            double ay = profile[vertexIndex].Y - profile[vertexIndex - 1].Y;
            double bx = profile[vertexIndex + 1].X - profile[vertexIndex].X;
            double by = profile[vertexIndex + 1].Y - profile[vertexIndex].Y;
            if (Math.Sqrt(ax * ax + ay * ay) < 0.001 || Math.Sqrt(bx * bx + by * by) < 0.001)
                return double.NaN;

            return Math.Abs(Math.Atan2(ax * by - ay * bx, ax * bx + ay * by)) * 180.0 / Math.PI;
        }

        public static bool TryGetGeneratedFormalDirection(OrderType order, SemiAutoType step, bool currentColorDown, out int direction)
        {
            direction = step.折弯方向;
            if (!IsTrueFoldStep(step))
                return false;

            if (!TryGetSourceAngleSign(order, step, out bool isPositiveAngle))
                return false;

            direction = ResolvePreviewDirectionFromBoardFace(currentColorDown, isPositiveAngle);
            return true;
        }

        public static int ResolveEffectivePreviewDirection(OrderType order, IReadOnlyList<SemiAutoType> steps, int stepIndex)
        {
            if (stepIndex < 0 || stepIndex >= steps.Count)
                return 0;

            // Generated plans are normalized once in NormalizeSemiAutoStepsForPreview;
            // custom manual plans store the operator-selected direction directly.
            return steps[stepIndex].折弯方向 == 0 ? 0 : 1;
        }

        private static int ResolvePreviewDirectionFromBoardFace(bool currentColorDown, bool isPositiveAngle)
        {
            return currentColorDown == isPositiveAngle ? 1 : 0;
        }

        private static bool TryGetSourceAngleSign(OrderType order, SemiAutoType step, out bool isPositiveAngle)
        {
            isPositiveAngle = false;
            int angleIndex = GetSourceAngleIndexForStep(order, step);
            if (angleIndex < 0)
                return false;

            double originalAngle = order.lengAngle[angleIndex].Angle;
            if (Math.Abs(originalAngle) < 0.001)
                return false;

            isPositiveAngle = originalAngle > 0;
            return true;
        }

        private static int GetSourceAngleIndexForStep(OrderType order, SemiAutoType step)
        {
            if (!IsTrueFoldStep(step))
                return -1;

            int longAngleIndex = step.长角序号;
            if (longAngleIndex < 0 || longAngleIndex >= order.lengAngle.Length)
                return -1;

            if (longAngleIndex == 0 || longAngleIndex == 99)
                return longAngleIndex;

            // 长角序号是被消耗的实体边；反向进给时该边在前一个图形点折弯。
            int angleIndex = step.坐标序号 == longAngleIndex - 1
                ? longAngleIndex
                : longAngleIndex + 1;
            return angleIndex >= 0 && angleIndex < order.lengAngle.Length ? angleIndex : -1;
        }

        private static bool IsTrueFoldStep(SemiAutoType step)
        {
            return step.行动类型 == SemiAutoActionFold && !IsLegacySemiAutoPlaceholder(step);
        }

        private static bool DoesStepExecutePreviewFlip(IReadOnlyList<SemiAutoType> steps, int currentIndex)
        {
            if (currentIndex < 0 || currentIndex >= steps.Count)
                return false;

            if (steps[currentIndex].行动类型 == SemiAutoActionFlip)
                return true;

            return ShouldApplyImplicitFlipAfterStep(steps, currentIndex);
        }

        private static bool ShouldApplyImplicitFlipAfterStep(IReadOnlyList<SemiAutoType> steps, int currentIndex)
        {
            if (currentIndex < 0 || currentIndex >= steps.Count - 1)
                return false;

            SemiAutoType current = steps[currentIndex];
            if (!CanImplicitlyFlip(current.行动类型))
                return false;

            if (steps[currentIndex + 1].行动类型 == SemiAutoActionFlip)
                return false;

            return current.内外选择 != steps[currentIndex + 1].内外选择;
        }

        public static void PackSemiAutoStepsToPlc(IReadOnlyList<SemiAutoType> steps, short[] target)
        {
            Array.Clear(target, 0, target.Length);

            int maxSteps = Math.Min(steps.Count, target.Length / 10);
            for (int i = 0; i < maxSteps; i++)
            {
                PackSemiAutoStep(steps, i, target);
            }
        }

        private static bool TryResolveGeneratedEndSquashDirection(
            OrderType order,
            SemiAutoType step,
            bool currentColorDown,
            out int direction)
        {
            direction = step.折弯方向;
            int edgeIndex = step.长角序号;
            if (edgeIndex != 0 && edgeIndex != 99)
                return false;

            LengAngle edge = order.lengAngle[edgeIndex];
            if (!IsSquashEndAngle(edge.Angle))
                return false;

            if (!IsLegacySemiAutoPlaceholder(step) && !IsSemiAutoSquashAction(step.行动类型))
                return false;

            direction = ResolveSquashDirectionFromEdge(edge, currentColorDown);
            return true;
        }

        public static bool TryPackSemiAutoPlanForPlc(
            IReadOnlyList<SemiAutoType> steps,
            short[] legacyTarget,
            short[] extensionTarget,
            IReadOnlyList<short> plcStatus,
            short downloadToken,
            out string errorMessage)
        {
            bool requiresMidSquashCapability = steps.Any(step => step.挤压方式 == SquashMode.Mid);
            if (requiresMidSquashCapability && !HasMidSquashPlcCapability(plcStatus))
            {
                Array.Clear(legacyTarget, 0, legacyTarget.Length);
                Array.Clear(extensionTarget, 0, extensionTarget.Length);
                errorMessage = Strings.Get("AutoView.Protocol.MidSquashCapabilityMissing");
                return false;
            }

            if (!TryPackSemiAutoExtension(steps, extensionTarget, downloadToken, out errorMessage))
            {
                Array.Clear(legacyTarget, 0, legacyTarget.Length);
                return false;
            }

            PackSemiAutoStepsToPlc(steps, legacyTarget);
            errorMessage = "";
            return true;
        }

        public static bool HasMidSquashPlcCapability(IReadOnlyList<short> plcStatus)
        {
            return plcStatus != null
                && plcStatus.Count >= 2
                && plcStatus[0] == SemiAutoProtocolMagic
                && plcStatus[1] >= SemiAutoProtocolVersion;
        }

        public static bool TryPackSemiAutoExtension(
            IReadOnlyList<SemiAutoType> steps,
            short[] target,
            short downloadToken,
            out string errorMessage)
        {
            Array.Clear(target, 0, target.Length);
            if (target.Length < SemiAutoProtocolExtensionLength)
            {
                errorMessage = Strings.Format(
                    "AutoView.Protocol.ExtensionLengthInsufficient",
                    SemiAutoProtocolExtensionLength,
                    target.Length);
                return false;
            }

            if (steps.Count > SemiAutoProtocolMaxSteps)
            {
                errorMessage = Strings.Format(
                    "AutoView.Protocol.StepCapacityExceeded",
                    steps.Count,
                    SemiAutoProtocolMaxSteps);
                return false;
            }

            target[0] = SemiAutoProtocolMagic;
            target[1] = SemiAutoProtocolVersion;
            target[2] = (short)steps.Count;
            target[3] = downloadToken;

            short activeMidGroup = 0;
            short nextMidGroup = 1;
            for (int i = 0; i < steps.Count; i++)
            {
                SemiAutoType step = steps[i];
                short mode = SemiAutoProtocolModeLegacy;
                short stage = SemiAutoProtocolStageNone;
                short group = 0;

                if (step.挤压方式 == SquashMode.Mid)
                {
                    mode = SemiAutoProtocolModeMidSquash;
                    if (step.行动类型 == SemiAutoActionFold && IsLegacySemiAutoPlaceholder(step))
                    {
                        activeMidGroup = nextMidGroup++;
                        stage = SemiAutoProtocolStageMidPreform;
                    }
                    else if (step.行动类型 == SemiAutoActionSquash && activeMidGroup > 0)
                    {
                        stage = SemiAutoProtocolStageMidSquash;
                    }
                    else
                    {
                        errorMessage = Strings.Format(
                            "AutoView.Protocol.MidSquashStageInvalid",
                            i + 1);
                        Array.Clear(target, 0, target.Length);
                        return false;
                    }

                    group = activeMidGroup;
                    if (stage == SemiAutoProtocolStageMidSquash)
                        activeMidGroup = 0;
                }

                int baseIndex = SemiAutoProtocolHeaderLength + i * SemiAutoProtocolFieldsPerStep;
                target[baseIndex] = mode;
                target[baseIndex + 1] = stage;
                target[baseIndex + 2] = group;
            }

            if (activeMidGroup != 0)
            {
                errorMessage = Strings.Get("AutoView.Protocol.MidSquashFinalStageMissing");
                Array.Clear(target, 0, target.Length);
                return false;
            }

            errorMessage = "";
            return true;
        }

        private static void PackSemiAutoStep(IReadOnlyList<SemiAutoType> steps, int index, short[] target)
        {
            SemiAutoType step = steps[index];
            int actionType = NormalizeSemiAutoActionType(step.行动类型);
            int baseIndex = index * 10;

            target[baseIndex + 0] = (short)actionType;
            target[baseIndex + 1] = (short)step.折弯方向;

            if (actionType == SemiAutoActionSlit)
            {
                target[baseIndex + 2] = (short)Math.Round(SemiAutoSlitSentinelAngle * 10.0);
                target[baseIndex + 3] = 0;
            }
            else if (IsSemiAutoSquashAction(actionType))
            {
                target[baseIndex + 2] = SemiAutoPlcSquashAngleCode;
                target[baseIndex + 3] = (short)Math.Round(step.回弹值);
            }
            else if (actionType == SemiAutoActionFlip)
            {
                target[baseIndex + 2] = SemiAutoPlcFlipAngleCode;
                target[baseIndex + 3] = 0;
            }
            else if (IsLegacySemiAutoPlaceholder(step))
            {
                target[baseIndex + 2] = SemiAutoPlcLegacyPlaceholderAngleCode;
                target[baseIndex + 3] = 0;
            }
            else
            {
                target[baseIndex + 2] = (short)Math.Round(step.折弯角度 * 10.0);
                target[baseIndex + 3] = (short)Math.Round(step.回弹值 * 10.0);
            }

            target[baseIndex + 4] = (short)Math.Round(step.后挡位置 * 10.0);
            target[baseIndex + 5] = (short)step.抓取类型;
            target[baseIndex + 6] = (short)step.松开高度;
            target[baseIndex + 7] = (short)step.翻板收缩值;
            // 重新抓取仅反映步骤表字段（操作员外加）；不再用侧别变化自动置位。
            target[baseIndex + 8] = (short)(step.重新抓取 != 0 ? 1 : 0);
            target[baseIndex + 9] = (short)Math.Round(step.锥度斜率);
        }

        public List<SemiAutoType> BuildExecutionSemiAutoSteps()
        {
            List<SemiAutoType> baseSteps = new List<SemiAutoType>(CurtOrder.lstSemiAuto);
            return BuildExecutionSemiAutoSteps(baseSteps);
        }

        internal IReadOnlyList<SemiAutoType> GetManualPageDisplaySteps()
        {
            // 分切等生产动作不写入正式折弯计划；方案确认下发后，手动页每次重建时
            // 都从正式计划重新派生执行步骤，避免页面切换后丢失首个分切步骤。
            return hasConfirmedSentPlan
                ? BuildExecutionSemiAutoSteps(CurtOrder.lstSemiAuto)
                : CurtOrder.lstSemiAuto;
        }

        public List<SemiAutoType> BuildExecutionSemiAutoSteps(IReadOnlyList<SemiAutoType> formalSteps)
        {
            List<SemiAutoType> baseSteps = new List<SemiAutoType>(formalSteps);
            if (baseSteps.Count <= 0)
                return baseSteps;

            List<SemiAutoType> executionSteps = new List<SemiAutoType>(baseSteps);

            if (TryGetInlineSlitPlan(out InlineSlitPlan inlinePlan))
            {
                if (TryBuildInlineSlitSequence(baseSteps, inlinePlan, out List<SemiAutoType> inlineSequence))
                    executionSteps = inlineSequence;
            }
            else if (CurtOrder.isTaper)
            {
                if (baseSteps[0].行动类型 != SemiAutoActionSlit)
                    executionSteps.Insert(0, CreateLeadingSlitExecutionStep(baseSteps[0]));
            }

            // 旧配方或手动换序可能只保存了侧别变化；下发 PLC 前必须物化为显式翻面步骤。
            EnsureExplicitFlipSteps(executionSteps);
            ApplyExecutionTaperData(executionSteps);
            NormalizeSemiAutoStepSequence(executionSteps);
            return executionSteps;
        }

        private SemiAutoType CreateLeadingSlitExecutionStep(SemiAutoType firstStep)
        {
            return new SemiAutoType
            {
                行动类型 = SemiAutoActionSlit,
                折弯方向 = 0,
                折弯角度 = SemiAutoSlitSentinelAngle,
                回弹值 = SemiAutoSlitSentinelSpringBack,
                后挡位置 = RoundBackGaugePosition(CurtOrder.Width),
                抓取类型 = 1,
                松开高度 = 0,
                翻板收缩值 = GetDefaultSemiAutoRetractValue(),
                重新抓取 = 0,
                is色下 = firstStep.is色下,
                锥度斜率 = 0,
                操作提示 = 0,
                内外选择 = firstStep.内外选择,
                长角序号 = -1,
                坐标序号 = firstStep.坐标序号
            };
        }

        private void ApplyExecutionTaperData(List<SemiAutoType> steps)
        {
            ApplyTaperDataToSteps(CurtOrder, steps);
        }

        private static void ApplyTaperDataToSteps(OrderType order, List<SemiAutoType> steps)
        {
            if (steps.Count <= 0)
                return;

            if (!order.isTaper || order.TaperLength == 0)
            {
                for (int i = 0; i < steps.Count; i++)
                {
                    SemiAutoType step = steps[i];
                    step.锥度斜率 = 0;
                    steps[i] = step;
                }
                return;
            }

            double remainingLength = order.Width;
            double remainingTaperWidth = CalculateRemainingTaperWidth(order);
            HashSet<int> consumedLongAngles = new HashSet<int>();

            for (int i = 0; i < steps.Count; i++)
            {
                SemiAutoType step = steps[i];
                int longAngleIndex = step.长角序号;
                if (longAngleIndex >= 0
                    && longAngleIndex < order.lengAngle.Length
                    && DoesStepConsumeTaperWidth(step)
                    && !consumedLongAngles.Contains(longAngleIndex))
                {
                    LengAngle longAngle = order.lengAngle[longAngleIndex];
                    bool canConsume = longAngleIndex == 0 || longAngleIndex == 99
                        ? longAngle.Length > 0 && longAngle.Angle > 0
                        : longAngle.Length > 0;
                    if (canConsume)
                    {
                        remainingLength -= longAngle.Length;
                        remainingTaperWidth -= longAngle.TaperWidth;
                        consumedLongAngles.Add(longAngleIndex);
                    }
                }

                step.锥度斜率 = (order.TaperLength == 0)
                    ? 0
                    : (remainingTaperWidth - remainingLength) / order.TaperLength * 100000;
                steps[i] = step;
            }
        }

        private static bool DoesStepConsumeTaperWidth(SemiAutoType step)
        {
            return step.行动类型 == SemiAutoActionFold
                || IsSemiAutoSquashAction(step.行动类型);
        }

        private static double CalculateRemainingTaperWidth(OrderType order)
        {
            double total = 0;
            for (int i = 0; i < order.lengAngle.Length; i++)
            {
                bool isHeadOrTail = i == 0 || i == order.lengAngle.Length - 1;
                if (isHeadOrTail)
                {
                    if (order.lengAngle[i].Length > 0 && order.lengAngle[i].Angle > 0)
                        total += order.lengAngle[i].TaperWidth;
                }
                else if (order.lengAngle[i].Length > 0)
                {
                    total += order.lengAngle[i].TaperWidth;
                }
            }

            return total;
        }

        private static void NormalizeSemiAutoStepSequence(List<SemiAutoType> steps)
        {
            for (int i = 0; i < steps.Count; i++)
            {
                SemiAutoType step = steps[i];
                step.折弯序号 = i + 1;
                steps[i] = step;
            }
        }

        private static bool IsLegacyAngle(double value, double target)
        {
            return Math.Abs(value - target) < 0.001;
        }

        public static double RoundBackGaugePosition(double value)
        {
            return Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }

        public static double CalculateOrderWidth(IReadOnlyList<LengAngle> lengAngles)
        {
            if (lengAngles == null || lengAngles.Count <= 0)
                return 0;

            double width = 0;
            for (int i = 0; i < lengAngles.Count; i++)
            {
                bool isHeadOrTail = (i == 0 || i == lengAngles.Count - 1);
                if (isHeadOrTail)
                {
                    if (lengAngles[i].Length > 0 && lengAngles[i].Angle > 0)
                        width += lengAngles[i].Length;
                }
                else
                {
                    width += lengAngles[i].Length;
                }
            }

            return RoundBackGaugePosition(width);
        }

        public static void RecalculateBackGaugePositionsByCurrentProfile(ref OrderType order)
        {
            if (order.lstSemiAuto.Count <= 0 || order.pxList.Count <= 0)
                return;

            List<PointF> currentProfile = CloneCurrentProfile(order.pxList);
            // 物理轮廓（平板起步、已执行折弯真正折起）：推动步后挡需要它判定
            // 折弯线到“物理平面终点”（第一处已折起折弯）的平直段，已折起部分不计入。
            List<PointF>? physicalProfile = BuildFlatPhysicalProfile(order.pxList);
            for (int i = 0; i < order.lstSemiAuto.Count; i++)
            {
                SemiAutoType step = order.lstSemiAuto[i];
                int anchorIndex = GetValidAnchorIndex(step.坐标序号, currentProfile.Count);
                double baseBackGauge = CalcBackGaugeByCurrentProfile(order, order.lstSemiAuto, i, currentProfile, physicalProfile, step, anchorIndex);
                step.后挡位置 = CalcStepBackGaugePosition(step, baseBackGauge);
                order.lstSemiAuto[i] = step;

                ApplyCanonicalGeometryStep(currentProfile, step, anchorIndex);
                if (physicalProfile != null)
                    ApplyPhysicalGeometryStep(physicalProfile, step, anchorIndex);
                if (ShouldApplyCanonicalFlipAfterStep(order.lstSemiAuto, i))
                {
                    FlipProfile(currentProfile);
                    if (physicalProfile != null)
                        FlipProfile(physicalProfile);
                }
            }
        }

        public static List<PointF> BuildSemiAutoGeometrySnapshot(OrderType order, int appliedStepCount)
        {
            if (order.lstSemiAuto.Count <= 0 || order.pxList.Count <= 0)
                return new List<PointF>();

            List<PointF> currentProfile = CloneCurrentProfile(order.pxList);
            int clampedCount = Math.Clamp(appliedStepCount, 0, order.lstSemiAuto.Count);
            for (int i = 0; i < clampedCount; i++)
            {
                SemiAutoType step = order.lstSemiAuto[i];
                int anchorIndex = GetValidAnchorIndex(step.坐标序号, currentProfile.Count);
                ApplyCanonicalGeometryStep(currentProfile, step, anchorIndex);
                if (ShouldApplyCanonicalFlipAfterStep(order.lstSemiAuto, i))
                    FlipProfile(currentProfile);
            }

            return currentProfile;
        }

        public static bool ResolveFlatSideIsLeft(List<PointF> profile, SemiAutoType step, int anchorIndex)
        {
            return IsFlatSideLeft(profile, anchorIndex, step.后挡位置);
        }

        private static List<PointF> CloneCurrentProfile(IReadOnlyList<PointF> source)
        {
            List<PointF> profile = new List<PointF>(source.Count);
            for (int i = 0; i < source.Count; i++)
                profile.Add(source[i]);
            return profile;
        }

        private static int GetValidAnchorIndex(int anchorIndex, int pointCount)
        {
            if (pointCount <= 0)
                return 0;
            if (anchorIndex < 0)
                return 0;
            if (anchorIndex >= pointCount)
                return pointCount - 1;
            return anchorIndex;
        }

        private static double CalcBackGaugeByCurrentProfile(
            OrderType order,
            IReadOnlyList<SemiAutoType> steps,
            int stepIndex,
            IReadOnlyList<PointF> profile,
            IReadOnlyList<PointF>? physicalProfile,
            SemiAutoType step,
            int anchorIndex)
        {
            if (profile.Count <= 0)
                return 0;

            if (TryCalcSquashBaseBackGauge(order, steps, stepIndex, step, out double squashBackGauge))
                return RoundBackGaugePosition(squashBackGauge);

            bool referenceSideIsLowerIndex = step.内外选择 == 1;
            if (step.抓取类型 == SemiAutoGripPush)
            {
                // 推动后挡优先取局部送料坐标中真正外露、首先接触后挡的平行末端段。
                // 没有合法末端接触面时，回退为折弯线沿参考侧到第一处已折折点的平直段。
                if (physicalProfile != null)
                {
                    int physicalAnchorIndex = GetValidAnchorIndex(step.坐标序号, physicalProfile.Count);
                    if (TryGetReferenceSideParallelOffsetTerminalRun(
                            physicalProfile,
                            physicalAnchorIndex,
                            referenceSideIsLowerIndex,
                            out double terminalContactRun)
                        && IsSemiAutoGripValidForRemainingLength(SemiAutoGripPush, terminalContactRun))
                    {
                        return RoundBackGaugePosition(terminalContactRun);
                    }

                    double flatRun = GetReferenceSideFlatRunFromAnchor(
                        physicalProfile,
                        physicalAnchorIndex,
                        referenceSideIsLowerIndex);
                    if (IsSemiAutoGripValidForRemainingLength(SemiAutoGripPush, flatRun))
                        return RoundBackGaugePosition(flatRun);
                }

                // 无物理轮廓（或平直段退化到小于后挡最小位置）时回退：
                // 先按规范轮廓“前进边求和”，再落到折点距离/侧路径长度等后备算法。
                if (TryCalcPushBackGaugeByForwardEdges(profile, anchorIndex, referenceSideIsLowerIndex, out double pushBackGauge)
                    && IsSemiAutoGripValidForRemainingLength(SemiAutoGripPush, pushBackGauge))
                {
                    return RoundBackGaugePosition(pushBackGauge);
                }
            }

            if (ShouldUseProjectedBackGaugeForStep(steps, stepIndex)
                && TryCalcProjectedBackGaugeByCurrentProfile(profile, step, anchorIndex, referenceSideIsLowerIndex, out double projectedBackGauge))
            {
                return RoundBackGaugePosition(projectedBackGauge);
            }

            if (TryCalcBackGaugeByFoldPointDistance(order, profile.Count, anchorIndex, referenceSideIsLowerIndex, out double backGauge))
                return RoundBackGaugePosition(backGauge);

            return RoundBackGaugePosition(GetSidePathLength(profile, anchorIndex, referenceSideIsLowerIndex));
        }

        // 推动方式(抓取类型=0)下,后挡 = 推动侧路径中与"折弯点到端点净位移"同向(点积>0)的边长之和。
        // 板材凹槽的回退边(与净前进方向相反)不计入后挡,因为后挡料只推前进方向的板材。
        private static bool TryCalcPushBackGaugeByForwardEdges(
            IReadOnlyList<PointF> profile,
            int anchorIndex,
            bool referenceSideIsLowerIndex,
            out double backGauge)
        {
            backGauge = 0;
            if (profile.Count <= 1)
                return false;

            int endIndex = referenceSideIsLowerIndex ? 0 : profile.Count - 1;
            if (endIndex == anchorIndex)
                return false;

            double netX = profile[endIndex].X - profile[anchorIndex].X;
            double netY = profile[endIndex].Y - profile[anchorIndex].Y;
            if (Math.Abs(netX) < 0.001 && Math.Abs(netY) < 0.001)
                return false;

            if (referenceSideIsLowerIndex)
            {
                for (int i = anchorIndex; i > 0; i--)
                {
                    double dx = profile[i - 1].X - profile[i].X;
                    double dy = profile[i - 1].Y - profile[i].Y;
                    if (dx * netX + dy * netY > 0)
                        backGauge += Math.Sqrt(dx * dx + dy * dy);
                }
            }
            else
            {
                for (int i = anchorIndex; i < profile.Count - 1; i++)
                {
                    double dx = profile[i + 1].X - profile[i].X;
                    double dy = profile[i + 1].Y - profile[i].Y;
                    if (dx * netX + dy * netY > 0)
                        backGauge += Math.Sqrt(dx * dx + dy * dy);
                }
            }

            return backGauge > 0.001;
        }

        private static bool TryCalcSquashBaseBackGauge(
            OrderType order,
            IReadOnlyList<SemiAutoType> steps,
            int stepIndex,
            SemiAutoType step,
            out double backGauge)
        {
            backGauge = 0;
            if (!IsSquashBackGaugeStep(step)
                || !TryGetSquashEdgeIndex(order, step, out int currentEdgeIndex))
            {
                return false;
            }

            double width = order.Width > 0 ? order.Width : CalculateOrderWidth(order.lengAngle);
            if (width <= 0)
                return false;

            HashSet<int> processedEdgeIndices = new();
            double processedSquashLength = 0;
            int lastIndex = Math.Min(stepIndex, steps.Count - 1);
            for (int i = 0; i <= lastIndex; i++)
            {
                SemiAutoType candidate = steps[i];
                if (!IsSquashBackGaugeStep(candidate)
                    || !TryGetSquashEdgeIndex(order, candidate, out int edgeIndex)
                    || !processedEdgeIndices.Add(edgeIndex))
                {
                    continue;
                }

                processedSquashLength += Math.Max(0, order.lengAngle[edgeIndex].Length);
            }

            if (!processedEdgeIndices.Contains(currentEdgeIndex))
                return false;

            backGauge = Math.Max(0, width - processedSquashLength);
            return true;
        }

        private static bool IsSquashBackGaugeStep(SemiAutoType step)
        {
            return IsSemiAutoSquashAction(step.行动类型) || IsLegacySemiAutoPlaceholder(step);
        }

        private static bool TryGetSquashEdgeIndex(OrderType order, SemiAutoType step, out int edgeIndex)
        {
            edgeIndex = step.长角序号;
            if (edgeIndex != 0 && edgeIndex != 99)
            {
                // 中间/双挤压：长角序号直接为中段边号 1..98
                if (edgeIndex > 0
                    && edgeIndex < 99
                    && order.lengAngle != null
                    && edgeIndex < order.lengAngle.Length
                    && order.lengAngle[edgeIndex].Length > 0
                    && (IsSpecialSquashMode(step.挤压方式) || IsSpecialSquashEdge(order.lengAngle[edgeIndex])))
                {
                    return true;
                }

                if (step.坐标序号 <= 0)
                    edgeIndex = 0;
                else if (order.pxList.Count > 0 && step.坐标序号 >= order.pxList.Count - 1)
                    edgeIndex = 99;
                else
                    return false;
            }

            if (order.lengAngle == null
                || edgeIndex < 0
                || edgeIndex >= order.lengAngle.Length
                || order.lengAngle[edgeIndex].Length <= 0)
            {
                return false;
            }

            return true;
        }

        private static bool ShouldUseProjectedBackGaugeForStep(IReadOnlyList<SemiAutoType> steps, int currentIndex)
        {
            if (currentIndex < 0 || currentIndex >= steps.Count)
                return false;
            if (!IsTrueFoldStep(steps[currentIndex]))
                return false;

            for (int i = currentIndex + 1; i < steps.Count; i++)
            {
                if (IsTrueFoldStep(steps[i]))
                    return false;
            }

            return true;
        }

        private static bool TryCalcProjectedBackGaugeByCurrentProfile(
            IReadOnlyList<PointF> profile,
            SemiAutoType step,
            int anchorIndex,
            bool referenceSideIsLowerIndex,
            out double backGauge)
        {
            backGauge = 0;
            if (profile.Count <= 1)
                return false;

            int referenceIndex = GetProjectedBackGaugeReferenceIndex(
                profile.Count,
                anchorIndex,
                referenceSideIsLowerIndex,
                step.抓取类型);
            if (referenceIndex == anchorIndex)
                return false;

            int feedSideNeighborIndex = referenceSideIsLowerIndex
                ? anchorIndex - 1
                : anchorIndex + 1;
            if (feedSideNeighborIndex < 0 || feedSideNeighborIndex >= profile.Count)
                return false;

            PointF anchor = profile[anchorIndex];
            double axisX = profile[feedSideNeighborIndex].X - anchor.X;
            double axisY = profile[feedSideNeighborIndex].Y - anchor.Y;
            double axisLength = Math.Sqrt(axisX * axisX + axisY * axisY);
            if (axisLength < 0.001)
                return false;

            // 后挡距离应沿当前送料参考边量取；屏幕 X 轴只在该参考边恰好水平时才等价。
            axisX /= axisLength;
            axisY /= axisLength;
            double referenceX = profile[referenceIndex].X - anchor.X;
            double referenceY = profile[referenceIndex].Y - anchor.Y;
            backGauge = Math.Abs(referenceX * axisX + referenceY * axisY);
            return true;
        }

        private static int GetProjectedBackGaugeReferenceIndex(
            int pointCount,
            int anchorIndex,
            bool referenceSideIsLowerIndex,
            int gripType)
        {
            int clampedAnchor = GetValidAnchorIndex(anchorIndex, pointCount);
            if (pointCount <= 1)
                return clampedAnchor;

            if (gripType == 0)
            {
                int neighborIndex = referenceSideIsLowerIndex
                    ? clampedAnchor - 1
                    : clampedAnchor + 1;
                return GetValidAnchorIndex(neighborIndex, pointCount);
            }

            return referenceSideIsLowerIndex ? 0 : pointCount - 1;
        }

        private static bool TryCalcBackGaugeByFoldPointDistance(
            OrderType order,
            int pointCount,
            int anchorIndex,
            bool referenceSideIsLowerIndex,
            out double backGauge)
        {
            backGauge = 0;
            if (order.lengAngle == null || order.lengAngle.Length <= 1 || pointCount <= 1)
                return false;

            int maxAnchorIndex = Math.Min(pointCount - 1, order.lengAngle.Length - 1);
            if (maxAnchorIndex <= 0)
                return false;

            int clampedAnchor = GetValidAnchorIndex(anchorIndex, maxAnchorIndex + 1);
            double distanceFromLowerReference = 0;
            for (int i = 1; i <= clampedAnchor; i++)
                distanceFromLowerReference += Math.Max(0, order.lengAngle[i].Length);

            double width = order.Width > 0 ? order.Width : CalculateOrderWidth(order.lengAngle);
            if (width <= 0)
            {
                for (int i = 1; i <= maxAnchorIndex; i++)
                    width += Math.Max(0, order.lengAngle[i].Length);
            }

            if (width <= 0)
                return false;

            backGauge = referenceSideIsLowerIndex
                ? distanceFromLowerReference
                : width - distanceFromLowerReference;
            if (backGauge < 0)
                backGauge = 0;

            return true;
        }

        private static double CalcStepBackGaugePosition(SemiAutoType step, double baseBackGauge)
        {
            return RoundBackGaugePosition(baseBackGauge + GetSquashBackGaugeCompensation(step.行动类型, step.折弯方向));
        }

        // 挤压步的后挡补偿，来自机器参数表:
        // Hmi_rArray[115/116]=压死边(向上/向下), Hmi_rArray[118/119]=压开边(向上/向下)。
        public static double GetSquashBackGaugeCompensation(int actionType, int squashDirection)
        {
            if (actionType == SemiAutoActionSquash)
                return (squashDirection == 0) ? Hmi_rArray[115] : Hmi_rArray[116];
            if (actionType == SemiAutoActionOpenSquash)
                return (squashDirection == 0) ? Hmi_rArray[118] : Hmi_rArray[119];
            return 0;
        }

        private static void RotateProfileSide(List<PointF> profile, int anchorIndex, double angle, bool rotateLeftSide)
        {
            if (profile.Count <= 0)
                return;

            PointF center = profile[anchorIndex];
            if (rotateLeftSide)
            {
                for (int i = 0; i < anchorIndex; i++)
                    profile[i] = RotatePoint(center, profile[i], angle);
            }
            else
            {
                for (int i = anchorIndex + 1; i < profile.Count; i++)
                    profile[i] = RotatePoint(center, profile[i], angle);
            }
        }

        private static PointF RotatePoint(PointF center, PointF point, double angle)
        {
            double radians = angle * Math.PI / 180.0;
            double x = (point.X - center.X) * Math.Cos(radians) + (point.Y - center.Y) * Math.Sin(radians) + center.X;
            double y = -(point.X - center.X) * Math.Sin(radians) + (point.Y - center.Y) * Math.Cos(radians) + center.Y;
            return new PointF((float)x, (float)y);
        }

        private static void ApplyCanonicalGeometryStep(List<PointF> profile, SemiAutoType step, int anchorIndex)
        {
            if (step.行动类型 == SemiAutoActionFold)
            {
                double foldAngle = IsLegacySemiAutoPlaceholder(step) ? 30.0 : step.折弯角度;
                double rotateAngle = (step.折弯方向 == 0) ? (180.0 + foldAngle) : (180.0 - foldAngle);
                bool rotateLowerIndexSide = step.内外选择 == 0;
                RotateProfileSide(profile, anchorIndex, rotateAngle, rotateLowerIndexSide);
            }
            else if (step.行动类型 == SemiAutoActionFlip)
            {
                FlipProfile(profile);
            }
        }

        private static bool ShouldApplyCanonicalFlipAfterStep(IReadOnlyList<SemiAutoType> steps, int currentIndex)
        {
            return DoesStepExecutePreviewFlip(steps, currentIndex)
                && steps[currentIndex].行动类型 != SemiAutoActionFlip;
        }

        private static bool IsFlatSideLeft(IReadOnlyList<PointF> profile, int pivotIndex, double targetFlatLength)
        {
            float leftLength = GetSidePathLength(profile, pivotIndex, true);
            float rightLength = GetSidePathLength(profile, pivotIndex, false);

            double leftDelta = Math.Abs(leftLength - targetFlatLength);
            double rightDelta = Math.Abs(rightLength - targetFlatLength);
            if (Math.Abs(leftDelta - rightDelta) < 0.01)
                return leftLength >= rightLength;

            return leftDelta <= rightDelta;
        }

        private static float GetSidePathLength(IReadOnlyList<PointF> profile, int pivotIndex, bool leftSide)
        {
            if (profile.Count <= 1)
                return 0f;

            float length = 0f;
            if (leftSide)
            {
                for (int i = pivotIndex; i > 0; i--)
                    length += GetSegmentLength(profile[i], profile[i - 1]);
            }
            else
            {
                for (int i = pivotIndex; i < profile.Count - 1; i++)
                    length += GetSegmentLength(profile[i], profile[i + 1]);
            }

            return length;
        }

        private static float GetSegmentLength(PointF p1, PointF p2)
        {
            return (float)Math.Sqrt(
                Math.Pow(p2.X - p1.X, 2) +
                Math.Pow(p2.Y - p1.Y, 2));
        }

        private static void FlipProfile(List<PointF> profile)
        {
            if (profile.Count <= 0)
                return;

            float minX = profile[0].X, maxX = profile[0].X;
            float minY = profile[0].Y, maxY = profile[0].Y;
            for (int i = 1; i < profile.Count; i++)
            {
                PointF p = profile[i];
                if (p.X < minX) minX = p.X;
                if (p.X > maxX) maxX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.Y > maxY) maxY = p.Y;
            }

            PointF center = new PointF((minX + maxX) / 2f, (minY + maxY) / 2f);
            for (int i = 0; i < profile.Count; i++)
                profile[i] = RotatePoint(center, profile[i], 180.0);
        }

        private List<FoldSequenceCandidate> BuildStandardFoldCandidates(SemiAutoGenerationContext context)
        {
            FoldShapeProfile shape = new FoldShapeProfile(CurtOrder, context);
            List<FoldSequenceCandidate> candidates = new List<FoldSequenceCandidate>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);

            AddStandardFoldCandidate(candidates, seen, shape, "StandardFoldStrategy", context.IsReverse, context.IsColorDown);
            AddStandardFoldCandidate(candidates, seen, shape, "OppositeOrderStrategy", !context.IsReverse, context.IsColorDown);
            AddStandardFoldCandidate(candidates, seen, shape, "OppositeColorSideStrategy", context.IsReverse, !context.IsColorDown);
            AddStandardFoldCandidate(candidates, seen, shape, "OppositeOrderColorSideStrategy", !context.IsReverse, !context.IsColorDown);

            // 规则 15：连续三次同向折是需要重排的良好信号 → 追加"中间折移到最后"的候选（独立于碰撞模型）。
            // 仅对未标记 需翻面 的敞口件启用：盒形/闭合件靠翻面成型，且现有碰撞模型无法否决盒形无翻面，
            // 若在此类件上放出无翻面重排会被误收为可行，故由 需翻面 标记兜底关闭。
            if (!context.RequiresFlip)
                AddThreeConsecutiveSameDirectionReorderCandidates(candidates, seen, shape);

            // 敞口件（未标需翻面）已有无翻面可行方案时：禁止再跑重排/有界搜索塞翻面方案。
            // 双向机交替上下折（如 20240801 阶梯件）应顺序改折弯方向，不应被搜索「热衷翻面」。
            if (!context.RequiresFlip && candidates.Any(candidate => candidate.IsFeasible && candidate.FlipCount == 0))
                return candidates;

            // 4 个标准候选全部硬失败 → 相邻交换 → 仍全失败则有界搜索。
            // 已有可行方案但最优软罚超阈 → 先相邻交换，软罚仍超阈再有界搜索（路线 B 质量触发）。
            if (!candidates.Any(candidate => candidate.IsFeasible))
            {
                AddReorderedFoldCandidates(candidates, seen, shape);
                if (!candidates.Any(candidate => candidate.IsFeasible)
                    || ShouldLaunchBoundedSearchForPoorQuality(GetBestFeasibleSoftPenaltyCount(candidates)))
                {
                    AddBoundedEdgeSearchCandidates(candidates, seen, shape, context);
                }
            }
            else if (ShouldLaunchBoundedSearchForPoorQuality(GetBestFeasibleSoftPenaltyCount(candidates)))
            {
                AddReorderedFoldCandidates(candidates, seen, shape);
                if (ShouldLaunchBoundedSearchForPoorQuality(GetBestFeasibleSoftPenaltyCount(candidates)))
                    AddBoundedEdgeSearchCandidates(candidates, seen, shape, context);
            }

            return candidates;
        }

        /// <summary>
        /// 最优可行方案软罚次数达到阈值时启动有界搜索（与翻面扣分无关）。
        /// </summary>
        public static bool ShouldLaunchBoundedSearchForPoorQuality(int bestFeasibleSoftPenaltyCount)
        {
            return bestFeasibleSoftPenaltyCount >= BoundedEdgeSearchPoorQualitySoftPenaltyThreshold;
        }

        private static int GetBestFeasibleSoftPenaltyCount(IEnumerable<FoldSequenceCandidate> candidates)
        {
            FoldSequenceCandidate? best = candidates
                .Where(candidate => candidate.IsFeasible)
                .OrderBy(candidate => candidate.ScorePenalty)
                .ThenByDescending(candidate => candidate.HabitScore)
                .FirstOrDefault();
            return best?.SoftPenaltyCount ?? 0;
        }

        private void AddReorderedFoldCandidates(
            List<FoldSequenceCandidate> candidates,
            HashSet<string> seen,
            FoldShapeProfile shape)
        {
            List<FoldSequenceCandidate> baseCandidates = new List<FoldSequenceCandidate>(candidates);
            foreach (FoldSequenceCandidate baseCandidate in baseCandidates)
            {
                for (int i = 0; i < baseCandidate.Steps.Count - 1; i++)
                {
                    if (!IsTrueFoldStep(baseCandidate.Steps[i]) || !IsTrueFoldStep(baseCandidate.Steps[i + 1]))
                        continue;

                    List<SemiAutoType> reorderedSteps = BuildAdjacentSwapSteps(
                        baseCandidate.Steps,
                        i,
                        baseCandidate.IsReverse,
                        baseCandidate.IsColorDown);
                    FoldSequenceCandidate candidate = new FoldSequenceCandidate(
                        $"ReorderStrategy({baseCandidate.StrategyName}:{i + 1}<->{i + 2})",
                        baseCandidate.IsReverse,
                        baseCandidate.IsColorDown,
                        shape,
                        reorderedSteps);
                    AddFoldSequenceCandidate(candidates, seen, candidate);
                }
            }
        }

        // 交换两个相邻折弯步后按当前几何重算派生状态（后挡、色面、翻面提示），
        // 并按当前夹取偏好和物理可夹持性重选夹持；偏好不可行时只做安全降级。
        private List<SemiAutoType> BuildAdjacentSwapSteps(
            IReadOnlyList<SemiAutoType> baseSteps,
            int swapIndex,
            bool isReverse,
            bool isColorDown)
        {
            OrderType candidateOrder = CurtOrder;
            candidateOrder.st逆序 = isReverse;
            candidateOrder.st色下 = isColorDown;
            candidateOrder.isSlitter = false;
            candidateOrder.isTaper = false;
            candidateOrder.边做边分切启用 = false;
            candidateOrder.lstSemiAuto = new List<SemiAutoType>(baseSteps);
            (candidateOrder.lstSemiAuto[swapIndex], candidateOrder.lstSemiAuto[swapIndex + 1]) =
                (candidateOrder.lstSemiAuto[swapIndex + 1], candidateOrder.lstSemiAuto[swapIndex]);

            EnsureExplicitFlipSteps(candidateOrder.lstSemiAuto);
            NormalizeSemiAutoStepsForPreview(candidateOrder, candidateOrder.lstSemiAuto, true);
            StabilizeSemiAutoGripsAndBackGauge(ref candidateOrder);

            return candidateOrder.lstSemiAuto;
        }

        // 规则 15「连续三次同向折 → 中间折放最后」：以物理折弯方向（向上0/向下1）扫描基础候选，
        // 发现长度 ≥3 的极大连续同向段时，把该段"正中间"那条折的步骤移到整个序列末尾，作为独立重排候选。
        // 该信号不依赖碰撞模型；生成的候选仍经可行性与评分统一裁决。
        private void AddThreeConsecutiveSameDirectionReorderCandidates(
            List<FoldSequenceCandidate> candidates,
            HashSet<string> seen,
            FoldShapeProfile shape)
        {
            List<FoldSequenceCandidate> baseCandidates = new List<FoldSequenceCandidate>(candidates);
            foreach (FoldSequenceCandidate baseCandidate in baseCandidates)
            {
                IReadOnlyList<SemiAutoType> steps = baseCandidate.Steps;
                // 仅处理纯折弯的基础候选：翻面/挤压会打断"连续三连"的判定与索引对应。
                if (steps.Count < 3 || steps.Any(step => !IsTrueFoldStep(step)))
                    continue;

                int i = 0;
                while (i < steps.Count)
                {
                    int j = i;
                    while (j + 1 < steps.Count && steps[j + 1].折弯方向 == steps[i].折弯方向)
                        j++;

                    int runLength = j - i + 1;
                    if (runLength >= 3)
                    {
                        int middleIndex = i + runLength / 2;
                        if (middleIndex < steps.Count - 1)
                        {
                            List<SemiAutoType> reorderedSteps = BuildMoveFoldToEndSteps(
                                steps,
                                middleIndex,
                                baseCandidate.IsReverse,
                                baseCandidate.IsColorDown);
                            FoldSequenceCandidate candidate = new FoldSequenceCandidate(
                                $"ThreeSameDirReorder({baseCandidate.StrategyName}:mid{middleIndex + 1}->last)",
                                baseCandidate.IsReverse,
                                baseCandidate.IsColorDown,
                                shape,
                                reorderedSteps);
                            AddFoldSequenceCandidate(candidates, seen, candidate);
                        }
                    }

                    i = j + 1;
                }
            }
        }

        // 把指定折弯步移到序列末尾后按当前几何重算派生状态（后挡、色面、翻面提示、夹持）。
        private List<SemiAutoType> BuildMoveFoldToEndSteps(
            IReadOnlyList<SemiAutoType> baseSteps,
            int moveIndex,
            bool isReverse,
            bool isColorDown)
        {
            OrderType candidateOrder = CurtOrder;
            candidateOrder.st逆序 = isReverse;
            candidateOrder.st色下 = isColorDown;
            candidateOrder.isSlitter = false;
            candidateOrder.isTaper = false;
            candidateOrder.边做边分切启用 = false;
            candidateOrder.lstSemiAuto = new List<SemiAutoType>(baseSteps);
            SemiAutoType moved = candidateOrder.lstSemiAuto[moveIndex];
            candidateOrder.lstSemiAuto.RemoveAt(moveIndex);
            candidateOrder.lstSemiAuto.Add(moved);

            EnsureExplicitFlipSteps(candidateOrder.lstSemiAuto);
            NormalizeSemiAutoStepsForPreview(candidateOrder, candidateOrder.lstSemiAuto, true);
            StabilizeSemiAutoGripsAndBackGauge(ref candidateOrder);

            return candidateOrder.lstSemiAuto;
        }

        private sealed class BoundedEdgeSearchNode
        {
            public BoundedEdgeSearchNode(
                List<SemiAutoType> steps,
                List<int> remainingEdges,
                bool isReverse,
                bool isColorDown,
                double remainingLength,
                double remainingTaperWidth,
                double prefixPenalty)
            {
                Steps = steps;
                RemainingEdges = remainingEdges;
                IsReverse = isReverse;
                IsColorDown = isColorDown;
                RemainingLength = remainingLength;
                RemainingTaperWidth = remainingTaperWidth;
                PrefixPenalty = prefixPenalty;
            }

            public List<SemiAutoType> Steps { get; }
            public List<int> RemainingEdges { get; }
            public bool IsReverse { get; }
            public bool IsColorDown { get; }
            public double RemainingLength { get; }
            public double RemainingTaperWidth { get; }
            public double PrefixPenalty { get; }
        }

        private void AddBoundedEdgeSearchCandidates(
            List<FoldSequenceCandidate> candidates,
            HashSet<string> seen,
            FoldShapeProfile shape,
            SemiAutoGenerationContext context)
        {
            // 中心翻面只适用于紧凑、无挤压的全直角普通件；ATT 等长轮廓和
            // 特殊挤压仍保留已验证的链式搜索，避免改变其几何剪枝行为。
            if (!IsCenterFlipSearchProfile())
            {
                AddReverseStyleBoundedEdgeSearchCandidates(candidates, seen, shape, context);
                return;
            }

            AddGeneralBoundedEdgeSearchCandidates(candidates, seen, shape, context);
        }

        private bool IsCenterFlipSearchProfile()
        {
            if (CurtOrder.lengAngle.Any(IsSpecialSquashEdge))
                return false;

            Dictionary<int, SemiAutoType> steps = BuildBoundedSearchSourceSteps(
                CurtOrder.st逆序,
                CurtOrder.st色下);
            return steps.Count is >= 4 and <= 7
                && steps.Values.All(step => Math.Abs(step.折弯角度 - 90.0) < 0.001);
        }

        private void AddReverseStyleBoundedEdgeSearchCandidates(
            List<FoldSequenceCandidate> candidates,
            HashSet<string> seen,
            FoldShapeProfile shape,
            SemiAutoGenerationContext context)
        {
            List<int> foldableEdges = GetReverseStyleFoldableEdgeIndexes(CurtOrder);
            if (foldableEdges.Count <= 1)
                return;

            int nodesExpanded = 0;
            int added = 0;
            // 优先从逆序放料起步（ATT 末端起始同族），再试其余朝向。
            (bool Reverse, bool ColorDown)[] starts =
            [
                (true, context.IsColorDown),
                (true, !context.IsColorDown),
                (false, context.IsColorDown),
                (false, !context.IsColorDown),
            ];

            foreach ((bool startReverse, bool startColorDown) in starts)
            {
                if (added >= BoundedEdgeSearchMaxCandidates || nodesExpanded >= BoundedEdgeSearchMaxNodes)
                    break;

                List<BoundedEdgeSearchNode> beam =
                [
                    new BoundedEdgeSearchNode(
                        new List<SemiAutoType>(),
                        new List<int>(foldableEdges),
                        startReverse,
                        startColorDown,
                        CurtOrder.Width,
                        CurtOrder.Width,
                        0)
                ];

                while (beam.Count > 0 && added < BoundedEdgeSearchMaxCandidates && nodesExpanded < BoundedEdgeSearchMaxNodes)
                {
                    List<BoundedEdgeSearchNode> nextBeam = new();
                    foreach (BoundedEdgeSearchNode node in beam)
                    {
                        if (node.RemainingEdges.Count <= 0)
                        {
                            if (TryAddBoundedSearchResult(candidates, seen, shape, node, startReverse, startColorDown))
                                added++;
                            continue;
                        }

                        // 末端边优先扩展，便于更早命中 ATT 同族逆序。
                        List<int> edgeChoices = node.RemainingEdges
                            .OrderByDescending(edge => edge)
                            .ToList();
                        foreach (int edgeJ in edgeChoices)
                        {
                            if (nodesExpanded >= BoundedEdgeSearchMaxNodes || added >= BoundedEdgeSearchMaxCandidates)
                                break;

                            foreach (bool mirrorRetry in new[] { false, true })
                            {
                                nodesExpanded++;
                                if (!TryExpandReverseStyleBoundedEdgeSearchNode(
                                    node,
                                    edgeJ,
                                    mirrorRetry,
                                        shape,
                                        out BoundedEdgeSearchNode? child)
                                    || child == null)
                                {
                                    continue;
                                }

                                if (child.RemainingEdges.Count <= 0)
                                {
                                    if (TryAddBoundedSearchResult(candidates, seen, shape, child, startReverse, startColorDown))
                                        added++;
                                }
                                else
                                {
                                    nextBeam.Add(child);
                                }

                                if (added >= BoundedEdgeSearchMaxCandidates)
                                    break;
                            }

                            if (added >= BoundedEdgeSearchMaxCandidates)
                                break;
                        }

                        if (added >= BoundedEdgeSearchMaxCandidates)
                            break;
                    }

                    beam = nextBeam
                        .OrderBy(n => n.PrefixPenalty)
                        .ThenByDescending(n => n.RemainingLength)
                        .Take(BoundedEdgeSearchBeamWidth)
                        .ToList();
                }
            }
        }

        private void AddGeneralBoundedEdgeSearchCandidates(
            List<FoldSequenceCandidate> candidates,
            HashSet<string> seen,
            FoldShapeProfile shape,
            SemiAutoGenerationContext context)
        {
            // 每个初始放料/色面组合都至少得到自己的搜索预算，避免 ATT 的
            // 逆序优先路径耗尽全局配额而完全跳过当前工件的正序金样路线。
            (bool Reverse, bool ColorDown)[] starts =
            [
                (true, context.IsColorDown),
                (true, !context.IsColorDown),
                (false, context.IsColorDown),
                (false, !context.IsColorDown),
            ];

            int totalAdded = AddCenterFlipBoundedSearchCandidates(candidates, seen, shape);
            int nodeBudgetPerStart = Math.Max(1, BoundedEdgeSearchMaxNodes / starts.Length);
            int remainingCandidateBudget = Math.Max(0, BoundedEdgeSearchMaxCandidates - totalAdded);
            int baseCandidateBudget = remainingCandidateBudget / starts.Length;
            int extraCandidateStarts = remainingCandidateBudget % starts.Length;

            for (int startIndex = 0; startIndex < starts.Length && totalAdded < BoundedEdgeSearchMaxCandidates; startIndex++)
            {
                (bool startReverse, bool startColorDown) = starts[startIndex];
                Dictionary<int, SemiAutoType> sourceSteps = BuildBoundedSearchSourceSteps(startReverse, startColorDown);
                if (sourceSteps.Count <= 1)
                    continue;

                int candidateBudget = baseCandidateBudget + (startIndex < extraCandidateStarts ? 1 : 0);
                int nodesExpanded = 0;
                int addedForStart = 0;
                List<BoundedEdgeSearchNode> beam =
                [
                    new BoundedEdgeSearchNode(
                        new List<SemiAutoType>(),
                        sourceSteps.Keys.ToList(),
                        startReverse,
                        startColorDown,
                        CurtOrder.Width,
                        CurtOrder.Width,
                        0)
                ];

                while (beam.Count > 0
                    && nodesExpanded < nodeBudgetPerStart
                    && addedForStart < candidateBudget
                    && totalAdded < BoundedEdgeSearchMaxCandidates)
                {
                    List<BoundedEdgeSearchNode> nextBeam = new();
                    foreach (BoundedEdgeSearchNode node in beam)
                    {
                        foreach (bool mirrorRetry in new[] { false, true })
                        {
                            // 翻面后优先从另一端继续；正序金样因而可形成
                            // 1→2→3→FLIP→7→6→5→4，而不是被末端优先剪枝。
                            bool chooseReverseDirection = mirrorRetry ? !node.IsReverse : node.IsReverse;
                            IEnumerable<int> edgeChoices = chooseReverseDirection
                                ? node.RemainingEdges.OrderByDescending(edge => edge)
                                : node.RemainingEdges.OrderBy(edge => edge);

                            foreach (int edgeKey in edgeChoices)
                            {
                                if (nodesExpanded >= nodeBudgetPerStart
                                    || addedForStart >= candidateBudget
                                    || totalAdded >= BoundedEdgeSearchMaxCandidates)
                                {
                                    break;
                                }

                                nodesExpanded++;
                                if (!TryExpandGeneralBoundedEdgeSearchNode(
                                        node,
                                        edgeKey,
                                        mirrorRetry,
                                        sourceSteps,
                                        shape,
                                        startReverse,
                                        startColorDown,
                                        out BoundedEdgeSearchNode? child)
                                    || child == null)
                                {
                                    continue;
                                }

                                if (child.RemainingEdges.Count <= 0)
                                {
                                    if (TryAddBoundedSearchResult(candidates, seen, shape, child, startReverse, startColorDown))
                                    {
                                        addedForStart++;
                                        totalAdded++;
                                    }
                                }
                                else
                                {
                                    nextBeam.Add(child);
                                }
                            }
                        }
                    }

                    beam = nextBeam
                        .OrderBy(node => node.PrefixPenalty)
                        .ThenByDescending(node => node.RemainingEdges.Count)
                        .Take(BoundedEdgeSearchBeamWidth)
                        .ToList();
                }
            }
        }

        private int AddCenterFlipBoundedSearchCandidates(
            List<FoldSequenceCandidate> candidates,
            HashSet<string> seen,
            FoldShapeProfile shape)
        {
            bool startReverse = CurtOrder.st逆序;
            bool startColorDown = CurtOrder.st色下;
            Dictionary<int, SemiAutoType> forwardSteps = BuildBoundedSearchSourceSteps(false, startColorDown);
            Dictionary<int, SemiAutoType> reverseSteps = BuildBoundedSearchSourceSteps(true, !startColorDown);
            int lastEntityEdge = Math.Max(
                forwardSteps.Keys.DefaultIfEmpty(0).Max(),
                reverseSteps.Keys.DefaultIfEmpty(0).Max());
            int splitIndex = (lastEntityEdge - 1) / 2;
            if (splitIndex <= 0 || lastEntityEdge <= splitIndex + 1)
                return 0;

            // 中心翻面不是把同一套正序模板倒排。前段与后段必须分别使用
            // 正/反序实体边模板，并把两段之间的实体边留作最终基准边。
            List<(int EntityEdge, bool IsReverse)> route = new();
            if (startReverse)
            {
                int residualEdge = lastEntityEdge - splitIndex;
                for (int edge = lastEntityEdge; edge > residualEdge; edge--)
                    route.Add((edge, true));
                for (int edge = 1; edge < residualEdge; edge++)
                    route.Add((edge, false));
            }
            else
            {
                int residualEdge = splitIndex + 1;
                for (int edge = 1; edge < residualEdge; edge++)
                    route.Add((edge, false));
                for (int edge = lastEntityEdge; edge > residualEdge; edge--)
                    route.Add((edge, true));
            }

            List<SemiAutoType> rawSteps = new();
            for (int i = 0; i < route.Count; i++)
            {
                if (i == splitIndex)
                    rawSteps.Add(CreateExplicitFlipStep(rawSteps[rawSteps.Count - 1]));

                (int entityEdge, bool stepIsReverse) = route[i];
                IReadOnlyDictionary<int, SemiAutoType> sourceSteps = stepIsReverse
                    ? reverseSteps
                    : forwardSteps;
                if (!sourceSteps.TryGetValue(entityEdge, out SemiAutoType step))
                    return 0;

                bool afterFlip = i >= splitIndex;
                step.内外选择 = (afterFlip ? !startReverse : startReverse) ? 1 : 0;
                step.is色下 = afterFlip ? !startColorDown : startColorDown;
                step.重新抓取 = 0;
                step.操作提示 = 0;
                rawSteps.Add(step);
            }

            List<SemiAutoType> finalized = FinalizeBoundedSearchSteps(rawSteps, startReverse, startColorDown);
            FoldSequenceCandidate candidate = new FoldSequenceCandidate(
                $"CenterFlipStrategy(start={(startReverse ? "R" : "F")}{(startColorDown ? "D" : "U")},split={splitIndex})",
                startReverse,
                startColorDown,
                shape,
                finalized);
            int before = candidates.Count;
            AddFoldSequenceCandidate(candidates, seen, candidate);
            return candidates.Count > before ? 1 : 0;
        }

        private Dictionary<int, SemiAutoType> BuildBoundedSearchSourceSteps(bool isReverse, bool isColorDown)
        {
            return BuildStandardStepsForOptions(isReverse, isColorDown)
                .Where(IsTrueFoldStep)
                .Where(step => step.长角序号 >= 0)
                .GroupBy(step => step.长角序号)
                .ToDictionary(group => group.Key, group => group.First());
        }

        private static List<int> GetReverseStyleFoldableEdgeIndexes(OrderType order)
        {
            int max = 1;
            while (max < order.lengAngle.Length && order.lengAngle[max].Length > 0)
                max++;

            List<int> edges = new();
            // 与 BuildStandardFoldSteps 逆序中间折一致：j = max-1 .. 2；特殊挤压可含边 1。
            for (int j = max - 1; j >= 2; j--)
                edges.Add(j);
            if (max > 1 && IsSpecialSquashEdge(order.lengAngle[1]) && !edges.Contains(1))
                edges.Add(1);
            return edges;
        }

        private bool TryExpandReverseStyleBoundedEdgeSearchNode(
            BoundedEdgeSearchNode parent,
            int edgeJ,
            bool mirrorRetry,
            FoldShapeProfile shape,
            out BoundedEdgeSearchNode? child)
        {
            child = null;
            bool isReverse = parent.IsReverse;
            bool isColorDown = parent.IsColorDown;
            List<SemiAutoType> steps = new List<SemiAutoType>(parent.Steps);
            double remainingLength = parent.RemainingLength;
            double remainingTaper = parent.RemainingTaperWidth;

            if (mirrorRetry)
            {
                // 单步失败后的镜像重试：插入显式翻面，并切换侧别/色面状态。
                if (steps.Count > 0 && steps[steps.Count - 1].行动类型 != SemiAutoActionFlip)
                {
                    SemiAutoType last = steps[steps.Count - 1];
                    steps.Add(CreateBoundedSearchFlipStep(last, isReverse, isColorDown, remainingLength));
                }

                isReverse = !isReverse;
                isColorDown = !isColorDown;
            }

            if (IsSpecialSquashEdge(CurtOrder.lengAngle[edgeJ]))
            {
                int idx = steps.Count;
                bool reverseFlag = isReverse;
                AppendMiddleSpecialSquashSteps(
                    steps,
                    CurtOrder,
                    edgeJ,
                    ref remainingLength,
                    ref remainingTaper,
                    ref reverseFlag,
                    isColorDown,
                    ref idx);
                isReverse = reverseFlag;
            }
            else if (!TryBuildReverseStyleMiddleFoldStep(
                    CurtOrder,
                    edgeJ,
                    isReverse,
                    isColorDown,
                    ref remainingLength,
                    ref remainingTaper,
                    out SemiAutoType foldStep))
            {
                return false;
            }
            else
            {
                steps.Add(foldStep);
            }

            FoldCollisionEvaluation collision = EvaluateFoldCollision(CurtOrder, steps, shape, out _);
            if (collision.HardReject)
                return false;

            List<int> remaining = parent.RemainingEdges.Where(edge => edge != edgeJ).ToList();
            child = new BoundedEdgeSearchNode(
                steps,
                remaining,
                isReverse,
                isColorDown,
                remainingLength,
                remainingTaper,
                collision.Penalty);
            return true;
        }

        private bool TryExpandGeneralBoundedEdgeSearchNode(
            BoundedEdgeSearchNode parent,
            int edgeKey,
            bool mirrorRetry,
            IReadOnlyDictionary<int, SemiAutoType> sourceSteps,
            FoldShapeProfile shape,
            bool startReverse,
            bool startColorDown,
            out BoundedEdgeSearchNode? child)
        {
            child = null;
            if (!sourceSteps.TryGetValue(edgeKey, out SemiAutoType foldStep))
                return false;

            bool isReverse = parent.IsReverse;
            bool isColorDown = parent.IsColorDown;
            List<SemiAutoType> steps = new(parent.Steps);

            if (mirrorRetry && steps.Count > 0)
            {
                SemiAutoType last = steps[steps.Count - 1];
                if (last.行动类型 != SemiAutoActionFlip)
                    steps.Add(CreateExplicitFlipStep(last));

                isReverse = !isReverse;
                isColorDown = !isColorDown;
            }

            foldStep.内外选择 = isReverse ? 1 : 0;
            foldStep.is色下 = isColorDown;
            foldStep.重新抓取 = 0;
            foldStep.操作提示 = 0;
            steps.Add(foldStep);

            List<SemiAutoType> finalized = FinalizeBoundedSearchSteps(steps, startReverse, startColorDown);
            FoldCollisionEvaluation collision = EvaluateFoldCollision(CurtOrder, finalized, shape, out _);
            if (collision.HardReject)
                return false;

            List<int> remaining = parent.RemainingEdges.Where(edge => edge != edgeKey).ToList();
            child = new BoundedEdgeSearchNode(
                finalized,
                remaining,
                isReverse,
                isColorDown,
                parent.RemainingLength,
                parent.RemainingTaperWidth,
                collision.Penalty);
            return true;
        }

        private static SemiAutoType CreateBoundedSearchFlipStep(
            SemiAutoType reference,
            bool isReverse,
            bool isColorDown,
            double remainingLength)
        {
            SemiAutoType flip = CreateExplicitFlipStep(reference);
            flip.后挡位置 = RoundBackGaugePosition(remainingLength);
            flip.内外选择 = isReverse ? 1 : 0;
            flip.is色下 = isColorDown;
            return flip;
        }

        /// <summary>
        /// 将相邻折弯/挤压步之间的隐式换侧物化为显式翻面步（行动类型 SemiAutoActionFlip）。
        /// 不改变扣分权重：原「步后隐式翻面」与现「显式翻面步」在评分里都计 1 次翻面。
        /// </summary>
        private static void EnsureExplicitFlipSteps(List<SemiAutoType> steps)
        {
            if (steps == null || steps.Count < 2)
                return;

            for (int i = 0; i < steps.Count - 1; i++)
            {
                if (!ShouldApplyImplicitFlipAfterStep(steps, i))
                    continue;

                steps.Insert(i + 1, CreateExplicitFlipStep(steps[i]));
                i++; // 跳过刚插入的翻面步，避免重复插入
            }
        }

        private static SemiAutoType CreateExplicitFlipStep(SemiAutoType reference)
        {
            return new SemiAutoType
            {
                行动类型 = SemiAutoActionFlip,
                // 显式翻面使用 PLC 翻面链路选择值 1；状态 823 据此等待顶部翻板到位。
                折弯方向 = 1,
                折弯角度 = 0,
                回弹值 = 0,
                后挡位置 = reference.后挡位置,
                抓取类型 = reference.抓取类型,
                松开高度 = 0,
                翻板收缩值 = reference.翻板收缩值,
                重新抓取 = 0, // 重新抓取仅由操作员外加，生成器不写入
                锥度斜率 = 0,
                操作提示 = 1,
                // 翻面没有对应的实体板边，不能参与 TaperWidth 扣减。
                长角序号 = -1,
                坐标序号 = reference.坐标序号,
                内外选择 = reference.内外选择,
                is色下 = reference.is色下,
            };
        }

        private bool TryBuildReverseStyleMiddleFoldStep(
            OrderType order,
            int edgeJ,
            bool isReverse,
            bool isColorDown,
            ref double remainingLength,
            ref double remainingTaperWidth,
            out SemiAutoType step)
        {
            step = new SemiAutoType();
            if (edgeJ < 1 || edgeJ >= order.lengAngle.Length || order.lengAngle[edgeJ].Length <= 0)
                return false;
            if (IsSpecialSquashEdge(order.lengAngle[edgeJ]))
                return false;
            if (edgeJ < 2)
                return false;

            double edgeAngle = order.lengAngle[edgeJ].Angle;
            remainingLength -= order.lengAngle[edgeJ].Length;
            remainingTaperWidth -= order.lengAngle[edgeJ].TaperWidth;
            int coordinateIndex = edgeJ - 1;

            step.行动类型 = SemiAutoActionFold;
            step.折弯方向 = ((!isColorDown && edgeAngle > 0) || (isColorDown && edgeAngle < 0)) ? 0 : 1;
            step.折弯角度 = Math.Abs(edgeAngle);
            step.回弹值 = (edgeAngle > 0) ? order.TopSpring : order.BtmSpring;
            step.后挡位置 = RoundBackGaugePosition(remainingLength);
            step.抓取类型 = SelectSemiAutoGripType(remainingLength);
            step.松开高度 = 0;
            step.翻板收缩值 = GetDefaultSemiAutoRetractValue();
            step.重新抓取 = 0;
            step.锥度斜率 = CalcTaperSlope(order.TaperLength, remainingTaperWidth, remainingLength);
            step.操作提示 = 0;
            step.同步外压 = false;
            step.挤压方式 = SquashMode.None;
            step.长角序号 = edgeJ;
            step.坐标序号 = coordinateIndex;
            step.内外选择 = isReverse ? 1 : 0;
            step.is色下 = isColorDown;
            return true;
        }

        private bool TryAddBoundedSearchResult(
            List<FoldSequenceCandidate> candidates,
            HashSet<string> seen,
            FoldShapeProfile shape,
            BoundedEdgeSearchNode node,
            bool startReverse,
            bool startColorDown)
        {
            if (node.Steps.Count <= 0)
                return false;

            List<SemiAutoType> finalized = FinalizeBoundedSearchSteps(node.Steps, startReverse, startColorDown);
            string strategyName =
                $"BoundedEdgeSearchStrategy(start={(startReverse ? "R" : "F")}{(startColorDown ? "D" : "U")},flips={finalized.Count(s => s.行动类型 == SemiAutoActionFlip)})";
            FoldSequenceCandidate candidate = new FoldSequenceCandidate(
                strategyName,
                startReverse,
                startColorDown,
                shape,
                finalized);
            int before = candidates.Count;
            AddFoldSequenceCandidate(candidates, seen, candidate);
            return candidates.Count > before;
        }

        private List<SemiAutoType> FinalizeBoundedSearchSteps(
            IReadOnlyList<SemiAutoType> rawSteps,
            bool isReverse,
            bool isColorDown)
        {
            OrderType candidateOrder = CurtOrder;
            candidateOrder.st逆序 = isReverse;
            candidateOrder.st色下 = isColorDown;
            candidateOrder.isSlitter = false;
            candidateOrder.isTaper = false;
            candidateOrder.边做边分切启用 = false;
            candidateOrder.lstSemiAuto = new List<SemiAutoType>(rawSteps);

            for (int i = 0; i < candidateOrder.lstSemiAuto.Count; i++)
            {
                SemiAutoType step = candidateOrder.lstSemiAuto[i];
                step.折弯序号 = i + 1;
                candidateOrder.lstSemiAuto[i] = step;
            }

            EnsureExplicitFlipSteps(candidateOrder.lstSemiAuto);
            NormalizeSemiAutoStepsForPreview(candidateOrder, candidateOrder.lstSemiAuto, true);
            StabilizeSemiAutoGripsAndBackGauge(ref candidateOrder);

            return candidateOrder.lstSemiAuto;
        }

        private void SetSemiAutoPlanSummary(int index, int count, double score)
        {
            CurrentSemiAutoPlanIndex = Math.Max(0, index);
            CurrentSemiAutoPlanCount = Math.Max(0, count);
            CurrentSemiAutoPlanScore = score;
            isPreviewCandidateBrowsingActive = count > 0;
            hasConfirmedSentPlan = false;
        }

        private void ClearSemiAutoPlanSummary()
        {
            CurrentSemiAutoPlanIndex = 0;
            CurrentSemiAutoPlanCount = 0;
            CurrentSemiAutoPlanScore = 0;
            previewableSemiAutoCandidates.Clear();
            currentPreviewableSemiAutoCandidateIndex = -1;
            isPreviewCandidateBrowsingActive = false;
            hasConfirmedSentPlan = false;
        }

        private void SetPreviewableSemiAutoCandidates(IReadOnlyList<FoldSequenceCandidate> candidates, FoldSequenceCandidate selectedCandidate)
        {
            previewableSemiAutoCandidates.Clear();
            previewableSemiAutoCandidates.AddRange(candidates);
            currentPreviewableSemiAutoCandidateIndex = previewableSemiAutoCandidates.FindIndex(candidate => ReferenceEquals(candidate, selectedCandidate));
            if (currentPreviewableSemiAutoCandidateIndex < 0)
                currentPreviewableSemiAutoCandidateIndex = 0;
            isPreviewCandidateBrowsingActive = previewableSemiAutoCandidates.Count > 0;
            hasConfirmedSentPlan = false;
        }

        public bool CanPreviewNextSemiAutoPlan()
        {
            return !HasManualSemiAutoEdits() && isPreviewCandidateBrowsingActive && previewableSemiAutoCandidates.Count > 1;
        }

        public bool TryApplyPreviewPreferences()
        {
            if (HasManualSemiAutoEdits() || !isPreviewCandidateBrowsingActive || previewableSemiAutoCandidates.Count <= 0)
                return false;

            List<FoldSequenceCandidate> browsableCandidates = BuildBrowsableSemiAutoCandidates(
                previewableSemiAutoCandidates,
                CurtOrder.st逆序,
                CurtOrder.st色下,
                preferNoFlip: !CurtOrder.需翻面);
            List<FoldSequenceCandidate> exactOrientationCandidates = browsableCandidates
                .Where(candidate => candidate.IsReverse == CurtOrder.st逆序
                    && candidate.IsColorDown == CurtOrder.st色下)
                .ToList();
            FoldSequenceCandidate? selected = SelectPreferredBrowsableSemiAutoCandidate(
                exactOrientationCandidates.Count > 0
                    ? exactOrientationCandidates
                    : browsableCandidates,
                CurtOrder.st逆序,
                CurtOrder.st色下,
                preferNoFlip: !CurtOrder.需翻面);
            if (selected == null)
                return false;

            previewableSemiAutoCandidates.Clear();
            previewableSemiAutoCandidates.AddRange(browsableCandidates);
            currentPreviewableSemiAutoCandidateIndex = previewableSemiAutoCandidates.FindIndex(
                candidate => ReferenceEquals(candidate, selected));
            if (currentPreviewableSemiAutoCandidateIndex < 0)
                return false;

            AdoptSemiAutoCandidateOrientation(selected);
            CurtOrder.lstSemiAuto = new List<SemiAutoType>(selected.Steps);
            MarkCurrentPlanAsGeneratedSelected();
            NormalizeGeneratedSemiAutoSequence();
            RebuildSemiAutoDerivedState(ref CurtOrder);
            SetSemiAutoPlanSummary(
                currentPreviewableSemiAutoCandidateIndex + 1,
                previewableSemiAutoCandidates.Count,
                selected.ScorePenalty);
            return true;
        }

        public bool TryPreviewNextSemiAutoPlan()
        {
            if (!CanPreviewNextSemiAutoPlan())
                return false;

            currentPreviewableSemiAutoCandidateIndex++;
            if (currentPreviewableSemiAutoCandidateIndex >= previewableSemiAutoCandidates.Count)
                currentPreviewableSemiAutoCandidateIndex = 0;

            FoldSequenceCandidate candidate = previewableSemiAutoCandidates[currentPreviewableSemiAutoCandidateIndex];
            AdoptSemiAutoCandidateOrientation(candidate);
            CurtOrder.lstSemiAuto = new List<SemiAutoType>(candidate.Steps);
            MarkCurrentPlanAsGeneratedSelected();
            NormalizeGeneratedSemiAutoSequence();
            RebuildSemiAutoDerivedState(ref CurtOrder);
            SetSemiAutoPlanSummary(
                currentPreviewableSemiAutoCandidateIndex + 1,
                previewableSemiAutoCandidates.Count,
                candidate.ScorePenalty);
            return true;
        }

        /// <summary>
        /// 把选中候选的正逆序/色面标志回写到当前工作单，
        /// 保证后续派生重算、预览与下发校验用与评估时一致的口径。
        /// </summary>
        private void AdoptSemiAutoCandidateOrientation(FoldSequenceCandidate candidate)
        {
            CurtOrder.st逆序 = candidate.IsReverse;
            CurtOrder.st色下 = candidate.IsColorDown;
        }

        public void ConfirmCurrentSemiAutoPlanSent()
        {
            hasConfirmedSentPlan = true;
            isPreviewCandidateBrowsingActive = false;
            previewableSemiAutoCandidates.Clear();
            currentPreviewableSemiAutoCandidateIndex = -1;
        }

        public string GetCurrentFormalPlanSummaryText()
        {
            if (isPreviewCandidateBrowsingActive && CurrentSemiAutoPlanCount > 0)
                return FormatPlanSummary(CurrentSemiAutoPlanIndex, CurrentSemiAutoPlanCount, CurrentSemiAutoPlanScore);

            if (hasConfirmedSentPlan)
                return Strings.Get("AutoView.PlanSummary.Confirmed");

            if (CurtOrder.lstSemiAuto.Count <= 0)
                return string.Empty;

            if (CurtOrder.SemiAutoPlanOrigin == SemiAutoPlanOriginCustomManual)
                return Strings.Get("AutoView.PlanSummary.Custom");

            return Strings.Get("AutoView.PlanSummary.Saved");
        }

        internal static string FormatPlanSummary(int index, int count, double score)
        {
            return Strings.Format("AutoView.PlanSummary.Current", index, count, score);
        }

        public string GetCurrentFormalPlanStructureExplanation(int currentDisplayIndex)
        {
            if (CurtOrder.lstSemiAuto.Count <= 0)
                return string.Empty;

            List<FoldStepSnapshot> snapshots = GetCurrentFormalPlanSnapshots();
            var builder = new System.Text.StringBuilder();

            if (TryGetCurrentPreviewCandidate(out FoldSequenceCandidate? candidate) && candidate is not null)
            {
                builder.AppendLine(MainFrm.Lang == 0
                    ? $"策略：{candidate.StrategyName}"
                    : $"Strategy: {candidate.StrategyName}");

                if (!string.IsNullOrWhiteSpace(candidate.DecisionSummary))
                {
                    builder.AppendLine(candidate.DecisionSummary.Trim());
                    builder.AppendLine();
                }
            }

            for (int i = 0; i < CurtOrder.lstSemiAuto.Count; i++)
            {
                SemiAutoType step = CurtOrder.lstSemiAuto[i];
                FoldStepSnapshot? snapshot = i < snapshots.Count ? snapshots[i] : null;
                string prefix = i == currentDisplayIndex ? "> " : string.Empty;
                builder.AppendLine(prefix + BuildStructureStepTitle(step, i + 1));

                foreach (string line in BuildStructureStepDetails(step, i, snapshot))
                    builder.AppendLine(line);

                if (i < CurtOrder.lstSemiAuto.Count - 1)
                    builder.AppendLine();
            }

            return builder.ToString().TrimEnd();
        }

        public void MarkCurrentPlanAsGeneratedSelected()
        {
            CurtOrder.SemiAutoPlanOrigin = SemiAutoPlanOriginGeneratedSelected;
        }

        public void MarkCurrentPlanAsCustomManual()
        {
            CurtOrder.SemiAutoPlanOrigin = SemiAutoPlanOriginCustomManual;
            isPreviewCandidateBrowsingActive = false;
            previewableSemiAutoCandidates.Clear();
            currentPreviewableSemiAutoCandidateIndex = -1;
        }

        public void MarkLoadedFormalPlan()
        {
            NormalizeManualFoldGeometryMappings(ref CurtOrder);
            NormalizeGeneratedSemiAutoSequence();
            RebuildSemiAutoDerivedState(ref CurtOrder);
            CurrentSemiAutoPlanIndex = 0;
            CurrentSemiAutoPlanCount = 0;
            CurrentSemiAutoPlanScore = 0;
            isPreviewCandidateBrowsingActive = false;
            hasConfirmedSentPlan = false;
            previewableSemiAutoCandidates.Clear();
            currentPreviewableSemiAutoCandidateIndex = -1;
        }

        internal static bool CanOperatorConfirmHardCollision(string planOrigin)
        {
            return string.Equals(
                planOrigin,
                SemiAutoPlanOriginCustomManual,
                StringComparison.Ordinal);
        }

        public SemiAutoPlanValidationResult ValidateCurrentFormalSemiAutoPlan(IReadOnlyList<SemiAutoType> steps)
        {
            if (steps.Count <= 0)
                return new SemiAutoPlanValidationResult(
                    false,
                    false,
                    Strings.Get("AutoView.Validation.EmptySteps"));

            SemiAutoGenerationContext context = new SemiAutoGenerationContext(CurtOrder);
            FoldShapeProfile shape = new FoldShapeProfile(CurtOrder, context);
            FoldSequenceCandidate candidate = new FoldSequenceCandidate(
                "LayoutConfirmation",
                CurtOrder.st逆序,
                CurtOrder.st色下,
                shape,
                new List<SemiAutoType>(steps));

            int maxStepCount = Hmi_iSemiAuto.Length / 10;
            if (candidate.Steps.Count > maxStepCount)
            {
                return new SemiAutoPlanValidationResult(
                    false,
                    false,
                    Strings.Format(
                        "AutoView.Validation.CapacityExceeded",
                        candidate.Steps.Count,
                        maxStepCount));
            }

            if (!TryValidateSpecialSquashStepSequence(candidate.Steps, out string squashFailureCode, out _))
            {
                return new SemiAutoPlanValidationResult(
                    false,
                    false,
                    Strings.Format(
                        "AutoView.Validation.StructuralFailure",
                        squashFailureCode,
                        DescribeFoldFailureCode(squashFailureCode)));
            }

            for (int i = 0; i < candidate.Steps.Count; i++)
            {
                if (!TryValidateSemiAutoStepForCandidate(candidate.Steps[i], i, candidate.Shape, out string failureCode, out _))
                {
                    return new SemiAutoPlanValidationResult(
                        false,
                        false,
                        Strings.Format(
                            "AutoView.Validation.StructuralFailure",
                            failureCode,
                            DescribeFoldFailureCode(failureCode)));
                }
            }

            FoldCollisionEvaluation collision = EvaluateFoldCollision(CurtOrder, candidate.Steps, candidate.Shape, out List<FoldStepSnapshot> snapshots);
            if (collision.HardReject)
            {
                bool canConfirm = CanOperatorConfirmHardCollision(CurtOrder.SemiAutoPlanOrigin);
                return new SemiAutoPlanValidationResult(
                    canConfirm,
                    canConfirm,
                    BuildCollisionRejectedCandidateSummary(candidate, collision, canConfirm));
            }

            if (collision.PrimaryCode != "Ok")
            {
                double habitScore = CalculateFoldHabitScore(candidate, snapshots);
                double manualPreferenceScore = CalculateManualPreferenceScore(candidate);
                FoldScoreBreakdown scoreBreakdown = CalculateFoldScoreBreakdown(candidate, snapshots, collision, habitScore, manualPreferenceScore);
                return new SemiAutoPlanValidationResult(
                    true,
                    true,
                    BuildAcceptedCandidateSummary(candidate, snapshots, collision, scoreBreakdown));
            }

            return new SemiAutoPlanValidationResult(
                true,
                false,
                Strings.Get("AutoView.Validation.Passed"));
        }

        private bool TryGetCurrentPreviewCandidate(out FoldSequenceCandidate? candidate)
        {
            if (isPreviewCandidateBrowsingActive
                && currentPreviewableSemiAutoCandidateIndex >= 0
                && currentPreviewableSemiAutoCandidateIndex < previewableSemiAutoCandidates.Count)
            {
                candidate = previewableSemiAutoCandidates[currentPreviewableSemiAutoCandidateIndex];
                return true;
            }

            candidate = default;
            return false;
        }

        private List<FoldStepSnapshot> GetCurrentFormalPlanSnapshots()
        {
            if (TryGetCurrentPreviewCandidate(out FoldSequenceCandidate? candidate) && candidate is not null && candidate.Snapshots.Count > 0)
                return candidate.Snapshots;

            if (CurtOrder.lstSemiAuto.Count <= 0)
                return new List<FoldStepSnapshot>();

            SemiAutoGenerationContext context = new SemiAutoGenerationContext(CurtOrder);
            FoldShapeProfile shape = new FoldShapeProfile(CurtOrder, context);
            _ = EvaluateFoldCollision(CurtOrder, CurtOrder.lstSemiAuto, shape, out List<FoldStepSnapshot> snapshots);
            return snapshots;
        }

        private string BuildStructureStepTitle(SemiAutoType step, int displayOrder)
        {
            string actionText = step.行动类型 switch
            {
                SemiAutoActionSlit => MainFrm.Lang == 0 ? "分条说明" : "Slit",
                SemiAutoActionFlip => MainFrm.Lang == 0 ? "翻面说明" : "Flip",
                SemiAutoActionSquash => MainFrm.Lang == 0 ? "压死边说明" : "Squash",
                SemiAutoActionOpenSquash => MainFrm.Lang == 0 ? "压开边说明" : "Open Squash",
                _ => MainFrm.Lang == 0 ? $"折弯 {step.折弯序号} 说明" : $"Fold {step.折弯序号}"
            };

            return MainFrm.Lang == 0
                ? $"{displayOrder}. {actionText}"
                : $"Step {displayOrder}. {actionText}";
        }

        private IEnumerable<string> BuildStructureStepDetails(SemiAutoType step, int stepIndex, FoldStepSnapshot? snapshot)
        {
            if (snapshot is null)
            {
                yield return MainFrm.Lang == 0 ? "  说明：当前步骤没有可用快照。" : "  Detail: no snapshot available.";
                yield break;
            }

            FoldStepSnapshot s = snapshot.Value;
            string orientationMode = s.InnerOuter == 0 ? "A-B" : "B-A";
            string sideLayout = s.InnerOuter == 0
                ? (MainFrm.Lang == 0 ? "左B右A" : "Left B / Right A")
                : (MainFrm.Lang == 0 ? "左A右B" : "Left A / Right B");

            yield return MainFrm.Lang == 0
                ? $"  侧别：{orientationMode}（{sideLayout}）"
                : $"  Side: {orientationMode} ({sideLayout})";
            yield return MainFrm.Lang == 0
                ? $"  色面：{LocalizationText.ColorSide(s.IsColorDown)}"
                : $"  Color side: {LocalizationText.ColorSide(s.IsColorDown)}";
            yield return MainFrm.Lang == 0
                ? $"  节点：{s.CoordinateIndex}"
                : $"  Node: {s.CoordinateIndex}";
            yield return MainFrm.Lang == 0
                ? $"  后挡：{FormatDisplayLength(s.BackGauge)}"
                : $"  Backgauge: {FormatDisplayLength(s.BackGauge)}";

            if (step.行动类型 == SemiAutoActionFlip)
            {
                yield return MainFrm.Lang == 0 ? "  动作：执行翻面并镜像当前成型状态" : "  Action: flip and mirror current state";
            }
            else if (step.行动类型 == SemiAutoActionSlit)
            {
                yield return MainFrm.Lang == 0 ? "  动作：执行分条" : "  Action: slit";
            }
            else
            {
                yield return MainFrm.Lang == 0
                    ? $"  抓取：{LocalizationText.GripType(step.抓取类型)}"
                    : $"  Grip: {LocalizationText.GripType(step.抓取类型)}";
                yield return MainFrm.Lang == 0
                    ? $"  折向：{LocalizationText.FoldDirectionShort(ResolveEffectivePreviewDirection(CurtOrder, CurtOrder.lstSemiAuto, stepIndex))}  角度：{step.折弯角度:0.0}°"
                    : $"  Fold: {LocalizationText.FoldDirectionShort(ResolveEffectivePreviewDirection(CurtOrder, CurtOrder.lstSemiAuto, stepIndex))}  Angle: {step.折弯角度:0.0}°";
            }

            if (s.HasFlipAfterStep)
                yield return MainFrm.Lang == 0 ? "  过渡：此步后切换翻面态" : "  Transition: flip after this step";
            if (s.HasRegrip)
                yield return MainFrm.Lang == 0 ? "  过渡：需要重新抓取" : "  Transition: regrip required";
            if (step.操作提示 == SemiAutoHintPlaceAtClamp)
                yield return MainFrm.Lang == 0
                    ? "  过渡：折后人工取板放置钳口再挤压"
                    : "  Transition: place sheet at clamp jaws then squash";
            if (step.同步外压)
                yield return MainFrm.Lang == 0
                    ? "  选项：折弯同步外压"
                    : "  Option: sync outside press during bend";
            if (s.HasShortGripRisk)
                yield return MainFrm.Lang == 0 ? "  风险：存在短夹取风险" : "  Risk: short grip";

            yield return MainFrm.Lang == 0
                ? $"  轮廓高度：{s.MaxProfileHeight:0.###}"
                : $"  Profile height: {s.MaxProfileHeight:0.###}";
        }

        public static string SerializeSemiAutoPlanReserve(OrderType order)
        {
            string origin = string.IsNullOrWhiteSpace(order.SemiAutoPlanOrigin)
                ? SemiAutoPlanOriginGeneratedSelected
                : order.SemiAutoPlanOrigin;
            return $"{origin}/{(order.st逆序 ? 1 : 0)}/{(order.st色下 ? 1 : 0)}/{(order.需翻面 ? 1 : 0)}";
        }

        public static void DeserializeSemiAutoPlanReserve(string raw, ref OrderType order)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return;

            string[] parts = raw.Split('/');
            if (parts.Length > 0)
                order.SemiAutoPlanOrigin = parts[0].Trim();
            if (parts.Length > 1)
                order.st逆序 = ParseSemiAutoReserveFlag(parts[1]);
            if (parts.Length > 2)
                order.st色下 = ParseSemiAutoReserveFlag(parts[2]);
            // 第 4 段为“需翻面/盒形”标记，旧文件缺省视为敞口件（不需翻面）。
            if (parts.Length > 3)
                order.需翻面 = ParseSemiAutoReserveFlag(parts[3]);
        }

        private static bool ParseSemiAutoReserveFlag(string raw)
        {
            string normalized = raw.Trim();
            if (normalized == "1")
                return true;
            if (normalized == "0")
                return false;

            return bool.TryParse(normalized, out bool value) && value;
        }

        private static void ReadExtendedSemiAutoFields(string[] fields, ref SemiAutoType step)
        {
            step.长角序号 = -1;
            step.坐标序号 = -1;
            step.挤压方式 = SquashMode.None;

            if (fields.Length > 9 && int.TryParse(fields[9], out int longAngleIndex))
                step.长角序号 = longAngleIndex;
            if (fields.Length > 10 && int.TryParse(fields[10], out int coordinateIndex))
                step.坐标序号 = coordinateIndex;
            if (fields.Length > 11 && int.TryParse(fields[11], out int innerOuter))
                step.内外选择 = innerOuter;
            if (fields.Length > 12)
            {
                string rawColorDown = fields[12].Trim();
                if (rawColorDown == "1")
                    step.is色下 = true;
                else if (rawColorDown == "0")
                    step.is色下 = false;
                else if (bool.TryParse(rawColorDown, out bool colorDown))
                    step.is色下 = colorDown;
            }
            if (fields.Length > 13 && int.TryParse(fields[13], out int operationHint))
                step.操作提示 = operationHint;
            if (fields.Length > 14 && double.TryParse(
                fields[14],
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out double taperSlope))
            {
                step.锥度斜率 = taperSlope;
            }
            if (fields.Length > 15 && int.TryParse(fields[15], out int squashMode))
                step.挤压方式 = (SquashMode)squashMode;
        }

        private static void BackfillLegacySemiAutoMetadata(ref OrderType order)
        {
            if (order.lstSemiAuto.Count <= 0 || order.pxList.Count <= 1 || order.lengAngle == null)
                return;

            for (int i = 0; i < order.lstSemiAuto.Count; i++)
            {
                SemiAutoType step = order.lstSemiAuto[i];
                if (step.坐标序号 >= 0 && step.长角序号 >= 0)
                    continue;

                if (step.行动类型 != SemiAutoActionFold
                    && step.行动类型 != SemiAutoActionSquash
                    && step.行动类型 != SemiAutoActionOpenSquash)
                    continue;

                if (TryInferFoldPointFromBackGauge(order, step.后挡位置, out int coordinateIndex, out int innerOuter))
                {
                    step.坐标序号 = coordinateIndex;
                    step.长角序号 = coordinateIndex;
                    step.内外选择 = innerOuter;
                    order.lstSemiAuto[i] = step;
                }
            }
        }

        private static bool TryInferFoldPointFromBackGauge(
            OrderType order,
            double backGauge,
            out int coordinateIndex,
            out int innerOuter)
        {
            coordinateIndex = 0;
            innerOuter = order.st逆序 ? 1 : 0;

            int maxCoordinateIndex = Math.Min(order.pxList.Count - 1, order.lengAngle.Length - 1);
            if (maxCoordinateIndex <= 0)
                return false;

            double width = order.Width > 0 ? order.Width : CalculateOrderWidth(order.lengAngle);
            if (width <= 0)
                return false;

            double distanceFromLowerReference = 0;
            double bestDelta = double.MaxValue;
            int bestCoordinateIndex = 0;
            int bestInnerOuter = innerOuter;

            for (int i = 0; i <= maxCoordinateIndex; i++)
            {
                if (i > 0)
                    distanceFromLowerReference += Math.Max(0, order.lengAngle[i].Length);

                CheckLegacyBackGaugeCandidate(backGauge, distanceFromLowerReference, i, 1, ref bestDelta, ref bestCoordinateIndex, ref bestInnerOuter);
                CheckLegacyBackGaugeCandidate(backGauge, width - distanceFromLowerReference, i, 0, ref bestDelta, ref bestCoordinateIndex, ref bestInnerOuter);
            }

            if (bestDelta == double.MaxValue)
                return false;

            coordinateIndex = bestCoordinateIndex;
            innerOuter = bestInnerOuter;
            return true;
        }

        private static void CheckLegacyBackGaugeCandidate(
            double backGauge,
            double candidate,
            int candidateCoordinateIndex,
            int candidateInnerOuter,
            ref double bestDelta,
            ref int bestCoordinateIndex,
            ref int bestInnerOuter)
        {
            double delta = Math.Abs(backGauge - candidate);
            if (delta >= bestDelta)
                return;

            bestDelta = delta;
            bestCoordinateIndex = candidateCoordinateIndex;
            bestInnerOuter = candidateInnerOuter;
        }

        private void AddStandardFoldCandidate(
            List<FoldSequenceCandidate> candidates,
            HashSet<string> seen,
            FoldShapeProfile shape,
            string strategyName,
            bool isReverse,
            bool isColorDown)
        {
            List<SemiAutoType> steps = BuildStandardStepsForOptions(isReverse, isColorDown);
            FoldSequenceCandidate candidate = new FoldSequenceCandidate(strategyName, isReverse, isColorDown, shape, steps);
            // 四种基础布置是人工调整入口，不能因步骤签名相同或碰撞硬拒而被去重/删除。
            // 签名仍写入 seen，避免后续搜索候选重复追加同一套步骤。
            seen.Add(BuildFoldSequenceSignature(candidate.Steps));
            EvaluateFoldSequenceCandidate(candidate);
            candidates.Add(candidate);
        }

        private void AddFoldSequenceCandidate(
            List<FoldSequenceCandidate> candidates,
            HashSet<string> seen,
            FoldSequenceCandidate candidate)
        {
            if (!seen.Add(BuildFoldSequenceSignature(candidate.Steps)))
                return;

            EvaluateFoldSequenceCandidate(candidate);
            candidates.Add(candidate);
        }

        private static int CalculatePreviewPreferenceDistance(
            FoldSequenceCandidate candidate,
            bool preferredReverse,
            bool preferredColorDown)
        {
            int distance = 0;
            if (candidate.IsReverse != preferredReverse)
                distance++;
            if (candidate.IsColorDown != preferredColorDown)
                distance++;
            return distance;
        }

        private static List<FoldSequenceCandidate> RankPreviewableSemiAutoCandidates(
            IEnumerable<FoldSequenceCandidate> candidates,
            bool preferredReverse,
            bool preferredColorDown,
            bool preferNoFlip = false)
        {
            IOrderedEnumerable<FoldSequenceCandidate> ordered = candidates
                // 推荐排序只接收通过硬校验的方案；基础四模板由浏览列表构造器单独保留，
                // 用于无解时进入布置页人工调整，但不会被当成自动推荐方案。
                .Where(candidate => candidate.IsFeasible)
                .OrderBy(candidate => preferNoFlip ? candidate.FlipCount : 0);

            // 敞口件（未标记「需翻面」）：在可行候选内优先无翻面折序，仅当无翻面完全不可行才回落翻面方案。
            // 盒形/闭合件（标记「需翻面」）：跳过此层，沿用工艺软评分，允许翻面方案凭更低碰撞罚胜出。
            // 现有近碰模型无法自动区分盒形/帽形，故由每件显式标记决定是否启用无翻面优先。
            return ordered
                // 工艺软评分优先于 UI 正逆序/色面偏好，避免「当前放料开关」压过更优折序（路线 B）。
                // UI 偏好仅在软分接近时作并列打破，兼顾现场切换下一方案的习惯。
                .ThenBy(candidate => candidate.ScorePenalty)
                .ThenByDescending(candidate => candidate.HabitScore)
                .ThenBy(candidate => CalculatePreviewPreferenceDistance(candidate, preferredReverse, preferredColorDown))
                .ToList();
        }

        private static List<FoldSequenceCandidate> BuildBrowsableSemiAutoCandidates(
            IEnumerable<FoldSequenceCandidate> candidates,
            bool preferredReverse,
            bool preferredColorDown,
            bool preferNoFlip)
        {
            List<FoldSequenceCandidate> source = candidates
                .Where(candidate => candidate.Steps.Count > 0)
                .ToList();
            List<FoldSequenceCandidate> result = source
                .Where(candidate => GetBaseStandardStrategyOrder(candidate.StrategyName) < 4)
                .OrderBy(candidate => GetBaseStandardStrategyOrder(candidate.StrategyName))
                .ToList();

            result.AddRange(RankPreviewableSemiAutoCandidates(
                source.Where(candidate => GetBaseStandardStrategyOrder(candidate.StrategyName) >= 4),
                preferredReverse,
                preferredColorDown,
                preferNoFlip));
            return result;
        }

        private static FoldSequenceCandidate? SelectPreferredBrowsableSemiAutoCandidate(
            IReadOnlyList<FoldSequenceCandidate> candidates,
            bool preferredReverse,
            bool preferredColorDown,
            bool preferNoFlip)
        {
            FoldSequenceCandidate? feasible = RankPreviewableSemiAutoCandidates(
                    candidates,
                    preferredReverse,
                    preferredColorDown,
                    preferNoFlip)
                .FirstOrDefault();
            if (feasible != null)
                return feasible;

            // 全部 Hard 时仍选一套最接近当前开关状态的基础模板，供折弯设置手工调整。
            return candidates
                .OrderBy(candidate => CalculatePreviewPreferenceDistance(
                    candidate,
                    preferredReverse,
                    preferredColorDown))
                .ThenBy(candidate => GetBaseStandardStrategyOrder(candidate.StrategyName))
                .FirstOrDefault();
        }

        private static int GetBaseStandardStrategyOrder(string strategyName)
        {
            return strategyName switch
            {
                "StandardFoldStrategy" => 0,
                "OppositeOrderStrategy" => 1,
                "OppositeColorSideStrategy" => 2,
                "OppositeOrderColorSideStrategy" => 3,
                _ => int.MaxValue,
            };
        }

        private List<SemiAutoType> BuildStandardStepsForOptions(bool isReverse, bool isColorDown)
        {
            // OrderType 是结构体：值拷贝后 lengAngle/pxList 数组引用共享（只读使用），
            // lstSemiAuto 换成候选自己的新列表，因此不会触碰全局 CurtOrder。
            OrderType candidateOrder = CurtOrder;
            candidateOrder.st逆序 = isReverse;
            candidateOrder.st色下 = isColorDown;
            candidateOrder.isSlitter = false;
            candidateOrder.isTaper = false;
            candidateOrder.边做边分切启用 = false;
            candidateOrder.lstSemiAuto = BuildStandardFoldSteps(candidateOrder, isReverse, isColorDown);

            for (int i = 0; i < candidateOrder.lstSemiAuto.Count; i++)
            {
                SemiAutoType step = candidateOrder.lstSemiAuto[i];
                step.锥度斜率 = 0;
                candidateOrder.lstSemiAuto[i] = step;
            }

            EnsureExplicitFlipSteps(candidateOrder.lstSemiAuto);
            NormalizeSemiAutoStepsForPreview(candidateOrder, candidateOrder.lstSemiAuto, true);
            StabilizeSemiAutoGripsAndBackGauge(ref candidateOrder);
            return candidateOrder.lstSemiAuto;
        }

        private static string BuildFoldSequenceSignature(IReadOnlyList<SemiAutoType> steps)
        {
            return string.Join(
                ";",
                steps.Select(s => string.Join(
                    "/",
                    s.行动类型,
                    s.长角序号,
                    s.坐标序号,
                    s.内外选择,
                    s.折弯方向,
                s.抓取类型,
                Math.Round(s.后挡位置, 3))));
        }

        private static string BuildFoldGenerationFailureMessage(IReadOnlyList<FoldSequenceCandidate> candidates)
        {
            if (candidates.Count <= 0)
                return Strings.Get("AutoView.Validation.NoEvaluableCandidates")
                    + Environment.NewLine
                    + BuildSemiAutoGenerationCheckListText();

            List<string> reasons = new List<string>();
            for (int i = 0; i < candidates.Count && reasons.Count < 3; i++)
            {
                FoldSequenceCandidate candidate = candidates[i];
                if (!string.IsNullOrWhiteSpace(candidate.DecisionSummary))
                    reasons.Add(candidate.DecisionSummary);
                else if (!string.IsNullOrWhiteSpace(candidate.FailureMessage))
                    reasons.Add($"{candidate.StrategyName} [{candidate.FailureCode}]: {candidate.FailureMessage}");
            }

            string summary = reasons.Count > 0
                ? string.Join(Environment.NewLine + Environment.NewLine, reasons)
                : Strings.Get("AutoView.Validation.AllCandidatesRejected");

            return summary + Environment.NewLine + Environment.NewLine + BuildSemiAutoGenerationCheckListText();
        }

        private static string BuildRejectedCandidateSummary(
            FoldSequenceCandidate candidate,
            string failureCode,
            string failureMessage)
        {
            string fingerprint = BuildFoldOrderFingerprint(candidate.Steps);
            return Strings.Format(
                "AutoView.Validation.RejectedCandidateSummary",
                candidate.StrategyName,
                failureCode,
                failureMessage,
                DescribeFoldFailureCode(failureCode),
                $"hardSoft=hard, hard=1, soft=0, fingerprint={fingerprint}");
        }

        private static string BuildCollisionRejectedCandidateSummary(
            FoldSequenceCandidate candidate,
            FoldCollisionEvaluation collision,
            bool allowOperatorConfirmation = false)
        {
            if (allowOperatorConfirmation)
            {
                return BuildManualHardCollisionValidationMessage(
                    candidate.StrategyName,
                    collision.PrimaryCode,
                    collision.Summary);
            }

            return Strings.Format(
                "AutoView.Validation.BlockedHardSummary",
                candidate.StrategyName,
                DescribeFoldFailureCode(collision.PrimaryCode),
                collision.Summary);
        }

        internal static string BuildManualHardCollisionValidationMessage(
            string strategyName,
            string failureCode,
            string engineeringSummary)
        {
            return Strings.Format(
                "AutoView.Validation.ManualHardSummary",
                strategyName,
                DescribeFoldFailureCode(failureCode),
                engineeringSummary);
        }

        private static string BuildSemiAutoGenerationCheckListText()
        {
            return Strings.Get("AutoView.Validation.GenerationCheckList");
        }

        private static string DescribeFoldFailureCode(string failureCode)
        {
            switch (failureCode)
            {
                case "NoSteps":
                    return Strings.Get("AutoView.Validation.Failure.NoSteps");
                case "SemiAutoCapacity":
                    return Strings.Get("AutoView.Validation.Failure.SemiAutoCapacity");
                case "UnknownAction":
                    return Strings.Get("AutoView.Validation.Failure.UnknownAction");
                case "GripTypeRange":
                    return Strings.Get("AutoView.Validation.Failure.GripTypeRange");
                case "GripPositionRange":
                    return Strings.Get("AutoView.Validation.Failure.GripPositionRange");
                case "PackingRange":
                    return Strings.Get("AutoView.Validation.Failure.PackingRange");
                case "CoordinateIndexOutOfRange":
                    return Strings.Get("AutoView.Validation.Failure.CoordinateIndexOutOfRange");
                case "InvalidSquashMode":
                case "InvalidSquashConfiguration":
                case "InvalidSquashEndAngle":
                case "InvalidSquashMiddleAngle":
                case "InvalidSquashStepSequence":
                    return Strings.Get("AutoView.Validation.Failure.InvalidSquash");
                case "CollisionHardReject":
                case "ClampCollisionHardReject":
                    return Strings.Get("AutoView.Validation.Failure.HardCollision");
                case "PostFlipProfileBelowFeedHardReject":
                    return Strings.Get("AutoView.Validation.Failure.PostFlipBelowFeed");
                case "ClampCollisionSoftPenalty":
                    return Strings.Get("AutoView.Validation.Failure.SoftCollision");
                case "BackGaugeWidthPenalty":
                    return Strings.Get("AutoView.Validation.Failure.BackGaugeWidth");
                case "OvergripHeightPenalty":
                    return Strings.Get("AutoView.Validation.Failure.OvergripHeight");
                default:
                    return Strings.Get("AutoView.Validation.Failure.Unclassified");
            }
        }

        private static string BuildAcceptedCandidateSummary(
            FoldSequenceCandidate candidate,
            IReadOnlyList<FoldStepSnapshot> snapshots,
            FoldCollisionEvaluation collision,
            FoldScoreBreakdown scoreBreakdown)
        {
            int flipCount = snapshots.Count(s => s.HasFlipAfterStep);
            int regripCount = snapshots.Count(s => s.HasRegrip);
            int shortGripRiskCount = snapshots.Count(s => s.HasShortGripRisk);
            double maxProfileHeight = snapshots.Count > 0 ? snapshots.Max(s => s.MaxProfileHeight) : 0;
            string userText = BuildAcceptedCandidateUserMessage(collision);
            string fingerprint = BuildFoldOrderFingerprint(candidate.Steps);
            string hardSoft = collision.HardReject ? "hard" : "soft-ok";

            string engineering = $"hardSoft={hardSoft}, hard={collision.HardRejectCount}, soft={collision.SoftPenaltyCount}, fingerprint={fingerprint}, steps={candidate.Steps.Count}, flip={flipCount}, regrip={regripCount}, shortGripRisk={shortGripRiskCount}, maxProfileHeight={maxProfileHeight:0.###}, feasibility={scoreBreakdown.FeasibilityPenalty:0.###}, motion={scoreBreakdown.MotionPenalty:0.###}, backGaugeTravel={scoreBreakdown.BackGaugeTravel:0.###}, residualBase={scoreBreakdown.ResidualBaseBonus:0.###}, penalty={scoreBreakdown.TotalPenalty:0.###}, habit={scoreBreakdown.HabitScore:0.###}, manual={scoreBreakdown.ManualPreferenceScore:0.###}";
            return Strings.Format(
                "AutoView.Validation.AcceptedSummary",
                candidate.StrategyName,
                userText,
                engineering);
        }

        private static string BuildFoldOrderFingerprint(IReadOnlyList<SemiAutoType> steps)
        {
            if (steps == null || steps.Count <= 0)
                return "-";

            return string.Join(
                ">",
                steps
                    .Where(IsTrueFoldStep)
                    .Select(step =>
                        $"{step.长角序号}/{step.折弯角度.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}/{step.后挡位置.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}"));
        }

        private static string BuildAcceptedCandidateUserMessage(FoldCollisionEvaluation collision)
        {
            if (collision.PrimaryCode == "Ok")
                return Strings.Get("AutoView.Validation.Recommended");

            return Strings.Format(
                "AutoView.Validation.ReviewRisk",
                DescribeFoldFailureCode(collision.PrimaryCode));
        }

        private void EvaluateFoldSequenceCandidate(FoldSequenceCandidate candidate)
        {
            if (candidate.Steps.Count <= 0)
            {
                candidate.Reject("NoSteps", Strings.Get("AutoView.Validation.EmptySteps"));
                return;
            }

            int maxStepCount = Hmi_iSemiAuto.Length / 10;
            if (candidate.Steps.Count > maxStepCount)
            {
                candidate.Reject(
                    "SemiAutoCapacity",
                    Strings.Format(
                        "AutoView.Validation.CapacityExceeded",
                        candidate.Steps.Count,
                        maxStepCount));
                return;
            }

            if (!TryValidateSpecialSquashStepSequence(candidate.Steps, out string squashFailureCode, out string squashFailureMessage))
            {
                candidate.Reject(squashFailureCode, squashFailureMessage);
                return;
            }

            for (int i = 0; i < candidate.Steps.Count; i++)
            {
                if (!TryValidateSemiAutoStepForCandidate(candidate.Steps[i], i, candidate.Shape, out string failureCode, out string failureMessage))
                {
                    candidate.Reject(failureCode, failureMessage);
                    return;
                }
            }

            FoldCollisionEvaluation collision = EvaluateFoldCollision(CurtOrder, candidate.Steps, candidate.Shape, out List<FoldStepSnapshot> snapshots);
            double habitScore = CalculateFoldHabitScore(candidate, snapshots);
            double manualPreferenceScore = CalculateManualPreferenceScore(candidate);
            FoldScoreBreakdown scoreBreakdown = CalculateFoldScoreBreakdown(candidate, snapshots, collision, habitScore, manualPreferenceScore);
            if (collision.HardReject)
            {
                // 保留硬拒绝的工程罚分和诊断明细，但该候选不会进入可预览方案列表。
                candidate.Reject(
                    "CollisionHardReject",
                    collision.Summary,
                    BuildCollisionRejectedCandidateSummary(candidate, collision),
                    scoreBreakdown.TotalPenalty,
                    habitScore,
                    manualPreferenceScore,
                    collision.SoftPenaltyCount);
                return;
            }

            candidate.Accept(scoreBreakdown, collision, snapshots);
        }

        private static bool TryValidateSemiAutoStepForCandidate(
            SemiAutoType step,
            int stepIndex,
            FoldShapeProfile shape,
            out string failureCode,
            out string failureMessage)
        {
            failureCode = "";
            failureMessage = "";

            if (step.行动类型 != SemiAutoActionFold
                && step.行动类型 != SemiAutoActionSquash
                && step.行动类型 != SemiAutoActionOpenSquash
                && step.行动类型 != SemiAutoActionSlit
                && step.行动类型 != SemiAutoActionFlip)
            {
                failureCode = "UnknownAction";
                failureMessage = Strings.Format(
                    "AutoView.Validation.Detail.ActionUndefined",
                    stepIndex + 1,
                    step.行动类型);
                return false;
            }

            if (step.抓取类型 < 0 || step.抓取类型 > 2)
            {
                failureCode = "GripTypeRange";
                failureMessage = Strings.Format(
                    "AutoView.Validation.Detail.GripTypeOutOfRange",
                    stepIndex + 1,
                    step.抓取类型);
                return false;
            }

            if (RequiresBackGaugePositioning(step)
                && !IsSemiAutoGripValidForRemainingLength(step.抓取类型, step.后挡位置))
            {
                double requiredLength = GetBackGaugeMinPosition() + GetSemiAutoGripAttachValue(step.抓取类型);
                failureCode = "GripPositionRange";
                failureMessage = Strings.Format(
                    "AutoView.Validation.Detail.GripPositionInsufficient",
                    stepIndex + 1,
                    LocalizationText.GripType(step.抓取类型),
                    requiredLength,
                    step.后挡位置);
                return false;
            }

            if (!CanPackSemiAutoStep(step))
            {
                failureCode = "PackingRange";
                failureMessage = Strings.Format(
                    "AutoView.Validation.Detail.PackingValueOutOfRange",
                    stepIndex + 1);
                return false;
            }

            bool needsGeometry = step.行动类型 == SemiAutoActionFold || IsSemiAutoSquashAction(step.行动类型);
            if (needsGeometry)
            {
                int pointCount = CurtOrder.pxList.Count;
                if (step.坐标序号 < 0 || (pointCount > 0 && step.坐标序号 >= pointCount))
                {
                    failureCode = "CoordinateIndexOutOfRange";
                    failureMessage = Strings.Format(
                        "AutoView.Validation.Detail.CoordinateIndexOutOfRange",
                        stepIndex + 1,
                        step.坐标序号);
                    return false;
                }
            }

            return true;
        }

        private static bool CanPackSemiAutoStep(SemiAutoType step)
        {
            if (!CanPackShort(step.行动类型) || !CanPackShort(step.折弯方向))
                return false;

            // 分条/翻面/占位步的角度域是固定编码,天然可打包;只需检查带变量的动作。
            if (IsSemiAutoSquashAction(step.行动类型))
            {
                if (!CanPackShort(Math.Round(step.回弹值)))
                    return false;
            }
            else if (step.行动类型 != SemiAutoActionSlit
                && step.行动类型 != SemiAutoActionFlip
                && !IsLegacySemiAutoPlaceholder(step))
            {
                if (!CanPackShort(Math.Round(step.折弯角度 * 10.0))
                    || !CanPackShort(Math.Round(step.回弹值 * 10.0)))
                    return false;
            }

            return CanPackShort(Math.Round(step.后挡位置 * 10.0))
                && CanPackShort(step.抓取类型)
                && CanPackShort(step.松开高度)
                && CanPackShort(step.翻板收缩值)
                && CanPackShort(step.重新抓取)
                && CanPackShort(Math.Round(step.锥度斜率));
        }

        private static bool CanPackShort(double value)
        {
            return value >= short.MinValue && value <= short.MaxValue;
        }

        private static FoldCollisionEvaluation EvaluateFoldCollision(
            OrderType order,
            IReadOnlyList<SemiAutoType> steps,
            FoldShapeProfile shape,
            out List<FoldStepSnapshot> snapshots)
        {
            snapshots = new List<FoldStepSnapshot>();
            List<PointF> profile = CloneCurrentProfile(order.pxList);
            // 预览口径轮廓增量推进：每步结果与 HasSemiAutoFoldCollision 内部
            // BuildSemiAutoPreviewStageProfile(i+1, applyFlipAfterLastIncludedStep:true) 从头重建等价，
            // 但整个序列的评估复杂度从 O(n²) 降为 O(n)。
            List<PointF> previewProfile = order.pxList.Count > 0
                ? BuildFlatPreviewProfile(order)
                : new List<PointF>();
            double backstopLimit = GetPlannerBackstopLimit();
            double penalty = 0;
            int hardRejects = 0;
            int softPenalties = 0;
            double maxProfileHeightOverall = 0;
            string primaryCode = "Ok";

            for (int i = 0; i < steps.Count; i++)
            {
                SemiAutoType step = steps[i];
                int anchorIndex = GetValidAnchorIndex(step.坐标序号, profile.Count);

                if (profile.Count > 0)
                    ApplyCanonicalGeometryStep(profile, step, anchorIndex);

                bool hasFlipAfterStep = step.行动类型 == SemiAutoActionFlip || ShouldApplyCanonicalFlipAfterStep(steps, i);
                if (step.行动类型 != SemiAutoActionFlip && ShouldApplyCanonicalFlipAfterStep(steps, i))
                    FlipProfile(profile);

                AdvancePreviewCollisionProfile(order, steps, i, previewProfile);

                SemiAutoType collisionStep = step;
                bool isPostFlipCompletion = hasFlipAfterStep
                    && TryGetPostFlipCollisionReferenceStep(steps, i, out collisionStep);
                AccumulatePreviewCollisionPenalties(
                    previewProfile,
                    collisionStep,
                    isPostFlipCompletion,
                    ref hardRejects,
                    ref softPenalties,
                    ref penalty,
                    ref primaryCode);

                double maxProfileHeight = GetMaxProfileHeight(profile);
                maxProfileHeightOverall = Math.Max(maxProfileHeightOverall, maxProfileHeight);

                if (step.后挡位置 > backstopLimit + InlineSlitWidthTolerance)
                {
                    softPenalties++;
                    penalty += FoldSoftRiskPenalty + (step.后挡位置 - backstopLimit) * FoldBackGaugeOverLimitDistanceWeight;
                    primaryCode = KeepFirstCollisionCode(primaryCode, "BackGaugeWidthPenalty");
                }

                bool shortGripRisk = RequiresBackGaugePositioning(step)
                    && step.后挡位置 > 0
                    && !IsSemiAutoGripValidForRemainingLength(step.抓取类型, step.后挡位置);
                if (shortGripRisk)
                {
                    softPenalties++;
                    penalty += FoldSoftRiskPenalty;
                    primaryCode = KeepFirstCollisionCode(primaryCode, "OvergripHeightPenalty");
                }

                snapshots.Add(new FoldStepSnapshot(
                    i + 1,
                    step.行动类型,
                    step.is色下,
                    step.内外选择,
                    step.坐标序号,
                    step.后挡位置,
                    hasFlipAfterStep,
                    step.重新抓取 != 0,
                    shortGripRisk,
                    maxProfileHeight));
            }

            bool hardReject = hardRejects > 0;
            string fingerprint = BuildFoldOrderFingerprint(steps);
            string summary = $"shape={shape.ShapeKey}; code={primaryCode}; hardReject={hardReject}; hard={hardRejects}; soft={softPenalties}; fingerprint={fingerprint}; maxProfileHeight={maxProfileHeightOverall:0.###}; backstop={backstopLimit:0.###}; backGaugeMin={GetBackGaugeMinPosition():0.###}; penalty={penalty:0.###}";
            return new FoldCollisionEvaluation(primaryCode, hardReject, hardRejects, softPenalties, penalty, summary);
        }

        private static void AccumulatePreviewCollisionPenalties(
            IReadOnlyList<PointF> previewProfile,
            SemiAutoType step,
            bool isPostFlipCompletion,
            ref int hardRejects,
            ref int softPenalties,
            ref double penalty,
            ref string primaryCode)
        {
            if (previewProfile.Count <= 1)
                return;

            List<PointF> collisionFrame = BuildSemiAutoPreviewCollisionFrame(previewProfile, step);
            List<PreviewCollisionSegmentDetail> details = GetPreviewCollisionSegmentDetails(
                collisionFrame,
                step,
                isFoldCompletionState: !isPostFlipCompletion,
                compareWorkingFlapArea: PreviewComparesWorkingFlapAfterFeed(
                    showingFlipCompletionState: false,
                    isFoldCompletionState: !isPostFlipCompletion));
            if (isPostFlipCompletion)
                details.AddRange(GetPostFlipBelowFeedCollisionDetails(collisionFrame));
            if (details.Count <= 0)
                return;

            bool hasHard = false;
            bool hasSoft = false;
            bool hasPostFlipBelowFeedHard = false;
            double maxSoftRatio = 0;
            for (int i = 0; i < details.Count; i++)
            {
                PreviewCollisionSegmentDetail detail = details[i];
                if (detail.Severity == PreviewCollisionSeverity.Hard)
                {
                    hasHard = true;
                    if (detail.AreaKind == PreviewCollisionAreaKind.PostFlipBelowFeed)
                        hasPostFlipBelowFeedHard = true;
                }
                else
                {
                    hasSoft = true;
                    if (detail.CollisionRatio > maxSoftRatio)
                        maxSoftRatio = detail.CollisionRatio;
                }
            }

            if (hasHard)
            {
                hardRejects++;
                penalty += FoldHardCollisionPenalty;
                primaryCode = hasPostFlipBelowFeedHard
                    ? "PostFlipProfileBelowFeedHardReject"
                    : KeepFirstCollisionCode(primaryCode, "ClampCollisionHardReject");
                return;
            }

            if (hasSoft)
            {
                softPenalties++;
                penalty += FoldSoftRiskPenalty + Math.Pow(maxSoftRatio, 3.0) * FoldNearCollisionCubicWeight;
                primaryCode = KeepFirstCollisionCode(primaryCode, "ClampCollisionSoftPenalty");
            }
        }

        // 将预览口径轮廓推进一步：折弯步绕锚点旋转对应侧，然后按预览翻面规则整体翻转。
        // 语义与 BuildPreviewProfileBySteps 的单步应用保持一致(方向直接取步骤自身的折弯方向)。
        private static void AdvancePreviewCollisionProfile(
            OrderType order,
            IReadOnlyList<SemiAutoType> steps,
            int stepIndex,
            List<PointF> previewProfile)
        {
            if (previewProfile.Count <= 1)
                return;

            SemiAutoType step = steps[stepIndex];
            if (step.行动类型 == SemiAutoActionFold)
            {
                double foldAngle = IsLegacySemiAutoPlaceholder(step) ? 30.0 : Math.Abs(step.折弯角度);
                if (foldAngle >= 0.001)
                {
                    int anchorIndex = GetValidAnchorIndex(step.坐标序号, previewProfile.Count);
                    int direction = step.折弯方向 == 0 ? 0 : 1;
                    // RotatePoint 以顺时针为正；碰撞预览从平板展开态折起。
                    double rotateAngle = direction == SemiAutoFoldDirectionUp
                        ? 180.0 + foldAngle
                        : 180.0 - foldAngle;
                    RotateProfileSide(previewProfile, anchorIndex, rotateAngle, step.内外选择 == 0);
                }
            }

            if (ShouldApplyPreviewFlipAfterStep(steps, stepIndex, stepIndex + 1, applyFlipAfterLastIncludedStep: true))
                RotateWholePreviewProfile(order, previewProfile, 180.0);
        }

        private static bool HasPreviewFoldCollision(IReadOnlyList<PointF> previewProfile, SemiAutoType step)
        {
            if (previewProfile.Count <= 1)
                return false;

            List<PointF> collisionFrame = BuildSemiAutoPreviewCollisionFrame(previewProfile, step);
            return GetPreviewCollisionSegmentDetails(
                collisionFrame,
                step,
                isFoldCompletionState: true,
                compareWorkingFlapArea: PreviewComparesWorkingFlapAfterFeed(
                    showingFlipCompletionState: false,
                    isFoldCompletionState: true)).Count > 0;
        }

        private static string KeepFirstCollisionCode(string currentCode, string nextCode)
        {
            return currentCode == "Ok" ? nextCode : currentCode;
        }

        private static double ReadPlannerSetupValue(int index, double fallback)
        {
            if (index >= 0 && index < Hmi_rArray.Length && Hmi_rArray[index] > 0)
                return Hmi_rArray[index];

            return fallback;
        }

        private static double GetMaxProfileHeight(IReadOnlyList<PointF> profile)
        {
            double max = 0;
            for (int i = 0; i < profile.Count; i++)
                max = Math.Max(max, Math.Abs(profile[i].Y));

            return max;
        }

        private static double GetPlannerBackstopLimit()
        {
            double configuredBackstopLimit = ReadPlannerSetupValue(110, 1000.0);
            return Math.Max(1000.0, configuredBackstopLimit);
        }

        private static bool RequiresBackGaugePositioning(SemiAutoType step)
        {
            return step.行动类型 == SemiAutoActionFold || IsSemiAutoSquashAction(step.行动类型);
        }

        public int GetDefaultSemiAutoGripType()
        {
            int configuredValue = Convert.ToInt32(ConfigData[L6_MachineSetup + DefaultSemiAutoGripConfigOffset]);
            if (configuredValue != SemiAutoGripGrip && configuredValue != SemiAutoGripOvergrip)
                configuredValue = SemiAutoGripOvergrip;

            return configuredValue;
        }

        public int SelectSemiAutoGripType(double remainingLength)
        {
            return SelectSemiAutoGripType(remainingLength, GetDefaultSemiAutoGripType());
        }

        public int SelectSemiAutoGripType(double remainingLength, int preferredGripType)
        {
            int preferred = preferredGripType == SemiAutoGripGrip
                ? SemiAutoGripGrip
                : SemiAutoGripOvergrip;

            if (IsSemiAutoGripValidForRemainingLength(preferred, remainingLength))
                return preferred;

            if (preferred == SemiAutoGripOvergrip && IsSemiAutoGripValidForRemainingLength(SemiAutoGripGrip, remainingLength))
                return SemiAutoGripGrip;

            return SemiAutoGripPush;
        }

        /// <summary>
        /// 按剩余板长选择当前允许的最强夹持：超程抓取 &gt; 抓取 &gt; 推动。
        /// 仅保留给诊断和兼容调用；自动步骤生成使用设置中的夹取偏好。
        /// </summary>
        public static int SelectOptimalSemiAutoGripType(double remainingLength)
        {
            if (IsSemiAutoGripValidForRemainingLength(SemiAutoGripOvergrip, remainingLength))
                return SemiAutoGripOvergrip;
            if (IsSemiAutoGripValidForRemainingLength(SemiAutoGripGrip, remainingLength))
                return SemiAutoGripGrip;
            return SemiAutoGripPush;
        }

        /// <summary>
        /// 自动生成器：为每个定位步按设置偏好选择夹持。
        /// 只看剩余板长不够——参考端折起后若没有可夹的平直尾段，必须改用推动。
        /// 规范轮廓是“剩余工作”视角（已执行折弯被摊平），无法反映参考端的物理形状，
        /// 因此这里从平板出发按物理方向推演一份轮廓，用“参考端平直尾长”判定可否抓取。
        /// </summary>
        /// <summary>
        /// 重算派生状态并把夹持与后挡收敛到自洽：
        /// 1) 先按物理轮廓和设置偏好选择夹持并重算后挡；
        /// 2) 抓取选择所用后挡与该抓取“实际产生”的后挡可能不一致（推动分支后挡算法不同，
        ///    会出现“选了抓取但其后挡不足”的假象，如 MX 系列深波纹件收尾折），
        ///    故对仍非法的定位步“只单向降级”夹持（超程→抓取→推动），每降一级重算后挡。
        /// 单向降级保证必然收敛、绝不振荡；只改本会被拒的步，不影响已可行方案。
        /// 若降到推动仍非法（后挡 ≤ 后挡最小位），则该步几何上确实无法定位，交由校验如实拒绝。
        /// </summary>
        private void StabilizeSemiAutoGripsAndBackGauge(ref OrderType order)
        {
            RebuildSemiAutoDerivedState(ref order, writeTrace: false);
            if (ApplyPreferredSemiAutoGrips(order, order.lstSemiAuto))
                RebuildSemiAutoDerivedState(ref order, writeTrace: false);

            List<SemiAutoType> steps = order.lstSemiAuto;
            if (steps == null || steps.Count <= 0)
                return;

            for (int guard = 0; guard <= steps.Count; guard++)
            {
                bool downgraded = false;
                for (int i = 0; i < steps.Count; i++)
                {
                    SemiAutoType step = steps[i];
                    if (!RequiresBackGaugePositioning(step))
                        continue;
                    if (IsSemiAutoGripValidForRemainingLength(step.抓取类型, step.后挡位置))
                        continue;

                    int weaker = DowngradeSemiAutoGrip(step.抓取类型);
                    if (weaker == step.抓取类型)
                        continue; // 已是推动，无更弱可降

                    step.抓取类型 = weaker;
                    steps[i] = step;
                    downgraded = true;
                }

                if (!downgraded)
                    break;

                RebuildSemiAutoDerivedState(ref order, writeTrace: false);
            }

            ApplyPushPreparationReleaseHeights(steps);
            ApplyAutomaticFlipPreparationReleaseHeights(steps);
        }

        /// <summary>
        /// 自动生成方案中，当前定位步采用推动时，紧邻上一步必须把钳口抬到中位，
        /// 为板料推入后挡位置留出空间。上一步可以是普通折弯、挤压或显式翻面。
        /// </summary>
        private static void ApplyPushPreparationReleaseHeights(List<SemiAutoType> steps)
        {
            if (steps == null || steps.Count < 2)
                return;

            for (int i = 1; i < steps.Count; i++)
            {
                SemiAutoType current = steps[i];
                if (!RequiresBackGaugePositioning(current) || current.抓取类型 != SemiAutoGripPush)
                    continue;

                SemiAutoType previous = steps[i - 1];
                previous.松开高度 = SemiAutoReleaseHeightMedium;
                steps[i - 1] = previous;
            }
        }

        /// <summary>
        /// 自动生成方案中的显式翻面由设备开关决定自动或人工执行。
        /// 翻面前一步统一抬到高位：人工翻面直接使用该空间；自动翻面由 PLC 状态 520
        /// 跳过该定位，并在动作 9 的自动翻面流程中自行控制钳口高度。
        /// </summary>
        private static void ApplyAutomaticFlipPreparationReleaseHeights(List<SemiAutoType> steps)
        {
            if (steps == null || steps.Count < 2)
                return;

            for (int i = 1; i < steps.Count; i++)
            {
                if (steps[i].行动类型 != SemiAutoActionFlip)
                    continue;

                SemiAutoType previous = steps[i - 1];
                previous.松开高度 = SemiAutoReleaseHeightHigh;
                steps[i - 1] = previous;
            }
        }

        // 夹持强度单向降级：超程(2) → 抓取(1) → 推动(0)。推动为最弱、无可再降。
        private static int DowngradeSemiAutoGrip(int gripType) => gripType switch
        {
            SemiAutoGripOvergrip => SemiAutoGripGrip,
            SemiAutoGripGrip => SemiAutoGripPush,
            _ => SemiAutoGripPush,
        };

        private bool ApplyPreferredSemiAutoGrips(OrderType order, List<SemiAutoType> steps)
        {
            if (steps == null || steps.Count <= 0)
                return false;

            bool changed = false;
            int preferredGripType = GetDefaultSemiAutoGripType();
            List<PointF>? profile = BuildFlatPhysicalProfile(order.pxList);
            for (int i = 0; i < steps.Count; i++)
            {
                SemiAutoType step = steps[i];
                int anchorIndex = profile != null ? GetValidAnchorIndex(step.坐标序号, profile.Count) : 0;

                if (RequiresBackGaugePositioning(step))
                {
                    int selected = profile != null
                        ? SelectSemiAutoGripTypeForProfile(profile, step, anchorIndex, preferredGripType)
                        : SelectSemiAutoGripType(step.后挡位置, preferredGripType);
                    if (selected != step.抓取类型)
                    {
                        step.抓取类型 = selected;
                        steps[i] = step;
                        changed = true;
                    }
                }

                if (profile != null)
                {
                    ApplyPhysicalGeometryStep(profile, step, anchorIndex);
                    if (step.行动类型 != SemiAutoActionFlip && ShouldApplyCanonicalFlipAfterStep(steps, i))
                        FlipProfile(profile);
                }
            }

            return changed;
        }

        /// <summary>
        /// 展开设计轮廓得到物理起始平板：顶点间距 = 设计轮廓相邻点的段长，全部落在 X 轴上。
        /// </summary>
        private static List<PointF>? BuildFlatPhysicalProfile(IReadOnlyList<PointF> designedProfile)
        {
            if (designedProfile == null || designedProfile.Count <= 1)
                return null;

            List<PointF> profile = new List<PointF>(designedProfile.Count) { new PointF(0f, 0f) };
            float x = 0f;
            for (int i = 1; i < designedProfile.Count; i++)
            {
                x += GetSegmentLength(designedProfile[i - 1], designedProfile[i]);
                profile.Add(new PointF(x, 0f));
            }

            return profile;
        }

        /// <summary>
        /// 物理推演 = 规范推演的逆：规范把设计弯“摊平”（180±角度），
        /// 物理把平板“折起”（180∓角度），两者复合为恒等旋转。
        /// </summary>
        private static void ApplyPhysicalGeometryStep(List<PointF> profile, SemiAutoType step, int anchorIndex)
        {
            if (step.行动类型 == SemiAutoActionFold)
            {
                double foldAngle = IsLegacySemiAutoPlaceholder(step) ? 30.0 : step.折弯角度;
                double rotateAngle = GetPhysicalFoldRotationAngle(step.折弯方向, foldAngle);
                bool rotateLowerIndexSide = step.内外选择 == 0;
                RotateProfileSide(profile, anchorIndex, rotateAngle, rotateLowerIndexSide);
            }
            else if (step.行动类型 == SemiAutoActionFlip)
            {
                FlipProfile(profile);
            }
        }

        private static double GetPhysicalFoldRotationAngle(int direction, double foldAngle)
        {
            return direction == SemiAutoFoldDirectionUp
                ? 180.0 - foldAngle
                : 180.0 + foldAngle;
        }

        /// <summary>
        /// 按执行该步前的轮廓选择夹持：后挡可达性沿用剩余板长口径，
        /// 抓取/超程另需参考端有足够的平直尾长（夹爪贴合量）。不足则推动。
        /// </summary>
        public static int SelectSemiAutoGripTypeForProfile(
            IReadOnlyList<PointF> profile,
            SemiAutoType step,
            int anchorIndex,
            int preferredGripType)
        {
            bool referenceSideIsLowerIndex = step.内外选择 == 1;
            double flatTail = GetReferenceSideFlatTailLength(profile, anchorIndex, referenceSideIsLowerIndex);
            int preferred = preferredGripType == SemiAutoGripGrip
                ? SemiAutoGripGrip
                : SemiAutoGripOvergrip;

            if (IsSemiAutoGripValidForRemainingLength(preferred, step.后挡位置)
                && flatTail > GetSemiAutoGripAttachValue(preferred))
            {
                return preferred;
            }

            if (preferred == SemiAutoGripOvergrip
                && IsSemiAutoGripValidForRemainingLength(SemiAutoGripGrip, step.后挡位置)
                && flatTail > GetSemiAutoGripAttachValue(SemiAutoGripGrip))
            {
                return SemiAutoGripGrip;
            }

            return SemiAutoGripPush;
        }

        /// <summary>
        /// 在锚点的局部送料轴和后挡接近法向中，识别参考侧末端是否为外露的首接触平行支撑段。
        /// 凹入、被其他轮廓遮挡、位于错误半平面或沿送料方向不在最外侧的平行末端均不能作为后挡接触面。
        /// </summary>
        private static bool TryGetReferenceSideParallelOffsetTerminalRun(
            IReadOnlyList<PointF> profile,
            int anchorIndex,
            bool referenceSideIsLowerIndex,
            out double terminalRun)
        {
            terminalRun = 0;
            if (profile == null || profile.Count <= 1)
                return false;

            anchorIndex = GetValidAnchorIndex(anchorIndex, profile.Count);
            int anchorNeighborIndex = referenceSideIsLowerIndex ? anchorIndex - 1 : anchorIndex + 1;
            int endIndex = referenceSideIsLowerIndex ? 0 : profile.Count - 1;
            int terminalNeighborIndex = referenceSideIsLowerIndex ? 1 : profile.Count - 2;
            if (anchorNeighborIndex < 0
                || anchorNeighborIndex >= profile.Count
                || endIndex == anchorIndex)
            {
                return false;
            }

            PointF anchor = profile[anchorIndex];
            double feedX = profile[anchorNeighborIndex].X - anchor.X;
            double feedY = profile[anchorNeighborIndex].Y - anchor.Y;
            double feedLength = Math.Sqrt(feedX * feedX + feedY * feedY);
            if (feedLength < 0.001)
                return false;
            feedX /= feedLength;
            feedY /= feedLength;

            PointF terminal = profile[endIndex];
            double terminalX = profile[terminalNeighborIndex].X - terminal.X;
            double terminalY = profile[terminalNeighborIndex].Y - terminal.Y;
            double terminalLength = Math.Sqrt(terminalX * terminalX + terminalY * terminalY);
            if (terminalLength < 0.001)
                return false;
            terminalX /= terminalLength;
            terminalY /= terminalLength;

            const double ParallelTolerance = 0.01;
            if (Math.Abs(feedX * terminalY - feedY * terminalX) > ParallelTolerance)
                return false;

            // 端点必须位于送料方向的最外侧：从端点回到轮廓内部时应逆着送料方向。
            // 若两者同向，说明该尾段是折回后继续向外延伸的边，不是后挡接触面。
            if (feedX * terminalX + feedY * terminalY >= 0)
                return false;

            const double ContactSupportTolerance = 0.2;
            double endpointOffsetX = terminal.X - anchor.X;
            double endpointOffsetY = terminal.Y - anchor.Y;
            double terminalFeedProjection = endpointOffsetX * feedX + endpointOffsetY * feedY;
            double terminalNormalProjection = endpointOffsetX * feedY - endpointOffsetY * feedX;

            // 在以锚点送料方向为 u、后挡接近方向为 n 的局部坐标中，末端段必须同时落在：
            // 1) 参考侧沿 u 的最外支撑位置；2) 后挡从 +n 方向接近时首先接触的外支撑线上。
            // 这样凹入或位于反侧的平行短边不会仅凭“平行”抢占真正的接触平面。
            double maxFeedProjection = 0;
            double maxNormalProjection = 0;
            int referenceStep = referenceSideIsLowerIndex ? -1 : 1;
            for (int index = anchorIndex; index >= 0 && index < profile.Count; index += referenceStep)
            {
                double pointOffsetX = profile[index].X - anchor.X;
                double pointOffsetY = profile[index].Y - anchor.Y;
                maxFeedProjection = Math.Max(maxFeedProjection, pointOffsetX * feedX + pointOffsetY * feedY);
                maxNormalProjection = Math.Max(maxNormalProjection, pointOffsetX * feedY - pointOffsetY * feedX);
            }

            if (Math.Abs(terminalNormalProjection) <= ContactSupportTolerance
                || maxFeedProjection - terminalFeedProjection > ContactSupportTolerance
                || maxNormalProjection - terminalNormalProjection > ContactSupportTolerance)
                return false;

            int indexStep = referenceSideIsLowerIndex ? 1 : -1;
            for (int index = endIndex; index != anchorIndex;)
            {
                int nextIndex = index + indexStep;
                if (nextIndex < 0 || nextIndex >= profile.Count)
                    break;

                double segmentX = profile[nextIndex].X - profile[index].X;
                double segmentY = profile[nextIndex].Y - profile[index].Y;
                double segmentLength = Math.Sqrt(segmentX * segmentX + segmentY * segmentY);
                if (segmentLength < 0.001)
                {
                    index = nextIndex;
                    continue;
                }

                double normalizedX = segmentX / segmentLength;
                double normalizedY = segmentY / segmentLength;
                double cross = Math.Abs(normalizedX * terminalY - normalizedY * terminalX);
                double dot = normalizedX * terminalX + normalizedY * terminalY;
                if (cross > ParallelTolerance || dot <= 0)
                    break;

                terminalRun += segmentLength;
                index = nextIndex;
            }

            return terminalRun > 0.001;
        }

        /// <summary>
        /// 从折弯线（锚点）沿参考侧走到"物理平面终点"的连续平直长度：
        /// 遇到第一处已折起的折弯（离开进给线）即停止，已折起部分不计入。
        /// 用于推动步后挡：推动基准停在已折结构的根部折点处。
        /// </summary>
        public static double GetReferenceSideFlatRunFromAnchor(
            IReadOnlyList<PointF> profile,
            int anchorIndex,
            bool referenceSideIsLowerIndex)
        {
            if (profile == null || profile.Count <= 1)
                return 0;

            anchorIndex = GetValidAnchorIndex(anchorIndex, profile.Count);
            int neighborIndex = referenceSideIsLowerIndex ? anchorIndex - 1 : anchorIndex + 1;
            if (neighborIndex < 0 || neighborIndex >= profile.Count)
                return 0;

            PointF anchor = profile[anchorIndex];
            double dirX = profile[neighborIndex].X - anchor.X;
            double dirY = profile[neighborIndex].Y - anchor.Y;
            double dirLength = Math.Sqrt(dirX * dirX + dirY * dirY);
            if (dirLength < 0.001)
                return 0;
            dirX /= dirLength;
            dirY /= dirLength;

            const double FlatLineTolerance = 0.2;
            bool IsOnFeedLine(PointF point)
            {
                double offsetX = point.X - anchor.X;
                double offsetY = point.Y - anchor.Y;
                return Math.Abs(offsetX * dirY - offsetY * dirX) <= FlatLineTolerance;
            }

            double flatRun = 0;
            if (referenceSideIsLowerIndex)
            {
                for (int i = anchorIndex; i > 0; i--)
                {
                    if (!IsOnFeedLine(profile[i]) || !IsOnFeedLine(profile[i - 1]))
                        break;
                    flatRun += GetSegmentLength(profile[i], profile[i - 1]);
                }
            }
            else
            {
                for (int i = anchorIndex; i < profile.Count - 1; i++)
                {
                    if (!IsOnFeedLine(profile[i]) || !IsOnFeedLine(profile[i + 1]))
                        break;
                    flatRun += GetSegmentLength(profile[i], profile[i + 1]);
                }
            }

            return flatRun;
        }

        /// <summary>
        /// 参考端（后挡侧）从端点起、落在进给线上的连续平直长度。
        /// 进给线 = 过锚点、沿锚点参考侧相邻段方向的直线（折弯线到后挡之间被夹持的板面）。
        /// 已折起的翻边/盒形偏离进给线，不计入；夹爪只能夹住这段平直尾段。
        /// 规范轮廓可能处于任意朝向，因此用点到进给线的垂距而不是水平高度判定。
        /// </summary>
        public static double GetReferenceSideFlatTailLength(
            IReadOnlyList<PointF> profile,
            int anchorIndex,
            bool referenceSideIsLowerIndex)
        {
            if (profile == null || profile.Count <= 1)
                return 0;

            anchorIndex = GetValidAnchorIndex(anchorIndex, profile.Count);
            int neighborIndex = referenceSideIsLowerIndex ? anchorIndex - 1 : anchorIndex + 1;
            if (neighborIndex < 0 || neighborIndex >= profile.Count)
                return 0;

            PointF anchor = profile[anchorIndex];
            double dirX = profile[neighborIndex].X - anchor.X;
            double dirY = profile[neighborIndex].Y - anchor.Y;
            double dirLength = Math.Sqrt(dirX * dirX + dirY * dirY);
            if (dirLength < 0.001)
                return 0;
            dirX /= dirLength;
            dirY /= dirLength;

            const double FlatLineTolerance = 0.2;
            bool IsOnFeedLine(PointF point)
            {
                double offsetX = point.X - anchor.X;
                double offsetY = point.Y - anchor.Y;
                return Math.Abs(offsetX * dirY - offsetY * dirX) <= FlatLineTolerance;
            }

            double flatTail = 0;
            if (referenceSideIsLowerIndex)
            {
                for (int i = 0; i < anchorIndex; i++)
                {
                    if (!IsOnFeedLine(profile[i]) || !IsOnFeedLine(profile[i + 1]))
                        break;
                    flatTail += GetSegmentLength(profile[i], profile[i + 1]);
                }
            }
            else
            {
                for (int i = profile.Count - 1; i > anchorIndex; i--)
                {
                    if (!IsOnFeedLine(profile[i]) || !IsOnFeedLine(profile[i - 1]))
                        break;
                    flatTail += GetSegmentLength(profile[i], profile[i - 1]);
                }
            }

            return flatTail;
        }

        public static bool IsSemiAutoGripValidForRemainingLength(int gripType, double remainingLength)
        {
            return remainingLength > GetBackGaugeMinPosition() + GetSemiAutoGripAttachValue(gripType);
        }

        public static double GetSemiAutoGripAttachValue(int gripType)
        {
            return gripType switch
            {
                SemiAutoGripOvergrip => 25.0,
                SemiAutoGripGrip => 5.0,
                _ => 0.0,
            };
        }

        public static double GetBackGaugeMinPosition()
        {
            return ReadPlannerSetupValue(111, 10.0);
        }

        public enum PreviewCollisionSeverity
        {
            Soft,
            Hard,
        }

        public enum PreviewCollisionAreaKind
        {
            MachineInterior = 0,
            UpperClamp = 1,
            LowerClamp = 2,
            UpperFlapParked = 3,
            LowerFlapParked = 4,
            UpperFlapSweep = 5,
            LowerFlapSweep = 6,
            PostFlipBelowFeed = 7,
        }

        public readonly struct PreviewCollisionSegmentDetail
        {
            public PreviewCollisionSegmentDetail(
                int segmentIndex,
                double collisionRatio,
                PreviewCollisionSeverity severity,
                PreviewCollisionAreaKind areaKind)
            {
                SegmentIndex = segmentIndex;
                CollisionRatio = collisionRatio;
                Severity = severity;
                AreaKind = areaKind;
            }

            public int SegmentIndex { get; }
            public double CollisionRatio { get; }
            public PreviewCollisionSeverity Severity { get; }
            public PreviewCollisionAreaKind AreaKind { get; }
        }

        public static HashSet<int> GetPreviewCollisionSegmentIndices(
            IReadOnlyList<PointF>? machineProfile,
            SemiAutoType step,
            bool isFoldCompletionState,
            bool compareWorkingFlapArea = false)
        {
            return GetPreviewCollisionSegmentDetails(machineProfile, step, isFoldCompletionState, compareWorkingFlapArea)
                .Select(detail => detail.SegmentIndex)
                .ToHashSet();
        }

        public static Dictionary<int, PreviewCollisionSeverity> GetPreviewCollisionSegmentSeverities(
            IReadOnlyList<PointF>? machineProfile,
            SemiAutoType step,
            bool isFoldCompletionState,
            bool compareWorkingFlapArea = false)
        {
            Dictionary<int, PreviewCollisionSeverity> severities = new();
            foreach (PreviewCollisionSegmentDetail detail in GetPreviewCollisionSegmentDetails(
                machineProfile,
                step,
                isFoldCompletionState,
                compareWorkingFlapArea))
            {
                severities[detail.SegmentIndex] = detail.Severity;
            }

            return severities;
        }

        public static List<PreviewCollisionSegmentDetail> GetPreviewCollisionSegmentDetails(
            IReadOnlyList<PointF>? machineProfile,
            SemiAutoType step,
            bool isFoldCompletionState,
            bool compareWorkingFlapArea = false)
        {
            List<PreviewCollisionSegmentDetail> details = new();
            if (machineProfile == null || machineProfile.Count <= 1 || step.行动类型 != SemiAutoActionFold)
                return details;

            PreviewCollisionBoundary boundary = GetPreviewCollisionBoundary();
            List<PreviewCollisionVizPolygon> collisionAreas = GetPreviewCollisionVizPolygons(step);
            List<PreviewCollisionVizPolygon> safetyClearanceAreas = collisionAreas
                .Where(area => area.Kind != PreviewCollisionVizKind.ForbiddenInteriorBelowFeed)
                .ToList();
            HashSet<int> addedSegments = new();

            // Hard 只来自当前画面已绘制的碰撞区。线段方向、X/Y 坐标和相邻点
            // 都不能单独触发 Hard；必须有一段实际长度进入碰撞区内部。
            for (int segmentIndex = 0; segmentIndex < machineProfile.Count - 1; segmentIndex++)
            {
                PointF segmentStart = machineProfile[segmentIndex];
                PointF segmentEnd = machineProfile[segmentIndex + 1];
                if (IsPreviewHorizontalFeedPlaneSegment(segmentStart, segmentEnd))
                    continue;

                Dictionary<PreviewCollisionAreaKind, double> collisionsByArea = new();
                foreach (PreviewCollisionVizPolygon area in collisionAreas)
                {
                    double collisionRatio = GetPreviewCollisionSegmentRatio(
                        segmentStart,
                        segmentEnd,
                        new[] { area.Points });
                    if (collisionRatio <= 0.000001)
                        continue;

                    if (!collisionsByArea.TryGetValue(area.AreaKind, out double existingRatio)
                        || collisionRatio > existingRatio)
                    {
                        collisionsByArea[area.AreaKind] = collisionRatio;
                    }
                }

                foreach (KeyValuePair<PreviewCollisionAreaKind, double> collision in collisionsByArea)
                {
                    addedSegments.Add(segmentIndex);
                    details.Add(new PreviewCollisionSegmentDetail(
                        segmentIndex,
                        collision.Value,
                        PreviewCollisionSeverity.Hard,
                        collision.Key));
                }
            }

            AddPreviewSafetyClearanceSegments(
                details,
                addedSegments,
                machineProfile,
                step,
                boundary,
                safetyClearanceAreas);

            if (isFoldCompletionState
                && TryGetPreviewActiveFoldSegmentIndex(machineProfile.Count, step, out int activeFoldSegmentIndex))
            {
                details.RemoveAll(detail => detail.SegmentIndex == activeFoldSegmentIndex);
            }

            return details;
        }

        private static bool TryGetPreviewActiveFoldSegmentIndex(
            int pointCount,
            SemiAutoType step,
            out int segmentIndex)
        {
            segmentIndex = -1;
            if (pointCount < 2
                || step.行动类型 != SemiAutoActionFold
                || IsLegacySemiAutoPlaceholder(step))
            {
                return false;
            }

            int anchorIndex = Math.Clamp(step.坐标序号, 0, pointCount - 1);
            bool feedSideUsesLowerIndex = step.内外选择 == 1;
            int activeNeighborIndex = feedSideUsesLowerIndex
                ? anchorIndex + 1
                : anchorIndex - 1;
            int feedNeighborIndex = feedSideUsesLowerIndex
                ? anchorIndex - 1
                : anchorIndex + 1;
            int neighborIndex = activeNeighborIndex >= 0 && activeNeighborIndex < pointCount
                ? activeNeighborIndex
                : feedNeighborIndex;
            if (neighborIndex < 0 || neighborIndex >= pointCount)
                return false;

            segmentIndex = Math.Min(anchorIndex, neighborIndex);
            return segmentIndex >= 0 && segmentIndex < pointCount - 1;
        }

        public static bool HasSemiAutoFoldCollision(
            OrderType order,
            IReadOnlyList<SemiAutoType> steps,
            int stepIndex)
        {
            if (stepIndex < 0 || stepIndex >= steps.Count)
                return false;

            OrderType evaluationOrder = order;
            evaluationOrder.lstSemiAuto = new List<SemiAutoType>(steps);
            List<PointF> stagedProfile = BuildSemiAutoPreviewStageProfile(
                evaluationOrder,
                stepIndex + 1,
                applyFlipAfterLastIncludedStep: true);
            if (stagedProfile.Count <= 1)
                return false;

            bool hasFlipAfterStep = DoesStepExecutePreviewFlip(steps, stepIndex);
            SemiAutoType collisionStep = steps[stepIndex];
            bool isPostFlipCompletion = hasFlipAfterStep
                && TryGetPostFlipCollisionReferenceStep(steps, stepIndex, out collisionStep);
            List<PointF> collisionFrame = BuildSemiAutoPreviewCollisionFrame(stagedProfile, collisionStep);
            if (isPostFlipCompletion
                && GetPostFlipBelowFeedCollisionDetails(collisionFrame).Count > 0)
            {
                return true;
            }

            return GetPreviewCollisionSegmentDetails(
                collisionFrame,
                collisionStep,
                isFoldCompletionState: !isPostFlipCompletion,
                compareWorkingFlapArea: PreviewComparesWorkingFlapAfterFeed(
                    showingFlipCompletionState: false,
                    isFoldCompletionState: !isPostFlipCompletion)).Count > 0;
        }

        private static bool TryGetPostFlipCollisionReferenceStep(
            IReadOnlyList<SemiAutoType> steps,
            int flipSourceIndex,
            out SemiAutoType referenceStep)
        {
            referenceStep = steps[flipSourceIndex];
            for (int i = flipSourceIndex + 1; i < steps.Count; i++)
            {
                if (IsTrueFoldStep(steps[i]) || IsSemiAutoSquashAction(steps[i].行动类型))
                {
                    referenceStep = steps[i];
                    return true;
                }
            }

            // 尾端翻面没有下一定位步时，使用翻面后的反侧送料帧。
            referenceStep.内外选择 = referenceStep.内外选择 == 0 ? 1 : 0;
            referenceStep.行动类型 = SemiAutoActionFold;
            return true;
        }

        public static List<PreviewCollisionSegmentDetail> GetPostFlipBelowFeedCollisionDetails(
            IReadOnlyList<PointF>? machineProfile)
        {
            List<PreviewCollisionSegmentDetail> details = new();
            if (machineProfile == null || machineProfile.Count <= 1)
                return details;

            HashSet<int> addedSegments = new();
            for (int pointIndex = 0; pointIndex < machineProfile.Count; pointIndex++)
            {
                if (machineProfile[pointIndex].Y >= -PostFlipBelowFeedHardLimitMm)
                    continue;

                int firstSegment = Math.Max(0, pointIndex - 1);
                int lastSegment = Math.Min(machineProfile.Count - 2, pointIndex);
                for (int segmentIndex = firstSegment; segmentIndex <= lastSegment; segmentIndex++)
                {
                    if (!addedSegments.Add(segmentIndex))
                        continue;

                    details.Add(new PreviewCollisionSegmentDetail(
                        segmentIndex,
                        1.0,
                        PreviewCollisionSeverity.Hard,
                        PreviewCollisionAreaKind.PostFlipBelowFeed));
                }
            }

            return details;
        }

        public static bool IsPostFlipPreviewStep(IReadOnlyList<SemiAutoType> steps, int stepIndex)
        {
            return steps != null
                && stepIndex > 0
                && stepIndex < steps.Count
                && DoesStepExecutePreviewFlip(steps, stepIndex - 1);
        }

        public static PreviewCollisionBoundary GetPreviewCollisionBoundary()
        {
            return previewCollisionConfig.Boundary;
        }

        public static bool PreviewCollisionAreaVisible => previewCollisionConfig.ShowCollisionArea;

        private static PreviewCollisionConfig previewCollisionConfig = PreviewCollisionConfig.Default;

        public static PreviewCollisionConfig ReadPreviewCollisionConfig(string? configPath = null)
        {
            PreviewCollisionConfig config = PreviewCollisionConfig.Default;
            string path = GetPreviewCollisionConfigPath(configPath);
            if (!File.Exists(path))
                return config;

            bool inSection = false;
            foreach (string rawLine in File.ReadAllLines(path, System.Text.Encoding.Default))
            {
                string line = rawLine.Trim();
                if (line.Length <= 0 || line.StartsWith("-----", StringComparison.Ordinal))
                    continue;
                if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
                {
                    inSection = string.Equals(line, "[PreviewCollision]", StringComparison.OrdinalIgnoreCase);
                    continue;
                }
                if (!inSection)
                    continue;

                string[] parts = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2)
                    continue;

                config = config.WithValue(parts[0], parts[^1]);
            }

            return MigrateLegacyPreviewCollisionConfig(config);
        }

        private static PreviewCollisionConfig MigrateLegacyPreviewCollisionConfig(PreviewCollisionConfig config)
        {
            PreviewCollisionBoundary boundary = config.Boundary;
            PreviewCollisionBoundary legacy = PreviewCollisionBoundary.LegacyDefault;
            PreviewCollisionBoundary current = PreviewCollisionBoundary.Default;

            if (IsLegacyPreviewCollisionValue(boundary.TopBoundaryAngle, legacy.TopBoundaryAngle))
                boundary = boundary.WithTopBoundaryAngle(current.TopBoundaryAngle);
            if (IsLegacyPreviewCollisionValue(boundary.UpperClampThickness, legacy.UpperClampThickness))
                boundary = boundary.WithUpperClampThickness(current.UpperClampThickness);
            if (IsLegacyPreviewCollisionValue(boundary.FlapHeight, legacy.FlapHeight))
                boundary = boundary.WithFlapHeight(current.FlapHeight);
            if (IsLegacyPreviewCollisionValue(boundary.BottomBoundaryAngle, legacy.BottomBoundaryAngle))
                boundary = boundary.WithBottomBoundaryAngle(current.BottomBoundaryAngle);
            if (IsLegacyPreviewCollisionValue(boundary.FlapLength, legacy.FlapLength))
                boundary = boundary.WithFlapLength(current.FlapLength);

            return new PreviewCollisionConfig(config.ShowCollisionArea, boundary);
        }

        private static bool IsLegacyPreviewCollisionValue(double value, double legacyValue)
        {
            return Math.Abs(value - legacyValue) <= 0.001;
        }

        public static void LoadPreviewCollisionConfig(string? configPath = null)
        {
            string path = GetPreviewCollisionConfigPath(configPath);
            previewCollisionConfig = ReadPreviewCollisionConfig(path);
            EnsurePreviewCollisionConfigFile(path, previewCollisionConfig);
        }

        private static string GetPreviewCollisionConfigPath(string? configPath)
        {
            return string.IsNullOrWhiteSpace(configPath)
                ? RuntimeConfigPaths.MainConfigFile
                : configPath;
        }

        private static void EnsurePreviewCollisionConfigFile(string configPath, PreviewCollisionConfig config)
        {
            if (!File.Exists(configPath))
                return;

            List<string> lines = File.ReadAllLines(configPath, System.Text.Encoding.Default).ToList();
            int sectionIndex = lines.FindIndex(line => string.Equals(line.Trim(), "[PreviewCollision]", StringComparison.OrdinalIgnoreCase));
            if (sectionIndex < 0)
            {
                if (lines.Count > 0 && lines[^1].Trim().Length > 0)
                    lines.Add("");
                lines.AddRange(config.ToConfigLines());
                File.WriteAllLines(configPath, lines, System.Text.Encoding.Default);
                return;
            }

            HashSet<string> existingKeys = new(StringComparer.OrdinalIgnoreCase);
            int insertIndex = lines.Count;
            for (int i = sectionIndex + 1; i < lines.Count; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
                {
                    insertIndex = i;
                    break;
                }

                string[] parts = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                    existingKeys.Add(parts[0]);
            }

            List<string> missingLines = config.ToConfigLines()
                .Skip(1)
                .Where(line =>
                {
                    string[] parts = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
                    return parts.Length >= 2 && !existingKeys.Contains(parts[0]);
                })
                .ToList();
            if (missingLines.Count <= 0)
                return;

            lines.InsertRange(insertIndex, missingLines);
            File.WriteAllLines(configPath, lines, System.Text.Encoding.Default);
        }

        public readonly struct PreviewCollisionConfig
        {
            public PreviewCollisionConfig(bool showCollisionArea, PreviewCollisionBoundary boundary)
            {
                ShowCollisionArea = showCollisionArea;
                Boundary = boundary;
            }

            public bool ShowCollisionArea { get; }
            public PreviewCollisionBoundary Boundary { get; }

            public static PreviewCollisionConfig Default => new(false, PreviewCollisionBoundary.Default);

            public PreviewCollisionConfig WithValue(string key, string value)
            {
                PreviewCollisionBoundary boundary = Boundary;
                return key switch
                {
                    "ShowCollisionArea" => new PreviewCollisionConfig(ReadConfigBool(value, ShowCollisionArea), boundary),
                    "ClampArmWidth" => new PreviewCollisionConfig(ShowCollisionArea, boundary.WithClampArmWidth(ReadConfigDouble(value, boundary.ClampArmWidth))),
                    "TopBoundaryAngle" => new PreviewCollisionConfig(ShowCollisionArea, boundary.WithTopBoundaryAngle(ReadConfigDouble(value, boundary.TopBoundaryAngle))),
                    "UpperClampThickness" => new PreviewCollisionConfig(ShowCollisionArea, boundary.WithUpperClampThickness(ReadConfigDouble(value, boundary.UpperClampThickness))),
                    "FlapHeight" => new PreviewCollisionConfig(ShowCollisionArea, boundary.WithFlapHeight(ReadConfigDouble(value, boundary.FlapHeight))),
                    "BottomBoundaryAngle" => new PreviewCollisionConfig(ShowCollisionArea, boundary.WithBottomBoundaryAngle(ReadConfigDouble(value, boundary.BottomBoundaryAngle))),
                    "UpperFlapAngle" => new PreviewCollisionConfig(ShowCollisionArea, boundary.WithUpperFlapAngle(ReadConfigDouble(value, boundary.UpperFlapAngle))),
                    "LowerFlapAngle" => new PreviewCollisionConfig(ShowCollisionArea, boundary.WithLowerFlapAngle(ReadConfigDouble(value, boundary.LowerFlapAngle))),
                    "ParkedFlapRetreatUnit" => new PreviewCollisionConfig(ShowCollisionArea, boundary.WithParkedFlapRetreatUnit(ReadConfigDouble(value, boundary.ParkedFlapRetreatUnit))),
                    "FlapLength" => new PreviewCollisionConfig(ShowCollisionArea, boundary.WithFlapLength(ReadConfigDouble(value, boundary.FlapLength))),
                    "CollisionEnvelopeDepth" => new PreviewCollisionConfig(ShowCollisionArea, boundary.WithCollisionEnvelopeDepth(ReadConfigDouble(value, boundary.CollisionEnvelopeDepth))),
                    "SoftCollisionRatio" => new PreviewCollisionConfig(ShowCollisionArea, boundary.WithSoftCollisionRatio(ReadConfigDouble(value, boundary.SoftCollisionRatio))),
                    _ => this,
                };
            }

            public IEnumerable<string> ToConfigLines()
            {
                yield return "[PreviewCollision]";
                yield return $"ShowCollisionArea {(ShowCollisionArea ? 1 : 0):F2}";
                yield return $"ClampArmWidth {Boundary.ClampArmWidth:F2}";
                yield return $"TopBoundaryAngle {Boundary.TopBoundaryAngle:F2}";
                yield return $"UpperClampThickness {Boundary.UpperClampThickness:F2}";
                yield return $"FlapHeight {Boundary.FlapHeight:F2}";
                yield return $"BottomBoundaryAngle {Boundary.BottomBoundaryAngle:F2}";
                yield return $"UpperFlapAngle {Boundary.UpperFlapAngle:F2}";
                yield return $"LowerFlapAngle {Boundary.LowerFlapAngle:F2}";
                yield return $"ParkedFlapRetreatUnit {Boundary.ParkedFlapRetreatUnit:F2}";
                yield return $"FlapLength {Boundary.FlapLength:F2}";
                yield return $"CollisionEnvelopeDepth {Boundary.CollisionEnvelopeDepth:F2}";
                yield return $"SoftCollisionRatio {Boundary.SoftCollisionRatio:F2}";
            }
        }

        private static bool ReadConfigBool(string value, bool fallback)
        {
            if (bool.TryParse(value, out bool boolValue))
                return boolValue;
            if (double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.CurrentCulture, out double currentValue))
                return Math.Abs(currentValue) > 0.001;
            if (double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double invariantValue))
                return Math.Abs(invariantValue) > 0.001;
            return fallback;
        }

        private static double ReadConfigDouble(string value, double fallback)
        {
            if (double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.CurrentCulture, out double currentValue))
                return currentValue;
            if (double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double invariantValue))
                return invariantValue;
            return fallback;
        }

        public static List<PointF[]> GetPreviewCollisionPolygons(SemiAutoType step)
        {
            // 兼容旧调用：返回钳身、机内禁区、非工作翻板停靠位和工作翻板平移扫掠区。
            return GetPreviewCollisionVizPolygons(step)
                .Select(entry => entry.Points)
                .ToList();
        }

        /// <summary>
        /// 预览碰撞区图示分组：
        /// 机内禁区 + 钳身实体 + 非工作翻板停靠位 + 工作翻板从停靠位到工作位的平移扫掠区。
        /// 线段实际进入区域内部为 Hard；物理实体边界外 2 mm 为 Soft 间隙。
        /// </summary>
        public static List<PreviewCollisionVizPolygon> GetPreviewCollisionVizPolygons(SemiAutoType step)
        {
            PreviewCollisionBoundary boundary = GetPreviewCollisionBoundary();
            List<PreviewCollisionVizPolygon> result = new();

            foreach (PointF[] upperClampPolygon in GetPreviewUpperClampCollisionPolygonParts(boundary))
            {
                AddPreviewCollisionVizPolygon(
                    result,
                    PreviewCollisionVizKind.ClampBody,
                    PreviewCollisionAreaKind.UpperClamp,
                    upperClampPolygon);
            }
            foreach (PointF[] lowerClampPolygon in GetPreviewLowerClampCollisionPolygonParts())
            {
                AddPreviewCollisionVizPolygon(
                    result,
                    PreviewCollisionVizKind.ClampBody,
                    PreviewCollisionAreaKind.LowerClamp,
                    lowerClampPolygon);
            }
            AddPreviewCollisionVizPolygon(
                result,
                PreviewCollisionVizKind.ForbiddenInteriorBelowFeed,
                PreviewCollisionAreaKind.MachineInterior,
                GetPreviewMachineInteriorBelowFeedPoints(boundary, step));
            // 送料区内部、上钳口碰撞区左下外侧 = 安全空间，不画「上侧禁区」夹层。
            // 上侧危险仅上钳口实体本身（ClampBody）与上翻板深穿。

            bool workingLowerFlap = PreviewUsesLowerWorkingFlap(step);
            AddPreviewCollisionVizPolygon(
                result,
                PreviewCollisionVizKind.ParkedFlapNear,
                workingLowerFlap
                    ? PreviewCollisionAreaKind.UpperFlapParked
                    : PreviewCollisionAreaKind.LowerFlapParked,
                GetPreviewParkedFlapCadPolygon(lowerFlap: !workingLowerFlap));
            AddPreviewCollisionVizPolygon(
                result,
                PreviewCollisionVizKind.FlapMotionSweep,
                workingLowerFlap
                    ? PreviewCollisionAreaKind.LowerFlapSweep
                    : PreviewCollisionAreaKind.UpperFlapSweep,
                GetPreviewFlapMotionSweepPolygon(workingLowerFlap));

            return result;
        }

        public enum PreviewCollisionVizKind
        {
            ForbiddenInteriorBelowFeed = 0,
            ClampBody = 1,
            ParkedFlapNear = 2,
            FlapMotionSweep = 3,
        }

        public readonly struct PreviewCollisionVizPolygon
        {
            public PreviewCollisionVizPolygon(
                PreviewCollisionVizKind kind,
                PreviewCollisionAreaKind areaKind,
                PointF[] points)
            {
                Kind = kind;
                AreaKind = areaKind;
                Points = points;
            }

            public PreviewCollisionVizKind Kind { get; }
            public PreviewCollisionAreaKind AreaKind { get; }
            public PointF[] Points { get; }
        }

        private static void AddPreviewCollisionVizPolygon(
            List<PreviewCollisionVizPolygon> polygons,
            PreviewCollisionVizKind kind,
            PreviewCollisionAreaKind areaKind,
            PointF[] polygon)
        {
            PointF[] cleaned = RemoveAdjacentDuplicatePreviewPoints(polygon);
            if (cleaned.Length >= 3 && GetPreviewPolygonArea(cleaned) >= 1.0)
                polygons.Add(new PreviewCollisionVizPolygon(kind, areaKind, cleaned));
        }

        private static List<PointF[]> BuildPreviewCollisionPolygons(SemiAutoType step, PreviewCollisionBoundary boundary)
        {
            // 可行性求值：钳身 + 非工作翻板停靠位 + 工作翻板平移扫掠区。
            // 物理区命中均为 Hard；机内水平以下由专用包络点检强制 Hard；实体外 2 mm 单独记 Soft。
            List<PointF[]> polygons = new();
            foreach (PointF[] upperClampPolygon in GetPreviewUpperClampCollisionPolygonParts(boundary))
                AddPreviewCollisionPolygon(polygons, upperClampPolygon);
            foreach (PointF[] lowerClampPolygon in GetPreviewLowerClampCollisionPolygonParts())
                AddPreviewCollisionPolygon(polygons, lowerClampPolygon);
            foreach (PointF[] flapPolygon in GetPreviewFlapPhysicalPolygons(step))
                AddPreviewCollisionPolygon(polygons, flapPolygon);

            return polygons;
        }

        private static List<PointF[]> BuildPreviewCollisionPolygons(
            SemiAutoType step,
            PreviewCollisionBoundary boundary,
            bool includeInteriorBelowFeed)
        {
            // 兼容旧签名：includeInteriorBelowFeed 仅影响图示路径，求值路径忽略该标志。
            if (includeInteriorBelowFeed)
                return GetPreviewCollisionPolygons(step);
            return BuildPreviewCollisionPolygons(step, boundary);
        }

        public readonly struct PreviewCollisionBoundary
        {
            public PreviewCollisionBoundary(
                double clampArmWidth,
                double topBoundaryAngle,
                double upperClampThickness,
                double flapHeight,
                double bottomBoundaryAngle,
                double upperFlapAngle,
                double lowerFlapAngle,
                double parkedFlapRetreatUnit,
                double flapLength,
                double collisionEnvelopeDepth,
                double softCollisionRatio)
            {
                ClampArmWidth = clampArmWidth;
                TopBoundaryAngle = topBoundaryAngle;
                UpperClampThickness = upperClampThickness;
                FlapHeight = flapHeight;
                BottomBoundaryAngle = bottomBoundaryAngle;
                UpperFlapAngle = upperFlapAngle;
                LowerFlapAngle = lowerFlapAngle;
                ParkedFlapRetreatUnit = parkedFlapRetreatUnit;
                FlapLength = flapLength;
                CollisionEnvelopeDepth = collisionEnvelopeDepth;
                SoftCollisionRatio = softCollisionRatio;
            }

            public double ClampArmWidth { get; }
            public double TopBoundaryAngle { get; }
            public double UpperClampThickness { get; }
            public double FlapHeight { get; }
            public double BottomBoundaryAngle { get; }
            public double UpperFlapAngle { get; }
            public double LowerFlapAngle { get; }
            public double ParkedFlapRetreatUnit { get; }
            public double FlapLength { get; }
            public double CollisionEnvelopeDepth { get; }
            // 兼容旧 PreviewCollision 配置；当前只作为 Soft 风险罚分强度，不再划分 Hard/Soft。
            public double SoftCollisionRatio { get; }
            public double UpperClampVerticalOffset
            {
                get
                {
                    double cosine = Math.Cos(TopBoundaryAngle * Math.PI / 180.0);
                    return UpperClampThickness / Math.Max(0.001, Math.Abs(cosine));
                }
            }

            public double WorkingFlapWidth => FlapHeight;

            public PreviewCollisionBoundary WithClampArmWidth(double value) => new(
                value,
                TopBoundaryAngle,
                UpperClampThickness,
                FlapHeight,
                BottomBoundaryAngle,
                UpperFlapAngle,
                LowerFlapAngle,
                ParkedFlapRetreatUnit,
                FlapLength,
                CollisionEnvelopeDepth,
                SoftCollisionRatio);

            public PreviewCollisionBoundary WithTopBoundaryAngle(double value) => new(
                ClampArmWidth,
                value,
                UpperClampThickness,
                FlapHeight,
                BottomBoundaryAngle,
                UpperFlapAngle,
                LowerFlapAngle,
                ParkedFlapRetreatUnit,
                FlapLength,
                CollisionEnvelopeDepth,
                SoftCollisionRatio);

            public PreviewCollisionBoundary WithUpperClampThickness(double value) => new(
                ClampArmWidth,
                TopBoundaryAngle,
                value,
                FlapHeight,
                BottomBoundaryAngle,
                UpperFlapAngle,
                LowerFlapAngle,
                ParkedFlapRetreatUnit,
                FlapLength,
                CollisionEnvelopeDepth,
                SoftCollisionRatio);

            public PreviewCollisionBoundary WithFlapHeight(double value) => new(
                ClampArmWidth,
                TopBoundaryAngle,
                UpperClampThickness,
                value,
                BottomBoundaryAngle,
                UpperFlapAngle,
                LowerFlapAngle,
                ParkedFlapRetreatUnit,
                FlapLength,
                CollisionEnvelopeDepth,
                SoftCollisionRatio);

            public PreviewCollisionBoundary WithBottomBoundaryAngle(double value) => new(
                ClampArmWidth,
                TopBoundaryAngle,
                UpperClampThickness,
                FlapHeight,
                value,
                UpperFlapAngle,
                LowerFlapAngle,
                ParkedFlapRetreatUnit,
                FlapLength,
                CollisionEnvelopeDepth,
                SoftCollisionRatio);

            public PreviewCollisionBoundary WithUpperFlapAngle(double value) => new(
                ClampArmWidth,
                TopBoundaryAngle,
                UpperClampThickness,
                FlapHeight,
                BottomBoundaryAngle,
                value,
                LowerFlapAngle,
                ParkedFlapRetreatUnit,
                FlapLength,
                CollisionEnvelopeDepth,
                SoftCollisionRatio);

            public PreviewCollisionBoundary WithLowerFlapAngle(double value) => new(
                ClampArmWidth,
                TopBoundaryAngle,
                UpperClampThickness,
                FlapHeight,
                BottomBoundaryAngle,
                UpperFlapAngle,
                value,
                ParkedFlapRetreatUnit,
                FlapLength,
                CollisionEnvelopeDepth,
                SoftCollisionRatio);

            public PreviewCollisionBoundary WithParkedFlapRetreatUnit(double value) => new(
                ClampArmWidth,
                TopBoundaryAngle,
                UpperClampThickness,
                FlapHeight,
                BottomBoundaryAngle,
                UpperFlapAngle,
                LowerFlapAngle,
                value,
                FlapLength,
                CollisionEnvelopeDepth,
                SoftCollisionRatio);

            public PreviewCollisionBoundary WithFlapLength(double value) => new(
                ClampArmWidth,
                TopBoundaryAngle,
                UpperClampThickness,
                FlapHeight,
                BottomBoundaryAngle,
                UpperFlapAngle,
                LowerFlapAngle,
                ParkedFlapRetreatUnit,
                value,
                CollisionEnvelopeDepth,
                SoftCollisionRatio);

            public PreviewCollisionBoundary WithCollisionEnvelopeDepth(double value) => new(
                ClampArmWidth,
                TopBoundaryAngle,
                UpperClampThickness,
                FlapHeight,
                BottomBoundaryAngle,
                UpperFlapAngle,
                LowerFlapAngle,
                ParkedFlapRetreatUnit,
                FlapLength,
                value,
                SoftCollisionRatio);

            public PreviewCollisionBoundary WithSoftCollisionRatio(double value) => new(
                ClampArmWidth,
                TopBoundaryAngle,
                UpperClampThickness,
                FlapHeight,
                BottomBoundaryAngle,
                UpperFlapAngle,
                LowerFlapAngle,
                ParkedFlapRetreatUnit,
                FlapLength,
                CollisionEnvelopeDepth,
                value);

            public static PreviewCollisionBoundary Default => new(
                clampArmWidth: 12.0,
                topBoundaryAngle: 40.0,
                upperClampThickness: 10.0,
                flapHeight: 12.0,
                bottomBoundaryAngle: 40.0,
                upperFlapAngle: 80.0,
                lowerFlapAngle: 80.0,
                parkedFlapRetreatUnit: 50.0,
                flapLength: 160.0,
                collisionEnvelopeDepth: 123.75,
                softCollisionRatio: 0.3);

            public static PreviewCollisionBoundary LegacyDefault => new(
                clampArmWidth: 12.0,
                topBoundaryAngle: 45.0,
                upperClampThickness: 15.0,
                flapHeight: 15.0,
                bottomBoundaryAngle: 35.0,
                upperFlapAngle: 80.0,
                lowerFlapAngle: 80.0,
                parkedFlapRetreatUnit: 50.0,
                flapLength: 400.0,
                collisionEnvelopeDepth: 123.75,
                softCollisionRatio: 0.3);
        }

        public static bool PreviewUsesLowerWorkingFlap(SemiAutoType step)
        {
            return step.折弯方向 == 0;
        }

        public static bool PreviewComparesWorkingFlapAfterFeed(bool showingFlipCompletionState, bool isFoldCompletionState)
        {
            return !showingFlipCompletionState;
        }

        public static double GetPreviewParkedFlapRetreatHeight(SemiAutoType step, PreviewCollisionBoundary boundary)
        {
            int displayedRetractValue = Math.Clamp(step.翻板收缩值 + 1, 1, 4);
            return displayedRetractValue * boundary.ParkedFlapRetreatUnit;
        }

        public static PointF GetPreviewParkedFlapOrigin(
            SemiAutoType step,
            bool lowerFlap,
            PreviewCollisionBoundary boundary)
        {
            double retreat = GetPreviewParkedFlapRetreatHeight(step, boundary);
            double retreatAngle = lowerFlap
                ? 180.0 + boundary.BottomBoundaryAngle
                : 180.0 - boundary.TopBoundaryAngle;
            double radians = ToRadians(retreatAngle);
            float verticalOffset = lowerFlap ? -10.0f : 10.0f;
            return new PointF(
                (float)(retreat * Math.Cos(radians)) - 15.0f,
                (float)(retreat * Math.Sin(radians)) + verticalOffset);
        }

        private const double PreviewCollisionSafetyClearance = 2.0;
        public static double PreviewCollisionSafetyClearanceMm => PreviewCollisionSafetyClearance;

        internal static IReadOnlyList<PointF[]> GetPreviewFlapPhysicalPolygons(SemiAutoType step)
        {
            List<PointF[]> polygons = new();
            bool workingLowerFlap = PreviewUsesLowerWorkingFlap(step);

            polygons.Add(GetPreviewParkedFlapCadPolygon(lowerFlap: !workingLowerFlap));
            // 工作翻板保持 CAD 原形和倾角，从完全收回位平移到钳口附近。
            // 碰撞区取整个平移通道，确保停靠位、工作位及两者之间的运动位置全部被覆盖。
            polygons.Add(GetPreviewFlapMotionSweepPolygon(workingLowerFlap));

            return polygons;
        }

        internal static PointF[] GetPreviewParkedFlapCadPolygon(bool lowerFlap)
        {
            // 设备截面图.dxf：绿色/橙色 HATCH，均为完全收回位置。
            return lowerFlap
                ?
                [
                    new PointF(-171.100f, -187.545f),
                    new PointF(-167.330f, -187.545f),
                    new PointF(-164.509f, -171.545f),
                    new PointF(-168.100f, -171.545f),
                    new PointF(-168.100f, -161.545f),
                    new PointF(-156.100f, -149.545f),
                    new PointF(-156.100f, -142.045f),
                    new PointF(-156.603f, -141.545f),
                    new PointF(-165.896f, -141.545f),
                    new PointF(-166.247f, -141.692f),
                    new PointF(-186.100f, -161.545f),
                    new PointF(-237.326f, -452.064f),
                    new PointF(-214.676f, -456.057f),
                    new PointF(-171.100f, -208.928f),
                ]
                :
                [
                    new PointF(-214.728f, 456.380f),
                    new PointF(-237.378f, 452.386f),
                    new PointF(-186.152f, 161.867f),
                    new PointF(-166.299f, 142.014f),
                    new PointF(-165.945f, 141.867f),
                    new PointF(-156.652f, 141.867f),
                    new PointF(-156.152f, 142.371f),
                    new PointF(-156.152f, 149.867f),
                    new PointF(-168.152f, 161.867f),
                    new PointF(-168.152f, 171.867f),
                    new PointF(-164.561f, 171.867f),
                ];
        }

        internal static PointF[] GetPreviewWorkingFlapPositionPolygon(bool lowerFlap)
        {
            PointF[] parked = GetPreviewParkedFlapCadPolygon(lowerFlap);
            PointF nose = lowerFlap
                ? new PointF(-156.603f, -141.545f)
                : new PointF(-156.152f, 141.867f);
            // 工作位保持 CAD 停靠位的实体形状与倾角，仅整体滑到钳口附近：
            // 下翻板最高上边贴送料水平线，上翻板最低下端贴送料水平线。
            return parked
                .Select(point => new PointF(point.X - nose.X, point.Y - nose.Y))
                .ToArray();
        }

        internal static PointF[] GetPreviewFlapMotionSweepPolygon(bool lowerFlap)
        {
            PointF[] parked = GetPreviewParkedFlapCadPolygon(lowerFlap);
            PointF[] working = GetPreviewWorkingFlapPositionPolygon(lowerFlap);

            // 平移扫掠 = CAD 实体与位移线段的 Minkowski 和。
            // 使用两端全部顶点的凸包形成保守包络，宁可多留安全空间，也不能漏掉中间运动位置。
            return BuildPreviewConvexHull(parked.Concat(working));
        }

        internal static PointF[] GetPreviewFlapCollisionEnvelope(SemiAutoType step, bool lowerFlap)
        {
            return PreviewUsesLowerWorkingFlap(step) == lowerFlap
                ? GetPreviewFlapMotionSweepPolygon(lowerFlap)
                : GetPreviewParkedFlapCadPolygon(lowerFlap);
        }

        private static PointF[] BuildPreviewConvexHull(IEnumerable<PointF> points)
        {
            List<PointF> sorted = points
                .OrderBy(point => point.X)
                .ThenBy(point => point.Y)
                .ToList();
            if (sorted.Count <= 1)
                return sorted.ToArray();

            List<PointF> lower = new();
            foreach (PointF point in sorted)
            {
                while (lower.Count >= 2
                    && PreviewHullCross(lower[^2], lower[^1], point) <= 0.0)
                {
                    lower.RemoveAt(lower.Count - 1);
                }
                lower.Add(point);
            }

            List<PointF> upper = new();
            for (int i = sorted.Count - 1; i >= 0; i--)
            {
                PointF point = sorted[i];
                while (upper.Count >= 2
                    && PreviewHullCross(upper[^2], upper[^1], point) <= 0.0)
                {
                    upper.RemoveAt(upper.Count - 1);
                }
                upper.Add(point);
            }

            lower.RemoveAt(lower.Count - 1);
            upper.RemoveAt(upper.Count - 1);
            lower.AddRange(upper);
            return lower.ToArray();
        }

        private static double PreviewHullCross(PointF origin, PointF first, PointF second)
        {
            return (first.X - origin.X) * (second.Y - origin.Y)
                - (first.Y - origin.Y) * (second.X - origin.X);
        }

        private static PointF[] RotatePreviewPolygon(
            IReadOnlyList<PointF> polygon,
            PointF center,
            double degrees)
        {
            double radians = ToRadians(degrees);
            double cosine = Math.Cos(radians);
            double sine = Math.Sin(radians);
            PointF[] result = new PointF[polygon.Count];
            for (int i = 0; i < polygon.Count; i++)
            {
                double x = polygon[i].X - center.X;
                double y = polygon[i].Y - center.Y;
                result[i] = new PointF(
                    (float)(center.X + x * cosine - y * sine),
                    (float)(center.Y + x * sine + y * cosine));
            }

            return result;
        }

        public static PointF[] GetPreviewFlapAreaPoints(
            bool lowerFlap,
            PointF origin,
            PreviewCollisionBoundary boundary)
        {
            GetPreviewFlapBasis(lowerFlap, boundary, out double ux, out double uy, out _, out _);
            double width = boundary.WorkingFlapWidth;
            double endAlong = boundary.FlapLength;
            PointF frontLeft = lowerFlap && Math.Abs(origin.X) <= 0.001f && Math.Abs(origin.Y) <= 0.001f
                ? new PointF(-10.0f, origin.Y)
                : origin;
            PointF frontRight = new((float)(frontLeft.X + width), frontLeft.Y);

            return
            [
                frontLeft,
                new PointF((float)(frontLeft.X + endAlong * ux), (float)(frontLeft.Y + endAlong * uy)),
                new PointF((float)(frontRight.X + endAlong * ux), (float)(frontRight.Y + endAlong * uy)),
                frontRight,
            ];
        }

        public static PointF[] GetPreviewFlapContourBandPoints(
            bool lowerFlap,
            PointF origin,
            PreviewCollisionBoundary boundary)
        {
            PointF[] flapArea = GetPreviewFlapAreaPoints(lowerFlap, origin, boundary);
            float collisionOffsetX = lowerFlap ? -6.0f : -15.0f;
            PointF innerStart = flapArea[0];
            PointF innerEnd = flapArea[1];
            PointF outerEnd = flapArea[2];
            PointF outerStart = flapArea[3];
            PointF outsideOffset = new(outerStart.X - innerStart.X, outerStart.Y - innerStart.Y);

            return
            [
                new PointF(outerStart.X + collisionOffsetX, outerStart.Y),
                new PointF(outerEnd.X + collisionOffsetX, outerEnd.Y),
                new PointF(outerEnd.X + outsideOffset.X + collisionOffsetX, outerEnd.Y + outsideOffset.Y),
                new PointF(outerStart.X + outsideOffset.X + collisionOffsetX, outerStart.Y + outsideOffset.Y),
            ];
        }

        public static PointF[] GetPreviewFlapCollisionPolygonPoints(
            bool lowerFlap,
            PointF origin,
            PreviewCollisionBoundary boundary)
        {
            PointF[] contourBand = GetPreviewFlapContourBandPoints(lowerFlap, origin, boundary);
            PreviewCollisionLine clampBoundary = ClampBoundaryLine(!lowerFlap, -boundary.CollisionEnvelopeDepth, boundary);
            PreviewCollisionLine flapOuterEdge = FlapOuterEdgeLine(contourBand);

            double minX = Math.Min(
                Math.Min(clampBoundary.Start.X, clampBoundary.End.X),
                contourBand.Min(point => point.X)) - 4.0;
            double maxX = Math.Max(
                Math.Max(clampBoundary.Start.X, clampBoundary.End.X),
                contourBand.Max(point => point.X)) + 4.0;
            double minY = lowerFlap
                ? Math.Min(contourBand.Min(point => point.Y), clampBoundary.End.Y) - 4.0
                : -4.0;
            double maxY = lowerFlap
                ? 4.0
                : Math.Max(contourBand.Max(point => point.Y), clampBoundary.End.Y) + 4.0;

            PointF[] polygon = RectPolygon(new PreviewCollisionRect(minX, maxX, minY, maxY));
            polygon = ClipPreviewPolygonByVisualRightOfLine(polygon, clampBoundary);
            polygon = ClipPreviewPolygonByVisualLeftOfLine(polygon, flapOuterEdge);

            return lowerFlap
                ? ClipPreviewPolygonBelowFeedPlane(polygon)
                : ClipPreviewPolygonAboveFeedPlane(polygon);
        }

        private static void AddPreviewSafetyClearanceSegments(
            List<PreviewCollisionSegmentDetail> details,
            HashSet<int> addedSegments,
            IReadOnlyList<PointF> machineProfile,
            SemiAutoType step,
            PreviewCollisionBoundary boundary,
            IReadOnlyList<PreviewCollisionVizPolygon> collisionAreas)
        {
            for (int segmentIndex = 0; segmentIndex < machineProfile.Count - 1; segmentIndex++)
            {
                if (addedSegments.Contains(segmentIndex)
                    || IsCurrentPreviewFoldSegment(segmentIndex, step, machineProfile.Count))
                {
                    continue;
                }

                PointF start = machineProfile[segmentIndex];
                PointF end = machineProfile[segmentIndex + 1];
                if (IsPreviewHorizontalFeedPlaneSegment(start, end)
                    || IsPreviewFoldPointIncidentSegment(start, end))
                    continue;

                HashSet<PreviewCollisionAreaKind> clearanceAreas = new();
                foreach (PreviewCollisionVizPolygon area in collisionAreas)
                {
                    double clearance = GetPreviewSegmentToPolygonsDistanceExcludingNormalFoldContact(
                        start,
                        end,
                        new[] { area.Points });
                    if (clearance <= PreviewCollisionSafetyClearance + 0.001)
                        clearanceAreas.Add(area.AreaKind);
                }

                foreach (PreviewCollisionAreaKind areaKind in clearanceAreas)
                {
                    addedSegments.Add(segmentIndex);
                    details.Add(new PreviewCollisionSegmentDetail(
                        segmentIndex,
                        Math.Max(0.000001, boundary.SoftCollisionRatio),
                        PreviewCollisionSeverity.Soft,
                        areaKind));
                }
            }
        }

        private static bool IsCurrentPreviewFoldSegment(int segmentIndex, SemiAutoType step, int profilePointCount)
        {
            int anchorIndex = GetValidAnchorIndex(step.坐标序号, profilePointCount);
            return step.内外选择 == 0
                ? segmentIndex == anchorIndex - 1
                : segmentIndex == anchorIndex;
        }

        private static bool IsPreviewClampFoldPoint(PointF point)
        {
            return Math.Abs(point.X) <= 0.001 && Math.Abs(point.Y) <= 0.001;
        }

        private static bool IsPreviewFoldPointIncidentSegment(PointF start, PointF end)
        {
            // 钳口和工作翻板都在折弯点附近。板料端点正常接触折弯点时不产生 2 mm Soft；
            // 实际进入任一碰撞区的 Hard 已在前一阶段完成检测，不受此豁免影响。
            return IsPreviewClampFoldPoint(start) || IsPreviewClampFoldPoint(end);
        }

        private static bool IsPreviewHorizontalFeedPlaneSegment(PointF start, PointF end)
        {
            // 预览固定为 1 px = 2 mm。送料侧和折弯侧一视同仁：水平线本身不构成碰撞区，
            // 因此落在进给水平线 ±1 px 内的线段不参与 Hard 或 2 mm Soft 检测。
            const float feedPlaneTolerance = 2.0f;
            return Math.Abs(start.Y) <= feedPlaneTolerance
                && Math.Abs(end.Y) <= feedPlaneTolerance
                && Math.Abs(start.Y - end.Y) <= feedPlaneTolerance;
        }

        private static double GetUpperFoldBoundaryY(double x, PreviewCollisionBoundary boundary)
        {
            return -Math.Tan(ToRadians(boundary.TopBoundaryAngle)) * x;
        }

        private static double GetLowerFoldBoundaryY(double x, PreviewCollisionBoundary boundary)
        {
            return Math.Tan(ToRadians(boundary.BottomBoundaryAngle)) * x;
        }

        /// <summary>
        /// 下钳口上表面与下翻板（工作位）包络在给定 X 处的最高点（最靠近进给水平）。
        /// </summary>
        private static double GetLowerClampAndFlapEnvelopeTopY(
            double x,
            PreviewCollisionBoundary boundary,
            bool lowerFlapWorking)
        {
            double clampTopY = double.NegativeInfinity;
            foreach (PointF[] lowerClampPolygon in GetPreviewLowerClampCollisionPolygonParts())
            {
                clampTopY = Math.Max(
                    clampTopY,
                    SamplePreviewPolygonMaxYAtX(lowerClampPolygon, x));
            }
            if (double.IsNegativeInfinity(clampTopY))
                clampTopY = GetLowerFoldBoundaryY(x, boundary);

            PointF[] lowerFlap = lowerFlapWorking
                ? GetPreviewWorkingFlapPositionPolygon(lowerFlap: true)
                : GetPreviewParkedFlapCadPolygon(lowerFlap: true);
            double flapEnvelope = SamplePreviewPolygonMaxYAtX(lowerFlap, x);

            if (double.IsNegativeInfinity(flapEnvelope))
                return clampTopY;
            return Math.Max(clampTopY, flapEnvelope);
        }

        private static float GetPreviewMachineInteriorMinimumX()
        {
            return GetPreviewLowerClampCollisionPolygonParts()
                .SelectMany(polygon => polygon)
                .Min(point => point.X);
        }

        private static double SamplePreviewPolygonMaxYAtX(IReadOnlyList<PointF> polygon, double x)
        {
            if (polygon == null || polygon.Count < 2)
                return double.NegativeInfinity;

            double maxY = double.NegativeInfinity;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i, i++)
            {
                PointF a = polygon[j];
                PointF b = polygon[i];
                double minX = Math.Min(a.X, b.X);
                double maxX = Math.Max(a.X, b.X);
                if (x < minX - 0.001 || x > maxX + 0.001)
                    continue;

                if (Math.Abs(b.X - a.X) < 0.001)
                {
                    maxY = Math.Max(maxY, Math.Max(a.Y, b.Y));
                    continue;
                }

                double t = (x - a.X) / (b.X - a.X);
                if (t < -0.001 || t > 1.001)
                    continue;
                double y = a.Y + t * (b.Y - a.Y);
                if (y > maxY)
                    maxY = y;
            }

            return maxY;
        }

        private static double GetPreviewCollisionSegmentRatio(
            PointF start,
            PointF end,
            IReadOnlyList<PointF[]> collisionPolygons)
        {
            double segmentLength = GetPreviewSegmentLength(start, end);
            if (segmentLength < 0.001)
                return 0.0;

            List<PreviewSegmentInterval> intervals = new();
            foreach (PointF[] polygon in collisionPolygons)
                AddPreviewPolygonIntervals(intervals, start, end, polygon);

            double covered = MergePreviewIntervals(intervals)
                .Sum(interval => Math.Max(0.0, interval.End - interval.Start));
            return Math.Clamp(covered, 0.0, 1.0);
        }

        private static double GetPreviewSegmentToPolygonsDistance(
            PointF start,
            PointF end,
            IReadOnlyList<PointF[]> polygons)
        {
            double minimum = double.PositiveInfinity;
            foreach (PointF[] polygon in polygons)
            {
                for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i, i++)
                {
                    PointF edgeStart = polygon[j];
                    PointF edgeEnd = polygon[i];
                    if (GetPreviewSegmentIntersectionParameters(start, end, edgeStart, edgeEnd).Any())
                        return 0.0;

                    minimum = Math.Min(minimum, DistanceFromPreviewPointToSegment(start, edgeStart, edgeEnd));
                    minimum = Math.Min(minimum, DistanceFromPreviewPointToSegment(end, edgeStart, edgeEnd));
                    minimum = Math.Min(minimum, DistanceFromPreviewPointToSegment(edgeStart, start, end));
                    minimum = Math.Min(minimum, DistanceFromPreviewPointToSegment(edgeEnd, start, end));
                }
            }

            return minimum;
        }

        private static double GetPreviewSegmentToPolygonsDistanceExcludingNormalFoldContact(
            PointF start,
            PointF end,
            IReadOnlyList<PointF[]> polygons)
        {
            PointF distanceStart = start;
            PointF distanceEnd = end;
            // 折弯点是板料、钳口鼻端与工作翻板的设计接触点。先裁掉 2 mm
            // 距离带对应的端部，再检查剩余板段；继续穿入任一实体仍会判 Hard。
            TrimPreviewSegmentFoldPointContact(ref distanceStart, ref distanceEnd);
            if (GetPreviewSegmentLength(distanceStart, distanceEnd) < 0.001)
                return double.PositiveInfinity;

            double minimum = double.PositiveInfinity;
            foreach (PointF[] polygon in polygons)
            {
                minimum = Math.Min(
                    minimum,
                    GetPreviewSegmentToPolygonsDistance(distanceStart, distanceEnd, [polygon]));
            }

            return minimum;
        }

        private static void TrimPreviewSegmentFoldPointContact(ref PointF start, ref PointF end)
        {
            bool startIsFoldPoint = IsPreviewClampFoldPoint(start);
            bool endIsFoldPoint = IsPreviewClampFoldPoint(end);
            if (!startIsFoldPoint && !endIsFoldPoint)
                return;

            double length = GetPreviewSegmentLength(start, end);
            if (length <= PreviewCollisionSafetyClearance + 0.01)
            {
                start = end;
                return;
            }

            double trimRatio = (PreviewCollisionSafetyClearance + 0.01) / length;
            if (startIsFoldPoint)
                start = InterpolatePreviewSegmentPoint(start, end, trimRatio);
            else
                end = InterpolatePreviewSegmentPoint(start, end, 1.0 - trimRatio);
        }

        private static double DistanceFromPreviewPointToSegment(
            PointF point,
            PointF segmentStart,
            PointF segmentEnd)
        {
            double dx = segmentEnd.X - segmentStart.X;
            double dy = segmentEnd.Y - segmentStart.Y;
            double lengthSquared = dx * dx + dy * dy;
            if (lengthSquared <= 0.000001)
                return GetPreviewSegmentLength(point, segmentStart);

            double t = ((point.X - segmentStart.X) * dx + (point.Y - segmentStart.Y) * dy) / lengthSquared;
            t = Math.Clamp(t, 0.0, 1.0);
            PointF projection = new(
                (float)(segmentStart.X + t * dx),
                (float)(segmentStart.Y + t * dy));
            return GetPreviewSegmentLength(point, projection);
        }

        /// <summary>
        /// 机内禁区图示：进给水平面与「下钳口+下翻板上沿包络」之间的夹层（X&lt;0）。
        /// 不再画水平以下整块大矩形。
        /// </summary>
        private static PointF[] GetPreviewMachineInteriorBelowFeedPoints(
            PreviewCollisionBoundary boundary,
            SemiAutoType step)
        {
            float leftBoundary = GetPreviewMachineInteriorMinimumX();
            const float mouthInset = 0.5f;
            const int samples = 32;

            List<PointF> poly = new(samples + 4)
            {
                new PointF(-mouthInset, 0f),
                new PointF(leftBoundary, 0f),
            };

            for (int i = 0; i <= samples; i++)
            {
                float x = leftBoundary + (-mouthInset - leftBoundary) * i / samples;
                float y = (float)GetLowerClampAndFlapEnvelopeTopY(
                    x,
                    boundary,
                    PreviewUsesLowerWorkingFlap(step));
                if (y > -0.001f)
                    y = -0.001f;
                poly.Add(new PointF(x, y));
            }

            return RemoveAdjacentDuplicatePreviewPoints(poly.ToArray());
        }

        private static void AddPreviewCollisionPolygon(List<PointF[]> polygons, PointF[] polygon)
        {
            PointF[] cleaned = RemoveAdjacentDuplicatePreviewPoints(polygon);
            if (cleaned.Length >= 3 && GetPreviewPolygonArea(cleaned) >= 1.0)
                polygons.Add(cleaned);
        }

        private static PreviewCollisionLine ClampBoundaryLine(bool upFold, double leftX, PreviewCollisionBoundary boundary)
        {
            PointF end = upFold
                ? new PointF((float)leftX, (float)GetUpperFoldBoundaryY(leftX, boundary))
                : new PointF((float)leftX, (float)GetLowerFoldBoundaryY(leftX, boundary));
            return new PreviewCollisionLine(PointF.Empty, end);
        }

        private static PreviewCollisionLine FlapOuterEdgeLine(IReadOnlyList<PointF> flapPolygon)
        {
            return new PreviewCollisionLine(flapPolygon[3], flapPolygon[2]);
        }

        private static PointF[] RectPolygon(PreviewCollisionRect rect)
        {
            return
            [
                new PointF((float)rect.MinX, (float)rect.MinY),
                new PointF((float)rect.MaxX, (float)rect.MinY),
                new PointF((float)rect.MaxX, (float)rect.MaxY),
                new PointF((float)rect.MinX, (float)rect.MaxY),
            ];
        }

        private static PointF[] ClipPreviewPolygonByVisualLeftOfLine(IReadOnlyList<PointF> points, PreviewCollisionLine line)
        {
            return ClipPreviewPolygonByBoundary(
                points,
                point => IsOnVisualLeftOfLine(point, line),
                (start, end) => IntersectPreviewSegmentWithLine(start, end, line));
        }

        private static PointF[] ClipPreviewPolygonByVisualRightOfLine(IReadOnlyList<PointF> points, PreviewCollisionLine line)
        {
            return ClipPreviewPolygonByBoundary(
                points,
                point => !IsOnVisualLeftOfLine(point, line) || PointOnInfinitePreviewLine(point, line),
                (start, end) => IntersectPreviewSegmentWithLine(start, end, line));
        }

        private static PointF[] ClipPreviewPolygonByBoundary(
            IReadOnlyList<PointF> points,
            Func<PointF, bool> isInside,
            Func<PointF, PointF, PointF> intersect)
        {
            if (points.Count <= 0)
                return [];

            List<PointF> clipped = new();
            for (int i = 0; i < points.Count; i++)
            {
                PointF current = points[i];
                PointF previous = points[(i + points.Count - 1) % points.Count];
                bool currentInside = isInside(current);
                bool previousInside = isInside(previous);
                if (currentInside != previousInside)
                    clipped.Add(intersect(previous, current));
                if (currentInside)
                    clipped.Add(current);
            }

            return RemoveAdjacentDuplicatePreviewPoints(clipped);
        }

        private static PointF[] RemoveAdjacentDuplicatePreviewPoints(IReadOnlyList<PointF> points)
        {
            List<PointF> result = new();
            foreach (PointF point in points)
            {
                if (result.Count == 0 || GetPreviewSegmentLength(result[^1], point) > 0.001)
                    result.Add(point);
            }

            if (result.Count > 1 && GetPreviewSegmentLength(result[0], result[^1]) <= 0.001)
                result.RemoveAt(result.Count - 1);
            return result.ToArray();
        }

        private static bool IsOnVisualLeftOfLine(PointF point, PreviewCollisionLine line)
        {
            double dy = line.End.Y - line.Start.Y;
            if (Math.Abs(dy) < 0.001)
                return point.X <= Math.Max(line.Start.X, line.End.X) + 0.001;

            double t = (point.Y - line.Start.Y) / dy;
            double lineX = line.Start.X + (line.End.X - line.Start.X) * t;
            return point.X <= lineX + 0.001;
        }

        private static bool PointOnInfinitePreviewLine(PointF point, PreviewCollisionLine line)
        {
            return Math.Abs(GetPreviewLineSide(line, point)) <= 0.001;
        }

        private static double GetPreviewLineSide(PreviewCollisionLine line, PointF point)
        {
            return (line.End.X - line.Start.X) * (point.Y - line.Start.Y)
                - (line.End.Y - line.Start.Y) * (point.X - line.Start.X);
        }

        private static PointF IntersectPreviewSegmentWithLine(PointF start, PointF end, PreviewCollisionLine line)
        {
            double segmentX = end.X - start.X;
            double segmentY = end.Y - start.Y;
            double lineX = line.End.X - line.Start.X;
            double lineY = line.End.Y - line.Start.Y;
            double denominator = segmentX * lineY - segmentY * lineX;
            if (Math.Abs(denominator) < 0.001)
                return start;

            double t = ((line.Start.X - start.X) * lineY - (line.Start.Y - start.Y) * lineX) / denominator;
            return new PointF(
                (float)(start.X + t * segmentX),
                (float)(start.Y + t * segmentY));
        }

        private static double GetPreviewPolygonArea(IReadOnlyList<PointF> points)
        {
            double area = 0.0;
            for (int i = 0, j = points.Count - 1; i < points.Count; j = i, i++)
                area += points[j].X * points[i].Y - points[i].X * points[j].Y;
            return Math.Abs(area) / 2.0;
        }

        private static void AddPreviewPolygonIntervals(
            List<PreviewSegmentInterval> intervals,
            PointF start,
            PointF end,
            IReadOnlyList<PointF> polygon)
        {
            if (polygon.Count < 3)
                return;

            List<double> cuts = [0.0, 1.0];
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i, i++)
            {
                foreach (double t in GetPreviewSegmentIntersectionParameters(start, end, polygon[j], polygon[i]))
                    cuts.Add(t);
            }

            List<double> sorted = cuts
                .Where(t => t >= -0.001 && t <= 1.001)
                .Select(t => Math.Clamp(Math.Round(t, 6), 0.0, 1.0))
                .Distinct()
                .OrderBy(t => t)
                .ToList();

            bool addedInterval = false;
            for (int i = 0; i < sorted.Count - 1; i++)
            {
                double intervalStart = sorted[i];
                double intervalEnd = sorted[i + 1];
                if (intervalEnd - intervalStart <= 0.000001)
                    continue;

                double mid = (intervalStart + intervalEnd) / 2.0;
                PointF midPoint = InterpolatePreviewSegmentPoint(start, end, mid);
                // 只有进入多边形内部的正长度区间才算 Hard。
                // 沿边或仅触碰一个边界点不属于“进入碰撞区”。
                if (PointInPreviewPolygon(midPoint, polygon)
                    && !PointOnPreviewPolygonEdge(midPoint, polygon))
                {
                    intervals.Add(new PreviewSegmentInterval(intervalStart, intervalEnd));
                    addedInterval = true;
                }
            }

            if (!addedInterval && (PointOnPreviewPolygonEdge(start, polygon) || PointOnPreviewPolygonEdge(end, polygon)))
                intervals.Add(new PreviewSegmentInterval(0.0, 0.0));
        }

        private static IEnumerable<double> GetPreviewSegmentIntersectionParameters(PointF a, PointF b, PointF c, PointF d)
        {
            double rx = b.X - a.X;
            double ry = b.Y - a.Y;
            double sx = d.X - c.X;
            double sy = d.Y - c.Y;
            double denominator = Cross2(rx, ry, sx, sy);
            double qpx = c.X - a.X;
            double qpy = c.Y - a.Y;

            if (Math.Abs(denominator) < 0.000001)
            {
                if (Math.Abs(Cross2(qpx, qpy, rx, ry)) > 0.001)
                    yield break;

                double rr = rx * rx + ry * ry;
                if (rr < 0.000001)
                    yield break;

                double firstProjection = ((c.X - a.X) * rx + (c.Y - a.Y) * ry) / rr;
                double secondProjection = ((d.X - a.X) * rx + (d.Y - a.Y) * ry) / rr;
                double overlapStart = Math.Max(0.0, Math.Min(firstProjection, secondProjection));
                double overlapEnd = Math.Min(1.0, Math.Max(firstProjection, secondProjection));
                if (overlapEnd < overlapStart - 0.000001)
                    yield break;

                yield return overlapStart;
                if (overlapEnd > overlapStart + 0.000001)
                    yield return overlapEnd;
                yield break;
            }

            double t = Cross2(qpx, qpy, sx, sy) / denominator;
            double u = Cross2(qpx, qpy, rx, ry) / denominator;
            if (t >= -0.001 && t <= 1.001 && u >= -0.001 && u <= 1.001)
                yield return t;
        }

        private static List<PreviewSegmentInterval> MergePreviewIntervals(IEnumerable<PreviewSegmentInterval> intervals)
        {
            List<PreviewSegmentInterval> sorted = intervals
                .Where(interval => interval.End - interval.Start > 0.000001)
                .OrderBy(interval => interval.Start)
                .ToList();
            List<PreviewSegmentInterval> merged = new();
            foreach (PreviewSegmentInterval interval in sorted)
            {
                if (merged.Count == 0 || interval.Start > merged[^1].End + 0.000001)
                {
                    merged.Add(interval);
                    continue;
                }

                PreviewSegmentInterval previous = merged[^1];
                merged[^1] = new PreviewSegmentInterval(previous.Start, Math.Max(previous.End, interval.End));
            }

            return merged;
        }

        private static PointF InterpolatePreviewSegmentPoint(PointF start, PointF end, double t)
        {
            return new PointF(
                (float)(start.X + (end.X - start.X) * t),
                (float)(start.Y + (end.Y - start.Y) * t));
        }

        private static double GetPreviewSegmentLength(PointF start, PointF end)
        {
            double dx = end.X - start.X;
            double dy = end.Y - start.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private static double Cross2(double ax, double ay, double bx, double by)
        {
            return ax * by - ay * bx;
        }

        private readonly struct PreviewSegmentInterval
        {
            public PreviewSegmentInterval(double start, double end)
            {
                Start = start;
                End = end;
            }

            public double Start { get; }
            public double End { get; }
        }

        private readonly struct PreviewCollisionRect
        {
            public PreviewCollisionRect(double minX, double maxX, double minY, double maxY)
            {
                MinX = minX;
                MaxX = maxX;
                MinY = minY;
                MaxY = maxY;
            }

            public double MinX { get; }
            public double MaxX { get; }
            public double MinY { get; }
            public double MaxY { get; }
        }

        private readonly struct PreviewCollisionLine
        {
            public PreviewCollisionLine(PointF start, PointF end)
            {
                Start = start;
                End = end;
            }

            public PointF Start { get; }
            public PointF End { get; }
        }

        private static bool PointInPreviewPolygon(PointF point, IReadOnlyList<PointF> polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i, i++)
            {
                PointF a = polygon[i];
                PointF b = polygon[j];
                bool intersects = (a.Y > point.Y) != (b.Y > point.Y)
                    && point.X < (b.X - a.X) * (point.Y - a.Y) / ((b.Y - a.Y) == 0 ? 0.000001 : b.Y - a.Y) + a.X;
                if (intersects)
                    inside = !inside;
            }

            return inside;
        }

        private static bool PointOnPreviewPolygonEdge(PointF point, IReadOnlyList<PointF> polygon)
        {
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i, i++)
            {
                if (IsPointOnPreviewSegment(point, polygon[j], polygon[i]))
                    return true;
            }

            return false;
        }

        private static bool IsPointOnPreviewSegment(PointF point, PointF start, PointF end)
        {
            double dx = end.X - start.X;
            double dy = end.Y - start.Y;
            double lengthSquared = dx * dx + dy * dy;
            if (lengthSquared < 0.000001)
                return GetPreviewSegmentLength(point, start) <= 0.001;

            double cross = (point.X - start.X) * dy - (point.Y - start.Y) * dx;
            if (Math.Abs(cross) > 0.001)
                return false;

            double dot = (point.X - start.X) * dx + (point.Y - start.Y) * dy;
            if (dot < -0.001)
                return false;

            return dot <= lengthSquared + 0.001;
        }

        private static PointF[] GetPreviewUpperClampBandPoints(double leftX, PreviewCollisionBoundary boundary)
        {
            double radians = ToRadians(180.0 - boundary.TopBoundaryAngle);
            double ux = Math.Cos(radians);
            double uy = Math.Sin(radians);
            double nx = -uy;
            double ny = ux;
            double endAlong = leftX / ux;
            return
            [
                new PointF(0, 0),
                new PointF((float)(endAlong * ux), (float)(endAlong * uy)),
                new PointF((float)(endAlong * ux + boundary.UpperClampThickness * nx), (float)(endAlong * uy + boundary.UpperClampThickness * ny)),
                new PointF((float)(boundary.UpperClampThickness * nx), (float)(boundary.UpperClampThickness * ny)),
            ];
        }

        private static IReadOnlyList<PointF[]> GetPreviewUpperClampCollisionPolygonParts(
            PreviewCollisionBoundary boundary)
        {
            // 设备截面图.dxf，黄色 HATCH；折弯点 (2008.940439, 956.169947) 已归一化为 (0,0)。
            PointF[] upperClampRearBody =
            [
                new PointF(-281.658f, 235.481f),
                new PointF(-313.797f, 197.179f),
                new PointF(-136.608f, 48.500f),
                new PointF(-121.164f, 48.500f),
                new PointF(-121.164f, 55.500f),
                new PointF(-67.164f, 55.500f),
                new PointF(-70.612f, 58.393f),
            ];
            PointF[] upperClampNearFoldHead =
            [
                new PointF(-64.757f, 54.255f),
                new PointF(-68.059f, 55.500f),
                new PointF(-121.164f, 55.500f),
                new PointF(-121.164f, 48.500f),
                new PointF(-121.164f, 45.500f),
                new PointF(-111.164f, 35.500f),
                new PointF(-67.782f, 35.500f),
                new PointF(-64.853f, 34.553f),
                new PointF(-27.414f, 7.500f),
                new PointF(-27.414f, 3.500f),
                new PointF(-17.914f, 3.500f),
                new PointF(-17.414f, 3.005f),
                new PointF(-17.414f, 0.500f),
                new PointF(-16.914f, 0.000f),
                new PointF(-12.856f, 0.000f),
                new PointF(-12.305f, 0.701f),
                new PointF(-12.092f, 0.967f),
                new PointF(-4.352f, 0.000f),
                new PointF(-0.400f, 0.000f),
                new PointF(0.000f, 1.493f),
                new PointF(-13.857f, 9.493f),
                new PointF(-15.481f, 10.660f),
            ];

            return [upperClampRearBody, upperClampNearFoldHead];
        }

        private static IReadOnlyList<PointF[]> GetPreviewLowerClampCollisionPolygonParts()
        {
            // 设备截面图.dxf，红色 HATCH；仅保留与板料可达空间相邻的钳身主体和折弯点鼻部。
            PointF[] lowerClampRearBody =
            [
                new PointF(-47.421f, -30.170f),
                new PointF(-97.421f, -30.170f),
                new PointF(-97.421f, -15.170f),
                new PointF(-107.331f, -15.170f),
                new PointF(-304.518f, -180.629f),
                new PointF(-272.378f, -218.931f),
            ];
            PointF[] lowerClampNearFoldHead =
            [
                // 尺寸图下切面为 30°，并通过折弯点。精确贴边不算进入实体。
                new PointF(-0.294449f, -0.170f),
                new PointF(-51.421f, -0.170f),
                new PointF(-63.421f, -12.170f),
                new PointF(-93.421f, -12.170f),
                new PointF(-97.421f, -16.170f),
                new PointF(-97.421f, -30.170f),
                new PointF(-49.383f, -28.511288f),
            ];

            return [lowerClampRearBody, lowerClampNearFoldHead];
        }

        private static PointF[] GetPreviewLowerClampBandPoints(double leftX, PreviewCollisionBoundary boundary)
        {
            double radians = ToRadians(180.0 + boundary.BottomBoundaryAngle);
            double ux = Math.Cos(radians);
            double uy = Math.Sin(radians);
            double nx = uy;
            double ny = -ux;
            double endAlong = leftX / ux;
            return
            [
                new PointF(0, 0),
                new PointF((float)(endAlong * ux), (float)(endAlong * uy)),
                new PointF((float)(endAlong * ux + boundary.FlapHeight * nx), (float)(endAlong * uy + boundary.FlapHeight * ny)),
                new PointF((float)(boundary.FlapHeight * nx), (float)(boundary.FlapHeight * ny)),
            ];
        }

        private static PointF[] ClipPreviewPolygonAboveFeedPlane(IReadOnlyList<PointF> points)
        {
            List<PointF> clipped = new();
            for (int i = 0; i < points.Count; i++)
            {
                PointF current = points[i];
                PointF previous = points[(i + points.Count - 1) % points.Count];
                bool currentInside = current.Y >= -0.001f;
                bool previousInside = previous.Y >= -0.001f;
                if (currentInside != previousInside)
                    clipped.Add(IntersectPreviewSegmentWithY(previous, current, 0));
                if (currentInside)
                    clipped.Add(current);
            }

            return clipped.ToArray();
        }

        private static PointF[] ClipPreviewPolygonBelowFeedPlane(IReadOnlyList<PointF> points)
        {
            List<PointF> clipped = new();
            for (int i = 0; i < points.Count; i++)
            {
                PointF current = points[i];
                PointF previous = points[(i + points.Count - 1) % points.Count];
                bool currentInside = current.Y <= 0.001f;
                bool previousInside = previous.Y <= 0.001f;
                if (currentInside != previousInside)
                    clipped.Add(IntersectPreviewSegmentWithY(previous, current, 0));
                if (currentInside)
                    clipped.Add(current);
            }

            return clipped.ToArray();
        }

        private static PointF IntersectPreviewSegmentWithY(PointF start, PointF end, float y)
        {
            float denominator = end.Y - start.Y;
            if (Math.Abs(denominator) < 0.001f)
                return new PointF(start.X, y);

            float t = (y - start.Y) / denominator;
            return new PointF(start.X + (end.X - start.X) * t, y);
        }

        private static void GetPreviewFlapBasis(
            bool lowerFlap,
            PreviewCollisionBoundary boundary,
            out double ux,
            out double uy,
            out double nx,
            out double ny)
        {
            double flapAngle = lowerFlap
                ? 180.0 + boundary.LowerFlapAngle
                : 180.0 - boundary.UpperFlapAngle;
            double radians = ToRadians(flapAngle);
            ux = Math.Cos(radians);
            uy = Math.Sin(radians);
            nx = lowerFlap ? -uy : uy;
            ny = lowerFlap ? ux : -ux;
        }

        private static double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180.0;
        }

        private static double CalculateFoldHabitScore(FoldSequenceCandidate candidate, IReadOnlyList<FoldStepSnapshot> snapshots)
        {
            double score = candidate.StrategyName == "StandardFoldStrategy" ? FoldStandardStrategyHabitScore : 0.0;
            if (candidate.Shape.HasMixedFoldDirections && snapshots.Count(s => s.HasFlipAfterStep) <= 1)
                score += FoldMixedDirectionLowFlipHabitScore;
            if (candidate.Shape.HasHeadSquash || candidate.Shape.HasTailSquash)
                score += candidate.Steps.Count(s => IsSemiAutoSquashAction(s.行动类型)) * FoldSquashStepHabitScore;

            return score;
        }

        private static double CalculateManualPreferenceScore(FoldSequenceCandidate candidate)
        {
            string key = BuildManualPreferenceKey(candidate.Shape.ShapeKey, BuildFoldSequenceSignature(candidate.Steps));
            if (!FoldManualPreferenceSamples.TryGetValue(key, out FoldManualPreferenceSample? sample))
                return 0.0;

            return Math.Min(500.0, 150.0 + sample.HitCount * 50.0);
        }

        private static string BuildManualPreferenceKey(string shapeKey, string sequenceSignature)
        {
            return shapeKey + "=>" + sequenceSignature;
        }

        private void RegisterManualSemiAutoPreference()
        {
            if (CurtOrder.lstSemiAuto.Count <= 0 || CurtOrder.pxList.Count <= 0)
                return;

            SemiAutoGenerationContext context = new SemiAutoGenerationContext(CurtOrder);
            FoldShapeProfile shape = new FoldShapeProfile(CurtOrder, context);
            string sequenceSignature = BuildFoldSequenceSignature(CurtOrder.lstSemiAuto);
            if (string.IsNullOrWhiteSpace(sequenceSignature))
                return;

            string key = BuildManualPreferenceKey(shape.ShapeKey, sequenceSignature);
            if (FoldManualPreferenceSamples.TryGetValue(key, out FoldManualPreferenceSample? sample))
                sample.Increment();
            else
                FoldManualPreferenceSamples[key] = new FoldManualPreferenceSample(sequenceSignature);
        }

        private static FoldScoreBreakdown CalculateFoldScoreBreakdown(
            FoldSequenceCandidate candidate,
            IReadOnlyList<FoldStepSnapshot> snapshots,
            FoldCollisionEvaluation collision,
            double habitScore,
            double manualPreferenceScore)
        {
            double backGaugeTravel = 0;
            for (int i = 1; i < snapshots.Count; i++)
                backGaugeTravel += Math.Abs(snapshots[i].BackGauge - snapshots[i - 1].BackGauge);

            int flipCount = snapshots.Count(s => s.HasFlipAfterStep);
            int regripCount = snapshots.Count(s => s.HasRegrip);
            int shortGripRiskCount = snapshots.Count(s => s.HasShortGripRisk);
            double strategyPenalty = candidate.StrategyName == "StandardFoldStrategy" ? 0.0 : FoldNonStandardStrategyPenalty;
            double flipPenalty = flipCount * FoldFlipPenaltyWeight;
            double flipPlacementPenalty = CountFlipsNotAfterDownFold(candidate.Steps) * FoldFlipPlacementPenaltyWeight;
            double regripPenalty = regripCount * FoldRegripPenaltyWeight;
            double shortGripPenalty = shortGripRiskCount * FoldShortGripRiskPenaltyWeight;
            double backGaugeTravelPenalty = backGaugeTravel * FoldBackGaugeTravelPenaltyWeight;
            double residualBaseBonus = 0.0;
            for (int i = candidate.Steps.Count - 1; i >= 0; i--)
            {
                if (!IsTrueFoldStep(candidate.Steps[i]))
                    continue;
                residualBaseBonus = Math.Max(0.0, candidate.Steps[i].后挡位置) * FoldResidualBasePreferenceWeight;
                break;
            }

            return new FoldScoreBreakdown(
                collision.Penalty,
                strategyPenalty,
                flipPenalty,
                flipPlacementPenalty,
                regripPenalty,
                shortGripPenalty,
                backGaugeTravelPenalty,
                residualBaseBonus,
                backGaugeTravel,
                habitScore,
                manualPreferenceScore);
        }

        /// <summary>
        /// 统计"未紧接向下折"的翻面步数量（翻面放置软偏好，规则 14）：
        /// 翻面步的紧前实体步应为向下折（折弯方向=1），为后续推动折弯让位；
        /// 若紧前步是挤压图形（含收尾双挤压的强制翻面）则豁免，不计罚。
        /// </summary>
        private static int CountFlipsNotAfterDownFold(IReadOnlyList<SemiAutoType> steps)
        {
            if (steps == null)
                return 0;

            int count = 0;
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i].行动类型 != SemiAutoActionFlip)
                    continue;

                if (i == 0)
                {
                    count++;
                    continue;
                }

                SemiAutoType prev = steps[i - 1];
                // 挤压图形前的翻面豁免（收尾双挤压强制翻面即走此路）。
                if (IsSemiAutoSquashAction(prev.行动类型))
                    continue;
                // 紧接向下折：符合"下折→翻面→推动"，不计罚。
                if (IsTrueFoldStep(prev) && prev.折弯方向 == SemiAutoFoldDirectionDown)
                    continue;

                count++;
            }

            return count;
        }

        private bool TryBuildInlineSlitSequence(
            List<SemiAutoType> baseSteps,
            InlineSlitPlan plan,
            out List<SemiAutoType> sequence)
        {
            sequence = new List<SemiAutoType>();
            if (baseSteps.Count <= 0)
            {
                return false;
            }

            SemiAutoType firstBaseStep = baseSteps[0];
            if (plan.OffcutFirst && plan.OffcutWidth > InlineSlitWidthTolerance)
            {
                double remainingWidthAfterOffcut = 0;
                for (int i = 0; i < plan.ProductWidths.Count; i++)
                    remainingWidthAfterOffcut += plan.ProductWidths[i];

                sequence.Add(CreateInlineSlitStep(
                    remainingWidthAfterOffcut,
                    firstBaseStep,
                    firstBaseStep,
                    firstBaseStep.坐标序号));
            }

            for (int i = 0; i < plan.ProductWidths.Count; i++)
            {
                double futureWidthOffset = 0;
                for (int j = i + 1; j < plan.ProductWidths.Count; j++)
                    futureWidthOffset += plan.ProductWidths[j];

                foreach (SemiAutoType step in baseSteps)
                {
                    sequence.Add(CloneSemiAutoStep(step, futureWidthOffset));
                }

                if (i < plan.ProductWidths.Count - 1)
                {
                    SemiAutoType previousStep = sequence[sequence.Count - 1];
                    sequence.Add(CreateInlineSlitStep(
                        futureWidthOffset,
                        previousStep,
                        firstBaseStep,
                        previousStep.坐标序号));
                }
            }

            return sequence.Count > 0;
        }

        private bool TryGetInlineSlitPlan(out InlineSlitPlan plan)
        {
            plan = default;

            if (!CurtOrder.边做边分切启用 || CurtOrder.isTaper)
            {
                return false;
            }

            if (!TryGetInlineSlitPieceCount(CurtOrder, out int pieceCount, out double frontOffcutWidth))
            {
                return false;
            }

            List<double> productWidths = new List<double>();
            for (int i = 0; i < pieceCount; i++)
                productWidths.Add(CurtOrder.Width);

            plan = new InlineSlitPlan(frontOffcutWidth, productWidths, true);
            return true;
        }

        public static bool TryGetInlineSlitPieceCount(OrderType order, out int pieceCount, out double frontOffcutWidth)
        {
            pieceCount = 0;
            frontOffcutWidth = 0;

            if (!order.边做边分切启用 || order.Width <= InlineSlitWidthTolerance)
                return false;

            if (order.边做边分切块数 <= 1)
                return false;

            if (order.边做边分切整板宽 <= order.Width)
                return false;

            pieceCount = order.边做边分切块数;
            frontOffcutWidth = order.边做边分切整板宽 - order.Width * pieceCount;
            if (frontOffcutWidth < -InlineSlitWidthTolerance)
                return false;

            if (Math.Abs(frontOffcutWidth) <= InlineSlitWidthTolerance)
                frontOffcutWidth = 0;

            return true;
        }

        public static string SerializeInlineSlitReserve(OrderType order)
        {
            string totalWidth = order.边做边分切整板宽.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            return $"{(order.边做边分切启用 ? 1 : 0)}/{totalWidth}/{order.边做边分切块数}";
        }

        public static void DeserializeInlineSlitReserve(string raw, ref OrderType order)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return;

            string[] parts = raw.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3)
                return;

            if (parts[0] == "1")
                order.边做边分切启用 = true;

            if (double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double totalWidth))
                order.边做边分切整板宽 = totalWidth;

            if (int.TryParse(parts[2], out int pieceCount))
            {
                order.边做边分切块数 = pieceCount;
                order.边做边分切前废料 = Math.Max(0, order.边做边分切整板宽 - order.Width * pieceCount);
                return;
            }

            if (double.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double offcutWidth))
            {
                order.边做边分切前废料 = offcutWidth;
                if (order.Width > InlineSlitWidthTolerance)
                {
                    int legacyCount = (int)Math.Floor((order.边做边分切整板宽 - offcutWidth + InlineSlitWidthTolerance) / order.Width);
                    if (legacyCount > 1)
                        order.边做边分切块数 = legacyCount;
                }
            }
        }

        private static SemiAutoType CloneSemiAutoStep(SemiAutoType step, double backGaugeOffset)
        {
            step.后挡位置 = RoundBackGaugePosition(step.后挡位置 + backGaugeOffset);
            return step;
        }

        private static SemiAutoType CreateInlineSlitStep(
            double slitWidth,
            SemiAutoType previousStep,
            SemiAutoType nextStep,
            int anchorIndex)
        {
            return new SemiAutoType
            {
                行动类型 = SemiAutoActionSlit,
                折弯方向 = nextStep.折弯方向,
                折弯角度 = SemiAutoSlitSentinelAngle,
                回弹值 = SemiAutoSlitSentinelSpringBack,
                后挡位置 = RoundBackGaugePosition(slitWidth),
                抓取类型 = previousStep.抓取类型,
                松开高度 = 0,
                翻板收缩值 = 3,
                长角序号 = previousStep.长角序号,
                坐标序号 = anchorIndex,
                重新抓取 = 0,
                is色下 = nextStep.is色下,
                锥度斜率 = 0,
                操作提示 = 0,
                内外选择 = nextStep.内外选择,
            };
        }
    }
}
