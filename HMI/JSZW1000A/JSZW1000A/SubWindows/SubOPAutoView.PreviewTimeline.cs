using System.Drawing.Drawing2D;

namespace JSZW1000A.SubWindows
{
    public partial class SubOPAutoView
    {
        private const float PreviewPixelsPerMillimeter = 0.5f;

        private bool IsFeedPhase()
        {
            return iDrawStep == 0 || (!showingFlipCompletionState && iDrawStep % 2 == 1);
        }

        private const double PreviewFlipAngle = 180.0;
        private const float PreviewClosedSquashGapPixels = 1.0f;
        private const float PreviewOpenSquashGapPixels = 2.0f;

        private void PreViewSt()
        {
            int currentIndex = GetCurrentPreviewStepIndex();
            if (!showingFlipCompletionState
                && iDrawStep > 0
                && iDrawStep % 2 == 1
                && currentIndex >= 0
                && MainFrm.CurtOrder.lstSemiAuto[currentIndex].行动类型 == MainFrm.SemiAutoActionFlip)
            {
                iDrawStep++;
                Flip_DataProc();
                return;
            }

            if (!showingFlipCompletionState && ShouldFlipAfterCurrentPreviewStep(currentIndex))
            {
                Flip_DataProc();
                return;
            }

            showingFlipCompletionState = false;

            iDrawStep++;

            if (iDrawStep > (MainFrm.CurtOrder.lstSemiAuto.Count) * 2)
            {
                tmr预览.Enabled = false;
                return;
            }

            refshPoint();
            redrawPreView(currentPreviewColorDown);
        }

        private int GetCurrentPreviewStepIndex()
        {
            if (MainFrm.CurtOrder.lstSemiAuto.Count <= 0)
                return -1;

            if (iDrawStep <= 0)
                return 0;

            int half = (int)((iDrawStep - 1) / 2);
            return Math.Clamp(half, 0, MainFrm.CurtOrder.lstSemiAuto.Count - 1);
        }

        private bool ShouldFlipAfterCurrentPreviewStep(int currentStepIndex)
        {
            if (showingFlipCompletionState)
                return false;
            if (iDrawStep <= 0 || iDrawStep % 2 != 0)
                return false;
            if (currentStepIndex < 0 || currentStepIndex >= MainFrm.CurtOrder.lstSemiAuto.Count - 1)
                return false;

            return MainFrm.CurtOrder.lstSemiAuto[currentStepIndex].内外选择
                != MainFrm.CurtOrder.lstSemiAuto[currentStepIndex + 1].内外选择;
        }

        private int GetDisplayedPreviewStepIndex(int currentStepIndex)
        {
            if (currentStepIndex < 0)
                return -1;

            if (showingFlipCompletionState
                && currentStepIndex < MainFrm.CurtOrder.lstSemiAuto.Count - 1
                && MainFrm.CurtOrder.lstSemiAuto[currentStepIndex].内外选择 != MainFrm.CurtOrder.lstSemiAuto[currentStepIndex + 1].内外选择)
            {
                int nextIndex = currentStepIndex + 1;
                while (nextIndex < MainFrm.CurtOrder.lstSemiAuto.Count
                    && MainFrm.CurtOrder.lstSemiAuto[nextIndex].行动类型 == MainFrm.SemiAutoActionFlip)
                {
                    nextIndex++;
                }

                if (nextIndex < MainFrm.CurtOrder.lstSemiAuto.Count)
                    return nextIndex;
            }

            return currentStepIndex;
        }

        internal int CurrentPreviewFoldOrderForLayout
        {
            get
            {
                int displayIndex = GetDisplayedPreviewStepIndex(GetCurrentPreviewStepIndex());
                if (displayIndex < 0)
                    return 0;

                for (int i = displayIndex; i >= 0; i--)
                {
                    MainFrm.SemiAutoType step = MainFrm.CurtOrder.lstSemiAuto[i];
                    if (step.行动类型 == MainFrm.SemiAutoActionFold)
                        return step.折弯序号;
                }

                return 0;
            }
        }

        private List<Point> BuildPreviewSegmentsForDrawStep(int drawStep)
        {
            List<Point> previewSegments = new();
            currentPreviewPolyline.Clear();
            currentPreviewCollisionProfile.Clear();
            currentPreviewCollisionSegments.Clear();
            currentPreviewCollisionDetails.Clear();
            currentPreviewDisplayStep = default;
            currentPreviewIsFoldCompletionState = false;
            currentPreviewComparesWorkingFlap = false;
            currentPreviewAppliedStepCount = 0;
            currentPreviewColorDown = MainFrm.CurtOrder.st色下;
            if (MainFrm.CurtOrder.lstSemiAuto.Count <= 0)
                return previewSegments;

            int currentIndex = GetCurrentPreviewStepIndex();
            if (currentIndex < 0)
                currentIndex = 0;

            bool afterCurrentFold = drawStep > 0 && drawStep % 2 == 0;
            int displayIndex = GetDisplayedPreviewStepIndex(currentIndex);
            if (displayIndex < 0)
                return previewSegments;

            MainFrm.SemiAutoType displayStep = MainFrm.CurtOrder.lstSemiAuto[displayIndex];
            int flipSourceAppliedStepCount = GetPreviewFlipSourceAppliedStepCount(currentIndex);
            int appliedStepCount = showingFlipCompletionState
                ? flipSourceAppliedStepCount
                : currentIndex + (afterCurrentFold ? 1 : 0);
            currentPreviewAppliedStepCount = appliedStepCount;

            bool applyFlipAfterLastIncludedStep = !showingFlipCompletionState && !afterCurrentFold;
            currentPreviewDisplayStep = displayStep;
            currentPreviewIsFoldCompletionState = afterCurrentFold;
            currentPreviewComparesWorkingFlap = MainFrm.PreviewComparesWorkingFlapAfterFeed(
                showingFlipCompletionState,
                afterCurrentFold);
            currentPreviewColorDown = showingFlipCompletionState
                ? MainFrm.ResolveSemiAutoPreviewColorDown(
                    MainFrm.CurtOrder,
                    flipSourceAppliedStepCount,
                    applyFlipAfterLastIncludedStep: false)
                : MainFrm.ResolveSemiAutoPreviewColorDown(
                    MainFrm.CurtOrder,
                    appliedStepCount,
                    applyFlipAfterLastIncludedStep);

            if (drawStep <= 0)
                return previewSegments;

            List<PointF> stagedProfile = MainFrm.BuildSemiAutoPreviewStageProfile(
                MainFrm.CurtOrder,
                appliedStepCount,
                applyFlipAfterLastIncludedStep);
            if (stagedProfile.Count <= 1)
                return previewSegments;

            List<PointF> collisionFrameProfile = TransformPreviewProfileToStepFrame(stagedProfile, displayStep);
            if (!showingFlipCompletionState)
            {
                currentPreviewCollisionProfile.AddRange(
                    MainFrm.BuildSemiAutoPreviewCollisionFrame(stagedProfile, displayStep));
                CalculatePreviewCollisionSegmentsForCurrentFrame();
            }

            List<PointF> transformed;
            if (showingFlipCompletionState)
            {
                transformed = BuildPreviewFlipTransitionFrame(collisionFrameProfile);
            }
            else
            {
                transformed = collisionFrameProfile;
            }

            List<Point> transformedPoints = new();
            foreach (PointF point in transformed)
                transformedPoints.Add(Point.Round(point));

            foreach (Point point in transformedPoints)
                currentPreviewPolyline.Add(point);

            for (int i = 1; i < transformedPoints.Count; i++)
            {
                previewSegments.Add(transformedPoints[i - 1]);
                previewSegments.Add(transformedPoints[i]);
            }

            return previewSegments;
        }

        private void CalculatePreviewCollisionSegmentsForCurrentFrame()
        {
            currentPreviewCollisionSegments.Clear();
            currentPreviewCollisionDetails.Clear();
            if (showingFlipCompletionState || currentPreviewCollisionProfile.Count <= 1)
                return;

            List<MainFrm.PreviewCollisionSegmentDetail> details = MainFrm.GetPreviewCollisionSegmentDetails(
                currentPreviewCollisionProfile,
                currentPreviewDisplayStep,
                currentPreviewIsFoldCompletionState,
                currentPreviewComparesWorkingFlap);
            int displayIndex = GetDisplayedPreviewStepIndex(GetCurrentPreviewStepIndex());
            if (!currentPreviewIsFoldCompletionState
                && MainFrm.IsPostFlipPreviewStep(MainFrm.CurtOrder.lstSemiAuto, displayIndex))
            {
                details.AddRange(MainFrm.GetPostFlipBelowFeedCollisionDetails(currentPreviewCollisionProfile));
            }

            foreach (MainFrm.PreviewCollisionSegmentDetail detail in details)
            {
                currentPreviewCollisionDetails.Add(detail);
                if (!currentPreviewCollisionSegments.TryGetValue(detail.SegmentIndex, out MainFrm.PreviewCollisionSeverity existingSeverity)
                    || detail.Severity == MainFrm.PreviewCollisionSeverity.Hard
                    || existingSeverity != MainFrm.PreviewCollisionSeverity.Hard)
                {
                    currentPreviewCollisionSegments[detail.SegmentIndex] = detail.Severity;
                }
            }
        }

        private List<PointF> BuildPreviewCollisionProfile(IReadOnlyList<PointF> screenProfile)
        {
            List<PointF> collisionProfile = new(screenProfile.Count);
            foreach (PointF point in screenProfile)
            {
                collisionProfile.Add(new PointF(
                    (point.X - cx) / PreviewPixelsPerMillimeter,
                    (cy - point.Y) / PreviewPixelsPerMillimeter));
            }

            return collisionProfile;
        }

        private void DrawPreviewCollisionBasis(Graphics graphic)
        {
            if (!MainFrm.PreviewCollisionAreaVisible
                || showingFlipCompletionState
                || currentPreviewDisplayStep.行动类型 != MainFrm.SemiAutoActionFold)
            {
                return;
            }

            List<MainFrm.PreviewCollisionVizPolygon> vizPolygons =
                MainFrm.GetPreviewCollisionVizPolygons(currentPreviewDisplayStep);
            if (vizPolygons.Count <= 0)
                return;

            using Brush forbiddenBrush = new SolidBrush(Color.FromArgb(95, 220, 20, 20));
            using Pen forbiddenPen = new(Color.FromArgb(230, 255, 48, 48), 2) { DashStyle = DashStyle.Dash };
            using Brush clampBrush = new SolidBrush(Color.FromArgb(70, 180, 40, 40));
            using Pen clampPen = new(Color.FromArgb(200, 220, 80, 80), 1) { DashStyle = DashStyle.Dot };
            using Brush nearBrush = new SolidBrush(Color.FromArgb(55, 255, 180, 40));
            using Pen nearPen = new(Color.FromArgb(180, 255, 170, 40), 1) { DashStyle = DashStyle.Dot };
            using Brush sweepBrush = new SolidBrush(Color.FromArgb(45, 255, 150, 20));
            using Pen sweepPen = new(Color.FromArgb(210, 255, 150, 20), 2) { DashStyle = DashStyle.Dash };
            using Pen clearancePen = new(
                Color.FromArgb(150, 255, 214, 64),
                (float)(2.0 * MainFrm.PreviewCollisionSafetyClearanceMm * PreviewPixelsPerMillimeter))
            {
                DashStyle = DashStyle.Dot,
                LineJoin = LineJoin.Round,
            };
            using Font labelFont = new("Microsoft YaHei UI", 9F, FontStyle.Bold);
            using Brush labelBrush = new SolidBrush(Color.FromArgb(230, 255, 90, 90));

            // CAD 实体外 2 mm 安全间隙：当前预览比例为 1 mm = 0.5 px，
            // 2 px 居中描边在实体外侧形成 1 px，对应真实 2 mm Soft 区。
            foreach (MainFrm.PreviewCollisionVizPolygon entry in vizPolygons)
            {
                if (entry.Points.Length < 3
                    || entry.Kind == MainFrm.PreviewCollisionVizKind.ForbiddenInteriorBelowFeed)
                {
                    continue;
                }

                PointF[] clearancePolygon = entry.Points
                    .Select(point => ToPreviewScreenPoint(point.X, point.Y))
                    .ToArray();
                graphic.DrawPolygon(clearancePen, clearancePolygon);
            }

            bool drewInteriorLabel = false;
            foreach (MainFrm.PreviewCollisionVizPolygon entry in vizPolygons)
            {
                if (entry.Points.Length < 3)
                    continue;

                PointF[] screenPolygon = entry.Points
                    .Select(point => ToPreviewScreenPoint(point.X, point.Y))
                    .ToArray();

                switch (entry.Kind)
                {
                    case MainFrm.PreviewCollisionVizKind.ForbiddenInteriorBelowFeed:
                        graphic.FillPolygon(forbiddenBrush, screenPolygon);
                        graphic.DrawPolygon(forbiddenPen, screenPolygon);
                        if (!drewInteriorLabel)
                        {
                            PointF labelAt = ToPreviewScreenPoint(
                                entry.Points.Average(p => p.X),
                                entry.Points.Average(p => p.Y));
                            string label = MainFrm.Lang == 0 ? "机内禁区" : "Interior No-Go";
                            graphic.DrawString(label, labelFont, labelBrush, labelAt.X - 28, labelAt.Y - 8);
                            drewInteriorLabel = true;
                        }
                        break;
                    case MainFrm.PreviewCollisionVizKind.ClampBody:
                        graphic.FillPolygon(clampBrush, screenPolygon);
                        graphic.DrawPolygon(clampPen, screenPolygon);
                        break;
                    case MainFrm.PreviewCollisionVizKind.ParkedFlapNear:
                        graphic.FillPolygon(nearBrush, screenPolygon);
                        graphic.DrawPolygon(nearPen, screenPolygon);
                        break;
                    case MainFrm.PreviewCollisionVizKind.FlapMotionSweep:
                        graphic.FillPolygon(sweepBrush, screenPolygon);
                        graphic.DrawPolygon(sweepPen, screenPolygon);
                        break;
                }
            }

            // 进给水平线：分清「机内水平以下禁区」与「钳口外侧可折区」。
            using Pen feedPlanePen = new(Color.FromArgb(200, 80, 220, 120), 1) { DashStyle = DashStyle.Dash };
            PointF feedLeft = ToPreviewScreenPoint(-Math.Max(MainFrm.GetPreviewCollisionBoundary().CollisionEnvelopeDepth, 200), 0);
            PointF feedRight = ToPreviewScreenPoint(Math.Max(MainFrm.GetPreviewCollisionBoundary().FlapLength, 160), 0);
            graphic.DrawLine(feedPlanePen, feedLeft, feedRight);
            using Brush feedLabelBrush = new SolidBrush(Color.FromArgb(220, 80, 220, 120));
            string feedLabel = MainFrm.Lang == 0 ? "进给水平" : "Feed plane";
            graphic.DrawString(feedLabel, labelFont, feedLabelBrush, ToPreviewScreenPoint(20, 8).X, ToPreviewScreenPoint(20, 8).Y);
        }

        private void DrawPreviewMotionOverlay(Graphics graphic)
        {
            if (showingFlipCompletionState)
            {
                DrawPreviewFlipMotionOverlay(graphic);
                return;
            }

        }

        private void DrawPreviewFlipMotionOverlay(Graphics graphic)
        {
            Rectangle arcBounds = new(cx - 72, cy - 72, 144, 144);
            using Pen arcPen = new(Color.FromArgb(230, 96, 176, 255), 3);
            arcPen.EndCap = LineCap.ArrowAnchor;
            graphic.DrawArc(arcPen, arcBounds, 180, 180);

            using Brush labelBrush = new SolidBrush(Color.FromArgb(230, 96, 176, 255));
            using Font font = new("Microsoft YaHei UI", 12F, FontStyle.Bold);
            string text = MainFrm.Lang == 0 ? "翻面中" : "Flipping";
            graphic.DrawString(text, font, labelBrush, cx - 16, cy - 150);
        }

        private PointF ToPreviewScreenPoint(double x, double y)
        {
            return new PointF(
                (float)(cx + x * PreviewPixelsPerMillimeter),
                (float)(cy - y * PreviewPixelsPerMillimeter));
        }

        private List<PointF> TransformPreviewProfileToStepFrame(IReadOnlyList<PointF> stagedProfile, MainFrm.SemiAutoType displayStep)
        {
            List<PointF> transformed = new();
            if (stagedProfile.Count <= 1)
                return transformed;

            int anchorIndex = Math.Clamp(displayStep.坐标序号, 0, stagedProfile.Count - 1);
            bool feedSideUsesLowerIndex = displayStep.内外选择 == 1;
            int neighborIndex = feedSideUsesLowerIndex
                ? Math.Max(anchorIndex - 1, 0)
                : Math.Min(anchorIndex + 1, stagedProfile.Count - 1);
            bool neighborFallback = false;
            if (neighborIndex == anchorIndex)
            {
                neighborFallback = true;
                neighborIndex = feedSideUsesLowerIndex
                    ? Math.Min(anchorIndex + 1, stagedProfile.Count - 1)
                    : Math.Max(anchorIndex - 1, 0);
            }
            if (neighborIndex == anchorIndex)
                return transformed;

            PointF anchor = stagedProfile[anchorIndex];
            PointF neighbor = stagedProfile[neighborIndex];
            double angle = Math.Atan2(neighbor.Y - anchor.Y, neighbor.X - anchor.X);

            // 正常:旋转让折弯主体(已折弯侧)朝左
            double rotateToTarget = Math.PI - angle;
            while (rotateToTarget > Math.PI)
                rotateToTarget -= 2 * Math.PI;
            while (rotateToTarget < -Math.PI)
                rotateToTarget += 2 * Math.PI;

            if (neighborFallback && Math.Abs(rotateToTarget) > Math.PI / 2)
            {
                // 端点回退:正常分支需要 > 90° 旋转(会颠倒折弯腿),
                // 改用最小旋转角(让 neighbor 朝右),避免 180° 翻面。
                // 翻面后 neighbor 在 anchor 左侧,正常分支旋转角 < 90°,不会触发此分支,
                // 折弯主体仍朝左(满足翻面场景);不翻面时 neighbor 在右侧,触发此分支,edge 朝右。
                rotateToTarget = -angle;
                while (rotateToTarget > Math.PI)
                    rotateToTarget -= 2 * Math.PI;
                while (rotateToTarget < -Math.PI)
                    rotateToTarget += 2 * Math.PI;
            }

            foreach (PointF point in stagedProfile)
            {
                double dx = point.X - anchor.X;
                double dy = point.Y - anchor.Y;
                double rx = dx * Math.Cos(rotateToTarget) - dy * Math.Sin(rotateToTarget);
                double ry = dx * Math.Sin(rotateToTarget) + dy * Math.Cos(rotateToTarget);
                transformed.Add(new PointF(
                    (float)(cx + rx * PreviewPixelsPerMillimeter),
                    (float)(cy - ry * PreviewPixelsPerMillimeter)));
            }

            ApplyPreviewSquashFeedBackGaugeOffset(transformed, displayStep);
            return transformed;
        }

        private void ApplyPreviewSquashFeedBackGaugeOffset(List<PointF> transformed, MainFrm.SemiAutoType displayStep)
        {
            if (transformed.Count <= 0 || !MainFrm.IsSemiAutoSquashAction(displayStep.行动类型) || currentPreviewIsFoldCompletionState)
                return;

            int displayIndex = GetDisplayedPreviewStepIndex(GetCurrentPreviewStepIndex());
            if (displayIndex <= 0 || !MainFrm.IsLegacySemiAutoPlaceholder(MainFrm.CurtOrder.lstSemiAuto[displayIndex - 1]))
                return;

            MainFrm.SemiAutoType preformStep = MainFrm.CurtOrder.lstSemiAuto[displayIndex - 1];
            float offsetX = (float)(
                (preformStep.后挡位置 - displayStep.后挡位置)
                * PreviewPixelsPerMillimeter);
            if (Math.Abs(offsetX) < 0.001f)
                return;

            for (int i = 0; i < transformed.Count; i++)
                transformed[i] = new PointF(transformed[i].X + offsetX, transformed[i].Y);
        }

        private static List<PointF> RotatePreviewProfileAroundPoint(IReadOnlyList<PointF> profile, PointF center, double angle)
        {
            List<PointF> rotated = new(profile.Count);
            double radians = angle * Math.PI / 180.0;
            foreach (PointF point in profile)
            {
                double x = (point.X - center.X) * Math.Cos(radians) + (point.Y - center.Y) * Math.Sin(radians) + center.X;
                double y = -(point.X - center.X) * Math.Sin(radians) + (point.Y - center.Y) * Math.Cos(radians) + center.Y;
                rotated.Add(new PointF((float)x, (float)y));
            }

            return rotated;
        }

        private List<PointF> BuildPreviewFlipTransitionFrame(IReadOnlyList<PointF> profile)
        {
            PointF foldCenter = new(cx, cy);
            return RotatePreviewProfileAroundPoint(profile, foldCenter, PreviewFlipAngle);
        }

        private int GetPreviewFlipSourceAppliedStepCount(int currentStepIndex)
        {
            if (currentStepIndex < 0)
                return 0;

            bool isExplicitFlip = MainFrm.CurtOrder.lstSemiAuto[currentStepIndex].行动类型
                == MainFrm.SemiAutoActionFlip;
            return isExplicitFlip ? currentStepIndex : currentStepIndex + 1;
        }

        private void ApplyPreviewSquashDeformations(List<PointF> screenProfile, int appliedStepCount)
        {
            if (screenProfile.Count < 3 || MainFrm.CurtOrder.lstSemiAuto.Count <= 0)
                return;

            int clampedCount = Math.Clamp(appliedStepCount, 0, MainFrm.CurtOrder.lstSemiAuto.Count);
            for (int i = 0; i < clampedCount; i++)
            {
                MainFrm.SemiAutoType step = MainFrm.CurtOrder.lstSemiAuto[i];
                if (!MainFrm.IsSemiAutoSquashAction(step.行动类型))
                    continue;
                if (!TryGetPreviewSquashEdgeSegmentIndex(screenProfile.Count, step, out int segmentIndex))
                    continue;

                float gap = GetPreviewSquashGapPixels(step);
                ApplyPreviewSquashEdgeDeformation(screenProfile, segmentIndex, gap);
            }
        }

        private float GetPreviewSquashGapPixels(MainFrm.SemiAutoType step)
        {
            if (step.行动类型 == MainFrm.SemiAutoActionOpenSquash)
                return PreviewOpenSquashGapPixels;

            return PreviewClosedSquashGapPixels;
        }

        private static void ApplyPreviewSquashEdgeDeformation(List<PointF> screenProfile, int segmentIndex, float gap)
        {
            int endPointIndex;
            int foldPointIndex;
            int bodyPointIndex;
            if (segmentIndex <= 0)
            {
                endPointIndex = 0;
                foldPointIndex = 1;
                bodyPointIndex = 2;
            }
            else
            {
                endPointIndex = screenProfile.Count - 1;
                foldPointIndex = screenProfile.Count - 2;
                bodyPointIndex = screenProfile.Count - 3;
            }

            PointF foldPoint = screenProfile[foldPointIndex];
            PointF bodyPoint = screenProfile[bodyPointIndex];
            PointF originalEndPoint = screenProfile[endPointIndex];
            float edgeLength = Distance(foldPoint, originalEndPoint);
            if (edgeLength < 0.001f)
                return;

            PointF bodyVector = new(bodyPoint.X - foldPoint.X, bodyPoint.Y - foldPoint.Y);
            float bodyLength = Distance(PointF.Empty, bodyVector);
            if (bodyLength < 0.001f)
                return;

            PointF unit = new(bodyVector.X / bodyLength, bodyVector.Y / bodyLength);
            PointF normal = new(-unit.Y, unit.X);
            float side = Cross(unit, new PointF(originalEndPoint.X - foldPoint.X, originalEndPoint.Y - foldPoint.Y)) >= 0
                ? 1.0f
                : -1.0f;

            screenProfile[endPointIndex] = new PointF(
                foldPoint.X + unit.X * edgeLength + normal.X * gap * side,
                foldPoint.Y + unit.Y * edgeLength + normal.Y * gap * side);
        }

        private static float Distance(PointF first, PointF second)
        {
            float dx = first.X - second.X;
            float dy = first.Y - second.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private static float Cross(PointF first, PointF second)
        {
            return first.X * second.Y - first.Y * second.X;
        }

        private void DrawCurrentPreviewActiveDisplayEdge(Graphics graphic, Pen foldPen)
        {
            if (showingFlipCompletionState)
                return;

            if (TryGetCurrentPreviewActiveFoldEdge(out PointF foldStartPoint, out PointF foldEndPoint))
            {
                graphic.DrawLine(foldPen, foldStartPoint, foldEndPoint);
                return;
            }

            if (TryGetCurrentPreviewSquashEdge(out foldStartPoint, out foldEndPoint))
            {
                DrawPreviewSquashDisplayEdge(
                    graphic,
                    foldPen,
                    currentPreviewDisplayStep,
                    foldStartPoint,
                    foldEndPoint,
                    showFormedOffset: currentPreviewIsFoldCompletionState);
            }
        }

        private void DrawCurrentPreviewSquashCue(Graphics graphic, Pen squashPen)
        {
            if (TryGetCurrentPreviewSquashCueEdge(out PointF startPoint, out PointF endPoint))
                DrawPreviewSquashDisplayEdge(graphic, squashPen, currentPreviewDisplayStep, startPoint, endPoint, currentPreviewIsFoldCompletionState);
        }

        private void DrawAppliedPreviewSquashEdges(Graphics graphic, Pen squashPen)
        {
            if (currentPreviewPolyline.Count < 2)
                return;

            int clampedCount = Math.Clamp(currentPreviewAppliedStepCount, 0, MainFrm.CurtOrder.lstSemiAuto.Count);
            for (int i = 0; i < clampedCount; i++)
            {
                MainFrm.SemiAutoType step = MainFrm.CurtOrder.lstSemiAuto[i];
                if (!MainFrm.IsSemiAutoSquashAction(step.行动类型))
                    continue;
                if (i == GetDisplayedPreviewStepIndex(GetCurrentPreviewStepIndex()) && currentPreviewIsFoldCompletionState)
                    continue;
                if (!TryGetCompletedPreviewSquashEdge(step, out PointF startPoint, out PointF endPoint))
                    continue;

                DrawPreviewSquashDisplayEdge(
                    graphic,
                    squashPen,
                    step,
                    startPoint,
                    endPoint,
                    showFormedOffset: true,
                    mirrorFormedOffset: ShouldMirrorCompletedPreviewSquash(i));
            }
        }

        private void DrawPreviewSquashDisplayEdge(
            Graphics graphic,
            Pen squashPen,
            MainFrm.SemiAutoType step,
            PointF startPoint,
            PointF endPoint,
            bool showFormedOffset,
            bool mirrorFormedOffset = false)
        {
            if (!TryBuildPreviewSquashDisplayEdge(step, startPoint, endPoint, showFormedOffset, mirrorFormedOffset, out PointF connectorStart, out PointF offsetStart, out PointF offsetEnd))
                return;

            if (Distance(connectorStart, offsetStart) > 0.001f)
                graphic.DrawLine(squashPen, connectorStart, offsetStart);
            graphic.DrawLine(squashPen, offsetStart, offsetEnd);
        }

        private bool TryBuildPreviewSquashDisplayEdge(
            MainFrm.SemiAutoType step,
            PointF startPoint,
            PointF endPoint,
            bool showFormedOffset,
            bool mirrorFormedOffset,
            out PointF connectorStart,
            out PointF offsetStart,
            out PointF offsetEnd)
        {
            connectorStart = PointF.Empty;
            offsetStart = PointF.Empty;
            offsetEnd = PointF.Empty;

            float length = Distance(startPoint, endPoint);
            if (length <= 0.001f)
                return false;

            int edgeIndex = ResolvePreviewSquashEdgeIndex(step);
            PointF foldEndpoint = GetCurrentPreviewSquashFoldEndpoint(step, edgeIndex);
            connectorStart = Distance(startPoint, foldEndpoint) <= Distance(endPoint, foldEndpoint)
                ? startPoint
                : endPoint;
            PointF remoteEnd = connectorStart == startPoint ? endPoint : startPoint;

            if (!showFormedOffset)
            {
                offsetStart = connectorStart;
                offsetEnd = remoteEnd;
                return true;
            }

            float gap = step.行动类型 == MainFrm.SemiAutoActionOpenSquash
                ? PreviewOpenSquashGapPixels
                : PreviewClosedSquashGapPixels;
            float directionSign = step.折弯方向 == 0 ? -1.0f : 1.0f;
            if (mirrorFormedOffset)
                directionSign = -directionSign;

            float offsetY = directionSign * gap;
            offsetStart = new PointF(connectorStart.X, connectorStart.Y + offsetY);
            offsetEnd = new PointF(remoteEnd.X, remoteEnd.Y + offsetY);
            return true;
        }

        private bool ShouldMirrorCompletedPreviewSquash(int squashStepIndex)
        {
            bool formedColorDown = MainFrm.ResolveSemiAutoPreviewColorDown(
                MainFrm.CurtOrder,
                Math.Clamp(squashStepIndex + 1, 0, MainFrm.CurtOrder.lstSemiAuto.Count),
                applyFlipAfterLastIncludedStep: false);

            return formedColorDown != currentPreviewColorDown;
        }

        private void DrawCurrentPreviewFoldAnnotation(Graphics graphic)
        {
            if (!TryGetCurrentPreviewFoldPoint(out PointF foldPoint))
                return;

            using Pen markerPen = new(Color.Lime, 2);
            using Brush markerBrush = new SolidBrush(Color.FromArgb(210, 0, 255, 0));
            const float radius = 6f;
            graphic.FillEllipse(markerBrush, foldPoint.X - radius, foldPoint.Y - radius, radius * 2, radius * 2);
            graphic.DrawEllipse(markerPen, foldPoint.X - radius - 3, foldPoint.Y - radius - 3, (radius + 3) * 2, (radius + 3) * 2);
            graphic.DrawLine(markerPen, foldPoint.X - 18, foldPoint.Y, foldPoint.X + 18, foldPoint.Y);
            graphic.DrawLine(markerPen, foldPoint.X, foldPoint.Y - 18, foldPoint.X, foldPoint.Y + 18);
        }

        private void DrawCurrentPreviewFoldInfo(Graphics graphic)
        {
            List<string> lines = BuildCurrentPreviewFoldInfoLines();
            if (lines.Count <= 0)
                return;

            using Font font = new("Microsoft YaHei UI", 13F, FontStyle.Bold);
            int padding = 10;
            float width = 0;
            float height = padding * 2;
            foreach (string line in lines)
            {
                SizeF size = graphic.MeasureString(line, font);
                width = Math.Max(width, size.Width);
                height += size.Height + 2;
            }

            RectangleF bounds = new(
                pictureBox1.Width - width - padding * 3 - 18,
                118,
                width + padding * 2,
                height);
            using Brush backgroundBrush = new SolidBrush(Color.FromArgb(170, 0, 0, 0));
            using Pen borderPen = new(Color.FromArgb(220, 0, 255, 0), 2);
            using Brush textBrush = new SolidBrush(Color.Lime);
            graphic.FillRectangle(backgroundBrush, bounds);
            graphic.DrawRectangle(borderPen, bounds.X, bounds.Y, bounds.Width, bounds.Height);

            float y = bounds.Y + padding;
            foreach (string line in lines)
            {
                graphic.DrawString(line, font, textBrush, bounds.X + padding, y);
                y += font.GetHeight(graphic) + 2;
            }
        }

        private bool ShouldSkipPreviewPolylineSegment(int segmentIndex)
        {
            return false;
        }

        private bool TryGetCurrentPreviewFoldSegmentIndex(out int segmentIndex)
        {
            segmentIndex = -1;
            if (showingFlipCompletionState || currentPreviewPolyline.Count < 2)
                return false;
            if (!TryGetCurrentPreviewFoldEndpointIndices(out int firstIndex, out int secondIndex))
                return false;

            segmentIndex = Math.Min(firstIndex, secondIndex);
            return segmentIndex >= 0 && segmentIndex < currentPreviewPolyline.Count - 1;
        }

        private bool TryGetCurrentPreviewSquashSegmentIndex(out int segmentIndex)
        {
            segmentIndex = -1;
            return false;
        }

        private bool TryGetCurrentPreviewSquashCueEdge(out PointF startPoint, out PointF endPoint)
        {
            startPoint = PointF.Empty;
            endPoint = PointF.Empty;
            return false;
        }

        private bool IsCurrentPreviewSquashDisplayStep()
        {
            return MainFrm.IsSemiAutoSquashAction(currentPreviewDisplayStep.行动类型)
                || MainFrm.IsLegacySemiAutoPlaceholder(currentPreviewDisplayStep);
        }

        private bool TryGetCurrentPreviewFoldPoint(out PointF foldPoint)
        {
            foldPoint = PointF.Empty;
            if (showingFlipCompletionState || currentPreviewPolyline.Count <= 0)
                return false;
            if (TryGetCurrentPreviewActiveFoldEdge(out PointF activeStart, out _))
            {
                foldPoint = activeStart;
                return true;
            }
            if (!TryGetCurrentPreviewFoldEndpointIndices(out int firstIndex, out int secondIndex))
                return false;

            int anchorIndex = Math.Clamp(currentPreviewDisplayStep.坐标序号, 0, currentPreviewPolyline.Count - 1);
            if (anchorIndex != firstIndex && anchorIndex != secondIndex)
                anchorIndex = firstIndex;
            foldPoint = currentPreviewPolyline[anchorIndex];
            return true;
        }

        private bool TryGetCurrentPreviewActiveFoldEdge(out PointF startPoint, out PointF endPoint)
        {
            startPoint = PointF.Empty;
            endPoint = PointF.Empty;
            if (currentPreviewPolyline.Count < 2)
                return false;
            if (MainFrm.IsLegacySemiAutoPlaceholder(currentPreviewDisplayStep))
                return false;

            if (!TryGetCurrentPreviewFoldEndpointIndices(out int firstIndex, out int secondIndex))
                return false;

            startPoint = currentPreviewPolyline[firstIndex];
            endPoint = currentPreviewPolyline[secondIndex];
            return true;
        }

        private bool TryGetCurrentPreviewActiveDisplayEdge(out PointF startPoint, out PointF endPoint)
        {
            if (TryGetCurrentPreviewActiveFoldEdge(out startPoint, out endPoint))
                return true;

            return TryGetCurrentPreviewSquashEdge(out startPoint, out endPoint);
        }

        private bool TryGetCurrentPreviewSquashEdge(out PointF startPoint, out PointF endPoint)
        {
            startPoint = PointF.Empty;
            endPoint = PointF.Empty;
            if (showingFlipCompletionState || currentPreviewPolyline.Count <= 0 || !TryGetCurrentPreviewSquashEdgeIndex(out int edgeIndex))
                return false;

            float edgeLength = (float)(
                MainFrm.CurtOrder.lengAngle[edgeIndex].Length
                * PreviewPixelsPerMillimeter);
            if (edgeLength <= 0.001f)
                return false;

            MainFrm.SemiAutoType geometryStep = GetCurrentPreviewSquashGeometryStep(edgeIndex);
            double angle = GetCurrentPreviewIndependentSquashEdgeAngle();
            PointF foldEndpoint = GetCurrentPreviewSquashFoldEndpoint(geometryStep, edgeIndex);
            if (MainFrm.IsSemiAutoSquashAction(currentPreviewDisplayStep.行动类型) && currentPreviewIsFoldCompletionState)
            {
                return TryBuildCompletedPreviewSquashEdge(geometryStep, edgeIndex, edgeLength, out startPoint, out endPoint);
            }

            startPoint = foldEndpoint;
            endPoint = new PointF(
                (float)(foldEndpoint.X + Math.Cos(angle) * edgeLength),
                (float)(foldEndpoint.Y - Math.Sin(angle) * edgeLength));
            return true;
        }

        private MainFrm.SemiAutoType GetCurrentPreviewSquashGeometryStep(int edgeIndex)
        {
            int displayIndex = GetDisplayedPreviewStepIndex(GetCurrentPreviewStepIndex());
            if (MainFrm.IsSemiAutoSquashAction(currentPreviewDisplayStep.行动类型)
                && displayIndex > 0)
            {
                MainFrm.SemiAutoType previousStep = MainFrm.CurtOrder.lstSemiAuto[displayIndex - 1];
                if (MainFrm.IsLegacySemiAutoPlaceholder(previousStep)
                    && ResolvePreviewSquashEdgeIndex(previousStep) == edgeIndex)
                {
                    return previousStep;
                }
            }

            return currentPreviewDisplayStep;
        }

        private PointF GetCurrentPreviewSquashFoldEndpoint(MainFrm.SemiAutoType step, int edgeIndex)
        {
            if (currentPreviewPolyline.Count <= 0)
                return new PointF(cx, cy);

            int anchorIndex = ResolvePreviewSquashAnchorIndex(step, edgeIndex);
            return currentPreviewPolyline[anchorIndex];
        }

        private bool TryGetCompletedPreviewSquashEdge(MainFrm.SemiAutoType step, out PointF startPoint, out PointF endPoint)
        {
            startPoint = PointF.Empty;
            endPoint = PointF.Empty;
            int edgeIndex = ResolvePreviewSquashEdgeIndex(step);
            if (!HasValidSquashEdgeLength(edgeIndex))
                return false;

            return TryBuildCompletedPreviewSquashEdge(
                step,
                edgeIndex,
                (float)(
                    MainFrm.CurtOrder.lengAngle[edgeIndex].Length
                    * PreviewPixelsPerMillimeter),
                out startPoint,
                out endPoint);
        }

        private bool TryBuildCompletedPreviewSquashEdge(
            MainFrm.SemiAutoType step,
            int edgeIndex,
            float edgeLength,
            out PointF startPoint,
            out PointF endPoint)
        {
            startPoint = PointF.Empty;
            endPoint = PointF.Empty;
            if (currentPreviewPolyline.Count < 2 || edgeLength <= 0.001f)
                return false;

            int anchorIndex = ResolvePreviewSquashAnchorIndex(step, edgeIndex);
            int neighborIndex = ResolvePreviewSquashBodyNeighborIndex(anchorIndex, edgeIndex);
            PointF foldPoint = currentPreviewPolyline[anchorIndex];
            PointF bodyPoint = currentPreviewPolyline[neighborIndex];
            float bodyX = bodyPoint.X - foldPoint.X;
            float bodyY = bodyPoint.Y - foldPoint.Y;
            float bodyLength = (float)Math.Sqrt(bodyX * bodyX + bodyY * bodyY);
            if (bodyLength <= 0.001f)
                return false;

            float unitX = bodyX / bodyLength;
            float unitY = bodyY / bodyLength;
            startPoint = foldPoint;
            endPoint = new PointF(
                foldPoint.X + unitX * edgeLength,
                foldPoint.Y + unitY * edgeLength);
            return true;
        }

        private int ResolvePreviewSquashAnchorIndex(MainFrm.SemiAutoType step, int edgeIndex)
        {
            int lastIndex = currentPreviewPolyline.Count - 1;
            int anchorIndex = step.坐标序号;
            if (anchorIndex < 0 || anchorIndex > lastIndex)
                return edgeIndex == 99 ? lastIndex : 0;
            if (edgeIndex == 99 && anchorIndex == 0 && lastIndex > 0)
                return lastIndex;
            if (edgeIndex == 0 && anchorIndex == lastIndex && lastIndex > 0)
                return 0;

            return anchorIndex;
        }

        private int ResolvePreviewSquashBodyNeighborIndex(int anchorIndex, int edgeIndex)
        {
            int preferredIndex = edgeIndex == 99 ? anchorIndex - 1 : anchorIndex + 1;
            if (preferredIndex >= 0 && preferredIndex < currentPreviewPolyline.Count)
                return preferredIndex;

            int fallbackIndex = edgeIndex == 99 ? anchorIndex + 1 : anchorIndex - 1;
            return Math.Clamp(fallbackIndex, 0, currentPreviewPolyline.Count - 1);
        }

        private static PointF ResolvePreviewSquashScreenNormal(float unitX, float unitY, int direction)
        {
            PointF normal = new(-unitY, unitX);
            bool shouldPointUp = direction == 0;
            if ((shouldPointUp && normal.Y > 0) || (!shouldPointUp && normal.Y < 0))
                normal = new PointF(-normal.X, -normal.Y);

            return normal;
        }

        private double GetCurrentPreviewIndependentSquashEdgeAngle()
        {
            if (MainFrm.IsLegacySemiAutoPlaceholder(currentPreviewDisplayStep) && currentPreviewIsFoldCompletionState)
            {
                double signedAngle = currentPreviewDisplayStep.折弯方向 == 0 ? 150.0 : -150.0;
                return signedAngle * Math.PI / 180.0;
            }

            int displayIndex = GetDisplayedPreviewStepIndex(GetCurrentPreviewStepIndex());
            if (MainFrm.IsSemiAutoSquashAction(currentPreviewDisplayStep.行动类型)
                && !currentPreviewIsFoldCompletionState
                && displayIndex > 0
                && MainFrm.IsLegacySemiAutoPlaceholder(MainFrm.CurtOrder.lstSemiAuto[displayIndex - 1]))
            {
                MainFrm.SemiAutoType preformStep = MainFrm.CurtOrder.lstSemiAuto[displayIndex - 1];
                double signedAngle = preformStep.折弯方向 == 0 ? 150.0 : -150.0;
                return signedAngle * Math.PI / 180.0;
            }

            return 0.0;
        }

        private static bool TryGetPreviewSquashEdgeSegmentIndex(int pointCount, MainFrm.SemiAutoType step, out int segmentIndex)
        {
            segmentIndex = -1;
            if (pointCount < 2)
                return false;

            if (step.长角序号 == 0 || step.坐标序号 <= 0)
            {
                segmentIndex = 0;
                return true;
            }

            if (step.长角序号 == 99 || step.坐标序号 >= pointCount - 1)
            {
                segmentIndex = pointCount - 2;
                return true;
            }

            return false;
        }

        private bool TryGetCurrentPreviewFoldEndpointIndices(out int firstIndex, out int secondIndex)
        {
            firstIndex = -1;
            secondIndex = -1;
            if (currentPreviewPolyline.Count < 2)
                return false;

            if (MainFrm.IsLegacySemiAutoPlaceholder(currentPreviewDisplayStep))
                return false;
            if (currentPreviewDisplayStep.行动类型 != MainFrm.SemiAutoActionFold)
                return false;

            int anchorIndex = Math.Clamp(currentPreviewDisplayStep.坐标序号, 0, currentPreviewPolyline.Count - 1);
            bool feedSideUsesLowerIndex = currentPreviewDisplayStep.内外选择 == 1;
            int activeNeighborIndex = feedSideUsesLowerIndex
                ? anchorIndex + 1
                : anchorIndex - 1;
            int feedNeighborIndex = feedSideUsesLowerIndex
                ? anchorIndex - 1
                : anchorIndex + 1;
            int neighborIndex = IsValidPreviewPolylineIndex(activeNeighborIndex)
                ? activeNeighborIndex
                : feedNeighborIndex;
            if (!IsValidPreviewPolylineIndex(neighborIndex))
            {
                neighborIndex = feedSideUsesLowerIndex
                    ? anchorIndex - 1
                    : anchorIndex + 1;
            }
            if (!IsValidPreviewPolylineIndex(neighborIndex))
                return false;

            firstIndex = anchorIndex;
            secondIndex = neighborIndex;
            return true;
        }

        private bool IsValidPreviewPolylineIndex(int index)
        {
            return index >= 0 && index < currentPreviewPolyline.Count;
        }

        private List<string> BuildCurrentPreviewFoldInfoLines()
        {
            List<string> lines = new();
            if (currentPreviewDisplayStep.行动类型 == MainFrm.SemiAutoActionFlip
                || currentPreviewDisplayStep.行动类型 == MainFrm.SemiAutoActionSlit)
            {
                return lines;
            }

            double length = GetCurrentPreviewFoldLength();
            double angle = GetCurrentPreviewDisplayAngle();
            string direction = GetCurrentPreviewFoldDirectionText();
            if (MainFrm.Lang == 0)
            {
                lines.Add($"当前边长: {MainFrm.FormatDisplayLength(length)}");
                lines.Add($"折弯角度: {angle:0.0}°");
                lines.Add($"折弯方向: {direction}");
            }
            else
            {
                lines.Add($"Length: {MainFrm.FormatDisplayLength(length)}");
                lines.Add($"Angle: {angle:0.0}°");
                lines.Add($"Direction: {direction}");
            }

            return lines;
        }

        private double GetCurrentPreviewFoldLength()
        {
            if (TryGetCurrentPreviewSquashEdgeIndex(out int squashEdgeIndex))
                return MainFrm.CurtOrder.lengAngle[squashEdgeIndex].Length;

            int targetIndex = currentPreviewDisplayStep.长角序号;
            if (targetIndex >= 0
                && targetIndex < MainFrm.CurtOrder.lengAngle.Length
                && MainFrm.CurtOrder.lengAngle[targetIndex].Length > 0)
            {
                return MainFrm.CurtOrder.lengAngle[targetIndex].Length;
            }

            if (TryGetCurrentPreviewFoldEndpointIndices(out int firstIndex, out int secondIndex))
            {
                PointF first = currentPreviewPolyline[firstIndex];
                PointF second = currentPreviewPolyline[secondIndex];
                return Math.Sqrt(Math.Pow(second.X - first.X, 2) + Math.Pow(second.Y - first.Y, 2));
            }

            return 0;
        }

        private bool TryGetCurrentPreviewSquashEdgeIndex(out int edgeIndex)
        {
            edgeIndex = ResolvePreviewSquashEdgeIndex(currentPreviewDisplayStep);
            if (!IsCurrentPreviewSquashDisplayStep())
                return false;

            if (HasValidSquashEdgeLength(edgeIndex))
                return true;

            int displayIndex = GetDisplayedPreviewStepIndex(GetCurrentPreviewStepIndex());
            if (MainFrm.IsSemiAutoSquashAction(currentPreviewDisplayStep.行动类型)
                && displayIndex > 0
                && MainFrm.IsLegacySemiAutoPlaceholder(MainFrm.CurtOrder.lstSemiAuto[displayIndex - 1]))
            {
                MainFrm.SemiAutoType preformStep = MainFrm.CurtOrder.lstSemiAuto[displayIndex - 1];
                int preformEdgeIndex = preformStep.长角序号 == 99 ? 99 : 0;
                if (HasValidSquashEdgeLength(preformEdgeIndex))
                {
                    edgeIndex = preformEdgeIndex;
                    return true;
                }
            }

            return false;
        }

        private static int ResolvePreviewSquashEdgeIndex(MainFrm.SemiAutoType step)
        {
            if (step.长角序号 == 99)
                return 99;
            if (step.长角序号 == 0)
                return 0;
            if (MainFrm.CurtOrder.pxList.Count > 0 && step.坐标序号 >= MainFrm.CurtOrder.pxList.Count - 1)
                return 99;

            return 0;
        }

        private static bool HasValidSquashEdgeLength(int edgeIndex)
        {
            return edgeIndex >= 0
                && edgeIndex < MainFrm.CurtOrder.lengAngle.Length
                && MainFrm.CurtOrder.lengAngle[edgeIndex].Length > 0;
        }

        private double GetCurrentPreviewDisplayAngle()
        {
            return Math.Abs(currentPreviewDisplayStep.折弯角度);
        }

        private string GetCurrentPreviewFoldDirectionText()
        {
            int direction = GetCurrentPreviewEffectiveDirection();
            return LocalizationText.FoldDirectionShort(direction);
        }

        private int GetCurrentPreviewEffectiveDirection()
        {
            int displayIndex = GetDisplayedPreviewStepIndex(GetCurrentPreviewStepIndex());
            if (displayIndex < 0)
                return currentPreviewDisplayStep.折弯方向;
            if (MainFrm.IsSemiAutoSquashAction(currentPreviewDisplayStep.行动类型)
                && displayIndex > 0
                && MainFrm.IsLegacySemiAutoPlaceholder(MainFrm.CurtOrder.lstSemiAuto[displayIndex - 1]))
            {
                return MainFrm.CurtOrder.lstSemiAuto[displayIndex - 1].折弯方向;
            }

            return MainFrm.ResolveEffectivePreviewDirection(MainFrm.CurtOrder, MainFrm.CurtOrder.lstSemiAuto, displayIndex);
        }

    }
}
