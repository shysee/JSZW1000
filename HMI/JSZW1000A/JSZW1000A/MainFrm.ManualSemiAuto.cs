using System.Reflection;

namespace JSZW1000A
{
    public partial class MainFrm
    {
        private const string OrderSequenceGeneratedFieldName = nameof(OrderType.生产序列已生成);
        private const string OrderManualSemiAutoFieldName = nameof(OrderType.半自动步骤已手动编辑);
        private const string SemiAutoActionFieldName = nameof(SemiAutoType.行动类型);
        private const string SemiAutoLongAngleFieldName = nameof(SemiAutoType.长角序号);
        private const string SemiAutoCoordinateFieldName = nameof(SemiAutoType.坐标序号);

        public bool HasManualSemiAutoEdits()
        {
            return GetOrderBoolField(OrderManualSemiAutoFieldName) && CurtOrder.lstSemiAuto.Count > 0;
        }

        public bool HasValidSemiAutoGeometryData()
        {
            if (CurtOrder.lstSemiAuto.Count <= 0 || CurtOrder.pxList.Count <= 1)
                return false;

            bool hasNormalFold = false;
            foreach (var step in CurtOrder.lstSemiAuto)
            {
                if (GetSemiAutoIntField(step, SemiAutoActionFieldName) != SemiAutoActionFold || IsLegacySemiAutoPlaceholder(step))
                    continue;

                hasNormalFold = true;
                int longAngleIndex = GetSemiAutoIntField(step, SemiAutoLongAngleFieldName);
                if (longAngleIndex == 0 || longAngleIndex == 99)
                    return false;

                int coordinateIndex = GetSemiAutoIntField(step, SemiAutoCoordinateFieldName);
                if (coordinateIndex <= 0 || coordinateIndex >= CurtOrder.pxList.Count - 1)
                    return false;
            }

            return hasNormalFold;
        }

        public void MarkSemiAutoStepsManuallyEdited()
        {
            if (CurtOrder.lstSemiAuto.Count <= 0)
                return;

            RegisterManualSemiAutoPreference();
            SetOrderBoolField(OrderSequenceGeneratedFieldName, true);
            SetOrderBoolField(OrderManualSemiAutoFieldName, true);
            MarkCurrentPlanAsCustomManual();
        }

        public void ApplyManualSemiAutoSnapshot(IReadOnlyList<SemiAutoType> steps)
        {
            CurtOrder.lstSemiAuto = new List<SemiAutoType>(steps);
            NormalizeManualFoldGeometryMappings(ref CurtOrder);
            MarkSemiAutoStepsManuallyEdited();
            NormalizeGeneratedSemiAutoSequence();
            RebuildSemiAutoDerivedState(ref CurtOrder);
        }

        internal static bool NormalizeManualFoldGeometryMappings(ref OrderType order)
        {
            if (order.lstSemiAuto.Count <= 0 || order.pxList.Count <= 2)
                return false;

            bool changed = false;
            bool migratedInvalidReverseRun = false;
            HashSet<int> migratedStepIndexes = new HashSet<int>();

            // 旧配方可能把 B 侧第一折保存到了末端点（例如 CM-5 的边7/点7）。
            // 只有检测到这种非法端点时，才把该段连续 B 侧步骤整体向前迁移一个点；
            // 正常的 CM-4 边6/点6必须保留点6，不能套用此迁移。
            int lastPointIndex = order.pxList.Count - 1;
            for (int i = 0; i < order.lstSemiAuto.Count; i++)
            {
                SemiAutoType step = order.lstSemiAuto[i];
                if (!IsTrueFoldStep(step)
                    || step.内外选择 != 1
                    || step.坐标序号 != lastPointIndex)
                {
                    continue;
                }

                for (int j = i; j < order.lstSemiAuto.Count; j++)
                {
                    SemiAutoType reverseStep = order.lstSemiAuto[j];
                    if (!IsTrueFoldStep(reverseStep) || reverseStep.内外选择 != 1)
                        break;
                    if (reverseStep.坐标序号 <= 0)
                        break;

                    reverseStep.坐标序号--;
                    order.lstSemiAuto[j] = reverseStep;
                    migratedStepIndexes.Add(j);
                    changed = true;
                }

                migratedInvalidReverseRun = true;
                break;
            }

            Dictionary<int, (int EdgeIndex, int StepIndex)> occupiedFoldPoints =
                new Dictionary<int, (int EdgeIndex, int StepIndex)>();
            for (int i = 0; i < order.lstSemiAuto.Count; i++)
            {
                SemiAutoType step = order.lstSemiAuto[i];
                if (step.行动类型 == SemiAutoActionFlip)
                {
                    if (step.长角序号 != -1)
                    {
                        step.长角序号 = -1;
                        order.lstSemiAuto[i] = step;
                        changed = true;
                    }
                    continue;
                }

                if (!IsTrueFoldStep(step))
                    continue;

                int coordinateIndex = step.坐标序号;
                if (coordinateIndex <= 0 || coordinateIndex >= lastPointIndex)
                    continue;

                // 折弯点是手动步骤的物理身份，改序时必须保持不变。
                // A 侧由点号消耗同号边；B 侧由点号消耗后一条实体边。
                int edgeIndex = step.内外选择 == 1 ? coordinateIndex + 1 : coordinateIndex;
                if (edgeIndex <= 0
                    || edgeIndex >= order.lengAngle.Length
                    || order.lengAngle[edgeIndex].Length <= 0
                    || IsSpecialSquashEdge(order.lengAngle[edgeIndex]))
                {
                    continue;
                }

                if (step.长角序号 != edgeIndex)
                {
                    step.长角序号 = edgeIndex;
                    order.lstSemiAuto[i] = step;
                    changed = true;
                }

                if (migratedInvalidReverseRun
                    && occupiedFoldPoints.TryGetValue(
                        coordinateIndex,
                        out (int EdgeIndex, int StepIndex) occupied)
                    && occupied.EdgeIndex != edgeIndex
                    && (migratedStepIndexes.Contains(i)
                        || migratedStepIndexes.Contains(occupied.StepIndex)))
                {
                    // 仅清理非法端点迁移后产生的中心残余边冲突。
                    // 正常手动步骤即使点号相同也不能在通用路径中被静默删除。
                    order.lstSemiAuto.RemoveAt(i);
                    migratedStepIndexes.Remove(i);
                    i--;
                    changed = true;
                    continue;
                }

                occupiedFoldPoints[coordinateIndex] = (edgeIndex, i);
            }

            return changed;
        }

        public void ResetSemiAutoManualEditFlag()
        {
            SetOrderBoolField(OrderManualSemiAutoFieldName, false);
        }

        public void RestoreSemiAutoPlanEditingState(IReadOnlyList<SemiAutoType> steps, bool manualEdited, string origin)
        {
            CurtOrder.lstSemiAuto = new List<SemiAutoType>(steps);
            CurtOrder.SemiAutoPlanOrigin = origin;
            SetOrderBoolField(OrderSequenceGeneratedFieldName, CurtOrder.lstSemiAuto.Count > 0);
            SetOrderBoolField(OrderManualSemiAutoFieldName, manualEdited);
        }

        public void MarkSemiAutoSequenceStale()
        {
            SetOrderBoolField(OrderSequenceGeneratedFieldName, false);
            SetOrderBoolField(OrderManualSemiAutoFieldName, false);
        }

        public int GetDefaultSemiAutoRetractValue()
        {
            int configuredValue = Convert.ToInt32(ConfigData[L6_MachineSetup + 9]);
            if (configuredValue < 2 || configuredValue > 4)
            {
                configuredValue = 4;
            }

            return configuredValue - 1;
        }

        private static bool GetOrderBoolField(string fieldName)
        {
            FieldInfo? field = typeof(OrderType).GetField(fieldName);
            if (field == null)
                return false;

            object boxed = CurtOrder;
            return (bool)(field.GetValue(boxed) ?? false);
        }

        private static void SetOrderBoolField(string fieldName, bool value)
        {
            FieldInfo? field = typeof(OrderType).GetField(fieldName);
            if (field == null)
                return;

            object boxed = CurtOrder;
            field.SetValue(boxed, value);
            CurtOrder = (OrderType)boxed;
        }

        private static int GetSemiAutoIntField(SemiAutoType step, string fieldName)
        {
            FieldInfo? field = typeof(SemiAutoType).GetField(fieldName);
            if (field == null)
                return 0;

            object boxed = step;
            return (int)(field.GetValue(boxed) ?? 0);
        }
    }
}
