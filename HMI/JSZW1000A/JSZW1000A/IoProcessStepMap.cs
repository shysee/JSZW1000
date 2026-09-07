namespace JSZW1000A
{
    internal sealed record IoProcessStep(int HmiIndex, string ChineseName, string PlcPath);

    internal static class IoProcessStepMap
    {
        private static readonly IoProcessStep[] CoreEntries =
        {
            new(61, "工艺步骤序号", "GVL.Hmi_iArray[61]"),
            new(200, "主半自动流程", "MAIN.fbMachine.iSemiAutoStp"),
            new(201, "自动上料流程", "MAIN.fbMachine.iFeedAutoStep"),
            new(202, "自动分条流程", "MAIN.fbMachine.iSlitterAutoStp"),
            new(203, "整机复位流程", "MAIN.fbMachine.iWholeRst"),
            new(204, "拉绳安全恢复流程", "MAIN.fbMachine: NOT In_EMG_RopeStop / tonRopeStop"),
            new(205, "后挡定位单元", "MAIN.fbMachine.fbBackGauge.iBgStep"),
            new(206, "翻转台单元", "MAIN.fbMachine.fbBackGauge.iTableStep"),
            new(207, "送料轴单元", "MAIN.fbMachine.fbBackGauge.iFeedStep"),
            new(208, "后挡回零单元", "MAIN.fbMachine.fbBackGauge.iBackToZero"),
            new(209, "钳口移动单元", "MAIN.fbMachine.fbClamp.fbClampMove.iStep"),
            new(210, "拉刀动作单元", "MAIN.fbMachine.fbSlitter.fbSlitterAct.iManSlitStep"),
            new(211, "上翻板滑动单元", "MAIN.fbMachine.fbApron.fbSlideAbsPos.iApronTopSlideAbs"),
            new(212, "下翻板滑动单元", "MAIN.fbMachine.fbApron.fbSlideAbsPos.iApronBtmSlideAbs"),
            new(213, "上翻板折弯单元", "MAIN.fbMachine.fbApron.fbFoldAbsPos.iApronTopFoldAbs"),
            new(214, "下翻板折弯单元", "MAIN.fbMachine.fbApron.fbFoldAbsPos.iApronBtmFoldAbs")
        };

        private static readonly IoProcessStep[] Jszw400DiagnosticEntries =
        {
            new(215, "诊断协议版本", "GVL.Hmi_iArray[215]"),
            new(216, "当前诊断流程", "GVL.Hmi_iArray[216]"),
            new(217, "当前目标动作", "GVL.Hmi_iArray[217]"),
            new(218, "预计下一状态", "GVL.Hmi_iArray[218]"),
            new(219, "未满足条件组一", "GVL.Hmi_iArray[219]"),
            new(220, "未满足条件组二", "GVL.Hmi_iArray[220]"),
            new(221, "诊断严重度", "GVL.Hmi_iArray[221]")
        };

        private static readonly IoProcessStep[] Jszw1000BOutFeedEntries =
        {
            new(241, "出料平台单元", "GVL.Hmi_iArray[241]")
        };

        public static readonly IoProcessStep[] Entries = CoreEntries
            .Concat(Jszw400DiagnosticEntries)
            .ToArray();

        public static IoProcessStep[] GetEntries(IoMachineVariant machineVariant)
        {
            return machineVariant == IoMachineVariant.Jszw400
                ? Entries
                : CoreEntries.Concat(Jszw1000BOutFeedEntries).ToArray();
        }
    }
}
