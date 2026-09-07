namespace JSZW1000A.SubWindows
{
    public partial class SubOPAutoView
    {
        private void UpdatePreviewStepInfo()
        {
            int currentIndex = GetCurrentPreviewStepIndex();
            if (currentIndex < 0)
            {
                lb下一操作提示.Text = string.Empty;
                lblPlanSummary.Text = mf.GetCurrentFormalPlanSummaryText();
                lblPlanSummary.ForeColor = Color.White;
                RefreshPreviewInfoText(-1);
                return;
            }

            int displayIndex = GetDisplayedPreviewStepIndex(currentIndex);
            if (displayIndex < 0)
                return;

            MainFrm.SemiAutoType currentStep = MainFrm.CurtOrder.lstSemiAuto[displayIndex];
            lblPlanSummary.Text = mf.GetCurrentFormalPlanSummaryText();
            lblPlanSummary.ForeColor = Color.White;

            if (showingFlipCompletionState)
            {
                lb下一操作提示.Text = Strings.Get("AutoView.NextAction.FlipComplete");
            }
            else if (IsFeedPhase())
            {
                lb下一操作提示.Text = MainFrm.Lang == 0
                    ? $"后挡送料 {MainFrm.FormatDisplayLength(currentStep.后挡位置)}"
                    : $"Backgauge feed {MainFrm.FormatDisplayLength(currentStep.后挡位置)}";
            }
            else if (currentIndex < MainFrm.CurtOrder.lstSemiAuto.Count - 1
                && MainFrm.CurtOrder.lstSemiAuto[currentIndex].内外选择 != MainFrm.CurtOrder.lstSemiAuto[currentIndex + 1].内外选择)
            {
                lb下一操作提示.Text = Strings.Get("AutoView.NextAction.Flip");
            }
            else if (MainFrm.ResolveEffectivePreviewDirection(MainFrm.CurtOrder, MainFrm.CurtOrder.lstSemiAuto, displayIndex) == 0)
            {
                lb下一操作提示.Text = Strings.Get("AutoView.NextAction.FoldUp");
            }
            else
            {
                lb下一操作提示.Text = Strings.Get("AutoView.NextAction.FoldDown");
            }

            RefreshPreviewInfoText(displayIndex);
            lastPreviewInfoDrawStep = iDrawStep;
            lastPreviewInfoFlipState = showingFlipCompletionState;
            lastPreviewInfoStructureMode = showStructureExplanationMode;
            lastPreviewInfoStepCount = MainFrm.CurtOrder.lstSemiAuto.Count;
        }

        private void RefreshPreviewInfoText(int displayIndex)
        {
            string nextAction = lb下一操作提示.Text?.Trim() ?? string.Empty;
            string previewMessage = mf?.GetPreviewMessageSnapshot()?.Trim() ?? string.Empty;
            string collisionWarning = BuildCurrentPreviewCollisionWarning(displayIndex, out bool hasHardCollision);
            string outFeedStatus = BuildOutFeedAutoStatus();
            string infoText = string.Join(
                Environment.NewLine,
                new[] { collisionWarning, outFeedStatus, previewMessage }.Where(text => !string.IsNullOrWhiteSpace(text)));
            bool showRuntimeMessages = !string.IsNullOrWhiteSpace(infoText);
            if (!string.Equals(rtbRuntimeMessages.Text, infoText, StringComparison.Ordinal))
                rtbRuntimeMessages.Text = infoText;
            rtbRuntimeMessages.SelectAll();
            rtbRuntimeMessages.SelectionColor = Color.LightYellow;
            if (!string.IsNullOrWhiteSpace(collisionWarning))
            {
                rtbRuntimeMessages.Select(0, collisionWarning.Length);
                rtbRuntimeMessages.SelectionColor = hasHardCollision
                    ? Color.Red
                    : Color.FromArgb(255, 214, 64);
            }
            rtbRuntimeMessages.Select(0, 0);
            if (lblRuntimeMessagesTitle.Visible != showRuntimeMessages)
                lblRuntimeMessagesTitle.Visible = showRuntimeMessages;
            if (rtbRuntimeMessages.Visible != showRuntimeMessages)
                rtbRuntimeMessages.Visible = showRuntimeMessages;

            if (showStructureExplanationMode)
            {
                string foldList = mf?.GetCurrentFormalPlanStructureExplanation(displayIndex) ?? string.Empty;
                System.Text.StringBuilder builder = new System.Text.StringBuilder();
                if (!string.IsNullOrWhiteSpace(nextAction))
                    builder.AppendLine(nextAction);

                if (!string.IsNullOrWhiteSpace(foldList))
                {
                    if (builder.Length > 0)
                        builder.AppendLine();
                    builder.Append(foldList.TrimEnd());
                }

                string newText = builder.ToString();
                if (!string.Equals(rtbPreviewPlan.Text, newText, StringComparison.Ordinal))
                    rtbPreviewPlan.Text = newText;
                return;
            }

            RenderFoldListText(nextAction, displayIndex);
        }

        internal static string BuildOutFeedAutoStatus()
        {
            if (!MainFrm.AdsConn)
                return Strings.Format("AutoView.OutFeed.Status", Strings.Get("OutFeed.Status.Disconnected"), 0);

            bool available = MainFrm.Hmi_bArray[250];
            bool ready = MainFrm.Hmi_bArray[251];
            bool readyToReceive = MainFrm.Hmi_bArray[252];
            bool busy = MainFrm.Hmi_bArray[253];
            bool done = MainFrm.Hmi_bArray[254];
            bool fault = MainFrm.Hmi_bArray[255];
            bool clearRequired = MainFrm.Hmi_bArray[262];
            int step = MainFrm.Hmi_iArray[241];
            int error = MainFrm.Hmi_iArray[242];

            string state;
            if (clearRequired)
                state = Strings.Get("OutFeed.Warning.ClearRequired");
            else if (fault)
                state = Strings.Format("OutFeed.Status.Fault", error);
            else if (busy)
                state = Strings.Format("OutFeed.Status.Busy", step);
            else if (done)
                state = Strings.Get("OutFeed.Status.Done");
            else if (readyToReceive)
                state = Strings.Get("OutFeed.Status.ReadyToReceive");
            else if (ready)
                state = Strings.Get("OutFeed.Status.Ready");
            else if (available)
                state = Strings.Get("OutFeed.Status.Idle");
            else
                state = Strings.Get("OutFeed.Status.Unavailable");

            return Strings.Format("AutoView.OutFeed.Status", state, step);
        }

        private string BuildCurrentPreviewCollisionWarning(int displayIndex, out bool hasHardCollision)
        {
            hasHardCollision = currentPreviewCollisionDetails
                .Any(detail => detail.Severity == MainFrm.PreviewCollisionSeverity.Hard);
            if (displayIndex < 0
                || displayIndex >= MainFrm.CurtOrder.lstSemiAuto.Count
                || currentPreviewCollisionDetails.Count <= 0)
            {
                return string.Empty;
            }

            MainFrm.SemiAutoType step = MainFrm.CurtOrder.lstSemiAuto[displayIndex];
            int foldOrder = step.折弯序号 > 0 ? step.折弯序号 : displayIndex + 1;
            MainFrm.PreviewCollisionSeverity displayedSeverity = hasHardCollision
                ? MainFrm.PreviewCollisionSeverity.Hard
                : MainFrm.PreviewCollisionSeverity.Soft;
            string collisionAreas = string.Join(
                "; ",
                currentPreviewCollisionDetails
                    .Where(detail => detail.Severity == displayedSeverity)
                    .GroupBy(detail => detail.AreaKind)
                    .OrderBy(group => group.Key)
                    .Select(group => string.Format(
                        Strings.Get("AutoView.Warning.CollisionAreaSegments"),
                        GetPreviewCollisionAreaName(group.Key),
                        string.Join(", ", group
                            .Select(detail => detail.SegmentIndex + 1)
                            .Distinct()
                            .OrderBy(segmentNumber => segmentNumber)))));
            bool isManualHardCollision = hasHardCollision
                && MainFrm.CanOperatorConfirmHardCollision(MainFrm.CurtOrder.SemiAutoPlanOrigin);
            string warningKey = isManualHardCollision
                ? "AutoView.Warning.CollisionHardManual"
                : hasHardCollision
                    ? "AutoView.Warning.CollisionHard"
                    : "AutoView.Warning.CollisionSoft";
            return string.Format(Strings.Get(warningKey), foldOrder, collisionAreas);
        }

        private static string GetPreviewCollisionAreaName(MainFrm.PreviewCollisionAreaKind areaKind)
        {
            string key = areaKind switch
            {
                MainFrm.PreviewCollisionAreaKind.MachineInterior => "AutoView.CollisionArea.MachineInterior",
                MainFrm.PreviewCollisionAreaKind.UpperClamp => "AutoView.CollisionArea.UpperClamp",
                MainFrm.PreviewCollisionAreaKind.LowerClamp => "AutoView.CollisionArea.LowerClamp",
                MainFrm.PreviewCollisionAreaKind.UpperFlapParked => "AutoView.CollisionArea.UpperFlapParked",
                MainFrm.PreviewCollisionAreaKind.LowerFlapParked => "AutoView.CollisionArea.LowerFlapParked",
                MainFrm.PreviewCollisionAreaKind.UpperFlapSweep => "AutoView.CollisionArea.UpperFlapSweep",
                MainFrm.PreviewCollisionAreaKind.LowerFlapSweep => "AutoView.CollisionArea.LowerFlapSweep",
                MainFrm.PreviewCollisionAreaKind.PostFlipBelowFeed => "AutoView.CollisionArea.PostFlipBelowFeed",
                _ => "AutoView.CollisionArea.Unknown",
            };
            return Strings.Get(key);
        }

        private void UpdatePreviewModeVisuals()
        {
            lblFoldListTitle.Text = showStructureExplanationMode
                ? (MainFrm.Lang == 0 ? "结构说明:" : "Structure:")
                : Strings.Get("AutoView.Label.FoldList");
            btnPreviewTextMode.Text = showStructureExplanationMode
                ? (MainFrm.Lang == 0 ? "步骤列表" : "Step List")
                : (MainFrm.Lang == 0 ? "结构说明" : "Explain");
        }

        private void RenderFoldListText(string nextAction, int currentDisplayIndex)
        {
            rtbPreviewPlan.SuspendLayout();
            rtbPreviewPlan.Clear();

            if (!string.IsNullOrWhiteSpace(nextAction))
            {
                AppendPreviewLine(nextAction, false, true, Color.White, Color.Transparent);
                AppendPreviewLine(string.Empty, false, false, Color.Black, Color.Transparent);
            }

            int currentBlockStart = -1;
            for (int i = 0; i < MainFrm.CurtOrder.lstSemiAuto.Count; i++)
            {
                MainFrm.SemiAutoType step = MainFrm.CurtOrder.lstSemiAuto[i];
                bool isCurrent = i == currentDisplayIndex;
                if (isCurrent)
                    currentBlockStart = rtbPreviewPlan.TextLength;

                string prefix = isCurrent ? "> " : "  ";
                AppendPreviewLine(prefix + BuildStepTitle(step, i + 1), isCurrent, true);

                foreach (string detail in BuildStepDetails(step, i))
                    AppendPreviewLine(detail, isCurrent, false);

                AppendPreviewLine(string.Empty, false, false, Color.Black, Color.Transparent);
            }

            if (currentBlockStart >= 0)
            {
                rtbPreviewPlan.SelectionStart = currentBlockStart;
                rtbPreviewPlan.SelectionLength = 0;
                rtbPreviewPlan.ScrollToCaret();
            }

            rtbPreviewPlan.SelectionLength = 0;
            rtbPreviewPlan.ResumeLayout();
        }

        private void AppendPreviewLine(string text, bool highlight, bool bold, Color? foreground = null, Color? background = null)
        {
            rtbPreviewPlan.SelectionStart = rtbPreviewPlan.TextLength;
            rtbPreviewPlan.SelectionLength = 0;
            rtbPreviewPlan.SelectionFont = new Font(
                rtbPreviewPlan.Font,
                bold ? FontStyle.Bold : FontStyle.Regular);
            rtbPreviewPlan.SelectionColor = foreground ?? (highlight ? Color.White : Color.Black);
            rtbPreviewPlan.SelectionBackColor = background ?? (highlight ? Color.FromArgb(128, 48, 48) : rtbPreviewPlan.BackColor);
            rtbPreviewPlan.AppendText(text + Environment.NewLine);
        }

        private string BuildStepTitle(MainFrm.SemiAutoType step, int displayOrder)
        {
            string actionText = step.行动类型 switch
            {
                MainFrm.SemiAutoActionSlit => MainFrm.Lang == 0 ? "分条" : "Slit",
                MainFrm.SemiAutoActionFlip => MainFrm.Lang == 0 ? "翻面" : "Flip",
                _ => MainFrm.Lang == 0 ? $"折弯 {step.折弯序号}" : $"Fold {step.折弯序号}"
            };

            return MainFrm.Lang == 0
                ? $"{displayOrder}. {actionText}"
                : $"Step {displayOrder}. {actionText}";
        }

        private IEnumerable<string> BuildStepDetails(MainFrm.SemiAutoType step, int stepIndex)
        {
            yield return (MainFrm.Lang == 0 ? "后挡位置 " : "Backgauge ")
                + MainFrm.FormatDisplayLength(step.后挡位置)
                + (MainFrm.Lang == 0 ? $"；{LocalizationText.GripType(step.抓取类型)}" : $"; {LocalizationText.GripType(step.抓取类型)}");

            if (step.行动类型 == MainFrm.SemiAutoActionFlip)
            {
                yield return MainFrm.Lang == 0 ? "材料翻面" : "Material side flip";
                yield break;
            }

            if (step.行动类型 == MainFrm.SemiAutoActionSlit)
            {
                yield return MainFrm.Lang == 0 ? "执行分条动作" : "Execute slitting";
                yield break;
            }

            int effectiveDirection = MainFrm.ResolveEffectivePreviewDirection(MainFrm.CurtOrder, MainFrm.CurtOrder.lstSemiAuto, stepIndex);
            string foldDirection = LocalizationText.FoldDirectionShort(effectiveDirection);
            string springback = step.回弹值 == 0
                ? "+0.0"
                : $"{step.回弹值:+0.0;-0.0;0.0}";
            yield return (MainFrm.Lang == 0 ? "折弯角度 " : "Fold Angle ")
                + $"{step.折弯角度:0.0}° ({springback}°) {foldDirection}";

            string clampHeight = MainFrm.Lang == 0
                ? LocalizationText.ReleaseHeightShort(step.松开高度)
                : LocalizationText.ReleaseHeight(step.松开高度);
            string regrip = step.重新抓取 != 0
                ? (MainFrm.Lang == 0 ? "；重新抓取" : "; Regrip")
                : string.Empty;
            yield return (MainFrm.Lang == 0 ? "压钳高度 " : "Clamp Height ")
                + clampHeight
                + regrip;
        }
    }
}
