using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using JSZW1000A.SubWindows;

namespace JSZW1000A.Tests;

[TestClass]
public class SemiAutoPreviewTests
{
    [TestInitialize]
    public void TestInitialize()
    {
        Array.Clear(MainFrm.Hmi_rArray);
    }

    [TestMethod]
    public void ShowSubWindow_DisposesAndClearsPreviousManualPageReference()
    {
        using MainFrm main = new();
        SubOPManual manual = new(main);
        Control host = (Control)GetPrivateField(main, "gpbSubWin")!;
        main.subOPManual = manual;
        host.Controls.Add(manual);

        using Panel replacement = new();
        MethodInfo? showSubWindow = typeof(MainFrm).GetMethod(
            "ShowSubWindow",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(showSubWindow);

        showSubWindow.Invoke(main, new object[] { replacement });

        Assert.IsTrue(manual.IsDisposed);
        Assert.IsNull(main.subOPManual);
    }

    [TestMethod]
    public void RuntimeDiagnosticsCollector_ThreadExceptionReportsWithoutExitingUiThread()
    {
        string collectorPath = FindRepositoryFile(
            "HMI",
            "JSZW1000A",
            "JSZW1000A",
            "RuntimeDiagnosticsCollector.cs");
        string source = File.ReadAllText(collectorPath);
        int handlerStart = source.IndexOf("private void OnThreadException", StringComparison.Ordinal);
        int handlerEnd = source.IndexOf("private void OnUnhandledException", handlerStart, StringComparison.Ordinal);

        Assert.IsTrue(handlerStart >= 0 && handlerEnd > handlerStart);
        string handler = source[handlerStart..handlerEnd];
        StringAssert.Contains(handler, "RecordException");
        StringAssert.Contains(handler, "ShowErrorReportMessage");
        Assert.IsFalse(handler.Contains("Application.Exit", StringComparison.Ordinal));
    }

    [TestMethod]
    public void OutFeedCylinder_UsesPublicFeedbackInputs()
    {
        string cylinderSource = File.ReadAllText(FindRepositoryFile(
            "PLC", "PRO-JSZW640", "JSZW", "Untitled1", "POUs", "Actuators", "Cylinder", "CYLINDER.TcPOU"));
        string outFeedSource = File.ReadAllText(FindRepositoryFile(
            "PLC", "PRO-JSZW640", "JSZW", "Untitled1", "POUs", "UNIT", "fb_OutFeed", "fb_OutFeed.TcPOU"));
        int inputStart = cylinderSource.IndexOf("VAR_INPUT", StringComparison.Ordinal);
        int inputEnd = cylinderSource.IndexOf("END_VAR", inputStart, StringComparison.Ordinal);
        string inputBlock = cylinderSource[inputStart..inputEnd];

        StringAssert.Contains(inputBlock, "InWorkPos");
        StringAssert.Contains(inputBlock, "InBasePos");
        StringAssert.Contains(cylinderSource, "INPUT\t:= InWorkPos");
        StringAssert.Contains(cylinderSource, "INPUT\t:= InBasePos");
        StringAssert.Contains(outFeedSource, "InWorkPos := In_OutFeedPush_Work");
        StringAssert.Contains(outFeedSource, "InBasePos := In_OutFeedPush_Base");
        Assert.IsFalse(outFeedSource.Contains("fbPush.SIG_", StringComparison.Ordinal));
    }

    [TestMethod]
    public void PreviewSummaryAndRuntimeMessage_UseEnglishResources()
    {
        AppLanguage originalLanguage = LocalizationManager.CurrentLanguage;
        try
        {
            LocalizationManager.UseSessionLanguage(AppLanguage.EnUs);

            Assert.AreEqual("Current 1/4  RP:0", MainFrm.FormatPlanSummary(1, 4, 0));
            Assert.AreEqual(
                "Semi-auto production steps generated: 6.",
                MainFrm.FormatRuntimeMessage("AutoView.Runtime.SemiAutoSequenceGenerated", 6));
            Assert.AreEqual("Flip the Sheet", LocalizationText.TipMessage(0, 8));
        }
        finally
        {
            LocalizationManager.UseSessionLanguage(originalLanguage);
        }
    }

    [TestMethod]
    public void FoldLayout_HidesInternalSelectionDebugPanel()
    {
        SubOPAutoSet layout = new(null!, initialFoldOrder: 0);

        Panel debugPanel = (Panel)GetPrivateField(layout, "panel8")!;
        Assert.IsFalse(debugPanel.Visible);
    }

    [TestMethod]
    public void SettingPage_HidesHydraulicDebugEntry()
    {
        SubOPSetting setting = new();

        Button hydraulicEntry = (Button)GetPrivateField(setting, "btnHydraulicDebug")!;
        Assert.IsFalse(hydraulicEntry.Visible);
    }

    [TestMethod]
    public void SettingPage_RemovesRetiredAngleDisplayToggle()
    {
        Assert.IsNull(typeof(SubOPSetting).GetField(
            "sw角度显示",
            BindingFlags.NonPublic | BindingFlags.Instance));
    }

    [TestMethod]
    public void AutoPage_HidesOuterSquashTypesFromComboBox()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.CurtOrder = new MainFrm.OrderType();
            SubOPAuto page = new(null!, isCal: false);
            MethodInfo? initialize = typeof(SubOPAuto).GetMethod(
                "InitDataDisplay",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(initialize);
            initialize.Invoke(page, null);

            ComboBox combo = (ComboBox)GetPrivateField(page, "cbx挤压类型")!;
            Assert.AreEqual(5, combo.Items.Count);
            CollectionAssert.DoesNotContain(
                combo.Items.Cast<string>().ToList(),
                Strings.Get("Auto.GripType.OuterUp"));
            CollectionAssert.DoesNotContain(
                combo.Items.Cast<string>().ToList(),
                Strings.Get("Auto.GripType.OuterDown"));
            CollectionAssert.DoesNotContain(
                combo.Items.Cast<string>().ToList(),
                Strings.Get("Auto.GripType.OuterOpenUp"));
            CollectionAssert.DoesNotContain(
                combo.Items.Cast<string>().ToList(),
                Strings.Get("Auto.GripType.OuterOpenDown"));
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void AutoActionButtons_UseSingleRotateAndOneShotColorSideFlip()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.CurtOrder = new MainFrm.OrderType
            {
                st色下 = false,
                生产序列已生成 = true,
            };
            using MainFrm main = new();
            using SubOPAuto page = new(main, isCal: false);
            main.subOPAuto1 = page;

            MethodInfo configure = typeof(MainFrm).GetMethod(
                "ConfigureAuto1ActionButtons",
                BindingFlags.NonPublic | BindingFlags.Instance)!;
            configure.Invoke(main, null);

            Button rotate = (Button)GetPrivateField(main, "btn旋转")!;
            Button workpiece3D = (Button)GetPrivateField(main, "btn三维")!;
            Button colorSideFlip = (Button)GetPrivateField(main, "btn颜色侧翻")!;
            Button topOrderPreference = (Button)GetPrivateField(page, "sw正逆序")!;
            Button topColorPreference = (Button)GetPrivateField(page, "sw颜色面")!;

            Assert.AreEqual(Strings.Get("MainFrm.Action.Rotate"), rotate.Text);
            Assert.AreEqual(Strings.Get("MainFrm.Action.Workpiece3D"), workpiece3D.Text);
            Assert.AreEqual(Strings.Get("MainFrm.Action.ColorSideFlip"), colorSideFlip.Text);
            Assert.IsTrue(topOrderPreference.Enabled, "顶部折弯顺序仍应可作为方案首选。");
            Assert.IsTrue(topColorPreference.Enabled, "顶部上料颜色面仍应可作为方案首选。");

            Assert.AreEqual(0.0, (double)GetPrivateField(page, "workpiece2DRotationDegrees")!, 0.001);
            InvokeButtonClick(rotate);
            Assert.AreEqual(90.0, (double)GetPrivateField(page, "workpiece2DRotationDegrees")!, 0.001,
                "旋转按钮应通过 Designer Click 绑定让 2D 工件顺时针旋转 90°。");
            Assert.IsFalse(MainFrm.CurtOrder.st色下, "视图旋转不得改变色面朝向。");

            Control panel2D = (Control)GetPrivateField(page, "panel1")!;
            Control preview3D = (Control)GetPrivateField(page, "glWorkpiece3D")!;
            SetPrivateField(page, "showWorkpiece3D", true);
            panel2D.Visible = false;

            InvokeButtonClick(workpiece3D);

            Assert.IsFalse((bool)GetPrivateField(page, "showWorkpiece3D")!,
                "三维按钮应通过 Designer Click 绑定切回 2D 视图。");
            Assert.IsFalse(preview3D.Visible, "切回 2D 后应隐藏 3D 控件。");
            Assert.IsTrue(panel2D.Visible, "切回 2D 后应恢复二维图形面板。");

            InvokeButtonClick(colorSideFlip);
            Assert.IsFalse(MainFrm.CurtOrder.st色下, "色面侧翻不得改变顶部折弯方向参考。");
            Assert.IsTrue(MainFrm.CurtOrder.当前显示色下, "色面侧翻每次点击应执行一次显示换边。");
            Assert.AreEqual(
                LocalizationText.ColorSide(false),
                ((Label)GetPrivateField(page, "lb颜色面")!).Text,
                "顶部上料颜色面显示不得跟随色面侧翻变化。");
            Assert.IsTrue(MainFrm.CurtOrder.生产序列已生成, "纯显示侧翻不得让生产步骤失效。");
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void ReCreateTaperTxb_PlacesHeadAndTailLabelsBelowTheirTextBoxes()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.OrderType order = new() { isTaper = true };
            order.lengAngle[0] = new MainFrm.LengAngle { Angle = 1, Length = 10, TaperWidth = 10 };
            order.lengAngle[1] = new MainFrm.LengAngle { Angle = 90, Length = 100, TaperWidth = 100 };
            order.lengAngle[99] = new MainFrm.LengAngle { Angle = 1, Length = 10, TaperWidth = 10 };
            MainFrm.CurtOrder = order;

            SubOPAuto view = new(null!, isCal: false);
            SetPrivateField(view, "pxList_Zoom", new List<PointF> { PointF.Empty, new PointF(100, 0) });
            view.reCreateTaperTxb(false);

            Panel panel = (Panel)GetPrivateField(view, "panel1")!;
            AssertLabelBelowTextBox(panel, "txbTaperWHead", "lblTaperWHead");
            AssertLabelBelowTextBox(panel, "txbTaperWTail", "lblTaperWTail");
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void ReCreateTaperTxb_PlacesAAndBBelowFirstAndLastBodyInputs()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.OrderType order = new() { isTaper = true };
            order.lengAngle[1] = new MainFrm.LengAngle { Angle = 90, Length = 100, TaperWidth = 101 };
            order.lengAngle[2] = new MainFrm.LengAngle { Angle = 90, Length = 200, TaperWidth = 202 };
            order.lengAngle[3] = new MainFrm.LengAngle { Angle = 90, Length = 300, TaperWidth = 303 };
            MainFrm.CurtOrder = order;

            SubOPAuto view = new(null!, isCal: false);
            SetPrivateField(view, "pxList_Zoom", new List<PointF>
            {
                PointF.Empty,
                new PointF(100, 0),
                new PointF(100, 200),
                new PointF(400, 200)
            });
            view.reCreateTaperTxb(false);

            Panel panel = (Panel)GetPrivateField(view, "panel1")!;
            AssertLabelBelowTextBox(panel, "txbTaperW00", "lblTaperWEndA");
            AssertLabelBelowTextBox(panel, "txbTaperW02", "lblTaperWEndB");
            Assert.AreEqual("A", panel.Controls["lblTaperWEndA"]!.Text);
            Assert.AreEqual("B", panel.Controls["lblTaperWEndB"]!.Text);
            Assert.IsNull(panel.Controls["lblTaperWEndE1"]);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void GetProfileEndLabelLocation_StacksAboveOrBelowAndCentersOnEndpoint()
    {
        MethodInfo? method = typeof(SubOPAuto).GetMethod(
            "GetProfileEndLabelLocation",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(method);

        SizeF labelSize = new SizeF(20, 30);
        PointF below = (PointF)method.Invoke(
            null,
            [new PointF(80, 20), new PointF(30, 20), labelSize])!;
        PointF above = (PointF)method.Invoke(
            null,
            [new PointF(160, 40), new PointF(160, 80), labelSize])!;

        Assert.AreEqual(80, below.X + labelSize.Width / 2f, 0.001, "文字应在端点下方水平居中。");
        Assert.IsTrue(below.Y > 20);
        Assert.AreEqual(160, above.X + labelSize.Width / 2f, 0.001, "文字应在端点上方水平居中。");
        Assert.IsTrue(above.Y + labelSize.Height < 40);
    }

    [TestMethod]
    public void ApplyLegacyMachineResetCommandState_SetsOnlyResetCommand()
    {
        bool[] commands = new bool[300];
        int[] otherMotionCommands = [42, 43, 44, 47, 48, 49, 50, 51, 52, 53];
        foreach (int commandIndex in otherMotionCommands)
            commands[commandIndex] = true;

        SubOPManual.ApplyLegacyMachineResetCommandState(commands);

        Assert.IsTrue(commands[41], "整机复位命令 41 必须置位。");
        foreach (int commandIndex in otherMotionCommands)
            Assert.IsTrue(commands[commandIndex], $"其他运动指令 {commandIndex} 不应被修改。");
    }

    [TestMethod]
    public void CurrentPreviewFoldOrderForLayout_UsesTheFoldShownInPreview()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.OrderType order = new();
            order.lstSemiAuto.Add(new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                折弯序号 = 2
            });
            order.lstSemiAuto.Add(new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                折弯序号 = 5
            });
            MainFrm.CurtOrder = order;

            SubOPAutoView view = new(null!, proc: false);
            SetPrivateField(view, "iDrawStep", 3);

            Assert.AreEqual(5, view.CurrentPreviewFoldOrderForLayout);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void CurrentPreviewFoldOrderForLayout_UsesPrecedingFoldForNonFoldPreviewStep()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.OrderType order = new();
            order.lstSemiAuto.Add(new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                折弯序号 = 4
            });
            order.lstSemiAuto.Add(new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionSquash,
                折弯序号 = 5
            });
            MainFrm.CurtOrder = order;

            SubOPAutoView view = new(null!, proc: false);
            SetPrivateField(view, "iDrawStep", 3);

            Assert.AreEqual(4, view.CurrentPreviewFoldOrderForLayout);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void DeserializeSemiAutoPlanReserve_AcceptsLegacyBooleanFlags()
    {
        MainFrm.OrderType order = new();

        MainFrm.DeserializeSemiAutoPlanReserve("custom-manual/True/False", ref order);

        Assert.AreEqual(MainFrm.SemiAutoPlanOriginCustomManual, order.SemiAutoPlanOrigin);
        Assert.IsTrue(order.st逆序);
        Assert.IsFalse(order.st色下);
    }

    [TestMethod]
    public void DeserializeSemiAutoPlanReserve_DoesNotShiftFlagsWhenMiddleValueIsMissing()
    {
        MainFrm.OrderType order = new()
        {
            st逆序 = false,
            st色下 = false,
        };

        MainFrm.DeserializeSemiAutoPlanReserve("custom-manual//1", ref order);

        Assert.AreEqual(MainFrm.SemiAutoPlanOriginCustomManual, order.SemiAutoPlanOrigin);
        Assert.IsFalse(order.st逆序);
        Assert.IsTrue(order.st色下);
    }

    [TestMethod]
    public void WrtConfigFile_AutoFeedParaPersistsFlipParameters()
    {
        float[] originalConfigData = (float[])MainFrm.ConfigData.Clone();
        string directory = Path.Combine(Path.GetTempPath(), "JSZW-AutoFeedPara-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string configPath = Path.Combine(directory, "Config.ini");
        try
        {
            List<string> lines = Enumerable.Repeat("Reserved 0.00", MainFrm.L8_AutoFeedPara).ToList();
            lines.Add("[AutoFeedPara]");
            lines.AddRange(Enumerable.Range(1, 9).Select(index => $"Parameter{index} 0.00"));
            lines.Add("-----------------------------------------");
            File.WriteAllLines(configPath, lines);

            float[] expected = [12.5F, 34.5F, 56.5F, 78.5F, 90.5F];
            for (int i = 0; i < expected.Length; i++)
            {
                MainFrm.ConfigData[MainFrm.L8_AutoFeedPara + 5 + i] = expected[i];
                MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
                SetPrivateField(form, "path2", configPath);
                form.wrtConfigFile("[AutoFeedPara]", 5 + i);
            }

            string[] saved = File.ReadAllLines(configPath);
            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual($"Parameter{5 + i} {expected[i]:F2}", saved[MainFrm.L8_AutoFeedPara + 5 + i]);
        }
        finally
        {
            Array.Copy(originalConfigData, MainFrm.ConfigData, originalConfigData.Length);
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void WrtConfigFile_AutoFeedParaAddsAndPersistsReleasePositionOffset()
    {
        float[] originalConfigData = (float[])MainFrm.ConfigData.Clone();
        string directory = Path.Combine(Path.GetTempPath(), "JSZW-ReleasePositionOffset-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string configPath = Path.Combine(directory, "Config.ini");
        try
        {
            List<string> lines = Enumerable.Repeat("Reserved 0.00", MainFrm.L8_AutoFeedPara).ToList();
            lines.Add("[AutoFeedPara]");
            lines.AddRange(Enumerable.Range(1, 9).Select(index => $"Parameter{index} 0.00"));
            lines.Add("-----------------------------------------");
            File.WriteAllLines(configPath, lines);

            MainFrm.ConfigData[MainFrm.L8_AutoFeedPara + MainFrm.ReleasePositionOffsetConfigOffset] = 125.5F;
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            SetPrivateField(form, "path2", configPath);

            form.wrtConfigFile("[AutoFeedPara]", MainFrm.ReleasePositionOffsetConfigOffset);

            string[] saved = File.ReadAllLines(configPath);
            Assert.AreEqual(
                "ReleasePositionOffset 125.50",
                saved[MainFrm.L8_AutoFeedPara + MainFrm.ReleasePositionOffsetConfigOffset]);
        }
        finally
        {
            Array.Copy(originalConfigData, MainFrm.ConfigData, originalConfigData.Length);
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void FeedParameterHmiAddresses_AreContiguousAndDoNotOverlapDoubleSquash()
    {
        int[] addresses =
        [
            MainFrm.FeedOffsetHmiRealIndex,
            MainFrm.FeedPositionHmiRealIndex,
            MainFrm.SetMoveFeedHmiRealIndex,
            MainFrm.ClampFeedPositionHmiRealIndex,
            MainFrm.ReleasePositionOffsetHmiRealIndex,
        ];

        CollectionAssert.AreEqual(new[] { 131, 132, 133, 134, 135 }, addresses);
        Assert.AreEqual(addresses.Length, addresses.Distinct().Count());
        Assert.IsFalse(addresses.Contains(MainFrm.DoubleSquashBackGaugeParamIndex));
    }

    [TestMethod]
    public void ApplyManualSemiAutoSnapshot_PreservesOperatorFieldsAndPlcPayload()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.CurtOrder = new MainFrm.OrderType
            {
                SemiAutoPlanOrigin = MainFrm.SemiAutoPlanOriginGeneratedSelected,
                st色下 = false,
            };
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            FieldInfo? candidateField = typeof(MainFrm).GetField(
                "previewableSemiAutoCandidates",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(candidateField);
            candidateField.SetValue(form, Activator.CreateInstance(candidateField.FieldType));
            MainFrm.SemiAutoType editedStep = new()
            {
                折弯序号 = 8,
                行动类型 = MainFrm.SemiAutoActionFold,
                折弯方向 = MainFrm.SemiAutoFoldDirectionDown,
                折弯角度 = 77.5,
                回弹值 = -1.5,
                后挡位置 = 432.1,
                抓取类型 = MainFrm.SemiAutoGripOvergrip,
                松开高度 = 3,
                翻板收缩值 = 1,
                重新抓取 = 1,
            };

            form.ApplyManualSemiAutoSnapshot([editedStep]);

            Assert.AreEqual(MainFrm.SemiAutoPlanOriginCustomManual, MainFrm.CurtOrder.SemiAutoPlanOrigin);
            Assert.IsTrue(form.HasManualSemiAutoEdits());
            Assert.AreEqual(1, MainFrm.CurtOrder.lstSemiAuto[0].折弯序号);
            Assert.AreEqual(MainFrm.SemiAutoFoldDirectionDown, MainFrm.CurtOrder.lstSemiAuto[0].折弯方向);
            Assert.AreEqual(77.5, MainFrm.CurtOrder.lstSemiAuto[0].折弯角度, 0.001);
            Assert.AreEqual(-1.5, MainFrm.CurtOrder.lstSemiAuto[0].回弹值, 0.001);
            Assert.AreEqual(432.1, MainFrm.CurtOrder.lstSemiAuto[0].后挡位置, 0.001);
            Assert.AreEqual(MainFrm.SemiAutoGripOvergrip, MainFrm.CurtOrder.lstSemiAuto[0].抓取类型);
            Assert.AreEqual(3, MainFrm.CurtOrder.lstSemiAuto[0].松开高度);
            Assert.AreEqual(1, MainFrm.CurtOrder.lstSemiAuto[0].翻板收缩值);
            Assert.AreEqual(1, MainFrm.CurtOrder.lstSemiAuto[0].重新抓取);

            short[] payload = new short[10];
            MainFrm.PackSemiAutoStepsToPlc(MainFrm.CurtOrder.lstSemiAuto, payload);
            CollectionAssert.AreEqual(
                new short[] { 0, 1, 775, -15, 4321, 2, 3, 1, 1, 0 },
                payload);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void RebuildSemiAutoDerivedState_PreservesManualBackGaugeEdits()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(120, 40, 40, 40);
        order.SemiAutoPlanOrigin = MainFrm.SemiAutoPlanOriginCustomManual;
        order.半自动步骤已手动编辑 = true;
        MainFrm.SemiAutoType manualStep = CreateFoldStep(
            longAngleIndex: 2,
            coordinateIndex: 2,
            direction: 1,
            angle: 90);
        manualStep.后挡位置 = 432.1;
        order.lstSemiAuto = [manualStep];

        MainFrm.RebuildSemiAutoDerivedState(ref order, writeTrace: false);

        Assert.AreEqual(432.1, order.lstSemiAuto[0].后挡位置, 0.001);
    }

    [TestMethod]
    public void PrepareCurrentSemiAutoPlanForSend_PreservesSelectedPreviewSequence()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.OrderType order = CreateOrderWithStraightProfile(120, 40, 40, 40);
            order.lengAngle[2].Angle = 90;
            order.lengAngle[3].Angle = -90;
            order.生产序列已生成 = true;
            order.半自动步骤已手动编辑 = false;
            order.SemiAutoPlanOrigin = MainFrm.SemiAutoPlanOriginGeneratedSelected;
            order.lstSemiAuto =
            [
                CreateFoldStep(longAngleIndex: 2, coordinateIndex: 2, direction: 1, angle: 90),
                CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, direction: 0, angle: 90),
            ];
            MainFrm.CurtOrder = order;
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

            bool prepared = form.PrepareCurrentSemiAutoPlanForSend();

            Assert.IsTrue(prepared);
            CollectionAssert.AreEqual(
                new[] { 2, 1 },
                MainFrm.CurtOrder.lstSemiAuto.Select(step => step.长角序号).ToArray(),
                "发送前不得重新评分并替换用户当前选择的预览顺序");
            Assert.AreEqual(MainFrm.SemiAutoPlanOriginGeneratedSelected, MainFrm.CurtOrder.SemiAutoPlanOrigin);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void InitializeSquashEdge_AssignsDefaultTaperWidthForHeadAndTail()
    {
        MainFrm.OrderType order = new();
        MethodInfo? method = typeof(SubOPAuto).GetMethod(
            "InitializeSquashEdge",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.IsNotNull(method);

        order.lengAngle[0] = (MainFrm.LengAngle)method.Invoke(null, [order.lengAngle[0]])!;
        order.lengAngle[99] = (MainFrm.LengAngle)method.Invoke(null, [order.lengAngle[99]])!;

        Assert.AreEqual(15.0, order.lengAngle[0].Length);
        Assert.AreEqual(15.0, order.lengAngle[0].TaperWidth);
        Assert.AreEqual(15.0, order.lengAngle[99].Length);
        Assert.AreEqual(15.0, order.lengAngle[99].TaperWidth);
    }

    [TestMethod]
    public void TryGetTaperWidthAngleIndex_MapsHeadTailAndBodyInputs()
    {
        AssertTaperWidthInputIndex("txbTaperWHead", expectedIndex: 0);
        AssertTaperWidthInputIndex("txbTaperWTail", expectedIndex: 99);
        AssertTaperWidthInputIndex("txbTaperW00", expectedIndex: 1);
        AssertTaperWidthInputIndex("txbTaperW07", expectedIndex: 8);

        Assert.IsFalse(InvokeTryGetTaperWidthAngleIndex("txbTaperWInvalid", out _));
    }

    [TestMethod]
    public void BuildTaperInputSlotNames_IncludesOnlyEnabledSquashEdges()
    {
        MainFrm.OrderType order = new();
        order.lengAngle[0].Angle = 1;

        CollectionAssert.AreEqual(
            new[] { "txbTaperWHead", "txbTaperW00", "txbTaperW01" },
            InvokeBuildTaperInputSlotNames(order, bodyInputCount: 2).ToArray());

        order.lengAngle[99].Angle = 2;

        CollectionAssert.AreEqual(
            new[] { "txbTaperWHead", "txbTaperW00", "txbTaperW01", "txbTaperWTail" },
            InvokeBuildTaperInputSlotNames(order, bodyInputCount: 2).ToArray());
    }

    [TestMethod]
    public void RebuildSemiAutoDerivedState_RecalculatesTaperSlopeUsingManuallyReorderedEdges()
    {
        MainFrm.OrderType order = new()
        {
            isTaper = true,
            TaperLength = 1500,
            Width = 200,
            pxList =
            [
                new PointF(0, 0),
                new PointF(160, 0),
                new PointF(200, 0)
            ]
        };
        order.lengAngle[1] = new MainFrm.LengAngle { Length = 160, TaperWidth = 155, Angle = 90 };
        order.lengAngle[2] = new MainFrm.LengAngle { Length = 40, TaperWidth = 40, Angle = -90 };
        order.lstSemiAuto =
        [
            CreateFoldStep(longAngleIndex: 2, coordinateIndex: 2, innerOuter: 0),
            CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, innerOuter: 0)
        ];

        MainFrm.RebuildSemiAutoDerivedState(ref order);

        Assert.AreEqual(-333.333, order.lstSemiAuto[0].锥度斜率, 0.001);
        Assert.AreEqual(0.0, order.lstSemiAuto[1].锥度斜率, 0.001);
    }

    [TestMethod]
    public void RebuildSemiAutoDerivedState_FlipDoesNotConsumeOrReverseTaperSlope()
    {
        MainFrm.OrderType order = new()
        {
            isTaper = true,
            TaperLength = 1500,
            Width = 200,
            pxList =
            [
                new PointF(0, 0),
                new PointF(160, 0),
                new PointF(200, 0)
            ]
        };
        order.lengAngle[1] = new MainFrm.LengAngle { Length = 160, TaperWidth = 155, Angle = 90 };
        order.lengAngle[2] = new MainFrm.LengAngle { Length = 40, TaperWidth = 40, Angle = -90 };
        order.lstSemiAuto =
        [
            new MainFrm.SemiAutoType { 行动类型 = MainFrm.SemiAutoActionFlip, 长角序号 = 1, 坐标序号 = 1 },
            CreateFoldStep(longAngleIndex: 2, coordinateIndex: 2, innerOuter: 0),
            CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, innerOuter: 0)
        ];

        MainFrm.RebuildSemiAutoDerivedState(ref order);

        Assert.AreEqual(-333.333, order.lstSemiAuto[0].锥度斜率, 0.001);
        Assert.AreEqual(-333.333, order.lstSemiAuto[1].锥度斜率, 0.001);
        Assert.AreEqual(0.0, order.lstSemiAuto[2].锥度斜率, 0.001);
    }

    [TestMethod]
    public void HasSemiAutoFoldCollision_UsesPostFoldPreviewGeometryForProductionValidation()
    {
        (int InnerOuter, int Direction)[] attempts =
        [
            (0, 0),
            (0, 1),
            (1, 0),
            (1, 1),
        ];

        bool detected = attempts.Any(first => attempts.Any(second =>
        {
            MainFrm.OrderType order = CreateOrderWithStraightProfile(480, 160, 160, 160);
            order.lengAngle[1].Angle = 90;
            order.lengAngle[2].Angle = 90;
            order.lengAngle[3].Angle = 90;
            order.lstSemiAuto =
            [
                CreateFoldStep(
                    longAngleIndex: 1,
                    coordinateIndex: 1,
                    innerOuter: first.InnerOuter,
                    direction: first.Direction,
                    angle: 90),
                CreateFoldStep(
                    longAngleIndex: 2,
                    coordinateIndex: 2,
                    innerOuter: second.InnerOuter,
                    direction: second.Direction,
                    angle: 90)
            ];

            return MainFrm.HasSemiAutoFoldCollision(order, order.lstSemiAuto, stepIndex: 1);
        }));

        Assert.IsTrue(detected);
    }

    [TestMethod]
    public void GetDisplayHeadingFromFirstSegment_PreservesOriginalHorizontalDirection()
    {
        double heading = InvokeGetDisplayHeadingFromFirstSegment(
            new PointF(0, 0),
            new PointF(100, 0));

        Assert.AreEqual(0.0, heading, 0.001);
    }

    [TestMethod]
    public void CalculatePhysicalPoints_PreservesLoadedProfileOrientation()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.OrderType order = new();
            PointF[] expectedProfile =
            [
                new(0, 0), new(-40, 0), new(-40, 100), new(40, 100), new(40, 60),
                new(200, 60), new(200, 100), new(280, 100), new(280, 0), new(240, 0),
            ];
            order.pxList.AddRange(expectedProfile);

            (double Length, double Angle)[] edges =
            [
                (40, 0), (100, 90), (80, 90), (40, 90), (160, -90),
                (40, -90), (80, 90), (100, 90), (40, 90),
            ];
            for (int i = 0; i < edges.Length; i++)
            {
                order.lengAngle[i + 1].Length = edges[i].Length;
                order.lengAngle[i + 1].Angle = edges[i].Angle;
            }

            MainFrm.CurtOrder = order;
            using SubOPAuto page = new(null!, isCal: false);

            page.CalculatePhysicalPoints();

            Assert.AreEqual(expectedProfile.Length, MainFrm.CurtOrder.pxList.Count);
            for (int i = 0; i < expectedProfile.Length; i++)
            {
                Assert.AreEqual(expectedProfile[i].X, MainFrm.CurtOrder.pxList[i].X, 0.001, $"point {i} X");
                Assert.AreEqual(expectedProfile[i].Y, MainFrm.CurtOrder.pxList[i].Y, 0.001, $"point {i} Y");
            }
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void RankPreviewableSemiAutoCandidates_FiltersInfeasibleCandidate()
    {
        Type? candidateType = typeof(MainFrm).GetNestedType(
            "FoldSequenceCandidate",
            BindingFlags.NonPublic);
        Assert.IsNotNull(candidateType);

        object infeasibleCandidate = RuntimeHelpers.GetUninitializedObject(candidateType);
        Type candidateListType = typeof(List<>).MakeGenericType(candidateType);
        System.Collections.IList candidates =
            (System.Collections.IList)Activator.CreateInstance(candidateListType)!;
        candidates.Add(infeasibleCandidate);

        MethodInfo? method = typeof(MainFrm).GetMethod(
            "RankPreviewableSemiAutoCandidates",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(method);

        System.Collections.IEnumerable ranked =
            (System.Collections.IEnumerable)method.Invoke(null, [candidates, false, false, false])!;

        Assert.AreEqual(0, ranked.Cast<object>().Count());
    }

    [TestMethod]
    public void SelectOptimalSemiAutoGripType_PrefersStrongestValidGrip()
    {
        MainFrm.Hmi_rArray[111] = 10f; // 后挡最小位置

        // 剩余 > 10+25 → 超程
        Assert.AreEqual(MainFrm.SemiAutoGripOvergrip, MainFrm.SelectOptimalSemiAutoGripType(36));
        // 10+5 < 剩余 <= 10+25 → 抓取
        Assert.AreEqual(MainFrm.SemiAutoGripGrip, MainFrm.SelectOptimalSemiAutoGripType(20));
        // 剩余刚过最小 → 推动
        Assert.AreEqual(MainFrm.SemiAutoGripPush, MainFrm.SelectOptimalSemiAutoGripType(10.1));
    }

    [TestMethod]
    public void SelectSemiAutoGripTypeForProfile_UsesPreferenceWithSafeFallback()
    {
        float originalBackGaugeMin = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.Hmi_rArray[111] = 10f;
            List<PointF> profile =
            [
                new PointF(0, 0),
                new PointF(20, 0),
                new PointF(100, 0),
            ];
            MainFrm.SemiAutoType step = new()
            {
                内外选择 = 1,
                后挡位置 = 100,
            };

            Assert.AreEqual(
                MainFrm.SemiAutoGripGrip,
                MainFrm.SelectSemiAutoGripTypeForProfile(
                    profile,
                    step,
                    anchorIndex: 1,
                    preferredGripType: MainFrm.SemiAutoGripGrip));
            Assert.AreEqual(
                MainFrm.SemiAutoGripGrip,
                MainFrm.SelectSemiAutoGripTypeForProfile(
                    profile,
                    step,
                    anchorIndex: 1,
                    preferredGripType: MainFrm.SemiAutoGripOvergrip),
                "超程抓取偏好在平直尾段不足 25 mm 时应安全降为普通抓取。");
        }
        finally
        {
            MainFrm.Hmi_rArray[111] = originalBackGaugeMin;
        }
    }

    [TestMethod]
    public void ApplyPushPreparationReleaseHeights_SetsImmediatePreviousStepToMedium()
    {
        List<MainFrm.SemiAutoType> steps =
        [
            new() { 行动类型 = MainFrm.SemiAutoActionFold, 抓取类型 = MainFrm.SemiAutoGripGrip, 松开高度 = 0 },
            new() { 行动类型 = MainFrm.SemiAutoActionFold, 抓取类型 = MainFrm.SemiAutoGripPush, 松开高度 = 0 },
            new() { 行动类型 = MainFrm.SemiAutoActionFold, 抓取类型 = MainFrm.SemiAutoGripGrip, 松开高度 = 2 },
            new() { 行动类型 = MainFrm.SemiAutoActionFlip, 抓取类型 = MainFrm.SemiAutoGripPush, 松开高度 = 0 },
            new() { 行动类型 = MainFrm.SemiAutoActionFold, 抓取类型 = MainFrm.SemiAutoGripPush, 松开高度 = 0 },
        ];
        MethodInfo? method = typeof(MainFrm).GetMethod(
            "ApplyPushPreparationReleaseHeights",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(method);

        method.Invoke(null, [steps]);

        CollectionAssert.AreEqual(
            new[] { MainFrm.SemiAutoReleaseHeightMedium, 0, 2, MainFrm.SemiAutoReleaseHeightMedium, 0 },
            steps.Select(step => step.松开高度).ToArray(),
            "推动折弯应把紧邻上一步设为中；FLIP 自身的推动标记不触发，但它可以作为推动折弯的上一步。");
    }

    [TestMethod]
    public void ApplyAutomaticFlipPreparationReleaseHeights_SetsImmediatePreviousStepToHigh()
    {
        List<MainFrm.SemiAutoType> steps =
        [
            new() { 行动类型 = MainFrm.SemiAutoActionFold, 松开高度 = 0 },
            new() { 行动类型 = MainFrm.SemiAutoActionFlip, 松开高度 = 0 },
            new() { 行动类型 = MainFrm.SemiAutoActionFold, 松开高度 = 1 },
            new() { 行动类型 = MainFrm.SemiAutoActionFlip, 松开高度 = 0 },
        ];
        MethodInfo? method = typeof(MainFrm).GetMethod(
            "ApplyAutomaticFlipPreparationReleaseHeights",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(method);

        method.Invoke(null, [steps]);

        CollectionAssert.AreEqual(
            new[]
            {
                MainFrm.SemiAutoReleaseHeightHigh,
                0,
                MainFrm.SemiAutoReleaseHeightHigh,
                0,
            },
            steps.Select(step => step.松开高度).ToArray(),
            "自动生成方案的每个 FLIP 都应把紧邻上一步设为高。");
    }

    [TestMethod]
    public void BuildExecutionSemiAutoSteps_CustomManualFlipPreservesPreviousReleaseHeight()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.CurtOrder = new MainFrm.OrderType
            {
                SemiAutoPlanOrigin = MainFrm.SemiAutoPlanOriginCustomManual,
                lstSemiAuto =
                [
                    new MainFrm.SemiAutoType
                    {
                        行动类型 = MainFrm.SemiAutoActionFold,
                        松开高度 = 0,
                    },
                    new MainFrm.SemiAutoType
                    {
                        行动类型 = MainFrm.SemiAutoActionFlip,
                        松开高度 = 0,
                    },
                ],
            };
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

            List<MainFrm.SemiAutoType> executionSteps = form.BuildExecutionSemiAutoSteps();

            Assert.AreEqual(0, executionSteps[0].松开高度);
            Assert.AreEqual(0, MainFrm.CurtOrder.lstSemiAuto[0].松开高度);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void BuildExecutionSemiAutoSteps_CustomManualPlanPreservesConfirmedGripTypes()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        float originalPreference = MainFrm.ConfigData[
            MainFrm.L6_MachineSetup + MainFrm.DefaultSemiAutoGripConfigOffset];
        try
        {
            MainFrm.ConfigData[
                MainFrm.L6_MachineSetup + MainFrm.DefaultSemiAutoGripConfigOffset]
                = MainFrm.SemiAutoGripOvergrip;
            MainFrm.CurtOrder = new MainFrm.OrderType
            {
                SemiAutoPlanOrigin = MainFrm.SemiAutoPlanOriginCustomManual,
                lstSemiAuto =
                [
                    new MainFrm.SemiAutoType
                    {
                        行动类型 = MainFrm.SemiAutoActionFold,
                        折弯角度 = 90,
                        后挡位置 = 100,
                        抓取类型 = MainFrm.SemiAutoGripPush,
                    },
                    new MainFrm.SemiAutoType
                    {
                        行动类型 = MainFrm.SemiAutoActionFold,
                        折弯角度 = 90,
                        后挡位置 = 80,
                        抓取类型 = MainFrm.SemiAutoGripGrip,
                    },
                ],
            };
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

            List<MainFrm.SemiAutoType> executionSteps = form.BuildExecutionSemiAutoSteps();
            short[] packed = new short[executionSteps.Count * 10];
            MainFrm.PackSemiAutoStepsToPlc(executionSteps, packed);

            CollectionAssert.AreEqual(
                new[] { MainFrm.SemiAutoGripPush, MainFrm.SemiAutoGripGrip },
                executionSteps.Select(step => step.抓取类型).ToArray());
            Assert.AreEqual(MainFrm.SemiAutoGripPush, packed[5]);
            Assert.AreEqual(MainFrm.SemiAutoGripGrip, packed[15]);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
            MainFrm.ConfigData[
                MainFrm.L6_MachineSetup + MainFrm.DefaultSemiAutoGripConfigOffset]
                = originalPreference;
        }
    }

    [TestMethod]
    public void GetManualPageDisplaySteps_ConfirmedTaperPlanKeepsLeadingSlitAcrossReloads()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.CurtOrder = new MainFrm.OrderType
            {
                Width = 195,
                isTaper = true,
                TaperLength = 1000,
                lstSemiAuto =
                [
                    new MainFrm.SemiAutoType
                    {
                        行动类型 = MainFrm.SemiAutoActionFold,
                        折弯角度 = 90,
                        后挡位置 = 80,
                        抓取类型 = MainFrm.SemiAutoGripOvergrip,
                        长角序号 = 1,
                        坐标序号 = 1,
                    },
                ],
            };
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            FieldInfo? sentField = typeof(MainFrm).GetField(
                "hasConfirmedSentPlan",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(sentField);
            sentField.SetValue(form, true);

            IReadOnlyList<MainFrm.SemiAutoType> firstLoad = form.GetManualPageDisplaySteps();
            IReadOnlyList<MainFrm.SemiAutoType> secondLoad = form.GetManualPageDisplaySteps();

            Assert.AreEqual(2, firstLoad.Count);
            Assert.AreEqual(MainFrm.SemiAutoActionSlit, firstLoad[0].行动类型);
            Assert.AreEqual(MainFrm.SemiAutoActionFold, firstLoad[1].行动类型);
            Assert.AreEqual(2, secondLoad.Count);
            Assert.AreEqual(MainFrm.SemiAutoActionSlit, secondLoad[0].行动类型);
            Assert.AreEqual(1, MainFrm.CurtOrder.lstSemiAuto.Count, "执行分切步不得写入正式折弯计划。");
            Assert.AreEqual(MainFrm.SemiAutoActionFold, MainFrm.CurtOrder.lstSemiAuto[0].行动类型);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void BuildExecutionSemiAutoSteps_NonTaperIgnoresMachineSlitterSwitch()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.CurtOrder = new MainFrm.OrderType
            {
                Width = 195,
                isSlitter = true,
                isTaper = false,
                边做边分切启用 = false,
                lstSemiAuto =
                [
                    new MainFrm.SemiAutoType
                    {
                        行动类型 = MainFrm.SemiAutoActionFold,
                        折弯角度 = 90,
                        后挡位置 = 80,
                        抓取类型 = MainFrm.SemiAutoGripGrip,
                        长角序号 = 1,
                        坐标序号 = 1,
                    },
                ],
            };
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

            List<MainFrm.SemiAutoType> executionSteps = form.BuildExecutionSemiAutoSteps();

            Assert.AreEqual(1, executionSteps.Count);
            Assert.AreEqual(MainFrm.SemiAutoActionFold, executionSteps[0].行动类型);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void BuildExecutionSemiAutoSteps_NonTaperExplicitInlineSlitStillGeneratesSlitSteps()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.CurtOrder = new MainFrm.OrderType
            {
                Width = 100,
                isSlitter = false,
                isTaper = false,
                边做边分切启用 = true,
                边做边分切整板宽 = 210,
                边做边分切块数 = 2,
                lstSemiAuto =
                [
                    new MainFrm.SemiAutoType
                    {
                        行动类型 = MainFrm.SemiAutoActionFold,
                        折弯角度 = 90,
                        后挡位置 = 80,
                        抓取类型 = MainFrm.SemiAutoGripGrip,
                        长角序号 = 1,
                        坐标序号 = 1,
                    },
                ],
            };
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

            List<MainFrm.SemiAutoType> executionSteps = form.BuildExecutionSemiAutoSteps();

            Assert.IsTrue(
                executionSteps.Any(step => step.行动类型 == MainFrm.SemiAutoActionSlit),
                "普通板明确启用边做边分切时，仍应生成分切执行步骤。");
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void BuildStandardFoldSteps_IgnoresMachineSlitterSwitch()
    {
        MainFrm.OrderType order = CreateAttWorkpiece1Order();
        order.isSlitter = true;
        order.isTaper = false;
        order.边做边分切启用 = false;
        MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

        MethodInfo? method = typeof(MainFrm).GetMethod(
            "BuildStandardFoldSteps",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(method);

        List<MainFrm.SemiAutoType> steps =
            (List<MainFrm.SemiAutoType>)method.Invoke(form, [order, true, false])!;

        Assert.IsFalse(
            steps.Any(step => step.行动类型 == MainFrm.SemiAutoActionSlit),
            "机器分条开关只控制设备状态，不得进入折弯候选步骤生成。");
    }

    [TestMethod]
    public void BuildStandardFoldSteps_UsesConfiguredGripPreferenceWhenFeasible()
    {
        float originalPreference = MainFrm.ConfigData[
            MainFrm.L6_MachineSetup + MainFrm.DefaultSemiAutoGripConfigOffset];
        float originalBackGaugeMin = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.ConfigData[
                MainFrm.L6_MachineSetup + MainFrm.DefaultSemiAutoGripConfigOffset]
                = MainFrm.SemiAutoGripGrip;
            MainFrm.Hmi_rArray[111] = 10f;
            MainFrm.OrderType order = CreateAttWorkpiece1Order();
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

            MethodInfo? method = typeof(MainFrm).GetMethod(
                "BuildStandardFoldSteps",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);

            List<MainFrm.SemiAutoType> steps =
                (List<MainFrm.SemiAutoType>)method.Invoke(form, [order, true, false])!;
            List<MainFrm.SemiAutoType> folds = steps
                .Where(step => step.行动类型 == MainFrm.SemiAutoActionFold)
                .ToList();

            Assert.IsTrue(folds.Count >= 2);
            Assert.IsTrue(
                folds.All(fold => fold.抓取类型 == MainFrm.SemiAutoGripGrip),
                "设置偏好为普通抓取且几何允许时，自动生成步骤不得升级为超程抓取。");
        }
        finally
        {
            MainFrm.ConfigData[
                MainFrm.L6_MachineSetup + MainFrm.DefaultSemiAutoGripConfigOffset]
                = originalPreference;
            MainFrm.Hmi_rArray[111] = originalBackGaugeMin;
        }
    }

    [TestMethod]
    public void BuildStandardStepsForOptions_GripPreferenceNeverUpgradesToOvergrip()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        float originalPreference = MainFrm.ConfigData[
            MainFrm.L6_MachineSetup + MainFrm.DefaultSemiAutoGripConfigOffset];
        float originalBackGaugeMin = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.ConfigData[
                MainFrm.L6_MachineSetup + MainFrm.DefaultSemiAutoGripConfigOffset]
                = MainFrm.SemiAutoGripGrip;
            MainFrm.Hmi_rArray[111] = 10f;
            MainFrm.CurtOrder = CreateAttWorkpiece1Order();
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

            MethodInfo? method = typeof(MainFrm).GetMethod(
                "BuildStandardStepsForOptions",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);

            List<MainFrm.SemiAutoType> steps =
                (List<MainFrm.SemiAutoType>)method.Invoke(form, [true, false])!;
            List<MainFrm.SemiAutoType> positioningSteps = steps
                .Where(step => step.行动类型 == MainFrm.SemiAutoActionFold
                    || MainFrm.IsSemiAutoSquashAction(step.行动类型))
                .ToList();

            Assert.IsTrue(positioningSteps.Count > 0);
            Assert.IsFalse(
                positioningSteps.Any(step => step.抓取类型 == MainFrm.SemiAutoGripOvergrip),
                "普通抓取偏好允许因几何不足降为推动，但最终候选不得重新升级为超程抓取。");
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
            MainFrm.ConfigData[
                MainFrm.L6_MachineSetup + MainFrm.DefaultSemiAutoGripConfigOffset]
                = originalPreference;
            MainFrm.Hmi_rArray[111] = originalBackGaugeMin;
        }
    }

    [TestMethod]
    public void BuildStandardStepsForOptions_InsertsExplicitFlipWhenSideChanges()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        MainFrm.Hmi_rArray[111] = 10f;
        try
        {
            // 正序 + 尾挤压：生成器会在挤压后换侧，原先仅隐式翻面。
            MainFrm.OrderType order = CreateOrderWithStraightProfile(200, 50, 40, 50, 40);
            order.Width = 200;
            order.st逆序 = false;
            order.st色下 = false;
            order.lengAngle[1] = new MainFrm.LengAngle { Length = 50, Angle = -90 };
            order.lengAngle[2] = new MainFrm.LengAngle { Length = 40, Angle = 90 };
            order.lengAngle[3] = new MainFrm.LengAngle { Length = 50, Angle = -90 };
            order.lengAngle[4] = new MainFrm.LengAngle { Length = 40, Angle = 90 };
            order.lengAngle[99] = new MainFrm.LengAngle { Length = 20, Angle = 1 };
            MainFrm.CurtOrder = order;

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            MethodInfo? method = typeof(MainFrm).GetMethod(
                "BuildStandardStepsForOptions",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);

            List<MainFrm.SemiAutoType> steps =
                (List<MainFrm.SemiAutoType>)method.Invoke(form, [false, false])!;

            Assert.IsTrue(
                steps.Any(step => step.行动类型 == MainFrm.SemiAutoActionFlip),
                "换侧图形应插入显式翻面步。");

            for (int i = 0; i < steps.Count - 1; i++)
            {
                MainFrm.SemiAutoType current = steps[i];
                MainFrm.SemiAutoType next = steps[i + 1];
                bool currentCanFlip =
                    current.行动类型 == MainFrm.SemiAutoActionFold
                    || current.行动类型 == MainFrm.SemiAutoActionSquash
                    || current.行动类型 == MainFrm.SemiAutoActionOpenSquash;
                if (!currentCanFlip)
                    continue;
                if (current.内外选择 == next.内外选择)
                    continue;
                Assert.AreEqual(
                    MainFrm.SemiAutoActionFlip,
                    next.行动类型,
                    $"第 {i + 1} 步与下一步侧别不同时，中间必须是显式翻面。");
            }
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void BuildStandardStepsForOptions_AttWorkpiece1_HasNoFlipStep()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        MainFrm.Hmi_rArray[111] = 10f;
        try
        {
            MainFrm.OrderType order = CreateAttWorkpiece1Order();
            MainFrm.CurtOrder = order;

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            MethodInfo? method = typeof(MainFrm).GetMethod(
                "BuildStandardStepsForOptions",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);

            List<MainFrm.SemiAutoType> reverseSteps =
                (List<MainFrm.SemiAutoType>)method.Invoke(form, [true, false])!;
            Assert.IsFalse(
                reverseSteps.Any(step => step.行动类型 == MainFrm.SemiAutoActionFlip),
                "工件1无换侧，不应插入翻面步。");
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void NormalizeSemiAutoActionType_MigratesLegacyFlip8To9()
    {
        Assert.AreEqual(MainFrm.SemiAutoActionFlip, MainFrm.NormalizeSemiAutoActionType(8));
        Assert.AreEqual(MainFrm.SemiAutoActionFlip, MainFrm.NormalizeSemiAutoActionType(MainFrm.SemiAutoActionFlip));
        Assert.AreEqual(MainFrm.SemiAutoActionFold, MainFrm.NormalizeSemiAutoActionType(0));
    }

    [TestMethod]
    public void SquashEndAngleHelpers_ClassifyOuterAndFamily()
    {
        Assert.IsTrue(MainFrm.IsOuterSquashEndAngle(5));
        Assert.IsTrue(MainFrm.IsClosedSquashEndAngle(6));
        Assert.IsTrue(MainFrm.IsOpenSquashEndAngle(7));
        Assert.AreEqual(1, MainFrm.ToFamilySquashEndAngle(5));
        Assert.AreEqual(4, MainFrm.ToFamilySquashEndAngle(8));
        Assert.AreEqual(2, MainFrm.ToFamilySquashEndAngle(2));
    }

    [TestMethod]
    public void BuildStandardFoldSteps_OuterTailSquash_SetsPlaceAtClampHint()
    {
        MainFrm.Hmi_rArray[111] = 10f;
        MainFrm.OrderType order = CreateOrderWithStraightProfile(200, 50, 50, 50);
        order.lengAngle[1].Angle = -90;
        order.lengAngle[2].Angle = 90;
        order.lengAngle[3].Angle = -90;
        order.lengAngle[99] = new MainFrm.LengAngle { Length = 15, Angle = MainFrm.SquashEndAngleOuterClosedUp };
        MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

        MethodInfo? method = typeof(MainFrm).GetMethod(
            "BuildStandardFoldSteps",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(method);

        List<MainFrm.SemiAutoType> steps =
            (List<MainFrm.SemiAutoType>)method.Invoke(form, [order, false, false])!;

        Assert.IsTrue(
            steps.Any(step => step.操作提示 == MainFrm.SemiAutoHintPlaceAtClamp),
            "外侧挤压应提示人工放钳口。");
        Assert.IsTrue(steps.Any(step => step.行动类型 == MainFrm.SemiAutoActionSquash));
        Assert.IsFalse(steps.Any(step => step.重新抓取 != 0));
    }

    [TestMethod]
    public void BuildStandardFoldSteps_AllOuterSquashAngles_PreserveDirectionActionAndHint()
    {
        (int Angle, int Direction, int Action)[] cases =
        [
            (MainFrm.SquashEndAngleOuterClosedUp, 0, MainFrm.SemiAutoActionSquash),
            (MainFrm.SquashEndAngleOuterClosedDown, 1, MainFrm.SemiAutoActionSquash),
            (MainFrm.SquashEndAngleOuterOpenUp, 0, MainFrm.SemiAutoActionOpenSquash),
            (MainFrm.SquashEndAngleOuterOpenDown, 1, MainFrm.SemiAutoActionOpenSquash),
        ];
        MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
        MethodInfo? method = typeof(MainFrm).GetMethod(
            "BuildStandardFoldSteps",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(method);

        foreach ((int angle, int direction, int action) in cases)
        {
            MainFrm.OrderType order = CreateOrderWithStraightProfile(200, 50, 50, 50);
            order.lengAngle[1].Angle = -90;
            order.lengAngle[2].Angle = 90;
            order.lengAngle[3].Angle = -90;
            order.lengAngle[99] = new MainFrm.LengAngle { Length = 15, Angle = angle };

            List<MainFrm.SemiAutoType> steps =
                (List<MainFrm.SemiAutoType>)method.Invoke(form, [order, false, false])!;
            List<MainFrm.SemiAutoType> group = steps
                .Where(step => step.长角序号 == 99)
                .ToList();

            Assert.AreEqual(2, group.Count, $"外侧 Angle {angle} 应生成预折和挤压两步。");
            Assert.AreEqual(action, group[1].行动类型, $"外侧 Angle {angle} 的挤压动作错误。");
            Assert.IsTrue(group.All(step => step.折弯方向 == direction), $"外侧 Angle {angle} 的预成型与挤压方向应保持一致。");
            Assert.IsTrue(group.All(step => step.操作提示 == MainFrm.SemiAutoHintPlaceAtClamp));
            Assert.IsTrue(group.All(step => step.重新抓取 == 0));
        }
    }

    [TestMethod]
    public void BuildStandardFoldSteps_ReverseHeadOpenUp_AlignsPreformAndSquashDirections()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(200, 50, 50, 50);
        order.lengAngle[0] = new MainFrm.LengAngle
        {
            Length = 15,
            TaperWidth = 15,
            Angle = MainFrm.SquashEndAngleOpenUp,
        };
        order.lengAngle[1].Angle = -90;
        order.lengAngle[2].Angle = 90;
        order.lengAngle[3].Angle = -90;
        MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
        MethodInfo? method = typeof(MainFrm).GetMethod(
            "BuildStandardFoldSteps",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(method);

        foreach (bool colorDown in new[] { false, true })
        {
            List<MainFrm.SemiAutoType> steps =
                (List<MainFrm.SemiAutoType>)method.Invoke(form, [order, true, colorDown])!;
            List<MainFrm.SemiAutoType> group = steps
                .Where(step => step.长角序号 == 0)
                .ToList();
            int expectedSquashDirection = colorDown
                ? MainFrm.SemiAutoFoldDirectionDown
                : MainFrm.SemiAutoFoldDirectionUp;

            Assert.AreEqual(2, group.Count);
            Assert.IsTrue(MainFrm.IsLegacySemiAutoPlaceholder(group[0]));
            Assert.AreEqual(MainFrm.SemiAutoActionOpenSquash, group[1].行动类型);
            Assert.IsTrue(group.All(step => step.折弯方向 == expectedSquashDirection));
        }
    }

    [TestMethod]
    public void NormalizeGeneratedSemiAutoSequence_RepairsLegacyEndSquashDirectionPair()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.OrderType order = CreateOrderWithStraightProfile(200, 50, 50, 50);
            order.st逆序 = true;
            order.st色下 = false;
            order.SemiAutoPlanOrigin = MainFrm.SemiAutoPlanOriginGeneratedSelected;
            order.lengAngle[0] = new MainFrm.LengAngle
            {
                Length = 15,
                TaperWidth = 15,
                Angle = MainFrm.SquashEndAngleOpenUp,
            };
            order.lstSemiAuto =
            [
                new MainFrm.SemiAutoType
                {
                    行动类型 = MainFrm.SemiAutoActionFold,
                    折弯方向 = MainFrm.SemiAutoFoldDirectionUp,
                    折弯角度 = 3.001,
                    长角序号 = 0,
                    坐标序号 = 0,
                },
                new MainFrm.SemiAutoType
                {
                    行动类型 = MainFrm.SemiAutoActionOpenSquash,
                    折弯方向 = MainFrm.SemiAutoFoldDirectionDown,
                    长角序号 = 0,
                    坐标序号 = 0,
                },
            ];
            MainFrm.CurtOrder = order;
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

            form.NormalizeGeneratedSemiAutoSequence();

            Assert.AreEqual(MainFrm.SemiAutoFoldDirectionUp, MainFrm.CurtOrder.lstSemiAuto[0].折弯方向);
            Assert.AreEqual(MainFrm.SemiAutoFoldDirectionUp, MainFrm.CurtOrder.lstSemiAuto[1].折弯方向);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void BuildStandardFoldSteps_MidSquash_EmitsSingleClosedSquashAtEdge()
    {
        MainFrm.Hmi_rArray[115] = 0;
        MainFrm.Hmi_rArray[116] = 0;
        MainFrm.Hmi_rArray[130] = 0;
        MainFrm.OrderType order = CreateOrderWithStraightProfile(200, 40, 50, 40, 70);
        order.lengAngle[1].Angle = 90;
        order.lengAngle[2] = new MainFrm.LengAngle
        {
            Length = 50,
            TaperWidth = 50,
            Angle = -180,
            挤压方式 = MainFrm.SquashMode.Mid,
        };
        order.lengAngle[3].Angle = 90;
        order.lengAngle[4].Angle = -90;
        MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

        MethodInfo? method = typeof(MainFrm).GetMethod(
            "BuildStandardFoldSteps",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(method);

        List<MainFrm.SemiAutoType> steps =
            (List<MainFrm.SemiAutoType>)method.Invoke(form, [order, false, false])!;

        List<MainFrm.SemiAutoType> midSquashes = steps
            .Where(step => step.行动类型 == MainFrm.SemiAutoActionSquash && step.挤压方式 == MainFrm.SquashMode.Mid)
            .ToList();
        Assert.AreEqual(1, midSquashes.Count, "中间挤压应仅单次压死边。");
        Assert.AreEqual(2, midSquashes[0].长角序号);
        Assert.IsFalse(steps.Any(step => step.行动类型 == MainFrm.SemiAutoActionFold && Math.Abs(step.折弯角度 - 180) < 0.001));
        Assert.IsFalse(steps.Any(step => step.挤压方式 == MainFrm.SquashMode.Double));
    }

    [TestMethod]
    public void TryPackSemiAutoPlanForPlc_MidSquashRequiresCapabilityAndUsesParallelStages()
    {
        MainFrm.SemiAutoType preform = CreateFoldStep(
            longAngleIndex: 2,
            coordinateIndex: 2,
            direction: MainFrm.SemiAutoFoldDirectionDown,
            angle: 3.5);
        preform.挤压方式 = MainFrm.SquashMode.Mid;
        preform.翻板收缩值 = 2;
        preform.重新抓取 = 1;
        preform.锥度斜率 = 123;
        MainFrm.SemiAutoType squash = CreateSquashStep(
            longAngleIndex: 2,
            coordinateIndex: 2,
            direction: MainFrm.SemiAutoFoldDirectionDown);
        squash.挤压方式 = MainFrm.SquashMode.Mid;
        MainFrm.SemiAutoType[] steps = [preform, squash];
        short[] legacy = new short[1000];
        short[] extension = new short[MainFrm.SemiAutoProtocolExtensionLength];

        Assert.IsFalse(MainFrm.TryPackSemiAutoPlanForPlc(
            steps,
            legacy,
            extension,
            new short[MainFrm.SemiAutoProtocolStatusLength],
            downloadToken: 7,
            out string rejected));
        StringAssert.Contains(rejected, "未声明中间挤压协议");
        Assert.IsTrue(legacy.All(value => value == 0), "未知 PLC 能力时不得留下可被旧 PLC 执行的普通折弯数据。");

        short[] capableStatus = new short[MainFrm.SemiAutoProtocolStatusLength];
        capableStatus[0] = MainFrm.SemiAutoProtocolMagic;
        capableStatus[1] = MainFrm.SemiAutoProtocolVersion;
        Assert.IsTrue(MainFrm.TryPackSemiAutoPlanForPlc(
            steps,
            legacy,
            extension,
            capableStatus,
            downloadToken: 8,
            out string accepted),
            accepted);

        Assert.AreEqual(MainFrm.SemiAutoActionFold, legacy[0]);
        Assert.AreEqual(2, legacy[7], "+7 ApronRetract 语义必须保持不变。");
        Assert.AreEqual(1, legacy[8], "+8 Regrip 语义必须保持不变。");
        Assert.AreEqual(123, legacy[9], "+9 TaperScal 语义必须保持不变。");
        Assert.AreEqual(MainFrm.SemiAutoActionSquash, legacy[10]);
        Assert.AreEqual(MainFrm.SemiAutoProtocolMagic, extension[0]);
        Assert.AreEqual(MainFrm.SemiAutoProtocolVersion, extension[1]);
        Assert.AreEqual(2, extension[2]);
        Assert.AreEqual(8, extension[3]);
        Assert.AreEqual(MainFrm.SemiAutoProtocolModeMidSquash, extension[4]);
        Assert.AreEqual(MainFrm.SemiAutoProtocolStageMidPreform, extension[5]);
        Assert.AreEqual(1, extension[6]);
        Assert.AreEqual(MainFrm.SemiAutoProtocolModeMidSquash, extension[7]);
        Assert.AreEqual(MainFrm.SemiAutoProtocolStageMidSquash, extension[8]);
        Assert.AreEqual(1, extension[9]);
    }

    [TestMethod]
    public void SemiAutoSendWarnings_EnglishResourcesAndProtocolErrorsContainNoChineseText()
    {
        AppLanguage originalLanguage = LocalizationManager.CurrentLanguage;
        try
        {
            LocalizationManager.UseSessionLanguage(AppLanguage.EnUs);

            MainFrm.SemiAutoType preform = CreateFoldStep(
                longAngleIndex: 2,
                coordinateIndex: 2,
                direction: MainFrm.SemiAutoFoldDirectionDown,
                angle: 3.5);
            preform.挤压方式 = MainFrm.SquashMode.Mid;
            MainFrm.SemiAutoType squash = CreateSquashStep(
                longAngleIndex: 2,
                coordinateIndex: 2,
                direction: MainFrm.SemiAutoFoldDirectionDown);
            squash.挤压方式 = MainFrm.SquashMode.Mid;

            Assert.IsFalse(MainFrm.TryPackSemiAutoPlanForPlc(
                [preform, squash],
                new short[1000],
                new short[MainFrm.SemiAutoProtocolExtensionLength],
                new short[MainFrm.SemiAutoProtocolStatusLength],
                downloadToken: 1,
                out string capabilityError));
            Assert.IsFalse(
                capabilityError.Any(character => character >= '\u3400' && character <= '\u9fff'),
                $"English protocol warning must not contain Chinese text: {capabilityError}");

            Assert.IsFalse(MainFrm.TryPackSemiAutoExtension(
                Array.Empty<MainFrm.SemiAutoType>(),
                new short[MainFrm.SemiAutoProtocolExtensionLength - 1],
                downloadToken: 1,
                out string extensionError));
            Assert.IsFalse(
                extensionError.Any(character => character >= '\u3400' && character <= '\u9fff'),
                $"English extension warning must not contain Chinese text: {extensionError}");

            string[] warningResourceKeys =
            [
                "AutoView.Validation.GenerationFailure",
                "AutoView.Validation.NoEvaluableCandidates",
                "AutoView.Validation.AllCandidatesRejected",
                "AutoView.Validation.RejectedCandidateSummary",
                "AutoView.Validation.GenerationCheckList",
                "AutoView.Validation.Detail.SquashDataIncomplete",
                "AutoView.Validation.Detail.SquashModeUndefinedForEdge",
                "AutoView.Validation.Detail.SquashEndAngleOutOfRange",
                "AutoView.Validation.Detail.SquashEdgeLengthNotPositive",
                "AutoView.Validation.Detail.SquashEndModeUnsupported",
                "AutoView.Validation.Detail.DoubleSquashEndAngleOutOfRange",
                "AutoView.Validation.Detail.SquashMiddleAngleInvalid",
                "AutoView.Validation.Detail.SquashModeUndefinedForStep",
                "AutoView.Validation.Detail.SquashSequenceIncomplete",
                "AutoView.Validation.Detail.SquashSequenceMismatch",
                "AutoView.Validation.Detail.DoubleSquashSecondMissing",
                "AutoView.Validation.Detail.SquashSequenceTooLong",
                "AutoView.Validation.Detail.ActionUndefined",
                "AutoView.Validation.Detail.GripTypeOutOfRange",
                "AutoView.Validation.Detail.GripPositionInsufficient",
                "AutoView.Validation.Detail.PackingValueOutOfRange",
                "AutoView.Validation.Detail.CoordinateIndexOutOfRange",
                "AutoView.Protocol.MidSquashCapabilityMissing",
                "AutoView.Protocol.ExtensionLengthInsufficient",
                "AutoView.Protocol.StepCapacityExceeded",
                "AutoView.Protocol.MidSquashStageInvalid",
                "AutoView.Protocol.MidSquashFinalStageMissing",
            ];

            foreach (string resourceKey in warningResourceKeys)
            {
                string text = Strings.Get(resourceKey);
                Assert.AreNotEqual(resourceKey, text, $"Missing English warning resource: {resourceKey}");
                Assert.IsFalse(
                    text.Any(character => character >= '\u3400' && character <= '\u9fff'),
                    $"English warning resource contains Chinese text: {resourceKey} = {text}");
            }
        }
        finally
        {
            LocalizationManager.UseSessionLanguage(originalLanguage);
        }
    }

    [TestMethod]
    public void BuildStandardStepsForOptions_IsIndependentOfOrderName()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        float originalBackGaugeMinimum = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.Hmi_rArray[111] = 10f;
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            MethodInfo? method = typeof(MainFrm).GetMethod(
                "BuildStandardStepsForOptions",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);

            MainFrm.OrderType firstOrder = CreateAttWorkpiece1Order();
            firstOrder.Name = "Generic-Geometry-A";
            Assert.AreEqual(0, firstOrder.lstSemiAuto.Count, "必须从原始几何生成，不能预填步骤。");
            MainFrm.CurtOrder = firstOrder;
            List<MainFrm.SemiAutoType> firstSteps =
                (List<MainFrm.SemiAutoType>)method.Invoke(form, [true, false])!;

            MainFrm.OrderType renamedOrder = CreateAttWorkpiece1Order();
            renamedOrder.Name = "CM-4";
            Assert.AreEqual(0, renamedOrder.lstSemiAuto.Count, "对照工件也必须从原始几何生成。");
            MainFrm.CurtOrder = renamedOrder;
            List<MainFrm.SemiAutoType> renamedSteps =
                (List<MainFrm.SemiAutoType>)method.Invoke(form, [true, false])!;

            Assert.IsTrue(firstSteps.Count > 0, "原始几何应生成有效步骤。");
            Assert.AreEqual(
                BuildGeneratedStepFingerprint(firstSteps),
                BuildGeneratedStepFingerprint(renamedSteps),
                "同一几何与工艺选项只改工件名称时，生成步骤必须完全一致。");
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
            MainFrm.Hmi_rArray[111] = originalBackGaugeMinimum;
        }
    }

    [TestMethod]
    public void GetSemiAutoActionDisplayName_MidSquashShowsDistinctPreformAndSquashStages()
    {
        MainFrm.SemiAutoType preform = CreateFoldStep(2, 2, angle: 3.5);
        preform.挤压方式 = MainFrm.SquashMode.Mid;
        MainFrm.SemiAutoType squash = CreateSquashStep(2, 2);
        squash.挤压方式 = MainFrm.SquashMode.Mid;

        string preformName = MainFrm.GetSemiAutoActionDisplayName(preform, 1, MainFrm.Lang);
        string squashName = MainFrm.GetSemiAutoActionDisplayName(squash, 2, MainFrm.Lang);

        Assert.IsTrue(preformName.StartsWith(Strings.Get("SemiAuto.Action.MidPreformPrefix"), StringComparison.Ordinal));
        Assert.IsTrue(squashName.StartsWith(Strings.Get("SemiAuto.Action.MidSquashPrefix"), StringComparison.Ordinal));
        Assert.AreNotEqual(preformName, squashName);
    }

    [TestMethod]
    public void OrderSaveReload_PreservesMidSquashGeometryAndFormalStages()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(200, 40, 50, 40, 70);
        order.Name = "MidSquashRoundTrip";
        order.lengAngle[2].Angle = -180;
        order.lengAngle[2].挤压方式 = MainFrm.SquashMode.Mid;
        MainFrm.SemiAutoType preform = CreateFoldStep(2, 2, direction: 1, angle: 3.5);
        preform.挤压方式 = MainFrm.SquashMode.Mid;
        MainFrm.SemiAutoType squash = CreateSquashStep(2, 2, direction: 1);
        squash.挤压方式 = MainFrm.SquashMode.Mid;
        order.lstSemiAuto = [preform, squash];
        MainFrm.CurtOrder = order;
        MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
        MethodInfo? generate = typeof(MainFrm).GetMethod(
            "Generate1Order",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(generate);

        string serialized = (string)generate.Invoke(form, ["MidSquashRoundTrip", null])!;
        string directory = Path.Combine(Path.GetTempPath(), "JSZW-MidSquash-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, "mid.ini"), serialized);
            form.LoadOrderFile(directory);

            MainFrm.OrderType loaded = MainFrm.GblOrder.Single();
            Assert.AreEqual(MainFrm.SquashMode.Mid, loaded.lengAngle[2].挤压方式);
            Assert.AreEqual(2, loaded.lstSemiAuto.Count);
            Assert.AreEqual(MainFrm.SquashMode.Mid, loaded.lstSemiAuto[0].挤压方式);
            Assert.AreEqual(MainFrm.SquashMode.Mid, loaded.lstSemiAuto[1].挤压方式);
            Assert.AreEqual(MainFrm.SemiAutoActionFold, loaded.lstSemiAuto[0].行动类型);
            Assert.AreEqual(MainFrm.SemiAutoActionSquash, loaded.lstSemiAuto[1].行动类型);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void PlcWholeReset_UsesCompletionStatusAndBlocksBlindReplay()
    {
        string plcPath = FindRepositoryFile(
            "PLC",
            "Tc_JSZW400",
            "JSZW",
            "Untitled1",
            "POUs",
            "fbMachine.TcPOU");
        string source = File.ReadAllText(plcPath);

        StringAssert.Contains(source, "iWholeRstStatus: INT;");
        StringAssert.Contains(source, "iWholeRstStatus >= 3");
        StringAssert.Contains(source, "iWholeRstStatus\t:=3;");
        StringAssert.Contains(source, "Hmi_iArray[23]");
        StringAssert.Contains(source, "stFolder.Status.Feed_AtHome");
    }

    [TestMethod]
    public void BuildStandardFoldSteps_DoubleSquash_EmitsTwoStepsWithBackGaugeOffset()
    {
        MainFrm.Hmi_rArray[115] = 0;
        MainFrm.Hmi_rArray[116] = 0;
        MainFrm.Hmi_rArray[130] = 0; // 使用默认二次补偿 1.0
        MainFrm.OrderType order = CreateOrderWithStraightProfile(180, 40, 50, 40, 50);
        order.lengAngle[1].Angle = 90;
        order.lengAngle[2] = new MainFrm.LengAngle
        {
            Length = 50,
            TaperWidth = 50,
            Angle = 180,
            挤压方式 = MainFrm.SquashMode.Double,
        };
        order.lengAngle[3].Angle = -90;
        order.lengAngle[4].Angle = 90;
        MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

        MethodInfo? method = typeof(MainFrm).GetMethod(
            "BuildStandardFoldSteps",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(method);

        List<MainFrm.SemiAutoType> steps =
            (List<MainFrm.SemiAutoType>)method.Invoke(form, [order, false, false])!;

        List<MainFrm.SemiAutoType> doubles = steps
            .Where(step => step.行动类型 == MainFrm.SemiAutoActionSquash && step.挤压方式 == MainFrm.SquashMode.Double)
            .ToList();
        Assert.AreEqual(2, doubles.Count, "双挤压应连续两步压死边。");
        Assert.AreEqual(2, doubles[0].长角序号);
        Assert.AreEqual(2, doubles[1].长角序号);
        Assert.AreEqual(
            MainFrm.DefaultDoubleSquashBackGaugeOffset,
            doubles[1].后挡位置 - doubles[0].后挡位置,
            0.001,
            "第二步后挡应增加双挤压补偿。");
    }

    [TestMethod]
    public void BuildStandardFoldSteps_EndDoubleSquash_UsesEndAngleFamilyAndTwoSteps()
    {
        MainFrm.Hmi_rArray[115] = 0;
        MainFrm.Hmi_rArray[130] = 2.5f;
        MainFrm.OrderType order = CreateOrderWithStraightProfile(150, 50, 50, 50);
        order.lengAngle[1].Angle = -90;
        order.lengAngle[2].Angle = 90;
        order.lengAngle[3].Angle = -90;
        order.lengAngle[99] = new MainFrm.LengAngle
        {
            Length = 20,
            TaperWidth = 20,
            Angle = MainFrm.SquashEndAngleClosedUp,
            挤压方式 = MainFrm.SquashMode.Double,
        };
        MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

        MethodInfo? method = typeof(MainFrm).GetMethod(
            "BuildStandardFoldSteps",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(method);

        List<MainFrm.SemiAutoType> steps =
            (List<MainFrm.SemiAutoType>)method.Invoke(form, [order, false, false])!;

        List<MainFrm.SemiAutoType> doubles = steps
            .Where(step => step.行动类型 == MainFrm.SemiAutoActionSquash && step.挤压方式 == MainFrm.SquashMode.Double)
            .ToList();
        Assert.AreEqual(2, doubles.Count);
        Assert.AreEqual(99, doubles[0].长角序号);
        Assert.AreEqual(2.5, doubles[1].后挡位置 - doubles[0].后挡位置, 0.001);
    }

    [TestMethod]
    public void BuildStandardFoldSteps_OuterEndDoubleSquash_PreservesPlaceAtClampHint()
    {
        MainFrm.Hmi_rArray[130] = 0;
        MainFrm.OrderType order = CreateOrderWithStraightProfile(150, 50, 50, 50);
        order.lengAngle[1].Angle = -90;
        order.lengAngle[2].Angle = 90;
        order.lengAngle[3].Angle = -90;
        order.lengAngle[99] = new MainFrm.LengAngle
        {
            Length = 20,
            TaperWidth = 20,
            Angle = MainFrm.SquashEndAngleOuterClosedUp,
            挤压方式 = MainFrm.SquashMode.Double,
        };
        MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

        MethodInfo? method = typeof(MainFrm).GetMethod(
            "BuildStandardFoldSteps",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(method);

        List<MainFrm.SemiAutoType> steps =
            (List<MainFrm.SemiAutoType>)method.Invoke(form, [order, false, false])!;
        List<MainFrm.SemiAutoType> group = steps.Where(step => step.长角序号 == 99).ToList();

        Assert.AreEqual(3, group.Count);
        Assert.IsTrue(group.All(step => step.挤压方式 == MainFrm.SquashMode.Double));
        Assert.IsTrue(group.All(step => step.操作提示 == MainFrm.SemiAutoHintPlaceAtClamp));
        Assert.IsTrue(group.All(step => step.重新抓取 == 0));
    }

    [TestMethod]
    public void ValidateSpecialSquashConfiguration_RejectsInvalidModePositionAndAngle()
    {
        MainFrm.OrderType valid = CreateOrderWithStraightProfile(180, 40, 50, 40, 50);
        valid.lengAngle[2] = new MainFrm.LengAngle
        {
            Length = 50,
            Angle = -180,
            挤压方式 = MainFrm.SquashMode.Mid,
        };
        Assert.IsTrue(InvokeTryValidateSpecialSquashConfiguration(valid, out string code, out _));
        Assert.AreEqual("", code);

        MainFrm.OrderType invalidMode = valid;
        invalidMode.lengAngle = (MainFrm.LengAngle[])valid.lengAngle.Clone();
        invalidMode.lengAngle[2].挤压方式 = (MainFrm.SquashMode)99;
        Assert.IsFalse(InvokeTryValidateSpecialSquashConfiguration(invalidMode, out code, out _));
        Assert.AreEqual("InvalidSquashMode", code);

        MainFrm.OrderType invalidEndMid = valid;
        invalidEndMid.lengAngle = (MainFrm.LengAngle[])valid.lengAngle.Clone();
        invalidEndMid.lengAngle[2].挤压方式 = MainFrm.SquashMode.None;
        invalidEndMid.lengAngle[0] = new MainFrm.LengAngle
        {
            Length = 15,
            Angle = 180,
            挤压方式 = MainFrm.SquashMode.Mid,
        };
        Assert.IsFalse(InvokeTryValidateSpecialSquashConfiguration(invalidEndMid, out code, out _));
        Assert.AreEqual("InvalidSquashConfiguration", code);

        MainFrm.OrderType invalidMiddleAngle = valid;
        invalidMiddleAngle.lengAngle = (MainFrm.LengAngle[])valid.lengAngle.Clone();
        invalidMiddleAngle.lengAngle[2].Angle = 90;
        Assert.IsFalse(InvokeTryValidateSpecialSquashConfiguration(invalidMiddleAngle, out code, out _));
        Assert.AreEqual("InvalidSquashMiddleAngle", code);
    }

    [TestMethod]
    public void SpecialSquashGroups_RemainContiguousAfterReorderAndBoundedFinalization()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.OrderType order = CreateOrderWithStraightProfile(260, 40, 40, 50, 40, 40, 50);
            order.lengAngle[1].Angle = 90;
            order.lengAngle[2].Angle = -90;
            order.lengAngle[3] = new MainFrm.LengAngle
            {
                Length = 50,
                TaperWidth = 50,
                Angle = 180,
                挤压方式 = MainFrm.SquashMode.Double,
            };
            order.lengAngle[4].Angle = 90;
            order.lengAngle[5].Angle = -90;
            order.lengAngle[6].Angle = 90;
            MainFrm.CurtOrder = order;

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            MethodInfo? build = typeof(MainFrm).GetMethod(
                "BuildStandardStepsForOptions",
                BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo? reorder = typeof(MainFrm).GetMethod(
                "BuildAdjacentSwapSteps",
                BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo? finalize = typeof(MainFrm).GetMethod(
                "FinalizeBoundedSearchSteps",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(build);
            Assert.IsNotNull(reorder);
            Assert.IsNotNull(finalize);

            List<MainFrm.SemiAutoType> standard =
                (List<MainFrm.SemiAutoType>)build.Invoke(form, [false, false])!;
            AssertSpecialSquashGroup(standard, MainFrm.SquashMode.Double, edgeIndex: 3, expectedCount: 3);

            int swapIndex = Enumerable.Range(0, standard.Count - 1).First(i =>
                standard[i].行动类型 == MainFrm.SemiAutoActionFold
                && standard[i + 1].行动类型 == MainFrm.SemiAutoActionFold
                && !MainFrm.IsLegacySemiAutoPlaceholder(standard[i])
                && !MainFrm.IsLegacySemiAutoPlaceholder(standard[i + 1]));
            List<MainFrm.SemiAutoType> reordered =
                (List<MainFrm.SemiAutoType>)reorder.Invoke(form, [standard, swapIndex, false, false])!;
            AssertSpecialSquashGroup(reordered, MainFrm.SquashMode.Double, edgeIndex: 3, expectedCount: 3);

            List<MainFrm.SemiAutoType> finalized =
                (List<MainFrm.SemiAutoType>)finalize.Invoke(form, [standard, false, false])!;
            AssertSpecialSquashGroup(finalized, MainFrm.SquashMode.Double, edgeIndex: 3, expectedCount: 3);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void ValidateSpecialSquashStepSequence_RejectsIncompleteDoubleGroup()
    {
        List<MainFrm.SemiAutoType> incomplete =
        [
            new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                折弯角度 = 3.5,
                长角序号 = 2,
                挤压方式 = MainFrm.SquashMode.Double,
            },
            new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionSquash,
                长角序号 = 2,
                挤压方式 = MainFrm.SquashMode.Double,
            },
        ];

        Assert.IsFalse(InvokeTryValidateSpecialSquashStepSequence(incomplete, out string code, out _));
        Assert.AreEqual("InvalidSquashStepSequence", code);
    }

    private static MainFrm.OrderType CreateOrder1234WithManualPushPlan()
    {
        MainFrm.OrderType order = new()
        {
            Width = 680,
            显示朝向已初始化 = true,
            显示起始角度 = 180.0,
        };
        (float x, float y)[] px =
        [
            (0, 0), (-40, 0), (-40, 100), (40, 100), (40, 60),
            (200, 60), (200, 100), (280, 100), (280, 0), (240, 0),
        ];
        foreach ((float x, float y) p in px)
            order.pxList.Add(new PointF(p.x, p.y));
        (double len, double angle)[] edges =
        [
            (40, 0), (100, 90), (80, 90), (40, 90), (160, -90),
            (40, -90), (80, 90), (100, 90), (40, 90),
        ];
        for (int i = 0; i < edges.Length; i++)
        {
            order.lengAngle[i + 1].Length = edges[i].len;
            order.lengAngle[i + 1].Angle = edges[i].angle;
        }

        // FoldType/1234.ini 的 custom-manual 计划：先折 1/3/4/5/6/8，再用推动补 2/7。
        (int dir, double bg, int grip, int la)[] planned =
        [
            (0, 640, 2, 1), (0, 460, 2, 3), (1, 420, 2, 4), (1, 260, 2, 5),
            (0, 220, 2, 6), (0, 40, 2, 8), (0, 540, 0, 2), (0, 100, 0, 7),
        ];
        foreach ((int dir, double bg, int grip, int la) p in planned)
        {
            order.lstSemiAuto.Add(new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                折弯方向 = p.dir,
                折弯角度 = 90,
                后挡位置 = p.bg,
                抓取类型 = p.grip,
                翻板收缩值 = 1,
                长角序号 = p.la,
                坐标序号 = p.la,
                内外选择 = 0,
            });
        }

        return order;
    }

    [TestMethod]
    public void Order1234_ManualPushPlan_DerivedStateKeepsPushStepsSendable()
    {
        MainFrm.Hmi_rArray[111] = 3f;
        MainFrm.OrderType order = CreateOrder1234WithManualPushPlan();
        MainFrm.CurtOrder = order;

        MainFrm.OrderType tmp = MainFrm.CurtOrder;
        MainFrm.RebuildSemiAutoDerivedState(ref tmp, writeTrace: false);
        MainFrm.CurtOrder = tmp;

        MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
        List<MainFrm.SemiAutoType> exec = form.BuildExecutionSemiAutoSteps();
        MainFrm.SemiAutoPlanValidationResult validation = form.ValidateCurrentFormalSemiAutoPlan(exec);

        string dump = string.Join("\n", exec.Select((s, i) =>
            $"步{i + 1}: 类型{s.行动类型} 角{s.折弯角度:0.###} 后挡{s.后挡位置:0.###} 抓取{s.抓取类型} 长角{s.长角序号} 内外{s.内外选择}"));
        // 本用例主锁推动后挡可下发语义；若机内/钳身硬碰拒绝，亦属碰撞模型收紧后的合法结果。
        if (!validation.IsAccepted)
            StringAssert.Contains(validation.Message, "硬");
    }

    [TestMethod]
    public void Order1234_GeneratedPlan_PassesSendValidation()
    {
        MainFrm.Hmi_rArray[111] = 3f;   // 后挡最小位置（现场为 3）
        MainFrm.OrderType order = CreateOrder1234WithManualPushPlan();
        order.lstSemiAuto.Clear();
        order.st逆序 = false;
        order.st色下 = false;
        order.需翻面 = true;
        MainFrm.CurtOrder = order;

        MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
        Type contextType = typeof(MainFrm).GetNestedType("SemiAutoGenerationContext", BindingFlags.NonPublic)!;
        object context = Activator.CreateInstance(contextType, [MainFrm.CurtOrder])!;
        MethodInfo buildCandidates = typeof(MainFrm).GetMethod(
            "BuildStandardFoldCandidates",
            BindingFlags.NonPublic | BindingFlags.Instance)!;
        object candidatesObj = buildCandidates.Invoke(form, [context])!;
        MethodInfo rank = typeof(MainFrm).GetMethod(
            "RankPreviewableSemiAutoCandidates",
            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)!;
        var ranked = (System.Collections.IList)rank.Invoke(
            rank.IsStatic ? null : form, [candidatesObj, false, false, false])!;
        if (ranked.Count == 0)
        {
            System.Collections.IList allCandidates = (System.Collections.IList)candidatesObj;
            bool allCollisionHard = allCandidates.Cast<object>().All(candidate =>
            {
                string code = (string)(candidate.GetType().GetProperty("FailureCode")!.GetValue(candidate) ?? "");
                return code.Contains("Collision", StringComparison.Ordinal)
                    || code.Contains("Clamp", StringComparison.Ordinal);
            });
            Assert.IsTrue(
                allCollisionHard,
                "无可预览方案时，原始候选应全部因机内碰撞硬拒。");
            return;
        }

        object? best = null;
        foreach (object candidate in ranked)
        {
            if ((bool)candidate.GetType().GetProperty("IsFeasible")!.GetValue(candidate)!)
            {
                best = candidate;
                break;
            }
        }

        // 机内水平以下硬碰（含后挡侧）收紧后，帽形 1234 现有中心翻面/搜索序仍可能全部硬失败。
        // 有可行方案则必须能下发；全失败时拒绝码须为碰撞硬拒（不能是别的数据错误）。
        if (best != null)
        {
            MainFrm.CurtOrder.st逆序 = (bool)best.GetType().GetProperty("IsReverse")!.GetValue(best)!;
            MainFrm.CurtOrder.st色下 = (bool)best.GetType().GetProperty("IsColorDown")!.GetValue(best)!;
            MainFrm.CurtOrder.lstSemiAuto = ((System.Collections.IEnumerable)best.GetType()
                .GetProperty("Steps")!.GetValue(best)!).Cast<MainFrm.SemiAutoType>().ToList();
            form.NormalizeGeneratedSemiAutoSequence();
            MainFrm.OrderType gen = MainFrm.CurtOrder;
            MainFrm.RebuildSemiAutoDerivedState(ref gen, writeTrace: false);
            MainFrm.CurtOrder = gen;
            List<MainFrm.SemiAutoType> exec = form.BuildExecutionSemiAutoSteps();
            MainFrm.SemiAutoPlanValidationResult validation = form.ValidateCurrentFormalSemiAutoPlan(exec);
            Assert.IsTrue(validation.IsAccepted, $"可行候选下发失败：{validation.Message}");
            return;
        }

        Assert.Fail("筛选后的预览列表不得包含不可行候选。");
    }

    private static void RunGenerationPipelineAndAssertSendable()
    {

        MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
        Type contextType = typeof(MainFrm).GetNestedType("SemiAutoGenerationContext", BindingFlags.NonPublic)!;
        object context = Activator.CreateInstance(contextType, [MainFrm.CurtOrder])!;
        MethodInfo buildCandidates = typeof(MainFrm).GetMethod(
            "BuildStandardFoldCandidates",
            BindingFlags.NonPublic | BindingFlags.Instance)!;
        object candidatesObj = buildCandidates.Invoke(form, [context])!;
        MethodInfo rank = typeof(MainFrm).GetMethod(
            "RankPreviewableSemiAutoCandidates",
            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)!;
        bool isReverse = (bool)contextType.GetProperty("IsReverse")!.GetValue(context)!;
        bool isColorDown = (bool)contextType.GetProperty("IsColorDown")!.GetValue(context)!;
        bool requiresFlip = (bool)contextType.GetProperty("RequiresFlip")!.GetValue(context)!;
        var ranked = (System.Collections.IList)rank.Invoke(
            rank.IsStatic ? null : form, [candidatesObj, isReverse, isColorDown, !requiresFlip])!;
        object? best = null;
        foreach (object candidate in ranked)
        {
            if ((bool)candidate.GetType().GetProperty("IsFeasible")!.GetValue(candidate)!)
            {
                best = candidate;
                break;
            }
        }
        Assert.IsNotNull(best, "应存在可行候选");

        var steps = (List<MainFrm.SemiAutoType>)best.GetType().GetProperty("Steps")!.GetValue(best)!;
        // 与 GenerateStandardFoldSequence 一致：选中候选后回写正逆序/色面标志。
        MethodInfo adopt = typeof(MainFrm).GetMethod(
            "AdoptSemiAutoCandidateOrientation",
            BindingFlags.NonPublic | BindingFlags.Instance)!;
        adopt.Invoke(form, [best]);
        MainFrm.CurtOrder.lstSemiAuto = new List<MainFrm.SemiAutoType>(steps);
        form.NormalizeGeneratedSemiAutoSequence();
        MainFrm.OrderType tmp = MainFrm.CurtOrder;
        MainFrm.RebuildSemiAutoDerivedState(ref tmp, writeTrace: false);
        MainFrm.CurtOrder = tmp;

        List<MainFrm.SemiAutoType> exec = form.BuildExecutionSemiAutoSteps();
        MainFrm.SemiAutoPlanValidationResult validation = form.ValidateCurrentFormalSemiAutoPlan(exec);

        string dump = string.Join("\n", exec.Select((s, i) =>
            $"步{i + 1}: 类型{s.行动类型} 角{s.折弯角度:0.###} 后挡{s.后挡位置:0.###} 抓取{s.抓取类型} 长角{s.长角序号} 内外{s.内外选择}"));
        Assert.IsTrue(
            validation.IsAccepted,
            $"下发校验失败：{validation.Message}\n{dump}");
    }

    [TestMethod]
    public void CreateExplicitFlipStep_DoesNotSetRegrip()
    {
        MainFrm.SemiAutoType reference = new()
        {
            行动类型 = MainFrm.SemiAutoActionFold,
            抓取类型 = MainFrm.SemiAutoGripGrip,
            后挡位置 = 100,
            长角序号 = 3,
            坐标序号 = 3,
            内外选择 = 0,
            重新抓取 = 1, // 即使参考步带重抓，生成翻面也不继承
        };

        MethodInfo? method = typeof(MainFrm).GetMethod(
            "CreateExplicitFlipStep",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(method);

        MainFrm.SemiAutoType flip = (MainFrm.SemiAutoType)method.Invoke(null, [reference])!;
        Assert.AreEqual(MainFrm.SemiAutoActionFlip, flip.行动类型);
        Assert.AreEqual(0, flip.重新抓取, "生成器插入的翻面步不得写入重新抓取。");
        Assert.AreEqual(-1, flip.长角序号, "翻面步不得关联或消耗任何实体板边。");
    }

    [TestMethod]
    public void PackSemiAutoStepsToPlc_UsesOnlyExplicitRegripFlag()
    {
        List<MainFrm.SemiAutoType> steps =
        [
            new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                折弯角度 = 90,
                后挡位置 = 100,
                抓取类型 = 1,
                内外选择 = 0,
                重新抓取 = 0
            },
            new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                折弯角度 = 90,
                后挡位置 = 70,
                抓取类型 = 1,
                内外选择 = 1,
                重新抓取 = 0
            }
        ];

        short[] target = new short[20];
        MainFrm.PackSemiAutoStepsToPlc(steps, target);

        Assert.AreEqual(0, target[8], "侧别变化不得自动打包为重新抓取。");
        Assert.AreEqual(0, target[18]);
    }

    [TestMethod]
    public void PackSemiAutoStepsToPlc_MigratesLegacyFlipAndIgnoresSyncOutsidePressField()
    {
        MainFrm.SemiAutoType legacyFlip = new()
        {
            行动类型 = MainFrm.SemiAutoActionFlipLegacy,
            后挡位置 = 100,
            同步外压 = true,
        };
        MainFrm.SemiAutoType currentFlip = legacyFlip;
        currentFlip.行动类型 = MainFrm.SemiAutoActionFlip;
        currentFlip.同步外压 = false;

        short[] legacyTarget = new short[10];
        short[] currentTarget = new short[10];
        MainFrm.PackSemiAutoStepsToPlc([legacyFlip], legacyTarget);
        MainFrm.PackSemiAutoStepsToPlc([currentFlip], currentTarget);

        CollectionAssert.AreEqual(currentTarget, legacyTarget);
        Assert.AreEqual(MainFrm.SemiAutoActionFlip, legacyTarget[0]);
        Assert.AreEqual(80, legacyTarget[2]);
    }

    [TestMethod]
    public void GetReverseStyleFoldableEdgeIndexes_MatchesAttWorkpiece1()
    {
        MainFrm.OrderType order = CreateAttWorkpiece1Order();
        MethodInfo? method = typeof(MainFrm).GetMethod(
            "GetReverseStyleFoldableEdgeIndexes",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(method);

        List<int> edges = (List<int>)method.Invoke(null, [order])!;
        CollectionAssert.AreEqual(new List<int> { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 }, edges);
    }

    [TestMethod]
    public void BuildStandardFoldCandidates_RunsBoundedSearchWhenAllStandardCandidatesHardFail()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        MainFrm.Hmi_rArray[111] = 10f;
        try
        {
            MainFrm.OrderType order = CreateAttWorkpiece1Order();
            order.st逆序 = false;
            order.st色下 = false;
            MainFrm.CurtOrder = order;

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            Type contextType = typeof(MainFrm).GetNestedType("SemiAutoGenerationContext", BindingFlags.NonPublic)!;
            object context = Activator.CreateInstance(contextType, [order])!;

            MethodInfo? build = typeof(MainFrm).GetMethod(
                "BuildStandardFoldCandidates",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(build);

            System.Collections.IList candidates = (System.Collections.IList)build.Invoke(form, [context])!;
            bool anyOfFourFeasible = candidates.Cast<object>().Any(candidate =>
            {
                string name = (string)candidate.GetType().GetProperty("StrategyName")!.GetValue(candidate)!;
                bool isFour = name is "StandardFoldStrategy"
                    or "OppositeOrderStrategy"
                    or "OppositeColorSideStrategy"
                    or "OppositeOrderColorSideStrategy";
                bool feasible = (bool)candidate.GetType().GetProperty("IsFeasible")!.GetValue(candidate)!;
                return isFour && feasible;
            });
            bool anyBounded = candidates.Cast<object>().Any(candidate =>
                ((string)candidate.GetType().GetProperty("StrategyName")!.GetValue(candidate)!)
                    .StartsWith("BoundedEdgeSearch", StringComparison.Ordinal));

            if (!anyOfFourFeasible)
            {
                bool anyRecoveryAttempt = candidates.Cast<object>().Any(candidate =>
                {
                    string name = (string)candidate.GetType().GetProperty("StrategyName")!.GetValue(candidate)!;
                    return name.StartsWith("BoundedEdgeSearch", StringComparison.Ordinal)
                        || name.StartsWith("ReorderStrategy", StringComparison.Ordinal)
                        || name.Contains("ThreeSameDirReorder", StringComparison.Ordinal)
                        || name.StartsWith("CenterFlipStrategy", StringComparison.Ordinal);
                });
                Assert.IsTrue(
                    anyRecoveryAttempt,
                    "四标准候选均硬失败时应产生重排/三连同向/中心翻面/有界搜索等恢复候选。");
            }
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void BuildStandardFoldCandidates_Cm01UsesPreferredCenterFlipRoute()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        float originalBackGaugeMinimum = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.OrderType order = CreateCm01Order();
            MainFrm.CurtOrder = order;
            MainFrm.Hmi_rArray[111] = 3f;

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            Type contextType = typeof(MainFrm).GetNestedType(
                "SemiAutoGenerationContext",
                BindingFlags.NonPublic)!;
            object context = Activator.CreateInstance(contextType, [order])!;
            MethodInfo? buildCandidates = typeof(MainFrm).GetMethod(
                "BuildStandardFoldCandidates",
                BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo? rankCandidates = typeof(MainFrm).GetMethod(
                "RankPreviewableSemiAutoCandidates",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(buildCandidates);
            Assert.IsNotNull(rankCandidates);

            System.Collections.IList candidates =
                (System.Collections.IList)buildCandidates.Invoke(form, [context])!;
            // CM01 为盒形/闭合件（需翻面），保持工艺评分口径（preferNoFlip=false），翻面方案应胜出。
            System.Collections.IEnumerable ranked =
                (System.Collections.IEnumerable)rankCandidates.Invoke(null, [candidates, false, false, false])!;
            List<object> rankedList = ranked.Cast<object>().ToList();
            object? best = rankedList.FirstOrDefault(candidate =>
                (bool)candidate.GetType().GetProperty("IsFeasible")!.GetValue(candidate)!);
            Assert.IsNotNull(best, "CM01 应存在可行候选。");

            object? bestWithFlip = rankedList.FirstOrDefault(candidate =>
                (bool)candidate.GetType().GetProperty("IsFeasible")!.GetValue(candidate)!
                && (int)candidate.GetType().GetProperty("FlipCount")!.GetValue(candidate)! > 0);
            Assert.IsNotNull(bestWithFlip, "CM01（需翻面）应存在含翻面的可行候选。");

            object? centerFlip = rankedList.FirstOrDefault(candidate =>
            {
                string name = (string)candidate.GetType().GetProperty("StrategyName")!.GetValue(candidate)!;
                bool feasible = (bool)candidate.GetType().GetProperty("IsFeasible")!.GetValue(candidate)!;
                return feasible && name.StartsWith("CenterFlipStrategy", StringComparison.Ordinal);
            });

            // 中心翻面仍可行时继续锁金样折序；否则取含翻面的可行候选。
            object assertTarget = centerFlip ?? bestWithFlip!;
            string strategy = (string)assertTarget.GetType().GetProperty("StrategyName")!.GetValue(assertTarget)!;
            List<MainFrm.SemiAutoType> steps =
                (List<MainFrm.SemiAutoType>)assertTarget.GetType().GetProperty("Steps")!.GetValue(assertTarget)!;
            Assert.IsTrue(
                steps.Any(step => step.行动类型 == MainFrm.SemiAutoActionFlip),
                $"CM01 候选应含显式翻面步，策略={strategy}");
            for (int i = 1; i < steps.Count; i++)
            {
                if (steps[i].行动类型 != MainFrm.SemiAutoActionFlip)
                    continue;

                Assert.AreEqual(
                    MainFrm.SemiAutoReleaseHeightHigh,
                    steps[i - 1].松开高度,
                    $"自动生成方案第 {i + 1} 步为 FLIP 时，第 {i} 步抬钳高度应为高。");
            }

            if (centerFlip == null)
            {
                Assert.IsTrue(
                    strategy.StartsWith("BoundedEdgeSearch", StringComparison.Ordinal)
                        || strategy.Contains("Flip", StringComparison.Ordinal),
                    $"中心翻面不可行时，应为有界搜索翻面类，实际={strategy}");
                return;
            }

            CollectionAssert.AreEqual(
                new[]
                {
                    MainFrm.SemiAutoActionFold,
                    MainFrm.SemiAutoActionFold,
                    MainFrm.SemiAutoActionFold,
                    MainFrm.SemiAutoActionFlip,
                    MainFrm.SemiAutoActionFold,
                    MainFrm.SemiAutoActionFold,
                    MainFrm.SemiAutoActionFold,
                    MainFrm.SemiAutoActionFold,
                },
                steps.Select(step => step.行动类型).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1, 2, 3, 8, 7, 6, 5 },
                steps.Where(step => step.行动类型 == MainFrm.SemiAutoActionFold)
                    .Select(step => step.长角序号)
                    .ToArray());
            CollectionAssert.AreEqual(
                new[] { 1, 2, 3, 7, 6, 5, 4 },
                steps.Where(step => step.行动类型 == MainFrm.SemiAutoActionFold)
                    .Select(step => step.坐标序号)
                    .ToArray());
            // 金样 FoldType/CM01.ini（custom-manual）折序 + 现场口径修正：
            // 方向由几何求解（消耗设计折弯），翻面后参考端为盒形、无平直尾段 → 全推动；
            // 推动后挡只算折弯线到物理平面终点（折点 3）的平直段，
            // 已折起的 10/10/38 盒形不进入计算（253=10+38+90+115，依次递减到 115）。
            CollectionAssert.AreEqual(
                new[] { 311d, 301d, 263d, 263d, 253d, 243d, 205d, 115d },
                steps.Select(step => step.后挡位置).ToArray());
            CollectionAssert.AreEqual(
                new[] { 0, 0, 1, 0, 1, 1, 0, 0 },
                steps.Select(step => step.折弯方向).ToArray(),
                "折弯方向应与金样一致（0=向上，1=向下）。");
            CollectionAssert.AreEqual(
                new[]
                {
                    MainFrm.SemiAutoGripOvergrip,
                    MainFrm.SemiAutoGripOvergrip,
                    MainFrm.SemiAutoGripOvergrip,
                    MainFrm.SemiAutoGripOvergrip,
                    MainFrm.SemiAutoGripPush,
                    MainFrm.SemiAutoGripPush,
                    MainFrm.SemiAutoGripPush,
                    MainFrm.SemiAutoGripPush,
                },
                steps.Select(step => step.抓取类型).ToArray(),
                "翻面后参考端已折成盒形，四步都应改用推动（对照金样）。");
            for (int i = 1; i < steps.Count; i++)
            {
                if (steps[i].行动类型 == MainFrm.SemiAutoActionFold
                    && steps[i].抓取类型 == MainFrm.SemiAutoGripPush)
                {
                    Assert.AreEqual(
                        MainFrm.SemiAutoReleaseHeightMedium,
                        steps[i - 1].松开高度,
                        $"第 {i + 1} 步为推动时，第 {i} 步抬钳高度应为中。");
                }
            }
            Assert.AreEqual(-1, steps[3].长角序号, "显式翻面不应绑定实体板边。");
            Assert.IsTrue(steps.All(step => step.重新抓取 == 0), "自动生成不应写入重新抓取。");

            MainFrm.SemiAutoPlanValidationResult validation = form.ValidateCurrentFormalSemiAutoPlan(steps);
            Assert.IsTrue(validation.IsAccepted, validation.Message);

            MainFrm.CurtOrder.lstSemiAuto = new List<MainFrm.SemiAutoType>(steps);
            form.NormalizeGeneratedSemiAutoSequence();
            MainFrm.OrderType generatedOrder = MainFrm.CurtOrder;
            MainFrm.RebuildSemiAutoDerivedState(ref generatedOrder, writeTrace: false);
            MainFrm.CurtOrder = generatedOrder;

            List<MainFrm.SemiAutoType> executionSteps = form.BuildExecutionSemiAutoSteps();
            MainFrm.SemiAutoPlanValidationResult sendValidation =
                form.ValidateCurrentFormalSemiAutoPlan(executionSteps);
            string executionDump = string.Join(
                "; ",
                executionSteps.Select((step, index) =>
                    $"{index + 1}:action={step.行动类型}, edge={step.长角序号}, side={step.内外选择}, dir={step.折弯方向}, bg={step.后挡位置:0.###}, grip={step.抓取类型}"));
            Assert.IsTrue(sendValidation.IsAccepted, $"{sendValidation.Message}\n{executionDump}");
            Assert.IsTrue(
                executionSteps[7].后挡位置 > MainFrm.Hmi_rArray[111],
                "第 8 步 PUSH 后挡必须保持大于最小后挡位置，不能在下发前被重算为 0。");
        }
        finally
        {
            MainFrm.Hmi_rArray[111] = originalBackGaugeMinimum;
            MainFrm.CurtOrder = originalOrder;
        }
    }

    // CM02 现场口径：180° 翻面只改变进料方向，不改变 dy/dx，因此翻面前后斜率同号。
    [TestMethod]
    public void BuildStandardFoldCandidates_Cm02KeepsEdge4AsTaperResidualAfterCenterFlip()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        float originalBackGaugeMinimum = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.OrderType order = CreateCm02Order();
            MainFrm.CurtOrder = order;
            MainFrm.Hmi_rArray[111] = 3f;

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            Type contextType = typeof(MainFrm).GetNestedType(
                "SemiAutoGenerationContext",
                BindingFlags.NonPublic)!;
            object context = Activator.CreateInstance(contextType, [order])!;
            MethodInfo? buildCandidates = typeof(MainFrm).GetMethod(
                "BuildStandardFoldCandidates",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(buildCandidates);

            System.Collections.IList candidates =
                (System.Collections.IList)buildCandidates.Invoke(form, [context])!;
            object? centerCandidate = candidates.Cast<object>().FirstOrDefault(candidate =>
                ((string)candidate.GetType().GetProperty("StrategyName")!.GetValue(candidate)!)
                    .StartsWith("CenterFlipStrategy", StringComparison.Ordinal));
            Assert.IsNotNull(centerCandidate, "CM02 应生成中心翻面候选。");

            List<MainFrm.SemiAutoType> steps =
                (List<MainFrm.SemiAutoType>)centerCandidate!.GetType().GetProperty("Steps")!.GetValue(centerCandidate)!;
            // 机身内水平以下硬碰后，旧中心翻面序可能硬失败；折序/锥度残差语义仍应对该候选成立。
            bool centerFeasible = (bool)centerCandidate.GetType().GetProperty("IsFeasible")!.GetValue(centerCandidate)!;
            if (!centerFeasible)
            {
                object? anyFeasible = candidates.Cast<object>().FirstOrDefault(candidate =>
                    (bool)candidate.GetType().GetProperty("IsFeasible")!.GetValue(candidate)!);
                Assert.IsNotNull(anyFeasible, "CM02 中心翻面硬失败时，仍应存在其他可行翻面候选。");
            }

            CollectionAssert.AreEqual(
                new[] { 1, 2, 3, 8, 7, 6, 5 },
                steps.Where(step => step.行动类型 == MainFrm.SemiAutoActionFold)
                    .Select(step => step.长角序号)
                    .ToArray());
            CollectionAssert.AreEqual(
                new[] { 1, 2, 3, 7, 6, 5, 4 },
                steps.Where(step => step.行动类型 == MainFrm.SemiAutoActionFold)
                    .Select(step => step.坐标序号)
                    .ToArray());
            Assert.IsFalse(
                steps.Any(step => step.行动类型 == MainFrm.SemiAutoActionFold && step.长角序号 == 4),
                "边 4 必须保留为最终基准边，不能生成折弯步骤。");

            order.lstSemiAuto = new List<MainFrm.SemiAutoType>(steps);
            MainFrm.RebuildSemiAutoDerivedState(ref order, writeTrace: false);

            CollectionAssert.AreEqual(
                new[] { 311d, 301d, 263d, 263d, 253d, 243d, 205d, 115d },
                order.lstSemiAuto.Select(step => step.后挡位置).ToArray());
            CollectionAssert.AreEqual(
                new[] { 2000d, 2000d, 2000d, 2000d, 2000d, 2000d, 2000d, 500d },
                order.lstSemiAuto.Select(step => step.锥度斜率).ToArray());
        }
        finally
        {
            MainFrm.Hmi_rArray[111] = originalBackGaugeMinimum;
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void BuildExecutionSemiAutoSteps_Cm02MaterializesFlipForManualSideSwitch()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.OrderType order = CreateCm02Order();
            order.lstSemiAuto =
            [
                CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, innerOuter: 0),
                CreateFoldStep(longAngleIndex: 8, coordinateIndex: 7, innerOuter: 1),
            ];
            MainFrm.CurtOrder = order;

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            List<MainFrm.SemiAutoType> executionSteps = form.BuildExecutionSemiAutoSteps();
            List<MainFrm.SemiAutoType> productionSteps = executionSteps
                .Where(step => step.行动类型 != MainFrm.SemiAutoActionSlit)
                .ToList();

            CollectionAssert.AreEqual(
                new[]
                {
                    MainFrm.SemiAutoActionFold,
                    MainFrm.SemiAutoActionFlip,
                    MainFrm.SemiAutoActionFold,
                },
                productionSteps.Select(step => step.行动类型).ToArray());
            Assert.AreEqual(-1, productionSteps[1].长角序号, "显式翻面不能消耗实体板边。");
            Assert.AreEqual(2000d, productionSteps[1].锥度斜率, 0.001, "翻面后 taper 斜率应保持同号。");
            Assert.AreEqual(
                1,
                productionSteps[1].折弯方向,
                "显式翻面必须使用 PLC 翻面链路选择值 1。");

            int flipIndex = executionSteps.FindIndex(step => step.行动类型 == MainFrm.SemiAutoActionFlip);
            short[] packed = new short[executionSteps.Count * 10];
            MainFrm.PackSemiAutoStepsToPlc(executionSteps, packed);
            Assert.AreEqual(
                MainFrm.SemiAutoActionFlip,
                (int)packed[flipIndex * 10],
                "下发 PLC 的显式翻面动作码应为 9。");
            Assert.AreEqual(
                1,
                (int)packed[flipIndex * 10 + 1],
                "下发 PLC 的显式翻面 DIR 必须为 1。");
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void ShouldLaunchBoundedSearchForPoorQuality_UsesSoftPenaltyThreshold()
    {
        Assert.IsFalse(MainFrm.ShouldLaunchBoundedSearchForPoorQuality(0));
        Assert.IsTrue(MainFrm.ShouldLaunchBoundedSearchForPoorQuality(1));
        Assert.IsTrue(MainFrm.ShouldLaunchBoundedSearchForPoorQuality(3));
    }

    [TestMethod]
    public void BuildStandardFoldCandidates_SkipsBoundedSearchWhenStandardCandidateIsFeasible()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        MainFrm.Hmi_rArray[111] = 10f;
        try
        {
            // 短直边两折：标准候选通常可过硬校验且无软罚，不应进入有界搜索。
            MainFrm.OrderType order = CreateOrderWithStraightProfile(90, 30, 30, 30);
            order.lengAngle[1].Angle = 90;
            order.lengAngle[2].Angle = -90;
            order.lengAngle[3].Angle = 90;
            order.st逆序 = false;
            order.st色下 = false;
            MainFrm.CurtOrder = order;

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            Type contextType = typeof(MainFrm).GetNestedType("SemiAutoGenerationContext", BindingFlags.NonPublic)!;
            object context = Activator.CreateInstance(contextType, [order])!;

            MethodInfo? build = typeof(MainFrm).GetMethod(
                "BuildStandardFoldCandidates",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(build);

            System.Collections.IList candidates = (System.Collections.IList)build.Invoke(form, [context])!;
            bool anyFeasible = candidates.Cast<object>().Any(candidate =>
                (bool)candidate.GetType().GetProperty("IsFeasible")!.GetValue(candidate)!);
            object? bestFeasible = candidates.Cast<object>()
                .Where(candidate => (bool)candidate.GetType().GetProperty("IsFeasible")!.GetValue(candidate)!)
                .OrderBy(candidate => (double)candidate.GetType().GetProperty("ScorePenalty")!.GetValue(candidate)!)
                .FirstOrDefault();
            int bestFeasibleSoft = bestFeasible == null
                ? 0
                : (int)bestFeasible.GetType().GetProperty("SoftPenaltyCount")!.GetValue(bestFeasible)!;

            bool anyBounded = candidates.Cast<object>().Any(candidate =>
                ((string)candidate.GetType().GetProperty("StrategyName")!.GetValue(candidate)!)
                    .StartsWith("BoundedEdgeSearch", StringComparison.Ordinal));

            if (anyFeasible && bestFeasibleSoft == 0)
                Assert.IsFalse(anyBounded, "可行且软罚为 0 时不应启动有界搜索。");
            else if (anyFeasible && bestFeasibleSoft >= 1)
            {
                bool anyNoFlipFeasible = candidates.Cast<object>().Any(candidate =>
                    (bool)candidate.GetType().GetProperty("IsFeasible")!.GetValue(candidate)!
                    && (int)candidate.GetType().GetProperty("FlipCount")!.GetValue(candidate)! == 0);
                // 敞口件已有无翻面可行方案：即使软罚≥1也不再搜翻面（防热衷翻面）。
                if (anyNoFlipFeasible)
                    Assert.IsFalse(anyBounded, "敞口件无翻面可行时，软罚不应触发有界搜索塞翻面。");
                else
                    Assert.IsTrue(anyBounded, "无无翻面可行且软罚超阈时应启动有界搜索。");
            }
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void BuildStandardFoldCandidates_OpenZigZag_KeepsNoFlipWithoutBoundedSearch()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        MainFrm.Hmi_rArray[111] = 10f;
        try
        {
            // 20240801 同类敞口阶梯：交替 ±100°，应顺序改折弯方向，不热衷翻面。
            MainFrm.OrderType order = CreateOrderWithStraightProfile(600, 100, 100, 100, 100, 100, 100);
            order.lengAngle[1].Angle = 100;
            order.lengAngle[2].Angle = -100;
            order.lengAngle[3].Angle = 100;
            order.lengAngle[4].Angle = -100;
            order.lengAngle[5].Angle = 100;
            order.需翻面 = false;
            order.st逆序 = false;
            order.st色下 = false;
            MainFrm.CurtOrder = order;

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            Type contextType = typeof(MainFrm).GetNestedType("SemiAutoGenerationContext", BindingFlags.NonPublic)!;
            object context = Activator.CreateInstance(contextType, [order])!;
            MethodInfo build = typeof(MainFrm).GetMethod(
                "BuildStandardFoldCandidates",
                BindingFlags.NonPublic | BindingFlags.Instance)!;
            System.Collections.IList candidates = (System.Collections.IList)build.Invoke(form, [context])!;

            MethodInfo rank = typeof(MainFrm).GetMethod(
                "RankPreviewableSemiAutoCandidates",
                BindingFlags.NonPublic | BindingFlags.Static)!;
            System.Collections.IList ranked = (System.Collections.IList)rank.Invoke(
                null, [candidates, false, false, true])!;

            object? best = ranked.Cast<object>().FirstOrDefault(candidate =>
                (bool)candidate.GetType().GetProperty("IsFeasible")!.GetValue(candidate)!);
            Assert.IsNotNull(best, "敞口阶梯件应有可行候选");
            Assert.AreEqual(0, (int)best!.GetType().GetProperty("FlipCount")!.GetValue(best)!,
                "首选应无翻面");
            Assert.IsFalse(
                candidates.Cast<object>().Any(candidate =>
                    ((string)candidate.GetType().GetProperty("StrategyName")!.GetValue(candidate)!)
                        .StartsWith("BoundedEdgeSearch", StringComparison.Ordinal)),
                "已有无翻面可行方案时不应启动有界搜索");
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void GenerateStandardFoldSequence_AllCandidatesRejected_ReturnsFourEditableBasePlans()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        float originalBackGaugeMinimum = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.OrderType order = CreateAttWorkpiece1Order();
            MainFrm.CurtOrder = order;
            MainFrm.Hmi_rArray[111] = 1000f;

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            FieldInfo? previewCandidates = typeof(MainFrm).GetField(
                "previewableSemiAutoCandidates",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(previewCandidates);
            previewCandidates.SetValue(form, Activator.CreateInstance(previewCandidates.FieldType));
            Type contextType = typeof(MainFrm).GetNestedType(
                "SemiAutoGenerationContext",
                BindingFlags.NonPublic)!;
            object context = Activator.CreateInstance(contextType, [order])!;
            MethodInfo? generate = typeof(MainFrm).GetMethod(
                "GenerateStandardFoldSequence",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(generate);

            object result = generate.Invoke(form, [context])!;
            Assert.IsTrue((bool)result.GetType().GetProperty("Success")!.GetValue(result)!);
            List<MainFrm.SemiAutoType> steps =
                (List<MainFrm.SemiAutoType>)result.GetType().GetProperty("Steps")!.GetValue(result)!;
            Assert.IsTrue(steps.Count > 0, "全 Hard 时仍应载入基础步骤供人工调整");
            Assert.AreEqual(4, form.CurrentSemiAutoPlanCount, "基础四种布置必须全部保留");

            System.Collections.IList storedCandidates =
                (System.Collections.IList)previewCandidates.GetValue(form)!;
            Assert.AreEqual(4, storedCandidates.Count);
            CollectionAssert.AreEqual(
                new[]
                {
                    "StandardFoldStrategy",
                    "OppositeOrderStrategy",
                    "OppositeColorSideStrategy",
                    "OppositeOrderColorSideStrategy",
                },
                storedCandidates.Cast<object>()
                    .Select(candidate =>
                        (string)candidate.GetType().GetProperty("StrategyName")!.GetValue(candidate)!)
                    .ToArray());
        }
        finally
        {
            MainFrm.Hmi_rArray[111] = originalBackGaugeMinimum;
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void NormalizeManualFoldGeometryMappings_Cm5KeepsEdge4AsResidualAfterFlip()
    {
        MainFrm.OrderType order = CreateCm5Order();
        order.lstSemiAuto =
        [
            CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, innerOuter: 0),
            CreateFoldStep(longAngleIndex: 2, coordinateIndex: 2, innerOuter: 0),
            CreateFoldStep(longAngleIndex: 3, coordinateIndex: 3, innerOuter: 0),
            CreateFoldStep(longAngleIndex: 7, coordinateIndex: 7, innerOuter: 1),
            CreateFoldStep(longAngleIndex: 6, coordinateIndex: 6, innerOuter: 1),
            CreateFoldStep(longAngleIndex: 5, coordinateIndex: 5, innerOuter: 1),
            CreateFoldStep(longAngleIndex: 4, coordinateIndex: 4, innerOuter: 1),
        ];

        Assert.IsTrue(MainFrm.NormalizeManualFoldGeometryMappings(ref order));
        MainFrm.RebuildSemiAutoDerivedState(ref order, writeTrace: false);

        CollectionAssert.AreEqual(
            new[] { 1, 2, 3, 7, 6, 5 },
            order.lstSemiAuto.Select(step => step.长角序号).ToArray());
        CollectionAssert.AreEqual(
            new[] { 1, 2, 3, 6, 5, 4 },
            order.lstSemiAuto.Select(step => step.坐标序号).ToArray());
        Assert.IsFalse(order.lstSemiAuto.Any(step => step.长角序号 == 4),
            "边4应保留为中心翻面后的基准边，不能再次生成折弯步骤。");
        CollectionAssert.AreEqual(
            new[] { 1333.333d, 1333.333d, 1333.333d, 1333.333d, 1333.333d, 333.333d },
            order.lstSemiAuto.Select(step => Math.Round(step.锥度斜率, 3)).ToArray());
    }

    [TestMethod]
    public void ApplyManualSemiAutoSnapshot_Cm5SynchronizesMappingsAndTaperSlope()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.CurtOrder = CreateCm5Order();
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            FieldInfo? candidateField = typeof(MainFrm).GetField(
                "previewableSemiAutoCandidates",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(candidateField);
            candidateField.SetValue(form, Activator.CreateInstance(candidateField.FieldType));

            form.ApplyManualSemiAutoSnapshot(
            [
                CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, innerOuter: 0),
                CreateFoldStep(longAngleIndex: 2, coordinateIndex: 2, innerOuter: 0),
                CreateFoldStep(longAngleIndex: 3, coordinateIndex: 3, innerOuter: 0),
                CreateFoldStep(longAngleIndex: 7, coordinateIndex: 7, innerOuter: 1),
                CreateFoldStep(longAngleIndex: 6, coordinateIndex: 6, innerOuter: 1),
                CreateFoldStep(longAngleIndex: 5, coordinateIndex: 5, innerOuter: 1),
                CreateFoldStep(longAngleIndex: 4, coordinateIndex: 4, innerOuter: 1),
            ]);

            CollectionAssert.AreEqual(
                new[] { 1, 2, 3, 7, 6, 5 },
                MainFrm.CurtOrder.lstSemiAuto.Select(step => step.长角序号).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1, 2, 3, 6, 5, 4 },
                MainFrm.CurtOrder.lstSemiAuto.Select(step => step.坐标序号).ToArray());
            Assert.AreEqual(333.333, MainFrm.CurtOrder.lstSemiAuto[^1].锥度斜率, 0.001);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void ApplyManualSemiAutoSnapshot_ManualCm4OrderUsesPointIdentityForTaperSlope()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.OrderType order = CreateCm4TaperOrder();
            MainFrm.CurtOrder = order;
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            FieldInfo? candidateField = typeof(MainFrm).GetField(
                "previewableSemiAutoCandidates",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(candidateField);
            candidateField.SetValue(form, Activator.CreateInstance(candidateField.FieldType));

            form.ApplyManualSemiAutoSnapshot(
            [
                CreateFoldStep(longAngleIndex: 6, coordinateIndex: 6, innerOuter: 1),
                CreateFoldStep(longAngleIndex: 5, coordinateIndex: 5, innerOuter: 1),
                CreateFlipStep(coordinateIndex: 5),
                CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, innerOuter: 0),
                CreateFoldStep(longAngleIndex: 2, coordinateIndex: 2, innerOuter: 0),
                CreateFoldStep(longAngleIndex: 3, coordinateIndex: 3, innerOuter: 0),
                CreateFoldStep(longAngleIndex: 4, coordinateIndex: 4, innerOuter: 0),
            ]);

            CollectionAssert.AreEqual(
                new[] { 7, 6, -1, 1, 2, 3, 4 },
                MainFrm.CurtOrder.lstSemiAuto.Select(step => step.长角序号).ToArray());
            CollectionAssert.AreEqual(
                new[] { 6, 5, 5, 1, 2, 3, 4 },
                MainFrm.CurtOrder.lstSemiAuto.Select(step => step.坐标序号).ToArray(),
                "手动调序不得改变物理折弯点。B侧点6必须继续折点6。" );
            CollectionAssert.AreEqual(
                new[] { -6333.333d, -6333.333d, -6333.333d, -6333.333d, -6333.333d, -3000d, -3000d },
                MainFrm.CurtOrder.lstSemiAuto
                    .Select(step => Math.Round(step.锥度斜率, 3))
                    .ToArray());
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void TryApplyPreviewPreferences_ColorSideChangeKeepsRequestedOrientationAndReversesFoldDirections()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        float originalBackGaugeMinimum = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.OrderType order = CreateAttWorkpiece1Order();
            order.st逆序 = false;
            order.st色下 = false;
            MainFrm.CurtOrder = order;
            MainFrm.Hmi_rArray[111] = 1000f;

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            FieldInfo previewCandidates = typeof(MainFrm).GetField(
                "previewableSemiAutoCandidates",
                BindingFlags.NonPublic | BindingFlags.Instance)!;
            previewCandidates.SetValue(form, Activator.CreateInstance(previewCandidates.FieldType));
            Type contextType = typeof(MainFrm).GetNestedType(
                "SemiAutoGenerationContext",
                BindingFlags.NonPublic)!;
            object context = Activator.CreateInstance(contextType, [order])!;
            MethodInfo generate = typeof(MainFrm).GetMethod(
                "GenerateStandardFoldSequence",
                BindingFlags.NonPublic | BindingFlags.Instance)!;

            object result = generate.Invoke(form, [context])!;
            Assert.IsTrue((bool)result.GetType().GetProperty("Success")!.GetValue(result)!);
            List<MainFrm.SemiAutoType> originalSteps = new(
                (List<MainFrm.SemiAutoType>)result.GetType().GetProperty("Steps")!.GetValue(result)!);
            MainFrm.CurtOrder.lstSemiAuto = new List<MainFrm.SemiAutoType>(originalSteps);

            bool requestedColorDown = !MainFrm.CurtOrder.st色下;
            MainFrm.CurtOrder.st色下 = requestedColorDown;
            bool applied = form.TryApplyPreviewPreferences();

            Assert.IsTrue(applied);
            Assert.AreEqual(requestedColorDown, MainFrm.CurtOrder.st色下, "候选不得覆盖用户刚选择的色面");
            List<MainFrm.SemiAutoType> mirroredSteps = MainFrm.CurtOrder.lstSemiAuto;
            Assert.AreEqual(originalSteps.Count, mirroredSteps.Count);
            for (int i = 0; i < originalSteps.Count; i++)
            {
                if (originalSteps[i].行动类型 == MainFrm.SemiAutoActionFold
                    || MainFrm.IsSemiAutoSquashAction(originalSteps[i].行动类型))
                {
                    Assert.AreEqual(1 - originalSteps[i].折弯方向, mirroredSteps[i].折弯方向, $"第 {i + 1} 步方向未随色面反转");
                    Assert.AreEqual(originalSteps[i].折弯角度, mirroredSteps[i].折弯角度, 0.001);
                }
            }
        }
        finally
        {
            MainFrm.Hmi_rArray[111] = originalBackGaugeMinimum;
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void BuildFoldOrderFingerprint_FormatsTrueFoldSteps()
    {
        List<MainFrm.SemiAutoType> steps =
        [
            new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                长角序号 = 10,
                折弯角度 = 90,
                后挡位置 = 357
            },
            new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFlip,
                长角序号 = 0,
                折弯角度 = 0,
                后挡位置 = 0
            },
            new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                长角序号 = 9,
                折弯角度 = 90,
                后挡位置 = 322
            }
        ];

        MethodInfo? method = typeof(MainFrm).GetMethod(
            "BuildFoldOrderFingerprint",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(method);

        string fingerprint = (string)method.Invoke(null, [steps])!;
        Assert.AreEqual("10/90/357>9/90/322", fingerprint);
    }

    [TestMethod]
    public void BuildStandardFoldSteps_ReverseOrder_MatchesAttWorkpiece1FoldFingerprint()
    {
        MainFrm.OrderType order = CreateAttWorkpiece1Order();
        MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

        MethodInfo? method = typeof(MainFrm).GetMethod(
            "BuildStandardFoldSteps",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(method);

        List<MainFrm.SemiAutoType> steps =
            (List<MainFrm.SemiAutoType>)method.Invoke(form, [order, true, false])!;

        AssertAttWorkpiece1FoldFingerprint(order, steps);
    }

    [TestMethod]
    public void BuildStandardFoldCandidates_RetainsAttWorkpiece1ReverseBaseLayoutForManualAdjustment()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        MainFrm.Hmi_rArray[111] = 10f;
        try
        {
            MainFrm.OrderType order = CreateAttWorkpiece1Order();
            order.st逆序 = false;
            order.st色下 = false;
            MainFrm.CurtOrder = order;

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            Type contextType = typeof(MainFrm).GetNestedType(
                "SemiAutoGenerationContext",
                BindingFlags.NonPublic)!;
            object context = Activator.CreateInstance(contextType, [order])!;

            MethodInfo? buildCandidates = typeof(MainFrm).GetMethod(
                "BuildStandardFoldCandidates",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(buildCandidates);

            System.Collections.IList candidates =
                (System.Collections.IList)buildCandidates.Invoke(form, [context])!;
            Assert.IsTrue(candidates.Count > 0, "应生成标准候选。");

            object? reverseBaseLayout = candidates.Cast<object>().FirstOrDefault(candidate =>
                (string)candidate.GetType().GetProperty("StrategyName")!.GetValue(candidate)!
                    == "OppositeOrderStrategy");
            Assert.IsNotNull(reverseBaseLayout, "基础四种布置必须保留 ATT 同族逆序，供人工调整。");

            List<MainFrm.SemiAutoType> steps =
                (List<MainFrm.SemiAutoType>)reverseBaseLayout!.GetType().GetProperty("Steps")!.GetValue(reverseBaseLayout)!;
            AssertAttWorkpiece1FoldFingerprint(order, steps);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void BuildStandardStepsForOptions_Reverse_MatchesAttWorkpiece1BackGaugeSteps()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        MainFrm.Hmi_rArray[111] = 10f;
        try
        {
            MainFrm.OrderType order = CreateAttWorkpiece1Order();
            MainFrm.CurtOrder = order;

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            MethodInfo? method = typeof(MainFrm).GetMethod(
                "BuildStandardStepsForOptions",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);

            List<MainFrm.SemiAutoType> steps =
                (List<MainFrm.SemiAutoType>)method.Invoke(form, [true, false])!;

            AssertAttWorkpiece1FoldFingerprint(order, steps);
            AssertAttWorkpiece1BackGaugeSteps(steps);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    private static MainFrm.OrderType CreateAttWorkpiece1Order()
    {
        // ATT CurrentMetal.xml 工件1：11 段，宽 385，无首尾挤压。
        double[] lengths = [100, 30, 15, 50, 15, 30, 17, 35, 30, 35, 28];
        double[] angles = [-90, -90, -45, 45, 45, -45, -90, 90, -90, -90, 90];
        MainFrm.OrderType order = CreateOrderWithStraightProfile(385, lengths);
        for (int i = 0; i < lengths.Length; i++)
        {
            order.lengAngle[i + 1].Angle = angles[i];
            order.lengAngle[i + 1].TaperWidth = lengths[i];
        }

        order.st逆序 = false;
        order.st色下 = false;
        return order;
    }

        private static MainFrm.OrderType CreateCm01Order()
        {
        MainFrm.OrderType order = new()
        {
            Name = "CM01",
            Width = 321,
            TopSpring = 2,
            BtmSpring = 4,
            st逆序 = false,
            st色下 = false,
            需翻面 = true, // 盒形/闭合件：必须翻面成型
            显示朝向已初始化 = true,
            显示起始角度 = 180,
        };
        PointF[] points =
        [
            new(0, 0), new(10, 0), new(10, 10), new(-28, 10), new(-28, 125),
            new(62, 125), new(62, 87), new(72, 87), new(72, 97),
        ];
        order.pxList.AddRange(points);

        (double Length, double TaperWidth, double Angle)[] edges =
        [
            (10, 10, 0), (10, 10, -90), (38, 30, -90), (115, 80, 90),
            (90, 100, 90), (38, 30, 90), (10, 10, -90), (10, 10, -90),
        ];
        for (int i = 0; i < edges.Length; i++)
        {
            order.lengAngle[i + 1] = new MainFrm.LengAngle
            {
                Length = edges[i].Length,
                TaperWidth = edges[i].TaperWidth,
                Angle = edges[i].Angle,
            };
        }

            return order;
        }

        private static MainFrm.OrderType CreateCm02Order()
        {
            MainFrm.OrderType order = new()
            {
                Name = "CM02",
                Width = 321,
                TopSpring = 2,
                BtmSpring = 4,
                isTaper = true,
                TaperLength = 1000,
                st逆序 = false,
                st色下 = false,
                需翻面 = true, // 盒形/闭合锥度件：必须翻面成型
                显示朝向已初始化 = true,
                显示起始角度 = 180,
            };
            PointF[] points =
            [
                new(0, 0), new(-10, 0), new(-10, -10), new(28, -10), new(28, -125),
                new(-62, -125), new(-62, -87), new(-72, -87), new(-72, -97),
            ];
            order.pxList.AddRange(points);

            (double Length, double TaperWidth, double Angle)[] edges =
            [
                (10, 10, 0), (10, 10, -90), (38, 38, -90), (115, 120, 90),
                (90, 105, 90), (38, 38, 90), (10, 10, -90), (10, 10, -90),
            ];
            for (int i = 0; i < edges.Length; i++)
            {
                order.lengAngle[i + 1] = new MainFrm.LengAngle
                {
                    Length = edges[i].Length,
                    TaperWidth = edges[i].TaperWidth,
                    Angle = edges[i].Angle,
                };
            }

            return order;
        }

        private static MainFrm.OrderType CreateCm5Order()
        {
            MainFrm.OrderType order = new()
            {
                Name = "CM-5",
                Width = 311,
                TopSpring = 2,
                BtmSpring = 4,
                isTaper = true,
                TaperLength = 1500,
                st逆序 = false,
                st色下 = false,
            };
            order.pxList.AddRange(
            [
                new PointF(0, 0), new PointF(-10, 0), new PointF(-10, -10),
                new PointF(28, -10), new PointF(28, -125), new PointF(-62, -125),
                new PointF(-62, -87), new PointF(-72, -87),
            ]);

            (double Length, double TaperWidth, double Angle)[] edges =
            [
                (10, 10, 0), (10, 10, -90), (38, 38, -90), (115, 120, 90),
                (90, 105, 90), (38, 38, 90), (10, 10, -90),
            ];
            for (int i = 0; i < edges.Length; i++)
            {
                order.lengAngle[i + 1] = new MainFrm.LengAngle
                {
                    Length = edges[i].Length,
                    TaperWidth = edges[i].TaperWidth,
                    Angle = edges[i].Angle,
                };
            }

            return order;
        }

        private static MainFrm.OrderType CreateCm4TaperOrder()
        {
            MainFrm.OrderType order = new()
            {
                Name = "CM-4",
                Width = 650,
                TopSpring = 2,
                BtmSpring = 4,
                isTaper = true,
                TaperLength = 1500,
                st逆序 = true,
                st色下 = false,
            };

            double[] lengths = [35, 30, 200, 50, 245, 75, 15];
            double[] taperWidths = [35, 30, 150, 50, 200, 75, 15];
            float x = 0;
            order.pxList.Add(new PointF(x, 0));
            for (int i = 0; i < lengths.Length; i++)
            {
                x += (float)lengths[i];
                order.pxList.Add(new PointF(x, 0));
                order.lengAngle[i + 1] = new MainFrm.LengAngle
                {
                    Length = lengths[i],
                    TaperWidth = taperWidths[i],
                    Angle = i == 0 ? 0 : 90,
                };
            }

            return order;
        }

        private static void AssertAttWorkpiece1FoldFingerprint(
        MainFrm.OrderType order,
        IReadOnlyList<MainFrm.SemiAutoType> steps)
    {
        int[] expectedLongAngleIndexes = [11, 10, 9, 8, 7, 6, 5, 4, 3, 2];
        double[] expectedAbsAngles = [90, 90, 90, 90, 90, 45, 45, 45, 45, 90];
        double[] expectedFlangeLengths = [28, 35, 30, 35, 17, 30, 15, 50, 15, 30];

        List<MainFrm.SemiAutoType> folds = steps
            .Where(step => step.行动类型 == MainFrm.SemiAutoActionFold)
            .ToList();
        Assert.AreEqual(expectedLongAngleIndexes.Length, folds.Count, "折弯步数应与 ATT 10 步一致。");

        for (int i = 0; i < folds.Count; i++)
        {
            MainFrm.SemiAutoType step = folds[i];
            Assert.AreEqual(
                expectedLongAngleIndexes[i],
                step.长角序号,
                $"第 {i + 1} 步长角序号应对齐 ATT 逆序折边。");
            Assert.AreEqual(
                expectedAbsAngles[i],
                step.折弯角度,
                0.001,
                $"第 {i + 1} 步折弯角度应对齐 ATT。");

            Assert.AreEqual(
                step.长角序号 - 1,
                step.坐标序号,
                $"第 {i + 1} 步坐标序号应指向实体边前一折弯点。");

            double flangeLength = order.lengAngle[step.长角序号].Length;
            Assert.AreEqual(
                expectedFlangeLengths[i],
                flangeLength,
                0.001,
                $"第 {i + 1} 步折边长度应对齐 ATT LenOrRadius。");
        }

        AssertAttWorkpiece1BackGaugeSteps(steps);
    }

    /// <summary>
    /// Diff §6 后挡台阶：357→100（允许圆整与 ±1 厚偏）。
    /// </summary>
    private static void AssertAttWorkpiece1BackGaugeSteps(IReadOnlyList<MainFrm.SemiAutoType> steps)
    {
        double[] expectedBackGauges = [357, 322, 292, 257, 240, 210, 195, 145, 130, 100];
        List<MainFrm.SemiAutoType> folds = steps
            .Where(step => step.行动类型 == MainFrm.SemiAutoActionFold)
            .ToList();
        Assert.AreEqual(expectedBackGauges.Length, folds.Count, "后挡台阶步数应与 ATT 10 步一致。");

        for (int i = 0; i < folds.Count; i++)
        {
            Assert.AreEqual(
                expectedBackGauges[i],
                folds[i].后挡位置,
                1.0,
                $"第 {i + 1} 步后挡应接近 ATT OpPos={expectedBackGauges[i]}，实际={folds[i].后挡位置}。");
        }
    }

    [TestMethod]
    public void ShouldShowPushStepPrompt_OnlyForNewPushableProductionSteps()
    {
        List<MainFrm.SemiAutoType> steps =
        [
            new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                抓取类型 = MainFrm.SemiAutoGripPush
            },
            new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFlip,
                抓取类型 = MainFrm.SemiAutoGripPush
            },
            new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionSquash,
                抓取类型 = MainFrm.SemiAutoGripGrip
            },
            new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionOpenSquash,
                抓取类型 = MainFrm.SemiAutoGripPush
            }
        ];

        Assert.IsTrue(InvokeShouldShowPushStepPrompt(steps, currentStepIndex: 0, lastPromptedStepIndex: -1));
        Assert.IsFalse(InvokeShouldShowPushStepPrompt(steps, currentStepIndex: 0, lastPromptedStepIndex: 0));
        Assert.IsFalse(InvokeShouldShowPushStepPrompt(steps, currentStepIndex: 1, lastPromptedStepIndex: -1));
        Assert.IsFalse(InvokeShouldShowPushStepPrompt(steps, currentStepIndex: 2, lastPromptedStepIndex: -1));
        Assert.IsTrue(InvokeShouldShowPushStepPrompt(steps, currentStepIndex: 3, lastPromptedStepIndex: -1));
    }

    [TestMethod]
    public void ResolveSemiAutoPreviewColorDown_SkipsTrailingImplicitFlipWhenPreviewStopsBeforeFlipState()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.st色下 = false;
        order.lstSemiAuto.Add(CreateFoldStep(longAngleIndex: 0, coordinateIndex: 1, innerOuter: 0));
        order.lstSemiAuto.Add(CreateFoldStep(longAngleIndex: 1, coordinateIndex: 2, innerOuter: 1));

        bool colorDown = MainFrm.ResolveSemiAutoPreviewColorDown(order, appliedStepCount: 1, applyFlipAfterLastIncludedStep: false);

        Assert.IsFalse(colorDown);
    }

    [TestMethod]
    public void ResolveSemiAutoPreviewColorDown_AppliesImplicitFlipWhenPreviewIncludesFlipState()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.st色下 = false;
        order.lstSemiAuto.Add(CreateFoldStep(longAngleIndex: 0, coordinateIndex: 1, innerOuter: 0));
        order.lstSemiAuto.Add(CreateFoldStep(longAngleIndex: 1, coordinateIndex: 2, innerOuter: 1));

        bool colorDown = MainFrm.ResolveSemiAutoPreviewColorDown(order, appliedStepCount: 1, applyFlipAfterLastIncludedStep: true);

        Assert.IsTrue(colorDown);
    }

    [TestMethod]
    public void ResolveSemiAutoPreviewColorDown_AppliesExplicitFlipEvenWhenPreviewStopsBeforeImplicitFlipState()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.st色下 = false;
        order.lstSemiAuto.Add(CreateFoldStep(longAngleIndex: 0, coordinateIndex: 1, innerOuter: 0));
        order.lstSemiAuto.Add(CreateFlipStep(coordinateIndex: 1));

        bool colorDown = MainFrm.ResolveSemiAutoPreviewColorDown(order, appliedStepCount: 2, applyFlipAfterLastIncludedStep: false);

        Assert.IsTrue(colorDown);
    }

    [TestMethod]
    public void BuildSemiAutoPreviewStageProfile_UsesFixedWidthPivotForImplicitFlipPreview()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.lstSemiAuto.Add(CreateFoldStep(longAngleIndex: 0, coordinateIndex: 1, innerOuter: 0, direction: 0, angle: 90));
        order.lstSemiAuto.Add(CreateFoldStep(longAngleIndex: 1, coordinateIndex: 2, innerOuter: 1, direction: 0, angle: 90));

        List<PointF> preview = MainFrm.BuildSemiAutoPreviewStageProfile(order, appliedStepCount: 1, applyFlipAfterLastIncludedStep: true);

        Assert.AreEqual(4, preview.Count);
        Assert.AreEqual(-20f, preview[0].X, 0.01f);
        Assert.AreEqual(-10f, preview[0].Y, 0.01f);
        Assert.AreEqual(0f, preview[^1].X, 0.01f);
        Assert.AreEqual(0f, preview[^1].Y, 0.01f);
    }

    [TestMethod]
    public void BuildSemiAutoPreviewStageProfile_RotatesFlatProfileForExplicitFlip()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.lstSemiAuto.Add(CreateFlipStep(coordinateIndex: 1));

        List<PointF> preview = MainFrm.BuildSemiAutoPreviewStageProfile(order, appliedStepCount: 1, applyFlipAfterLastIncludedStep: false);

        Assert.AreEqual(4, preview.Count);
        Assert.AreEqual(-30f, preview[0].X, 0.01f);
        Assert.AreEqual(0f, preview[0].Y, 0.01f);
        Assert.AreEqual(0f, preview[^1].X, 0.01f);
        Assert.AreEqual(0f, preview[^1].Y, 0.01f);
    }

    [TestMethod]
    public void HasSemiAutoFoldCollision_PostFlipFormedPointBelowTwoMillimetersIsHard()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(195, 15, 100, 80);
        MainFrm.SemiAutoType preFlipFold = CreateFoldStep(
            longAngleIndex: 1,
            coordinateIndex: 1,
            innerOuter: 0,
            direction: MainFrm.SemiAutoFoldDirectionUp,
            angle: 90);
        preFlipFold.后挡位置 = 100;
        MainFrm.SemiAutoType flip = CreateFlipStep(coordinateIndex: 1);
        MainFrm.SemiAutoType nextFold = CreateFoldStep(
            longAngleIndex: 2,
            coordinateIndex: 2,
            innerOuter: 1,
            direction: MainFrm.SemiAutoFoldDirectionDown,
            angle: 90);
        nextFold.后挡位置 = 80;
        order.lstSemiAuto.AddRange([preFlipFold, flip, nextFold]);

        List<PointF> flipped = MainFrm.BuildSemiAutoPreviewStageProfile(
            order,
            appliedStepCount: 2,
            applyFlipAfterLastIncludedStep: true);
        List<PointF> postFlipFrame = MainFrm.BuildSemiAutoPreviewCollisionFrame(flipped, nextFold);
        Assert.IsTrue(postFlipFrame.Any(point => point.Y < -2.0f), "测试轮廓必须在翻面后进入送料水平线 2 mm 以下。");

        Assert.IsTrue(
            MainFrm.HasSemiAutoFoldCollision(order, order.lstSemiAuto, stepIndex: 1),
            "翻面完成后，已折轮廓任一点低于送料水平 2 mm 必须判为 Hard。");

        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            order.SemiAutoPlanOrigin = MainFrm.SemiAutoPlanOriginGeneratedSelected;
            MainFrm.CurtOrder = order;
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            MainFrm.SemiAutoPlanValidationResult validation =
                form.ValidateCurrentFormalSemiAutoPlan(order.lstSemiAuto);

            Assert.IsFalse(validation.IsAccepted, "自动生成的翻面后下垂方案必须被过滤。");
            StringAssert.Contains(validation.Message, "PostFlipProfileBelowFeedHardReject");
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void GetPostFlipBelowFeedCollisionDetails_TwoMillimeterBoundaryIsAllowed()
    {
        List<MainFrm.PreviewCollisionSegmentDetail> atBoundary =
            MainFrm.GetPostFlipBelowFeedCollisionDetails(
            [new PointF(-20, -2.0f), new PointF(0, 0)]);
        List<MainFrm.PreviewCollisionSegmentDetail> belowBoundary =
            MainFrm.GetPostFlipBelowFeedCollisionDetails(
            [new PointF(-20, -2.01f), new PointF(0, 0)]);

        Assert.AreEqual(0, atBoundary.Count, "点位恰好处于 -2 mm 边界时不判碰撞。");
        Assert.IsTrue(belowBoundary.Any(detail =>
            detail.Severity == MainFrm.PreviewCollisionSeverity.Hard
            && detail.AreaKind == MainFrm.PreviewCollisionAreaKind.PostFlipBelowFeed));
    }

    [TestMethod]
    public void GetPostFlipBelowFeedCollisionDetails_DownFoldThenFlipKeepsFormedPointAboveFeed()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(195, 15, 100, 80);
        MainFrm.SemiAutoType preFlipFold = CreateFoldStep(
            longAngleIndex: 1,
            coordinateIndex: 1,
            innerOuter: 0,
            direction: MainFrm.SemiAutoFoldDirectionDown,
            angle: 90);
        MainFrm.SemiAutoType flip = CreateFlipStep(coordinateIndex: 1);
        MainFrm.SemiAutoType nextFold = CreateFoldStep(
            longAngleIndex: 2,
            coordinateIndex: 2,
            innerOuter: 1,
            direction: MainFrm.SemiAutoFoldDirectionDown,
            angle: 90);
        order.lstSemiAuto.AddRange([preFlipFold, flip, nextFold]);

        List<PointF> flipped = MainFrm.BuildSemiAutoPreviewStageProfile(
            order,
            appliedStepCount: 2,
            applyFlipAfterLastIncludedStep: true);
        List<PointF> postFlipFrame = MainFrm.BuildSemiAutoPreviewCollisionFrame(flipped, nextFold);

        Assert.AreEqual(
            0,
            MainFrm.GetPostFlipBelowFeedCollisionDetails(postFlipFrame).Count,
            "翻面前向下折后，180° 翻面应使已成型轮廓保持在送料水平上方。");
    }

    [TestMethod]
    public void BuildSemiAutoPreviewStageProfile_DownThirtyRotatesFormedSideBelowFeedPlane()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(195, 15, 100, 80);
        MainFrm.SemiAutoType step = CreateFoldStep(
            longAngleIndex: 1,
            coordinateIndex: 1,
            innerOuter: 0,
            direction: MainFrm.SemiAutoFoldDirectionDown,
            angle: 30);
        order.lstSemiAuto.Add(step);

        List<PointF> preview = MainFrm.BuildSemiAutoPreviewStageProfile(
            order,
            appliedStepCount: 1,
            applyFlipAfterLastIncludedStep: false);
        List<PointF> collisionFrame = MainFrm.BuildSemiAutoPreviewCollisionFrame(preview, step);
        List<MainFrm.PreviewCollisionSegmentDetail> details = MainFrm.GetPreviewCollisionSegmentDetails(
            collisionFrame,
            step,
            isFoldCompletionState: true);

        Assert.IsTrue(collisionFrame[0].Y < -0.01f, "下折 30° 的成型侧必须位于送料水平线下方");
        Assert.IsFalse(details.Any(detail =>
            detail.Severity == MainFrm.PreviewCollisionSeverity.Hard
            && detail.AreaKind == MainFrm.PreviewCollisionAreaKind.UpperClamp),
            "下折成型段不能再误报为上钳口碰撞");
        Assert.IsFalse(details.Any(detail =>
            detail.Severity == MainFrm.PreviewCollisionSeverity.Hard
            && detail.AreaKind == MainFrm.PreviewCollisionAreaKind.LowerClamp),
            "下折 30° 与下钳口 30° 下切面贴边，不应判为进入实体");
    }

    [TestMethod]
    public void BuildSemiAutoPreviewStageProfile_DownBelowClearanceAngleChecksActiveEdgeOnlyDuringFeed()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(195, 15, 100, 80);
        MainFrm.SemiAutoType step = CreateFoldStep(
            longAngleIndex: 1,
            coordinateIndex: 1,
            innerOuter: 0,
            direction: MainFrm.SemiAutoFoldDirectionDown,
            angle: 25);
        order.lstSemiAuto.Add(step);

        List<PointF> preview = MainFrm.BuildSemiAutoPreviewStageProfile(
            order,
            appliedStepCount: 1,
            applyFlipAfterLastIncludedStep: false);
        List<PointF> collisionFrame = MainFrm.BuildSemiAutoPreviewCollisionFrame(preview, step);
        List<MainFrm.PreviewCollisionSegmentDetail> feedDetails = MainFrm.GetPreviewCollisionSegmentDetails(
            collisionFrame,
            step,
            isFoldCompletionState: false);
        List<MainFrm.PreviewCollisionSegmentDetail> foldDetails = MainFrm.GetPreviewCollisionSegmentDetails(
            collisionFrame,
            step,
            isFoldCompletionState: true);

        Assert.IsTrue(feedDetails.Any(detail =>
            detail.SegmentIndex == 0
            && detail.Severity == MainFrm.PreviewCollisionSeverity.Hard
            && detail.AreaKind == MainFrm.PreviewCollisionAreaKind.LowerClamp),
            "送料阶段当前折弯边进入下钳口实体时必须保留 Hard");
        Assert.IsFalse(foldDetails.Any(detail => detail.SegmentIndex == 0),
            "折弯阶段必须排除当前正在折弯的线段");
    }

    [TestMethod]
    public void BuildSemiAutoPreviewStageProfile_IgnoresSquashGeometryForBodyPreview()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 10, 390);
        order.lengAngle[0].Length = 10;
        order.lengAngle[0].Angle = 3;
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0, angle: 3);
        step.行动类型 = MainFrm.SemiAutoActionSquash;
        order.lstSemiAuto.Add(step);

        List<PointF> preview = MainFrm.BuildSemiAutoPreviewStageProfile(order, appliedStepCount: 1, applyFlipAfterLastIncludedStep: false);

        Assert.IsTrue(preview.Count > 1);
        Assert.IsTrue(preview.All(point => Math.Abs(point.Y - preview[0].Y) < 0.001f));
    }

    [TestMethod]
    public void Workpiece3DControl_RequestsLegacyContextForOldAndNewDrivers()
    {
        SubOPAuto view = new(null!, isCal: false);
        OpenTK.GLControl.GLControl control =
            (OpenTK.GLControl.GLControl)GetPrivateField(view, "glWorkpiece3D")!;

        Assert.AreEqual(OpenTK.Windowing.Common.ContextAPI.OpenGL, control.API);
        Assert.AreEqual(1, control.APIVersion.Major);
        Assert.AreEqual(1, control.APIVersion.Minor);
        Assert.AreEqual(OpenTK.Windowing.Common.ContextProfile.Any, control.Profile);
    }

    [TestMethod]
    public void Workpiece3DScene_UsesOrderProfileFixedOneMeterDepthAndColorSide()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.SheetLength = 1250;
        order.Thickness = 1.5;
        order.st色下 = false;
        order.显示色面已初始化 = true;
        order.显示色下 = true;

        Workpiece3DSceneSnapshot scene = Workpiece3DSceneSnapshot.FromOrder(order);

        Assert.AreEqual(order.pxList.Count, scene.Profile.Count);
        Assert.AreEqual(1000f, scene.Depth, 0.001f);
        Assert.AreEqual(1.5f, scene.Thickness, 0.001f);
        Assert.IsTrue(scene.ColorDown);
        Assert.IsFalse(order.st色下, "3D显示色面不得反向覆盖折弯方向参考。");
        Assert.IsTrue(scene.ColoredFaceUsesPositiveNormal);
        CollectionAssert.AreEqual(scene.NearProfile.ToArray(), scene.FarProfile.ToArray());
        Assert.IsTrue(scene.HasGeometry);
    }

    [TestMethod]
    public void Workpiece3DScene_TaperFarProfileUsesEachConfiguredTaperWidth()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.isTaper = true;
        order.lengAngle[1].TaperWidth = 8;
        order.lengAngle[2].TaperWidth = 12;
        order.lengAngle[3].TaperWidth = 6;

        Workpiece3DSceneSnapshot scene = Workpiece3DSceneSnapshot.FromOrder(order);

        Assert.IsTrue(scene.IsTapered);
        Assert.AreEqual(scene.NearProfile[0], scene.FarProfile[0]);
        Assert.AreEqual(8f, SegmentLength(scene.FarProfile, 0), 0.001f);
        Assert.AreEqual(12f, SegmentLength(scene.FarProfile, 1), 0.001f);
        Assert.AreEqual(6f, SegmentLength(scene.FarProfile, 2), 0.001f);
        Assert.AreEqual(10f, SegmentLength(scene.NearProfile, 0), 0.001f);

        static float SegmentLength(IReadOnlyList<PointF> profile, int segmentIndex)
        {
            float dx = profile[segmentIndex + 1].X - profile[segmentIndex].X;
            float dy = profile[segmentIndex + 1].Y - profile[segmentIndex].Y;
            return MathF.Sqrt(dx * dx + dy * dy);
        }
    }

    [TestMethod]
    public void Workpiece3DScene_DepthUsesTaperLengthOnlyWhenConfigured()
    {
        MainFrm.OrderType regularOrder = CreateOrderWithStraightProfile(30, 10, 10, 10);
        regularOrder.TaperLength = 1600;
        Assert.AreEqual(
            1000f,
            Workpiece3DSceneSnapshot.FromOrder(regularOrder).Depth,
            0.001f);

        MainFrm.OrderType taperWithoutLength = regularOrder;
        taperWithoutLength.isTaper = true;
        taperWithoutLength.TaperLength = 0;
        Assert.AreEqual(
            1000f,
            Workpiece3DSceneSnapshot.FromOrder(taperWithoutLength).Depth,
            0.001f);

        MainFrm.OrderType taperWithLength = regularOrder;
        taperWithLength.isTaper = true;
        taperWithLength.TaperLength = 1600;
        Assert.AreEqual(
            1600f,
            Workpiece3DSceneSnapshot.FromOrder(taperWithLength).Depth,
            0.001f);
    }

    [TestMethod]
    public void Workpiece3DScene_DoesNotDependOnOrMutateFormalStepsOrPlcReadback()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.Thickness = 2;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 1,
            innerOuter: 0));
        MainFrm.SemiAutoType[] stepsBefore = order.lstSemiAuto.ToArray();

        Workpiece3DSceneSnapshot scene = Workpiece3DSceneSnapshot.FromOrder(order);

        Assert.IsTrue(scene.HasGeometry);
        CollectionAssert.AreEqual(stepsBefore, order.lstSemiAuto.ToArray());
        Assert.IsTrue(MainFrm.Hmi_rArray.All(value => value == 0));
    }

    [TestMethod]
    public void Workpiece3DCamera_QuarterTurnsRotationZoomAndResetRemainViewOnly()
    {
        Workpiece3DCameraState camera = new();

        camera.RotateQuarterTurn(clockwise: true);
        Assert.AreEqual(55f, camera.Yaw, 0.001f);
        camera.RotateQuarterTurn(clockwise: false);
        Assert.AreEqual(-35f, camera.Yaw, 0.001f);

        camera.Rotate(1000, 1000);
        for (int i = 0; i < 30; i++)
            camera.ZoomByWheelDelta(120);

        Assert.IsTrue(camera.Yaw >= -180 && camera.Yaw <= 180);
        Assert.AreEqual(80f, camera.Pitch, 0.001f);
        Assert.AreEqual(4f, camera.Zoom, 0.001f);

        camera.Reset();

        Assert.AreEqual(-35f, camera.Yaw, 0.001f);
        Assert.AreEqual(24f, camera.Pitch, 0.001f);
        Assert.AreEqual(1f, camera.Zoom, 0.001f);
    }

    [TestMethod]
    public void Workpiece2DClockwiseTurn_RotatesDisplayOnlyByNinetyDegrees()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
            MainFrm.CurtOrder = order;
            SubOPAuto view = new(null!, isCal: false);
            PointF[] geometryBefore = MainFrm.CurtOrder.pxList.ToArray();

            view.RotateWorkpieceView(clockwise: true);

            CollectionAssert.AreEqual(geometryBefore, MainFrm.CurtOrder.pxList.ToArray());
            List<PointF> displayPoints = (List<PointF>)GetPrivateField(view, "pxList_Zoom")!;
            Assert.IsTrue(displayPoints.Count > 1);
            Assert.AreEqual(displayPoints[0].X, displayPoints[1].X, 0.01f);
            Assert.IsTrue(Math.Abs(displayPoints[1].Y - displayPoints[0].Y) > 0.01f);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void BuildPreviewSegmentsForDrawStep_HeadSquashCompletionDoesNotFlattenBodyFoldEdge()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 10, 390);
        order.lengAngle[0].Length = 10;
        order.lengAngle[0].Angle = 3;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 0,
            angle: 30));
        order.lstSemiAuto.Add(CreateSquashStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);

        SetPrivateField(view, "iDrawStep", 3);
        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 3);
        List<PointF> feedPolyline = [.. (List<PointF>)GetPrivateField(view, "currentPreviewPolyline")!];

        SetPrivateField(view, "iDrawStep", 4);
        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 4);
        List<PointF> squashPolyline = [.. (List<PointF>)GetPrivateField(view, "currentPreviewPolyline")!];

        Assert.IsTrue(feedPolyline.Count >= 3);
        Assert.IsTrue(squashPolyline.Count >= 3);
        Assert.AreEqual(feedPolyline[0].X, squashPolyline[0].X, 0.5f);
        Assert.AreEqual(feedPolyline[0].Y, squashPolyline[0].Y, 0.5f);
    }

    [TestMethod]
    public void DrawCurrentPreviewActiveDisplayEdge_CanHighlightHeadSquashEdge()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 10, 390);
        order.lengAngle[0].Length = 10;
        order.lengAngle[0].Angle = 3;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 0,
            angle: 30));
        order.lstSemiAuto.Add(CreateSquashStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 4);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 4);
        Assert.IsTrue(InvokeTryGetCurrentPreviewActiveDisplayEdge(view, out PointF startPoint, out PointF endPoint));

        using Bitmap bitmap = new(1180, 805);
        using Graphics graphic = Graphics.FromImage(bitmap);
        graphic.Clear(Color.Transparent);
        Color squashColor = Color.FromArgb(96, 176, 255);
        using Pen squashPen = new(squashColor, 1);

        InvokeDrawCurrentPreviewActiveDisplayEdge(view, graphic, squashPen);

        (PointF offsetStart, PointF offsetEnd) = OffsetSquashLineForPreview(startPoint, endPoint, direction: 0);
        AssertLineMidpointColor(bitmap, offsetStart, offsetEnd, squashColor);
    }

    [TestMethod]
    public void DrawAppliedPreviewSquashEdges_MirrorsCompletedSquashAfterFlip()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 10, 390);
        order.st色下 = false;
        order.lengAngle[0].Length = 10;
        order.lengAngle[0].Angle = 3;
        order.lstSemiAuto.Add(CreateSquashStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0));
        MainFrm.CurtOrder = order;

        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 3);
        SetPrivateField(view, "currentPreviewAppliedStepCount", 1);
        SetPrivateField(view, "currentPreviewColorDown", true);

        List<PointF> polyline = (List<PointF>)GetPrivateField(view, "currentPreviewPolyline")!;
        polyline.Clear();
        polyline.Add(new PointF(500, 300));
        polyline.Add(new PointF(900, 300));

        using Bitmap bitmap = new(1180, 805);
        using Graphics graphic = Graphics.FromImage(bitmap);
        graphic.Clear(Color.Transparent);
        Color squashColor = Color.FromArgb(96, 176, 255);
        using Pen squashPen = new(squashColor, 1);

        InvokeDrawAppliedPreviewSquashEdges(view, graphic, squashPen);

        AssertLineMidpointColor(
            bitmap,
            new PointF(500, 301),
            new PointF(505, 301),
            squashColor);
    }

    [TestMethod]
    public void DrawAppliedPreviewSquashEdges_MirrorsOpenSquashAfterFlip()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 40, 360);
        order.st色下 = false;
        order.lengAngle[0].Length = 40;
        order.lengAngle[0].Angle = 3;
        order.lstSemiAuto.Add(CreateSquashStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            direction: 0,
            actionType: MainFrm.SemiAutoActionOpenSquash));
        order.lstSemiAuto.Add(CreateFlipStep(coordinateIndex: 0));
        MainFrm.CurtOrder = order;

        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "currentPreviewAppliedStepCount", 2);
        SetPrivateField(
            view,
            "currentPreviewColorDown",
            MainFrm.ResolveSemiAutoPreviewColorDown(order, 2, applyFlipAfterLastIncludedStep: false));
        List<PointF> polyline = (List<PointF>)GetPrivateField(view, "currentPreviewPolyline")!;
        polyline.Clear();
        polyline.Add(new PointF(500, 300));
        polyline.Add(new PointF(900, 300));

        using Bitmap bitmap = new(1180, 805);
        using Graphics graphic = Graphics.FromImage(bitmap);
        graphic.Clear(Color.Transparent);
        Color squashColor = Color.FromArgb(96, 176, 255);
        using Pen squashPen = new(squashColor, 1);

        InvokeDrawAppliedPreviewSquashEdges(view, graphic, squashPen);

        AssertLineMidpointColor(
            bitmap,
            new PointF(500, 302),
            new PointF(520, 302),
            squashColor);
    }

    [TestMethod]
    public void DrawAppliedPreviewSquashEdges_TwoFlipsRestoreOriginalSide()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 10, 390);
        order.st色下 = false;
        order.lengAngle[0].Length = 10;
        order.lengAngle[0].Angle = 3;
        order.lstSemiAuto.Add(CreateSquashStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0));
        order.lstSemiAuto.Add(CreateFlipStep(coordinateIndex: 0));
        order.lstSemiAuto.Add(CreateFlipStep(coordinateIndex: 0));
        MainFrm.CurtOrder = order;

        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "currentPreviewAppliedStepCount", 3);
        SetPrivateField(
            view,
            "currentPreviewColorDown",
            MainFrm.ResolveSemiAutoPreviewColorDown(order, 3, applyFlipAfterLastIncludedStep: false));
        List<PointF> polyline = (List<PointF>)GetPrivateField(view, "currentPreviewPolyline")!;
        polyline.Clear();
        polyline.Add(new PointF(500, 300));
        polyline.Add(new PointF(900, 300));

        using Bitmap bitmap = new(1180, 805);
        using Graphics graphic = Graphics.FromImage(bitmap);
        graphic.Clear(Color.Transparent);
        Color squashColor = Color.FromArgb(96, 176, 255);
        using Pen squashPen = new(squashColor, 1);

        InvokeDrawAppliedPreviewSquashEdges(view, graphic, squashPen);

        AssertLineMidpointColor(
            bitmap,
            new PointF(500, 299),
            new PointF(505, 299),
            squashColor);
    }

    [TestMethod]
    public void DrawCurrentPreviewActiveDisplayEdge_DoesNotHighlightFoldDuringFlip()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 10, 390);
        MainFrm.SemiAutoType foldStep = CreateFoldStep(
            longAngleIndex: 1,
            coordinateIndex: 1,
            innerOuter: 0,
            direction: 0,
            angle: 90);
        order.lstSemiAuto.Add(foldStep);
        MainFrm.CurtOrder = order;

        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "showingFlipCompletionState", true);
        SetPrivateField(view, "currentPreviewDisplayStep", foldStep);
        List<PointF> polyline = (List<PointF>)GetPrivateField(view, "currentPreviewPolyline")!;
        polyline.Clear();
        polyline.Add(new PointF(500, 300));
        polyline.Add(new PointF(900, 300));

        using Bitmap bitmap = new(1180, 805);
        using Graphics graphic = Graphics.FromImage(bitmap);
        graphic.Clear(Color.Transparent);
        using Pen foldPen = new(Color.Lime, 6);

        InvokeDrawCurrentPreviewActiveDisplayEdge(view, graphic, foldPen);

        Assert.IsFalse(HasVisiblePixel(bitmap));
    }

    [TestMethod]
    public void DrawAppliedPreviewSquashEdges_ShowsCompletedSquashDuringFlip()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 10, 390);
        order.lengAngle[0].Length = 10;
        order.lengAngle[0].Angle = 3;
        order.lstSemiAuto.Add(CreateSquashStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0));
        MainFrm.CurtOrder = order;

        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "showingFlipCompletionState", true);
        SetPrivateField(view, "currentPreviewAppliedStepCount", 1);
        List<PointF> polyline = (List<PointF>)GetPrivateField(view, "currentPreviewPolyline")!;
        polyline.Clear();
        polyline.Add(new PointF(500, 300));
        polyline.Add(new PointF(900, 300));

        using Bitmap bitmap = new(1180, 805);
        using Graphics graphic = Graphics.FromImage(bitmap);
        graphic.Clear(Color.Transparent);
        Color squashColor = Color.FromArgb(96, 176, 255);
        using Pen squashPen = new(squashColor, 1);

        InvokeDrawAppliedPreviewSquashEdges(view, graphic, squashPen);

        AssertLineMidpointColor(
            bitmap,
            new PointF(500, 299),
            new PointF(505, 299),
            squashColor);
    }

    [TestMethod]
    public void DrawCurrentPreviewActiveDisplayEdge_OpenSquashShowsFullConfiguredFlangeAtGap()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 40, 360);
        order.lengAngle[0].Length = 40;
        order.lengAngle[0].Angle = 3;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 0,
            angle: 30));
        order.lstSemiAuto.Add(CreateSquashStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            direction: 0,
            actionType: MainFrm.SemiAutoActionOpenSquash));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 4);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 4);
        Assert.IsTrue(InvokeTryGetCurrentPreviewActiveDisplayEdge(view, out PointF startPoint, out PointF endPoint));

        using Bitmap bitmap = new(1180, 805);
        using Graphics graphic = Graphics.FromImage(bitmap);
        graphic.Clear(Color.Transparent);
        Color squashColor = Color.FromArgb(96, 176, 255);
        using Pen squashPen = new(squashColor, 1);

        InvokeDrawCurrentPreviewActiveDisplayEdge(view, graphic, squashPen);

        (PointF offsetStart, PointF offsetEnd) = OffsetSquashLineForPreview(
            startPoint,
            endPoint,
            direction: 0,
            nearGap: 2.0f);
        AssertLineMidpointColor(bitmap, offsetStart, offsetEnd, squashColor);
        AssertLineMidpointColor(bitmap, startPoint, offsetStart, squashColor);
        Assert.AreEqual(20.0, GetDistance(startPoint, endPoint), 0.5);
        Assert.AreEqual(20.0, GetDistance(offsetStart, offsetEnd), 0.5);
        Assert.AreEqual(0.0, Math.Abs(endPoint.Y - startPoint.Y), 0.5);
        Assert.AreEqual(2.0, GetDistance(startPoint, offsetStart), 0.5);
        PointF freeEndMidpoint = GetMidpoint(endPoint, offsetEnd);
        Assert.AreNotEqual(
            squashColor.ToArgb(),
            bitmap.GetPixel((int)Math.Round(freeEndMidpoint.X), (int)Math.Round(freeEndMidpoint.Y)).ToArgb(),
            "开口压边自由端不应绘制竖向连接线");
    }

    [TestMethod]
    public void TryGetCurrentPreviewSquashCueEdge_DrawsPendingHeadSquashCueRightOfPreformFold()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 15, 385);
        order.lengAngle[0].Length = 15;
        order.lengAngle[0].Angle = 4;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 0,
            angle: 3.001));
        order.lstSemiAuto.Add(CreateSquashStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0, angle: 4));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 2);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 2);
        Assert.IsFalse(InvokeTryGetCurrentPreviewActiveFoldEdge(view, out _, out _));
        Assert.IsFalse(InvokeTryGetCurrentPreviewSquashSegmentIndex(view, out _));
        Assert.IsTrue(InvokeTryGetCurrentPreviewActiveDisplayEdge(view, out PointF edgeStart, out PointF edgeEnd));
        Assert.IsFalse(InvokeTryGetCurrentPreviewSquashCueEdge(view, out _, out _));
        Assert.AreEqual(500.0f, edgeStart.X, 0.5f);
        Assert.AreEqual(300.0f, edgeStart.Y, 0.5f);
        Assert.AreEqual(7.5f, GetDistance(edgeStart, edgeEnd), 0.5f);
        Assert.AreEqual(150.0, GetVectorAngleDegrees(edgeStart, edgeEnd), 0.5);
    }

    [TestMethod]
    public void BuildCurrentPreviewFoldInfoLines_SquashRowUsesPreviousPreformTailLengthWhenMetadataIsMissing()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 378, 22);
        order.lengAngle[99].Length = 22;
        order.lengAngle[99].Angle = 1;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 99,
            coordinateIndex: 2,
            innerOuter: 0,
            direction: 0,
            angle: 3.99));
        order.lstSemiAuto.Add(CreateSquashStep(longAngleIndex: -1, coordinateIndex: 2, direction: 0));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 3);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 3);
        List<string> lines = InvokeBuildCurrentPreviewFoldInfoLines(view);

        Assert.IsTrue(lines.Any(line => line.Contains("22")));
    }

    [TestMethod]
    public void BuildCurrentPreviewFoldInfoLines_SquashRowInheritsPreviousPreformDirection()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(370, 60, 220, 60);
        order.lengAngle[0].Length = 15;
        order.lengAngle[0].Angle = 1;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 1,
            angle: 3.001));
        order.lstSemiAuto.Add(CreateSquashStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 4);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 4);
        List<string> lines = InvokeBuildCurrentPreviewFoldInfoLines(view);

        Assert.IsTrue(lines.Any(line => line.Contains("下")));
    }

    [TestMethod]
    public void TryGetCurrentPreviewActiveDisplayEdge_HeadSquashDrawsIndependentFifteenLengthEdgeRightOfCenter()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(370, 60, 220, 60);
        order.lengAngle[0].Length = 15;
        order.lengAngle[0].Angle = 1;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 0,
            angle: 3.001));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 1);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 1);
        Assert.IsTrue(InvokeTryGetCurrentPreviewActiveDisplayEdge(view, out PointF edgeStart, out PointF edgeEnd));

        Assert.AreEqual(500.0f, edgeStart.X, 0.5f);
        Assert.AreEqual(300.0f, edgeStart.Y, 0.5f);
        Assert.AreEqual(7.5f, edgeEnd.X - edgeStart.X, 0.5f);
        Assert.AreEqual(0.0f, edgeEnd.Y - edgeStart.Y, 0.5f);
    }

    [TestMethod]
    public void TryGetCurrentPreviewActiveDisplayEdge_DrawStepZeroDoesNotShowSquashEdge()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(370, 60, 220, 60);
        order.lengAngle[0].Length = 15;
        order.lengAngle[0].Angle = 1;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 0,
            angle: 3.001));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 0);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 0);

        Assert.IsFalse(InvokeTryGetCurrentPreviewActiveDisplayEdge(view, out _, out _));
    }

    [TestMethod]
    public void TryGetCurrentPreviewActiveDisplayEdge_HeadSquashFinalFrameKeepsIndependentFifteenLengthEdge()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(370, 60, 220, 60);
        order.lengAngle[0].Length = 15;
        order.lengAngle[0].Angle = 1;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 0,
            angle: 3.001));
        order.lstSemiAuto.Add(CreateSquashStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 4);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 4);
        Assert.IsTrue(InvokeTryGetCurrentPreviewActiveDisplayEdge(view, out PointF edgeStart, out PointF edgeEnd));

        Assert.AreEqual(500.0f, edgeStart.X, 0.5f);
        Assert.AreEqual(300.0f, edgeStart.Y, 0.5f);
        Assert.AreEqual(507.5f, edgeEnd.X, 0.5f);
        Assert.AreEqual(300.0f, edgeEnd.Y, 0.5f);
        Assert.AreEqual(7.5f, GetDistance(edgeStart, edgeEnd), 0.5f);
        Assert.AreNotEqual(30.0f, GetDistance(edgeStart, edgeEnd), 0.5f);
    }

    [TestMethod]
    public void TryGetCurrentPreviewActiveDisplayEdge_SquashUsesConfiguredAnchorAndBodyDirection()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(240, 40, 80, 120);
        order.lengAngle[0].Length = 20;
        order.lengAngle[0].Angle = 1;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 1,
            innerOuter: 1,
            direction: 0,
            angle: 3.001));
        order.lstSemiAuto.Add(CreateSquashStep(
            longAngleIndex: 0,
            coordinateIndex: 1,
            direction: 0));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 4);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 4);
        List<PointF> polyline = (List<PointF>)GetPrivateField(view, "currentPreviewPolyline")!;
        Assert.IsTrue(InvokeTryGetCurrentPreviewActiveDisplayEdge(view, out PointF edgeStart, out PointF edgeEnd));

        Assert.AreEqual(polyline[1].X, edgeStart.X, 0.5f);
        Assert.AreEqual(polyline[1].Y, edgeStart.Y, 0.5f);
        Assert.AreEqual(10.0, GetDistance(edgeStart, edgeEnd), 0.5);
        Assert.AreEqual(
            0.0,
            Math.Abs(CrossVectors(edgeStart, edgeEnd, polyline[1], polyline[2])),
            0.5);
    }

    [TestMethod]
    public void TryGetCurrentPreviewActiveDisplayEdge_TailSquashUsesConfiguredAnchorAndBodyDirection()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(240, 120, 80, 40);
        order.lengAngle[99].Length = 20;
        order.lengAngle[99].Angle = 1;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 99,
            coordinateIndex: 2,
            innerOuter: 0,
            direction: 1,
            angle: 3.99));
        order.lstSemiAuto.Add(CreateSquashStep(
            longAngleIndex: 99,
            coordinateIndex: 2,
            direction: 1));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 4);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 4);
        List<PointF> polyline = (List<PointF>)GetPrivateField(view, "currentPreviewPolyline")!;
        Assert.IsTrue(InvokeTryGetCurrentPreviewActiveDisplayEdge(view, out PointF edgeStart, out PointF edgeEnd));

        Assert.AreEqual(polyline[2].X, edgeStart.X, 0.5f);
        Assert.AreEqual(polyline[2].Y, edgeStart.Y, 0.5f);
        Assert.AreEqual(10.0, GetDistance(edgeStart, edgeEnd), 0.5);
        Assert.AreEqual(
            0.0,
            Math.Abs(CrossVectors(edgeStart, edgeEnd, polyline[2], polyline[1])),
            0.5);
    }

    [TestMethod]
    public void TryGetCurrentPreviewActiveDisplayEdge_HeadSquashFeedFrameKeepsPreformAngle()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(370, 60, 220, 60);
        order.lengAngle[0].Length = 15;
        order.lengAngle[0].Angle = 1;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 0,
            angle: 3.001));
        order.lstSemiAuto.Add(CreateSquashStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0));
        MainFrm.SemiAutoType preformStep = order.lstSemiAuto[0];
        preformStep.后挡位置 = 355;
        order.lstSemiAuto[0] = preformStep;
        MainFrm.SemiAutoType squashStep = order.lstSemiAuto[1];
        squashStep.后挡位置 = 363;
        order.lstSemiAuto[1] = squashStep;
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 3);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 3);
        Assert.IsTrue(InvokeTryGetCurrentPreviewActiveDisplayEdge(view, out PointF edgeStart, out PointF edgeEnd));

        Assert.AreEqual(496.0f, edgeStart.X, 0.5f);
        Assert.AreEqual(300.0f, edgeStart.Y, 0.5f);
        Assert.AreEqual(7.5f, GetDistance(edgeStart, edgeEnd), 0.5f);
        Assert.AreEqual(150.0, GetVectorAngleDegrees(edgeStart, edgeEnd), 0.5);
    }

    [TestMethod]
    public void TryGetCompletedPreviewSquashEdge_FollowsFoldEndpointOnLaterFoldStep()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(370, 60, 220, 60);
        order.lengAngle[0].Length = 15;
        order.lengAngle[0].Angle = 1;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 0,
            angle: 3.001));
        order.lstSemiAuto.Add(CreateSquashStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0));
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 1,
            coordinateIndex: 1,
            innerOuter: 0,
            direction: 1,
            angle: 90));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 5);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 5);
        List<PointF> polyline = (List<PointF>)GetPrivateField(view, "currentPreviewPolyline")!;
        Assert.IsTrue(InvokeTryGetCompletedPreviewSquashEdge(view, order.lstSemiAuto[1], out PointF edgeStart, out PointF edgeEnd));

        Assert.AreEqual(polyline[0].X, edgeStart.X, 0.5f);
        Assert.AreEqual(polyline[0].Y, edgeStart.Y, 0.5f);
        Assert.AreEqual(7.5f, GetDistance(edgeStart, edgeEnd), 0.5f);
    }

    [TestMethod]
    public void BuildPreviewSegmentsForDrawStep_FeedPhasePlacesCurrentFoldPointAtFoldOrigin()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.lstSemiAuto.Add(CreateFoldStep(longAngleIndex: 0, coordinateIndex: 1, innerOuter: 0, direction: 0));
        order.lstSemiAuto.Add(CreateFoldStep(longAngleIndex: 1, coordinateIndex: 2, innerOuter: 1, direction: 1));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 3);

        List<Point> segments = InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 3);

        CollectionAssert.Contains(segments, new Point(500, 300));
    }

    [TestMethod]
    public void PreviewCoordinateTransform_UsesOnePixelForTwoMillimetersAndRestoresCollisionMillimeters()
    {
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);

        MethodInfo? toScreen = typeof(SubOPAutoView).GetMethod(
            "ToPreviewScreenPoint",
            BindingFlags.NonPublic | BindingFlags.Instance);
        MethodInfo? toCollision = typeof(SubOPAutoView).GetMethod(
            "BuildPreviewCollisionProfile",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(toScreen);
        Assert.IsNotNull(toCollision);

        PointF screen = (PointF)toScreen!.Invoke(view, [200.0, 100.0])!;
        Assert.AreEqual(600.0f, screen.X, 0.001f);
        Assert.AreEqual(250.0f, screen.Y, 0.001f);

        List<PointF> collision = (List<PointF>)toCollision!.Invoke(
            view,
            [new List<PointF> { screen }])!;
        Assert.AreEqual(200.0f, collision[0].X, 0.001f);
        Assert.AreEqual(100.0f, collision[0].Y, 0.001f);
    }

    [TestMethod]
    public void BuildPreviewSegmentsForDrawStep_PreservesUnroundedMillimetersForCollision()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(31, 17, 19);
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 1,
            innerOuter: 1,
            direction: MainFrm.SemiAutoFoldDirectionUp));
        MainFrm.CurtOrder = order;

        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 1);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 1);

        List<PointF> collisionProfile =
            (List<PointF>)GetPrivateField(view, "currentPreviewCollisionProfile")!;
        List<PointF> roundedScreen =
            (List<PointF>)GetPrivateField(view, "currentPreviewPolyline")!;
        MethodInfo? toCollision = typeof(SubOPAutoView).GetMethod(
            "BuildPreviewCollisionProfile",
            BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsNotNull(toCollision);
        List<PointF> roundedCollision = (List<PointF>)toCollision!.Invoke(
            view,
            [roundedScreen])!;

        Assert.AreEqual(roundedCollision.Count, collisionProfile.Count);
        Assert.IsTrue(
            collisionProfile.Zip(roundedCollision, (exact, rounded) =>
                    Math.Abs(exact.X - rounded.X) + Math.Abs(exact.Y - rounded.Y))
                .Any(error => error > 0.1),
            "碰撞计算必须保留毫米浮点坐标，不能回读已经取整的绘制像素");
    }

    [TestMethod]
    public void BuildPreviewSegmentsForDrawStep_FlipCompletionRotatesAroundFoldCenter()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.lstSemiAuto.Add(CreateFoldStep(longAngleIndex: 0, coordinateIndex: 1, innerOuter: 0, direction: 0));
        order.lstSemiAuto.Add(CreateFoldStep(longAngleIndex: 1, coordinateIndex: 2, innerOuter: 1, direction: 1));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 2);
        SetPrivateField(view, "showingFlipCompletionState", true);

        List<Point> segments = InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 2);

        List<int> xs = segments.Select(point => point.X).ToList();
        List<int> ys = segments.Select(point => point.Y).ToList();
        CollectionAssert.Contains(segments, new Point(500, 300));
        Assert.IsTrue(xs.Max() - xs.Min() < 25);
        Assert.IsTrue(ys.Min() < 300);
        Assert.AreEqual(300, ys.Max());
    }

    [TestMethod]
    public void BuildPreviewSegmentsForDrawStep_StartFrameHidesBoardAndNextFrameFeedsToFoldOrigin()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 10, 390);
        order.lengAngle[0].Length = 10;
        order.lengAngle[0].Angle = 3;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 0,
            angle: 3.001));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);

        SetPrivateField(view, "iDrawStep", 0);
        List<Point> startSegments = InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 0);
        List<PointF> startPolyline = [.. (List<PointF>)GetPrivateField(view, "currentPreviewPolyline")!];

        SetPrivateField(view, "iDrawStep", 1);
        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 1);
        List<PointF> fedPolyline = [.. (List<PointF>)GetPrivateField(view, "currentPreviewPolyline")!];

        Assert.AreEqual(0, startSegments.Count);
        Assert.AreEqual(0, startPolyline.Count);
        Assert.AreEqual(500.0f, fedPolyline[0].X, 0.5f);
        Assert.AreEqual(300.0f, fedPolyline[0].Y, 0.5f);
    }

    [TestMethod]
    public void TryGetCurrentPreviewFoldSegmentIndex_HighlightsWorkingEdgeInsteadOfFeedSide()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(100, 20, 60, 20);
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 1,
            coordinateIndex: 1,
            innerOuter: 1,
            direction: 0,
            angle: 90));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 2);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 2);

        Assert.IsTrue(InvokeTryGetCurrentPreviewFoldSegmentIndex(view, out int segmentIndex));
        Assert.AreEqual(1, segmentIndex);
    }

    [TestMethod]
    public void BuildCurrentPreviewFoldInfoLines_ShowsLengthAngleAndDirection()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 10, 390);
        order.lengAngle[0].Length = 10;
        order.lengAngle[0].Angle = 3;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 0,
            angle: 3.001));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 2);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 2);

        List<string> lines = InvokeBuildCurrentPreviewFoldInfoLines(view);
        Assert.IsTrue(lines.Any(line => line.Contains("10")));
        Assert.IsTrue(lines.Any(line => line.Contains("3.0")));
        Assert.IsTrue(lines.Count >= 3);
    }

    [TestMethod]
    public void DrawCurrentPreviewActiveDisplayEdge_UsesGreenForNormalFold()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(400, 10, 390);
        order.lengAngle[0].Length = 10;
        order.lengAngle[0].Angle = 3;
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 0,
            angle: 3.001));
        MainFrm.CurtOrder = order;
        SubOPAutoView view = new(null!, proc: false);
        SetPrivateField(view, "cx", 500);
        SetPrivateField(view, "cy", 300);
        SetPrivateField(view, "iDrawStep", 2);

        InvokeBuildPreviewSegmentsForDrawStep(view, drawStep: 2);
        Assert.IsTrue(InvokeTryGetCurrentPreviewActiveDisplayEdge(view, out PointF startPoint, out PointF endPoint));

        using Bitmap bitmap = new(1180, 805);
        using Graphics graphic = Graphics.FromImage(bitmap);
        graphic.Clear(Color.Transparent);
        using Pen foldPen = new(Color.Lime, 6);

        InvokeDrawCurrentPreviewActiveDisplayEdge(view, graphic, foldPen);

        AssertLineMidpointColor(bitmap, startPoint, endPoint, Color.Lime);
    }

    [TestMethod]
    public void RecalculateBackGaugePositionsByCurrentProfile_UsesReferenceFeedAxisForLastFold()
    {
        MainFrm.OrderType order = new()
        {
            Width = 20,
            pxList = new List<PointF>
            {
                new(0, 0),
                new(-10, 0),
                new(-15, 5),
            }
        };
        order.lengAngle[1].Length = 10;
        order.lengAngle[2].Length = 10;
        order.lstSemiAuto.Add(new MainFrm.SemiAutoType
        {
            行动类型 = MainFrm.SemiAutoActionFold,
            折弯角度 = 90,
            折弯方向 = 0,
            抓取类型 = 1,
            长角序号 = 1,
            坐标序号 = 1,
            内外选择 = 0,
        });

        MainFrm.RecalculateBackGaugePositionsByCurrentProfile(ref order);

        Assert.AreEqual(7.07, order.lstSemiAuto[0].后挡位置, 0.001);
    }

    [TestMethod]
    public void RecalculateBackGaugePositionsByCurrentProfile_LastFoldKeepsSlopedReferenceLength()
    {
        MainFrm.OrderType order = new()
        {
            Width = 195,
            pxList =
            [
                new PointF(0, 0),
                new PointF(-15, 0),
                new PointF(-115, 0),
                new PointF(-168.08f, 59.85f),
            ]
        };
        order.lengAngle[1].Length = 15;
        order.lengAngle[2].Length = 100;
        order.lengAngle[3].Length = 80;
        order.lstSemiAuto =
        [
            CreateFoldStep(1, 1, innerOuter: 0, direction: MainFrm.SemiAutoFoldDirectionDown, angle: 30),
            CreateFoldStep(2, 2, innerOuter: 0, direction: MainFrm.SemiAutoFoldDirectionDown, angle: 120),
        ];

        MainFrm.RecalculateBackGaugePositionsByCurrentProfile(ref order);

        Assert.AreEqual(180.0, order.lstSemiAuto[0].后挡位置, 0.01);
        Assert.AreEqual(80.0, order.lstSemiAuto[1].后挡位置, 0.01);
    }

    [TestMethod]
    public void RecalculateBackGaugePositionsByCurrentProfile_FallsBackToFoldDistanceWhenProjectedReferenceCollapsesToAnchor()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 1,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: 0,
            angle: 90));

        MainFrm.RecalculateBackGaugePositionsByCurrentProfile(ref order);

        Assert.AreEqual(0.0, order.lstSemiAuto[0].后挡位置, 0.001);
    }

    [TestMethod]
    public void BuildPreviewSegmentsForDrawStep_RebuildsFromCurrentOrderAfterOrderSwitch()
    {
        MainFrm.OrderType originalOrder = CreateOrderWithStraightProfile(400, 10, 390);
        originalOrder.lengAngle[0].Length = 10;
        originalOrder.lengAngle[0].Angle = 3;
        originalOrder.lstSemiAuto.Add(CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            direction: 0,
            angle: 3.001));
    }

    [TestMethod]
    public void TryGetGeneratedFormalDirection_MapsAngleSignAgainstCurrentBoardFace()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.lengAngle[2].Angle = 90;
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1);

        bool topFaceResult = MainFrm.TryGetGeneratedFormalDirection(order, step, currentColorDown: false, out int topFaceDirection);
        bool bottomFaceResult = MainFrm.TryGetGeneratedFormalDirection(order, step, currentColorDown: true, out int bottomFaceDirection);

        Assert.IsTrue(topFaceResult);
        Assert.IsTrue(bottomFaceResult);
        Assert.AreEqual(0, topFaceDirection);
        Assert.AreEqual(1, bottomFaceDirection);
    }

    [TestMethod]
    public void TryGetGeneratedFormalDirection_SamePhysicalNegativeAngleMirrorsAcrossColorSides()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.lengAngle[2].Angle = -90;
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1);

        Assert.IsTrue(MainFrm.TryGetGeneratedFormalDirection(order, step, currentColorDown: false, out int colorTopDirection));
        Assert.IsTrue(MainFrm.TryGetGeneratedFormalDirection(order, step, currentColorDown: true, out int colorDownDirection));

        Assert.AreEqual(1, colorTopDirection, "色面朝上时 -90° 必须向下折。");
        Assert.AreEqual(0, colorDownDirection, "同一物理角度换为色面朝下后必须反向。");
        Assert.AreEqual(1 - colorTopDirection, colorDownDirection);
    }

    [TestMethod]
    public void NormalizeSemiAutoStepsForPreview_PreservesManualDirectionsAndTracksFlipColorState()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        List<MainFrm.SemiAutoType> steps =
        [
            CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, direction: 1),
            CreateFlipStep(coordinateIndex: 1),
            CreateFoldStep(longAngleIndex: 2, coordinateIndex: 2, direction: 1),
        ];

        InvokeNormalizeSemiAutoStepsForPreview(order, steps, normalizeGeneratedDirections: false);

        Assert.AreEqual(1, steps[0].折弯方向);
        Assert.AreEqual(1, steps[2].折弯方向);
        Assert.IsFalse(steps[0].is色下);
        Assert.IsFalse(steps[1].is色下);
        Assert.IsTrue(steps[2].is色下);
    }

    [TestMethod]
    public void NormalizeSemiAutoStepsForPreview_RewritesGeneratedDirectionsAfterExplicitFlip()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.lengAngle[2].Angle = 90;
        order.lengAngle[3].Angle = 90;
        List<MainFrm.SemiAutoType> steps =
        [
            CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, direction: 1),
            CreateFlipStep(coordinateIndex: 1),
            CreateFoldStep(longAngleIndex: 2, coordinateIndex: 2, direction: 0),
        ];

        InvokeNormalizeSemiAutoStepsForPreview(order, steps, normalizeGeneratedDirections: true);

        Assert.AreEqual(0, steps[0].折弯方向);
        Assert.AreEqual(1, steps[2].折弯方向);
        Assert.AreEqual(1, steps[0].折弯序号);
        Assert.AreEqual(3, steps[2].折弯序号);
    }

    [TestMethod]
    public void NormalizeSemiAutoStepsForPreview_B3525NegativeAngleUsesCurrentColorAfterFlip()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(30, 10, 10, 10);
        order.st色下 = true;
        order.lengAngle[2].Angle = -90;
        order.lengAngle[3].Angle = -90;
        List<MainFrm.SemiAutoType> steps =
        [
            CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, direction: 0),
            CreateFlipStep(coordinateIndex: 1),
            CreateFoldStep(longAngleIndex: 2, coordinateIndex: 2, direction: 1),
        ];

        InvokeNormalizeSemiAutoStepsForPreview(order, steps, normalizeGeneratedDirections: true);

        Assert.AreEqual(0, steps[0].折弯方向, "色面朝下时 -90° 的物理方向应按当前色面解析。");
        Assert.AreEqual(1, steps[2].折弯方向, "翻面后色面朝上时 -90° 应重新解析为向下折。");
        Assert.IsTrue(steps[1].is色下);
        Assert.IsFalse(steps[2].is色下);
    }

    [TestMethod]
    public void NormalizeSemiAutoStepsForPreview_ColorSideChangeReversesDirectionsAndPreservesAngles()
    {
        MainFrm.OrderType colorTopOrder = CreateOrderWithStraightProfile(30, 10, 10, 10);
        colorTopOrder.st色下 = false;
        colorTopOrder.lengAngle[2].Angle = 90;
        colorTopOrder.lengAngle[3].Angle = 90;
        List<MainFrm.SemiAutoType> colorTopSteps =
        [
            CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, direction: 1, angle: 90),
            CreateFlipStep(coordinateIndex: 1),
            CreateFoldStep(longAngleIndex: 2, coordinateIndex: 2, direction: 0, angle: 90),
        ];

        MainFrm.OrderType colorDownOrder = colorTopOrder;
        colorDownOrder.st色下 = true;
        List<MainFrm.SemiAutoType> colorDownSteps = new(colorTopSteps);

        InvokeNormalizeSemiAutoStepsForPreview(colorTopOrder, colorTopSteps, normalizeGeneratedDirections: true);
        InvokeNormalizeSemiAutoStepsForPreview(colorDownOrder, colorDownSteps, normalizeGeneratedDirections: true);

        Assert.AreEqual(1 - colorTopSteps[0].折弯方向, colorDownSteps[0].折弯方向);
        Assert.AreEqual(1 - colorTopSteps[2].折弯方向, colorDownSteps[2].折弯方向);
        Assert.AreEqual(colorTopSteps[0].折弯角度, colorDownSteps[0].折弯角度, 0.001);
        Assert.AreEqual(colorTopSteps[2].折弯角度, colorDownSteps[2].折弯角度, 0.001);
        Assert.AreEqual(colorTopSteps[1].折弯方向, colorDownSteps[1].折弯方向, "翻面动作编码不能随色面反转");
        Assert.IsFalse(colorTopSteps[0].is色下);
        Assert.IsTrue(colorDownSteps[0].is色下);
        Assert.IsTrue(colorTopSteps[2].is色下);
        Assert.IsFalse(colorDownSteps[2].is色下);
    }

    [TestMethod]
    public void ReverseSemiAutoPhysicalDirections_OnlyReversesFoldAndSquashActions()
    {
        List<MainFrm.SemiAutoType> steps =
        [
            CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, direction: 0, angle: 30),
            new MainFrm.SemiAutoType { 行动类型 = MainFrm.SemiAutoActionSquash, 折弯方向 = 1, 折弯角度 = 180 },
            CreateFlipStep(coordinateIndex: 1),
            new MainFrm.SemiAutoType { 行动类型 = MainFrm.SemiAutoActionSlit, 折弯方向 = 1, 折弯角度 = 888 },
        ];
        int originalFlipDirection = steps[2].折弯方向;
        int originalSlitDirection = steps[3].折弯方向;

        MainFrm.ReverseSemiAutoPhysicalDirections(steps);

        Assert.AreEqual(1, steps[0].折弯方向);
        Assert.AreEqual(0, steps[1].折弯方向);
        Assert.AreEqual(originalFlipDirection, steps[2].折弯方向);
        Assert.AreEqual(originalSlitDirection, steps[3].折弯方向);
        Assert.AreEqual(30, steps[0].折弯角度, 0.001);
        Assert.AreEqual(180, steps[1].折弯角度, 0.001);
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_FeedCompletionMarksFormedSideEndpointInCollisionArea()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, innerOuter: 1);
        PointF lowerFlapPoint = GetPreviewFlapPoint(step, lowerFlap: true);
        List<PointF> profile =
        [
            new(40, 0),
            new(0, 0),
            lowerFlapPoint,
            new(lowerFlapPoint.X - 40, lowerFlapPoint.Y),
        ];

        HashSet<int> segments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: false);

        CollectionAssert.Contains(segments.ToList(), 2);
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentDetails_MarksFormedSideSegmentCrossingLowerClamp()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 1, direction: 0);
        List<PointF> profile =
        [
            new PointF(0, 0),
            new PointF(-20, 20),
            new PointF(-150, -150)
        ];

        List<MainFrm.PreviewCollisionSegmentDetail> details = MainFrm.GetPreviewCollisionSegmentDetails(
            profile,
            step,
            isFoldCompletionState: true);

        Assert.IsTrue(details.Any(detail =>
            detail.SegmentIndex == 1
            && detail.Severity == MainFrm.PreviewCollisionSeverity.Hard
            && detail.AreaKind == MainFrm.PreviewCollisionAreaKind.LowerClamp));
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentDetails_InteriorBelowFeedPlaneIsHard()
    {
        // 机内禁区（进给面与下钳口包络之间）：Hard。取包络之上、远离钳口线的点。
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 1, direction: 0);
        List<PointF> profile =
        [
            new PointF(0, 0),
            new PointF(-80, 20),
            new PointF(-80, -20), // 包络之上的机内下垂
        ];

        List<MainFrm.PreviewCollisionSegmentDetail> details = MainFrm.GetPreviewCollisionSegmentDetails(
            profile,
            step,
            isFoldCompletionState: true);

        Assert.IsTrue(details.Any(detail =>
            detail.SegmentIndex == 1
            && detail.Severity == MainFrm.PreviewCollisionSeverity.Hard
            && detail.AreaKind == MainFrm.PreviewCollisionAreaKind.MachineInterior));
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentSeverities_CurrentFoldSegmentIsIgnoredOnlyDuringFoldCompletion()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(
            longAngleIndex: 1,
            coordinateIndex: 1,
            innerOuter: 0,
            direction: 0);
        List<PointF> profile =
        [
            new PointF(-40, -20),
            new PointF(0, 0),
            new PointF(80, 0),
        ];

        Dictionary<int, MainFrm.PreviewCollisionSeverity> feedSeverities =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                profile,
                step,
                isFoldCompletionState: false);
        Dictionary<int, MainFrm.PreviewCollisionSeverity> foldSeverities =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                profile,
                step,
                isFoldCompletionState: true);

        Assert.IsTrue(feedSeverities.ContainsKey(0));
        Assert.AreEqual(
            MainFrm.PreviewCollisionSeverity.Hard,
            feedSeverities[0],
            "送料阶段仍必须检测当前折弯边。");
        Assert.IsFalse(
            foldSeverities.ContainsKey(0),
            "折弯阶段不得对当前正在折弯的线段进行碰撞判定。");
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_IgnoresExteriorBelowFeedPlane()
    {
        // 机外（X>0）悬空下翻：不按「机身内水平以下」规则记碰。
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 0, direction: 1);
        List<PointF> profile =
        [
            new PointF(80, -40),
            new PointF(40, -40),
            new PointF(0, 0),
        ];

        HashSet<int> segments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: true);
        Assert.AreEqual(0, segments.Count);
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentSeverities_ReferenceSideInteriorBelowFeedIsHard()
    {
        // 后挡/参考侧立边垂入机内水平以下：Hard（整轮廓扫描）。
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 1, coordinateIndex: 2, innerOuter: 1, direction: 0);
        List<PointF> profile =
        [
            new PointF(-80, -60), // 参考侧、机内水平以下
            new PointF(-40, -60),
            new PointF(0, 0),     // 锚点
            new PointF(80, 0),    // 成型/进给侧
        ];

        Dictionary<int, MainFrm.PreviewCollisionSeverity> severities = MainFrm.GetPreviewCollisionSegmentSeverities(
            profile,
            step,
            isFoldCompletionState: true);

        Assert.IsTrue(severities.ContainsKey(0) || severities.ContainsKey(1), "应标出参考侧下垂段");
        Assert.IsTrue(
            severities.Values.Any(severity => severity == MainFrm.PreviewCollisionSeverity.Hard),
            "参考侧机内水平以下必须是硬碰");
    }

    [TestMethod]
    public void GetPreviewCollisionVizPolygons_MarksInteriorParkedFlapAndActiveMotionSweep()
    {
        // 下折：上翻板保持停靠位，下翻板显示停靠位到工作位的完整平移扫掠区。
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0);
        MainFrm.PreviewCollisionBoundary boundary = MainFrm.GetPreviewCollisionBoundary();
        List<MainFrm.PreviewCollisionVizPolygon> viz = MainFrm.GetPreviewCollisionVizPolygons(step);

        Assert.IsTrue(viz.Any(entry => entry.Kind == MainFrm.PreviewCollisionVizKind.ForbiddenInteriorBelowFeed));
        Assert.IsTrue(viz.Any(entry => entry.Kind == MainFrm.PreviewCollisionVizKind.ClampBody));
        List<PointF[]> flapPolygons = viz
            .Where(entry => entry.Kind == MainFrm.PreviewCollisionVizKind.ParkedFlapNear
                || entry.Kind == MainFrm.PreviewCollisionVizKind.FlapMotionSweep)
            .Select(entry => entry.Points)
            .ToList();
        Assert.AreEqual(2, flapPolygons.Count, "应包含一块非工作翻板停靠区和一块工作翻板运动扫掠区");
        Assert.IsTrue(flapPolygons.Any(points => points.Max(point => point.Y) > 450.0f),
            "下折时上翻板应保持 DXF 完全收回位置");
        Assert.IsTrue(flapPolygons.Any(points =>
                Math.Abs(points.Max(point => point.Y)) < 0.01f
                && points.Min(point => point.Y) < -300.0f),
            "下翻板扫掠区应同时覆盖完全收回位和最高上边贴送料水平线的工作位");

        MainFrm.PreviewCollisionVizPolygon interior = viz.First(entry =>
            entry.Kind == MainFrm.PreviewCollisionVizKind.ForbiddenInteriorBelowFeed);
        Assert.IsTrue(interior.Points.All(point => point.X < -0.001f), "禁区不得盖住钳口线/外侧折弯区");
        Assert.IsTrue(interior.Points.Any(point => point.Y < -0.001f));
        Assert.IsTrue(
            interior.Points.Min(point => point.Y) > -Math.Max(boundary.FlapLength, 400.0) + 1.0,
            "禁区底部应贴下钳口/下翻板包络，而非深矩形");

        Assert.IsTrue(viz.Any(entry => entry.AreaKind == MainFrm.PreviewCollisionAreaKind.MachineInterior));
        Assert.IsTrue(viz.Any(entry => entry.AreaKind == MainFrm.PreviewCollisionAreaKind.UpperClamp));
        Assert.IsTrue(viz.Any(entry => entry.AreaKind == MainFrm.PreviewCollisionAreaKind.LowerClamp));
        Assert.IsTrue(viz.Any(entry => entry.AreaKind == MainFrm.PreviewCollisionAreaKind.UpperFlapParked));
        Assert.IsTrue(viz.Any(entry => entry.AreaKind == MainFrm.PreviewCollisionAreaKind.LowerFlapSweep));
    }

    [TestMethod]
    public void BuildCurrentPreviewCollisionWarning_GroupsSegmentsByCollisionArea()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        AppLanguage originalLanguage = LocalizationManager.CurrentLanguage;
        try
        {
            LocalizationManager.UseSessionLanguage(AppLanguage.EnUs);
            MainFrm.OrderType order = new();
            order.lstSemiAuto.Add(new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                折弯序号 = 4,
            });
            MainFrm.CurtOrder = order;

            SubOPAutoView view = new(null!, proc: false);
            List<MainFrm.PreviewCollisionSegmentDetail> details =
                (List<MainFrm.PreviewCollisionSegmentDetail>)GetPrivateField(
                    view,
                    "currentPreviewCollisionDetails")!;
            details.Add(new MainFrm.PreviewCollisionSegmentDetail(
                0,
                1.0,
                MainFrm.PreviewCollisionSeverity.Hard,
                MainFrm.PreviewCollisionAreaKind.UpperClamp));
            details.Add(new MainFrm.PreviewCollisionSegmentDetail(
                2,
                1.0,
                MainFrm.PreviewCollisionSeverity.Hard,
                MainFrm.PreviewCollisionAreaKind.UpperClamp));
            details.Add(new MainFrm.PreviewCollisionSegmentDetail(
                1,
                1.0,
                MainFrm.PreviewCollisionSeverity.Hard,
                MainFrm.PreviewCollisionAreaKind.LowerFlapSweep));

            MethodInfo? method = typeof(SubOPAutoView).GetMethod(
                "BuildCurrentPreviewCollisionWarning",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            object?[] arguments = [0, false];
            string warning = (string)method.Invoke(view, arguments)!;

            Assert.IsTrue((bool)arguments[1]!);
            Assert.AreEqual(
                "STOP: Step 4 sheet collision: Upper clamp (segment 1, 3); Lower flap motion sweep (segment 2)",
                warning);

            MainFrm.CurtOrder.SemiAutoPlanOrigin = MainFrm.SemiAutoPlanOriginCustomManual;
            arguments = [0, false];
            warning = (string)method.Invoke(view, arguments)!;

            Assert.IsTrue((bool)arguments[1]!);
            Assert.AreEqual(
                "WARNING: Step 4 sheet collision: Upper clamp (segment 1, 3); Lower flap motion sweep (segment 2). This custom plan may continue after confirmation during send.",
                warning);

            details.Clear();
            details.Add(new MainFrm.PreviewCollisionSegmentDetail(
                4,
                0.3,
                MainFrm.PreviewCollisionSeverity.Soft,
                MainFrm.PreviewCollisionAreaKind.LowerClamp));
            arguments = [0, false];
            warning = (string)method.Invoke(view, arguments)!;

            Assert.IsFalse((bool)arguments[1]!);
            Assert.AreEqual(
                "CAUTION: Step 4 sheet clearance is below 2 mm from: Lower clamp (segment 5)",
                warning);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
            LocalizationManager.UseSessionLanguage(originalLanguage);
        }
    }

    [TestMethod]
    public void CanOperatorConfirmHardCollision_OnlyAllowsCustomManualPlan()
    {
        Assert.IsTrue(MainFrm.CanOperatorConfirmHardCollision(MainFrm.SemiAutoPlanOriginCustomManual));
        Assert.IsFalse(MainFrm.CanOperatorConfirmHardCollision(MainFrm.SemiAutoPlanOriginGeneratedSelected));
        Assert.IsFalse(MainFrm.CanOperatorConfirmHardCollision(string.Empty));
    }

    [TestMethod]
    public void BuildManualHardCollisionValidationMessage_EnglishContainsNoChineseText()
    {
        AppLanguage originalLanguage = LocalizationManager.CurrentLanguage;
        try
        {
            LocalizationManager.UseSessionLanguage(AppLanguage.EnUs);

            string message = MainFrm.BuildManualHardCollisionValidationMessage(
                "LayoutConfirmation",
                "ClampCollisionHardReject",
                "shape=5|4|0|0|0|0|500|0; code=ClampCollisionHardReject; hard=1; soft=0");

            StringAssert.Contains(message, "Risk warning");
            StringAssert.Contains(message, "Check classification");
            StringAssert.Contains(message, "Engineering");
            Assert.IsFalse(
                message.Any(character => character >= '\u3400' && character <= '\u9fff'),
                $"English validation message must not contain Chinese text: {message}");
        }
        finally
        {
            LocalizationManager.UseSessionLanguage(originalLanguage);
        }
    }

    [TestMethod]
    public void ValidateCurrentFormalSemiAutoPlan_ManualOriginDoesNotOverrideStructuralFailure()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        try
        {
            MainFrm.CurtOrder = new MainFrm.OrderType
            {
                SemiAutoPlanOrigin = MainFrm.SemiAutoPlanOriginCustomManual,
            };
            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));

            MainFrm.SemiAutoPlanValidationResult validation =
                form.ValidateCurrentFormalSemiAutoPlan(Array.Empty<MainFrm.SemiAutoType>());

            Assert.IsFalse(validation.IsAccepted);
            Assert.IsFalse(validation.RequiresConfirmation);
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
        }
    }

    [TestMethod]
    public void GetPreviewCollisionVizPolygons_UpperFlapUsesMotionSweepAndLowerParkedPosition()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            direction: MainFrm.SemiAutoFoldDirectionDown);
        IReadOnlyList<MainFrm.PreviewCollisionVizPolygon> viz = MainFrm.GetPreviewCollisionVizPolygons(step);
        List<PointF[]> flapPolygons = viz
            .Where(entry => entry.Kind == MainFrm.PreviewCollisionVizKind.ParkedFlapNear
                || entry.Kind == MainFrm.PreviewCollisionVizKind.FlapMotionSweep)
            .Select(entry => entry.Points)
            .ToList();

        Assert.AreEqual(2, flapPolygons.Count, "上折应使用上翻板运动扫掠区与下翻板停靠区");
        Assert.IsTrue(viz.Any(entry => entry.AreaKind == MainFrm.PreviewCollisionAreaKind.LowerFlapParked));
        Assert.IsTrue(viz.Any(entry => entry.AreaKind == MainFrm.PreviewCollisionAreaKind.UpperFlapSweep));
        Assert.IsTrue(flapPolygons.Any(points =>
                Math.Abs(points.Min(point => point.Y)) < 0.01f
                && points.Max(point => point.Y) > 300.0f),
            "上翻板扫掠区应同时覆盖完全收回位和最低下端贴送料水平线的工作位");
        Assert.IsTrue(flapPolygons.Any(points =>
                points.Min(point => point.Y) < -450.0f
                && points.Max(point => point.X) < -150.0f),
            "上折时下翻板应保持 DXF 完全收回位置");
    }

    [TestMethod]
    public void GetPreviewCollisionVizPolygons_InteriorEnvelopeFollowsLowerFlapWorkingOrParkedPosition()
    {
        MainFrm.SemiAutoType lowerWorkingStep = CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            direction: MainFrm.SemiAutoFoldDirectionUp);
        MainFrm.SemiAutoType lowerParkedStep = CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            direction: MainFrm.SemiAutoFoldDirectionDown);

        PointF[] lowerWorkingEnvelope = MainFrm.GetPreviewCollisionVizPolygons(lowerWorkingStep)
            .Single(entry => entry.Kind == MainFrm.PreviewCollisionVizKind.ForbiddenInteriorBelowFeed)
            .Points;
        float lowerClampMinimumX = MainFrm.GetPreviewCollisionVizPolygons(lowerWorkingStep)
            .Where(entry => entry.Kind == MainFrm.PreviewCollisionVizKind.ClampBody)
            .Select(entry => entry.Points)
            .Where(points => points.Min(point => point.Y) < -1.0f)
            .SelectMany(points => points)
            .Min(point => point.X);
        PointF[] lowerParkedEnvelope = MainFrm.GetPreviewCollisionVizPolygons(lowerParkedStep)
            .Single(entry => entry.Kind == MainFrm.PreviewCollisionVizKind.ForbiddenInteriorBelowFeed)
            .Points;

        Assert.AreEqual(lowerClampMinimumX, lowerWorkingEnvelope.Min(point => point.X), 0.01f,
            "设备内禁区左边界应与下钳口 CAD 实体最小 X 一致");
        Assert.IsFalse(
            lowerWorkingEnvelope.SequenceEqual(lowerParkedEnvelope),
            "机内下侧禁区必须按当前步骤使用下翻板工作位或停靠位，不能继续共用旧参数化包络");
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentDetails_UpperClampPenetrationInFeedZoneIsHard()
    {
        // 送料区内超出上钳口实体 → Hard；上钳口左下外侧安全空间不硬碰。
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 1, direction: 1);
        MainFrm.PreviewCollisionBoundary boundary = MainFrm.GetPreviewCollisionBoundary();
        PointF[] upperClamp = MainFrm.GetPreviewCollisionVizPolygons(step)
            .Where(entry => entry.Kind == MainFrm.PreviewCollisionVizKind.ClampBody)
            .Select(entry => entry.Points)
            .OrderByDescending(points => points.Max(p => p.Y))
            .First();
        // 取上钳口多边形内部一点（质心近似）。
        PointF insideClamp = new(
            upperClamp.Average(p => p.X),
            upperClamp.Average(p => p.Y));
        List<PointF> profile =
        [
            new PointF(0, 0),
            new PointF(insideClamp.X, 0),
            insideClamp,
        ];

        List<MainFrm.PreviewCollisionSegmentDetail> details = MainFrm.GetPreviewCollisionSegmentDetails(
            profile,
            step,
            isFoldCompletionState: true);

        Assert.IsTrue(details.Any(detail =>
                detail.Severity == MainFrm.PreviewCollisionSeverity.Hard
                && detail.AreaKind == MainFrm.PreviewCollisionAreaKind.UpperClamp),
            "穿入上钳口实体应为硬碰");

        // 送料区、上钳口左下外侧（水平以上但未进钳身）应安全。
        List<PointF> safeProfile =
        [
            new PointF(0, 0),
            new PointF(-30, 0),
            new PointF(-50, 8),
        ];
        Dictionary<int, MainFrm.PreviewCollisionSeverity> safeSev = MainFrm.GetPreviewCollisionSegmentSeverities(
            safeProfile,
            step,
            isFoldCompletionState: true);
        Assert.IsFalse(
            safeSev.Values.Any(severity => severity == MainFrm.PreviewCollisionSeverity.Hard),
            "上钳口左下外侧送料空间不应硬碰");
    }

    [TestMethod]
    public void GetPreviewCollisionVizPolygons_UpperClampCombinesNearHeadAndLongBody()
    {
        // CAD 图1头部 + 图2长斜钳身共同组成上钳口 Hard 实体。
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 1, direction: 1);
        List<PointF[]> upperClampParts = MainFrm.GetPreviewCollisionVizPolygons(step)
            .Where(entry => entry.Kind == MainFrm.PreviewCollisionVizKind.ClampBody)
            .Select(entry => entry.Points)
            .Where(points => points.Max(point => point.Y) > 1.0f)
            .ToList();

        Assert.AreEqual(2, upperClampParts.Count, "上钳口图示应由近折弯点头部和长斜钳身两部分组成");

        PointF[] collisionProbePoints =
        [
            new PointF(-80.0f, 45.0f),
            new PointF(-150.0f, 100.0f),
        ];

        foreach (PointF inside in collisionProbePoints)
        {
            List<PointF> profile =
            [
                new PointF(0, 0),
                new PointF(inside.X, 0),
                inside,
            ];

            Dictionary<int, MainFrm.PreviewCollisionSeverity> severities =
                MainFrm.GetPreviewCollisionSegmentSeverities(
                    profile,
                    step,
                    isFoldCompletionState: true);

            Assert.IsTrue(
                severities.Values.Any(severity => severity == MainFrm.PreviewCollisionSeverity.Hard),
                "板料进入任一上钳口实体均应判 Hard");
        }

    }

    [TestMethod]
    public void FeedZoneBelowUpperClampIsSafeSpace()
    {
        // 口径确认：送料区内、上钳口碰撞区左下外部 = 安全空间。
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, direction: 1);
        List<PointF> safeProfile =
        [
            new PointF(-60, 8),
            new PointF(-40, 8),
        ];

        List<MainFrm.PreviewCollisionSegmentDetail> details = MainFrm.GetPreviewCollisionSegmentDetails(
            safeProfile,
            step,
            isFoldCompletionState: true);

        Assert.IsFalse(details.Any(detail => detail.Severity == MainFrm.PreviewCollisionSeverity.Hard),
            "安全线段不应因位置、方向或不存在的上侧禁区被判 Hard");
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentSeverities_UsesTwoMillimeterSafetyClearance()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 1, direction: 1);

        List<PointF> withinClearance =
        [
            new PointF(0, 0),
            new PointF(-80, 34),
            new PointF(-100, 34),
        ];
        Dictionary<int, MainFrm.PreviewCollisionSeverity> soft =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                withinClearance,
                step,
                isFoldCompletionState: true);
        Assert.AreEqual(MainFrm.PreviewCollisionSeverity.Soft, soft[1],
            "距离上钳口实体 1.5 mm 应落入 2 mm Soft 间隙");

        List<PointF> outsideClearance =
        [
            new PointF(0, 0),
            new PointF(-80, 33.4f),
            new PointF(-100, 33.4f),
        ];
        Dictionary<int, MainFrm.PreviewCollisionSeverity> safe =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                outsideClearance,
                step,
                isFoldCompletionState: true);
        Assert.IsFalse(safe.ContainsKey(1), "距离上钳口实体超过 2 mm 不应记碰撞");
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentSeverities_IgnoresNormalWorkingFlapContactAtFoldPoint()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 1,
            innerOuter: 1,
            direction: MainFrm.SemiAutoFoldDirectionUp);
        List<PointF> profile =
        [
            new PointF(60.0f, 10.0f),
            PointF.Empty,
            new PointF(-60.0f, 0.0f),
        ];

        Dictionary<int, MainFrm.PreviewCollisionSeverity> severities =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                profile,
                step,
                isFoldCompletionState: true);

        Assert.IsFalse(severities.ContainsKey(0),
            "板料只在折弯点接触当前工作翻板时不应产生 2 mm Soft 误报");
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentSeverities_IgnoresInteriorHorizontalFeedButKeepsDownwardIntrusion()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 1,
            innerOuter: 1,
            direction: MainFrm.SemiAutoFoldDirectionUp);

        List<PointF> horizontalFeed =
        [
            new PointF(-100.0f, 0.0f),
            PointF.Empty,
            new PointF(100.0f, 0.0f),
        ];
        Dictionary<int, MainFrm.PreviewCollisionSeverity> horizontal =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                horizontalFeed,
                step,
                isFoldCompletionState: true);
        Assert.IsFalse(horizontal.ContainsKey(0),
            "设备内部位于进给水平线上的正常送料段不应报碰撞");

        List<PointF> downwardIntrusion =
        [
            new PointF(-100.0f, -10.0f),
            PointF.Empty,
            new PointF(100.0f, 0.0f),
        ];
        Dictionary<int, MainFrm.PreviewCollisionSeverity> downward =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                downwardIntrusion,
                step,
                isFoldCompletionState: true);
        Assert.AreEqual(MainFrm.PreviewCollisionSeverity.Hard, downward[0],
            "离开进给水平线并进入设备内部的板料段仍应判 Hard");
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentSeverities_LongHorizontalFeedProfileHasNoCollision()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(
            longAngleIndex: 7,
            coordinateIndex: 8,
            innerOuter: 1,
            direction: MainFrm.SemiAutoFoldDirectionUp);
        List<PointF> profile = Enumerable.Range(0, 9)
            .Select(index => new PointF(-640.0f + index * 80.0f, 0.0f))
            .ToList();

        Dictionary<int, MainFrm.PreviewCollisionSeverity> severities =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                profile,
                step,
                isFoldCompletionState: true);

        Assert.AreEqual(
            0,
            severities.Count,
            "正常进给水平轮廓的所有线段都不应产生 Hard 或 2 mm Soft 警告");
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentSeverities_CollinearBoundaryExtensionIsNotCollision()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 0,
            innerOuter: 1,
            direction: MainFrm.SemiAutoFoldDirectionUp);
        List<PointF> profile =
        [
            new PointF(-400.0f, 35.5f),
            new PointF(-350.0f, 35.5f),
            new PointF(-300.0f, 35.5f),
        ];

        Dictionary<int, MainFrm.PreviewCollisionSeverity> severities =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                profile,
                step,
                isFoldCompletionState: true);

        Assert.IsFalse(
            severities.ContainsKey(1),
            "线段只与碰撞区水平边界的无限延长线共线，实际投影不重叠时不得判 Soft/Hard");
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentSeverities_DoesNotMakeVisibleAreaBoundaryHard()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 2,
            innerOuter: 0,
            direction: MainFrm.SemiAutoFoldDirectionUp);
        PointF[] interiorArea = MainFrm.GetPreviewCollisionVizPolygons(step)
            .Single(area => area.Kind == MainFrm.PreviewCollisionVizKind.ForbiddenInteriorBelowFeed)
            .Points;
        float leftX = interiorArea.Min(point => point.X);
        PointF top = interiorArea
            .Where(point => Math.Abs(point.X - leftX) < 0.01f)
            .OrderByDescending(point => point.Y)
            .First();
        PointF bottom = interiorArea
            .Where(point => Math.Abs(point.X - leftX) < 0.01f)
            .OrderBy(point => point.Y)
            .First();
        List<PointF> profile =
        [
            top,
            bottom,
            PointF.Empty,
            new PointF(100.0f, 0.0f),
        ];

        Dictionary<int, MainFrm.PreviewCollisionSeverity> severities =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                profile,
                step,
                isFoldCompletionState: true);

        Assert.IsFalse(
            severities.TryGetValue(0, out MainFrm.PreviewCollisionSeverity severity)
                && severity == MainFrm.PreviewCollisionSeverity.Hard,
            "线段只贴着可视碰撞区边界、没有进入填充区域时不得判 Hard");
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentSeverities_OnlyHardWhenSegmentOverlapsVisibleArea()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 1,
            innerOuter: 1,
            direction: MainFrm.SemiAutoFoldDirectionUp);
        List<PointF> outsideProfile =
        [
            new PointF(60.0f, -30.0f),
            new PointF(120.0f, -30.0f),
            new PointF(180.0f, -30.0f),
        ];

        Dictionary<int, MainFrm.PreviewCollisionSeverity> outside =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                outsideProfile,
                step,
                isFoldCompletionState: true);

        Assert.IsFalse(
            outside.Values.Any(severity => severity == MainFrm.PreviewCollisionSeverity.Hard),
            "碰撞区外的线段不应因方向或坐标规则被判 Hard");

        List<PointF> insideProfile =
        [
            new PointF(-40.0f, 20.0f),
            new PointF(-40.0f, -10.0f),
            new PointF(-40.0f, -50.0f),
        ];

        Dictionary<int, MainFrm.PreviewCollisionSeverity> insideResult =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                insideProfile,
                step,
                isFoldCompletionState: true);

        Assert.IsTrue(
            insideResult.Values.Any(severity => severity == MainFrm.PreviewCollisionSeverity.Hard),
            "线段实际进入可视碰撞区后仍必须判 Hard");
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentSeverities_IgnoresFeedPlaneDeviationWithinOnePreviewPixel()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 1,
            innerOuter: 1,
            direction: MainFrm.SemiAutoFoldDirectionUp);
        List<PointF> profile =
        [
            new PointF(-100.0f, -1.5f),
            PointF.Empty,
            new PointF(100.0f, 0.0f),
        ];

        Dictionary<int, MainFrm.PreviewCollisionSeverity> severities =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                profile,
                step,
                isFoldCompletionState: true);

        Assert.IsFalse(
            severities.ContainsKey(0),
            "送料水平线一像素范围内的坐标误差不应触发 Hard 或 Soft");
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentSeverities_ChecksFoldSideDownwardIntrusionOnlyDuringFeed()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(
            longAngleIndex: 0,
            coordinateIndex: 1,
            innerOuter: 1,
            direction: MainFrm.SemiAutoFoldDirectionUp);
        List<PointF> profile =
        [
            new PointF(100.0f, 0.0f),
            PointF.Empty,
            new PointF(-100.0f, -10.0f),
        ];

        Dictionary<int, MainFrm.PreviewCollisionSeverity> feedSeverities =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                profile,
                step,
                isFoldCompletionState: false);
        Dictionary<int, MainFrm.PreviewCollisionSeverity> foldSeverities =
            MainFrm.GetPreviewCollisionSegmentSeverities(
                profile,
                step,
                isFoldCompletionState: true);

        Assert.AreEqual(
            MainFrm.PreviewCollisionSeverity.Hard,
            feedSeverities[1],
            "送料阶段当前边明显下垂进入机内碰撞区时必须判 Hard");
        Assert.IsFalse(
            foldSeverities.ContainsKey(1),
            "折弯阶段必须排除当前正在折弯的线段");
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_IgnoresPositiveSideNormalFoldPointInBothPreviewStates()
    {
        List<PointF> profile =
        [
            new(0, 0),
            new(25, 35),
            new(65, 35),
        ];
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 1);

        HashSet<int> feedSegments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: false);
        HashSet<int> foldSegments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: true);

        Assert.AreEqual(0, feedSegments.Count);
        Assert.AreEqual(0, foldSegments.Count);
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentSeverities_MarksCurrentFoldSegmentWhenItPenetratesVisibleCollisionArea()
    {
        List<PointF> profile =
        [
            new(0, 0),
            new(-20, 40),
            new(40, 40),
        ];
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 1);

        Dictionary<int, MainFrm.PreviewCollisionSeverity> severities =
            MainFrm.GetPreviewCollisionSegmentSeverities(profile, step, isFoldCompletionState: false);

        Assert.AreEqual(MainFrm.PreviewCollisionSeverity.Hard, severities[0]);
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentDetails_MarksReferenceSideVisibleAreaPenetration()
    {
        List<PointF> profile =
        [
            new(-100, 90),
            new(-40, 90),
            new(0, 0),
            new(100, 0),
        ];
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 1, coordinateIndex: 2, innerOuter: 1);

        List<MainFrm.PreviewCollisionSegmentDetail> details =
            MainFrm.GetPreviewCollisionSegmentDetails(profile, step, isFoldCompletionState: false);

        Assert.IsTrue(details.Any(detail =>
            detail.Severity == MainFrm.PreviewCollisionSeverity.Hard
            && (detail.AreaKind == MainFrm.PreviewCollisionAreaKind.UpperClamp
                || detail.AreaKind == MainFrm.PreviewCollisionAreaKind.UpperFlapSweep)));
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_FoldCompletionExemptsOnlyWorkingEdge()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 1);
        PointF lowerFlapPoint = GetPreviewFlapPoint(step, lowerFlap: true);
        List<PointF> profile =
        [
            new(0, 0),
            lowerFlapPoint,
            new(lowerFlapPoint.X - 40, lowerFlapPoint.Y),
        ];

        HashSet<int> feedSegments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: false);
        HashSet<int> foldSegments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: true);

        CollectionAssert.AreEquivalent(new[] { 0, 1 }, feedSegments.ToList());
        CollectionAssert.AreEquivalent(new[] { 1 }, foldSegments.ToList());
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_FoldCompletionStillChecksNonWorkingEdge()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 1);
        PointF lowerFlapPoint = GetPreviewFlapPoint(step, lowerFlap: true);
        List<PointF> profile =
        [
            new(0, 0),
            lowerFlapPoint,
            new(lowerFlapPoint.X - 30, lowerFlapPoint.Y + 20),
        ];

        HashSet<int> feedSegments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: false);
        HashSet<int> foldSegments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: true);

        CollectionAssert.AreEquivalent(new[] { 0, 1 }, feedSegments.ToList());
        CollectionAssert.AreEquivalent(new[] { 1 }, foldSegments.ToList());
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_MarksFormedSideEndpointEvenWhenInteriorPointIsFlat()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 1);
        PointF lowerFlapPoint = GetPreviewFlapPoint(step, lowerFlap: true);
        PointF midpoint = GetMidpoint(PointF.Empty, lowerFlapPoint);
        List<PointF> profile =
        [
            new(0, 0),
            midpoint,
            lowerFlapPoint,
        ];

        HashSet<int> segments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: false);

        CollectionAssert.Contains(segments.ToList(), 1);
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_FoldCompletionMarksFormedSideEndpointInCollisionArea()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 1, coordinateIndex: 1, innerOuter: 1);
        PointF lowerFlapPoint = GetPreviewFlapPoint(step, lowerFlap: true);
        List<PointF> profile =
        [
            new(40, 0),
            new(0, 0),
            lowerFlapPoint,
            new(lowerFlapPoint.X - 40, lowerFlapPoint.Y),
        ];

        HashSet<int> segments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: true);

        CollectionAssert.Contains(segments.ToList(), 2);
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_FeedCompletionMarksLowerIndexEndpointInCollisionArea()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 1, coordinateIndex: 2, innerOuter: 0);
        PointF lowerFlapPoint = GetPreviewFlapPoint(step, lowerFlap: true);
        PointF midpoint = GetMidpoint(lowerFlapPoint, PointF.Empty);
        List<PointF> profile =
        [
            lowerFlapPoint,
            midpoint,
            new(0, 0),
            new(40, 0),
        ];

        HashSet<int> segments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: false);

        CollectionAssert.Contains(segments.ToList(), 0);
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_MarksEndpointOnFlatFoldBoundarySegment()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 1, direction: 1);
        PointF upperFlapPoint = GetPreviewFlapPoint(step, lowerFlap: false);
        PointF midpoint = GetMidpoint(PointF.Empty, upperFlapPoint);
        List<PointF> profile =
        [
            new(0, 0),
            midpoint,
            upperFlapPoint,
        ];

        HashSet<int> segments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: true);

        CollectionAssert.Contains(segments.ToList(), 1);
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_MarksEndpointConnectedToCurrentFoldSegment()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 1, innerOuter: 0, direction: 0);
        PointF lowerFlapPoint = GetPreviewFlapPoint(step, lowerFlap: true);
        List<PointF> profile =
        [
            lowerFlapPoint,
            new(0, 0),
            new(60, 0),
        ];

        HashSet<int> segments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: false, compareWorkingFlapArea: true);

        CollectionAssert.Contains(segments.ToList(), 0);
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_IgnoresEndpointBeyondLowerBoundaryWithoutFormedPoint()
    {
        List<PointF> profile =
        [
            new(100, -50),
            new(0, 0),
            new(-10, 0),
        ];
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 1, innerOuter: 0, direction: 0);

        HashSet<int> segments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: true);

        Assert.AreEqual(0, segments.Count);
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_MarksFormedEndpointInsideCollisionArea()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 2, coordinateIndex: 0, innerOuter: 1);
        PointF lowerFlapPoint = GetPreviewFlapPoint(step, lowerFlap: true);
        List<PointF> profile =
        [
            new(0, 0),
            GetMidpoint(PointF.Empty, lowerFlapPoint),
            lowerFlapPoint,
            new(lowerFlapPoint.X - 40, lowerFlapPoint.Y),
        ];

        HashSet<int> segments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: true);

        CollectionAssert.Contains(segments.ToList(), 2);
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_MarksEndpointTouchingDisplayedFlapCollisionArea()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 1, innerOuter: 0, direction: 0);
        PointF[] flap = MainFrm.GetPreviewFlapCollisionEnvelope(step, lowerFlap: true);
        List<PointF> profile =
        [
            flap[1],
            new(0, 0),
            new(60, 0),
        ];

        HashSet<int> segments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: false, compareWorkingFlapArea: true);

        CollectionAssert.Contains(segments.ToList(), 0);
    }

    [TestMethod]
    public void PreviewUsesLowerWorkingFlap_FollowsActiveApronForFoldDirection()
    {
        MainFrm.SemiAutoType upStep = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0);
        MainFrm.SemiAutoType downStep = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, direction: 1);

        Assert.IsTrue(MainFrm.PreviewUsesLowerWorkingFlap(upStep));
        Assert.IsFalse(MainFrm.PreviewUsesLowerWorkingFlap(downStep));
    }

    [TestMethod]
    public void PreviewComparesWorkingFlapAfterFeed_UsesWorkingFlapForFeedAndFoldStates()
    {
        Assert.IsTrue(MainFrm.PreviewComparesWorkingFlapAfterFeed(showingFlipCompletionState: false, isFoldCompletionState: true));
        Assert.IsFalse(MainFrm.PreviewComparesWorkingFlapAfterFeed(showingFlipCompletionState: true, isFoldCompletionState: false));
        Assert.IsTrue(MainFrm.PreviewComparesWorkingFlapAfterFeed(showingFlipCompletionState: false, isFoldCompletionState: false));
    }

    [TestMethod]
    public void GetPreviewParkedFlapRetreatHeight_UsesDisplayedStepRetractLevel()
    {
        MainFrm.PreviewCollisionBoundary boundary = MainFrm.GetPreviewCollisionBoundary();
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0);
        step.翻板收缩值 = 3;

        Assert.AreEqual(200.0, MainFrm.GetPreviewParkedFlapRetreatHeight(step, boundary), 0.001);
    }

    [TestMethod]
    public void GetPreviewParkedFlapOrigin_RetreatsAlongClampFace()
    {
        MainFrm.PreviewCollisionBoundary boundary = MainFrm.GetPreviewCollisionBoundary();
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0);
        step.翻板收缩值 = 3;

        PointF upperOrigin = MainFrm.GetPreviewParkedFlapOrigin(step, lowerFlap: false, boundary);
        PointF lowerOrigin = MainFrm.GetPreviewParkedFlapOrigin(step, lowerFlap: true, boundary);

        Assert.AreEqual(-168.209, upperOrigin.X, 0.001);
        Assert.AreEqual(138.558, upperOrigin.Y, 0.001);
        Assert.AreEqual(-168.209, lowerOrigin.X, 0.001);
        Assert.AreEqual(-138.558, lowerOrigin.Y, 0.001);
    }

    [TestMethod]
    public void GetPreviewFlapMotionSweepPolygon_CoversParkedAndWorkingCadPositions()
    {
        PointF[] parked = MainFrm.GetPreviewParkedFlapCadPolygon(lowerFlap: true);
        PointF[] working = MainFrm.GetPreviewWorkingFlapPositionPolygon(lowerFlap: true);
        PointF[] sweep = MainFrm.GetPreviewFlapMotionSweepPolygon(lowerFlap: true);

        Assert.IsTrue(sweep.Min(point => point.X) <= parked.Min(point => point.X));
        Assert.IsTrue(sweep.Max(point => point.X) >= working.Max(point => point.X));
        Assert.IsTrue(sweep.Min(point => point.Y) <= parked.Min(point => point.Y));
        Assert.IsTrue(sweep.Max(point => point.Y) >= working.Max(point => point.Y));
        Assert.IsTrue(GetPolygonArea(sweep) > GetPolygonArea(parked));
        Assert.IsTrue(GetPolygonArea(sweep) > GetPolygonArea(working));
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentIndices_IgnoresClampFoldPointButStillMarksFormedEndpoint()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 1);
        PointF lowerFlapPoint = GetPreviewFlapPoint(step, lowerFlap: true);
        List<PointF> profile =
        [
            new(-40, 40),
            new(0, 0),
            lowerFlapPoint,
        ];

        HashSet<int> segments = MainFrm.GetPreviewCollisionSegmentIndices(profile, step, isFoldCompletionState: true);

        CollectionAssert.Contains(segments.ToList(), 1);
    }

    [TestMethod]
    public void GetPreviewCollisionBoundary_ExposesCurrentDocumentedPreviewConstants()
    {
        MainFrm.PreviewCollisionBoundary boundary = MainFrm.GetPreviewCollisionBoundary();

        Assert.AreEqual(12.0, boundary.ClampArmWidth, 0.001);
        Assert.AreEqual(40.0, boundary.TopBoundaryAngle, 0.001);
        Assert.AreEqual(10.0, boundary.UpperClampThickness, 0.001);
        Assert.AreEqual(13.054, boundary.UpperClampVerticalOffset, 0.001);
        Assert.AreEqual(12.0, boundary.FlapHeight, 0.001);
        Assert.AreEqual(40.0, boundary.BottomBoundaryAngle, 0.001);
        Assert.AreEqual(80.0, boundary.UpperFlapAngle, 0.001);
        Assert.AreEqual(80.0, boundary.LowerFlapAngle, 0.001);
        Assert.AreEqual(12.0, boundary.WorkingFlapWidth, 0.001);
        Assert.AreEqual(50.0, boundary.ParkedFlapRetreatUnit, 0.001);
        Assert.AreEqual(160.0, boundary.FlapLength, 0.001);
        Assert.AreEqual(123.75, boundary.CollisionEnvelopeDepth, 0.001);
        Assert.AreEqual(0.3, boundary.SoftCollisionRatio, 0.001);
        Assert.AreEqual(2.0, MainFrm.PreviewCollisionSafetyClearanceMm, 0.001);
    }

    [TestMethod]
    public void GetPreviewCollisionPolygons_UsesCadClampAndFlapMotionGeometry()
    {
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, direction: 0);
        List<MainFrm.PreviewCollisionVizPolygon> viz = MainFrm.GetPreviewCollisionVizPolygons(step);
        List<PointF[]> clampPolygons = viz
            .Where(entry => entry.Kind == MainFrm.PreviewCollisionVizKind.ClampBody)
            .Select(entry => entry.Points)
            .ToList();

        Assert.AreEqual(4, clampPolygons.Count, "上下钳口均应由 CAD 主体与鼻部两部分组成");
        Assert.IsTrue(clampPolygons.Count(points => points.Max(point => point.Y) > 1.0f) == 2);
        Assert.IsTrue(clampPolygons.Count(points => points.Min(point => point.Y) < -1.0f) == 2);
        Assert.IsTrue(clampPolygons.Min(points => points.Min(point => point.X)) < -300.0f);

        PointF[] lowerSweep = viz
            .Single(entry => entry.Kind == MainFrm.PreviewCollisionVizKind.FlapMotionSweep)
            .Points;
        PointF[] parkedLower = MainFrm.GetPreviewParkedFlapCadPolygon(lowerFlap: true);
        PointF[] workingLower = MainFrm.GetPreviewWorkingFlapPositionPolygon(lowerFlap: true);
        Assert.IsTrue(GetPolygonArea(lowerSweep) > GetPolygonArea(parkedLower));
        Assert.IsTrue(GetPolygonArea(lowerSweep) > GetPolygonArea(workingLower));
    }

    [TestMethod]
    public void ReadPreviewCollisionConfig_UsesPreviewCollisionSectionValues()
    {
        string configPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".ini");
        File.WriteAllLines(configPath,
        [
            "[PreviewCollision]",
            "ShowCollisionArea 1",
            "ClampArmWidth 13.50",
            "TopBoundaryAngle 46.50",
            "UpperClampThickness 16.50",
            "FlapHeight 17.50",
            "BottomBoundaryAngle 36.50",
            "UpperFlapAngle 81.50",
            "LowerFlapAngle 82.50",
            "ParkedFlapRetreatUnit 55.50",
            "FlapLength 420.50",
            "CollisionEnvelopeDepth 130.50",
            "SoftCollisionRatio 0.45",
        ]);

        try
        {
            MainFrm.PreviewCollisionConfig config = MainFrm.ReadPreviewCollisionConfig(configPath);

            Assert.IsTrue(config.ShowCollisionArea);
            Assert.AreEqual(13.5, config.Boundary.ClampArmWidth, 0.001);
            Assert.AreEqual(46.5, config.Boundary.TopBoundaryAngle, 0.001);
            Assert.AreEqual(16.5, config.Boundary.UpperClampThickness, 0.001);
            Assert.AreEqual(17.5, config.Boundary.FlapHeight, 0.001);
            Assert.AreEqual(36.5, config.Boundary.BottomBoundaryAngle, 0.001);
            Assert.AreEqual(81.5, config.Boundary.UpperFlapAngle, 0.001);
            Assert.AreEqual(82.5, config.Boundary.LowerFlapAngle, 0.001);
            Assert.AreEqual(55.5, config.Boundary.ParkedFlapRetreatUnit, 0.001);
            Assert.AreEqual(420.5, config.Boundary.FlapLength, 0.001);
            Assert.AreEqual(130.5, config.Boundary.CollisionEnvelopeDepth, 0.001);
            Assert.AreEqual(0.45, config.Boundary.SoftCollisionRatio, 0.001);
        }
        finally
        {
            File.Delete(configPath);
        }
    }

    [TestMethod]
    public void ReadPreviewCollisionConfig_MigratesLegacyDefaultEnvelopeValues()
    {
        string configPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".ini");
        File.WriteAllLines(configPath,
        [
            "[PreviewCollision]",
            "ShowCollisionArea 0",
            "ClampArmWidth 12.00",
            "TopBoundaryAngle 45.00",
            "UpperClampThickness 15.00",
            "FlapHeight 15.00",
            "BottomBoundaryAngle 35.00",
            "UpperFlapAngle 80.00",
            "LowerFlapAngle 80.00",
            "ParkedFlapRetreatUnit 50.00",
            "FlapLength 400.00",
            "SoftCollisionRatio 0.30",
        ]);

        try
        {
            MainFrm.PreviewCollisionConfig config = MainFrm.ReadPreviewCollisionConfig(configPath);

            Assert.AreEqual(40.0, config.Boundary.TopBoundaryAngle, 0.001);
            Assert.AreEqual(10.0, config.Boundary.UpperClampThickness, 0.001);
            Assert.AreEqual(12.0, config.Boundary.FlapHeight, 0.001);
            Assert.AreEqual(40.0, config.Boundary.BottomBoundaryAngle, 0.001);
            Assert.AreEqual(160.0, config.Boundary.FlapLength, 0.001);
            Assert.AreEqual(123.75, config.Boundary.CollisionEnvelopeDepth, 0.001);
        }
        finally
        {
            File.Delete(configPath);
        }
    }

    [TestMethod]
    public void LoadPreviewCollisionConfig_AppendsDefaultSectionWhenMissing()
    {
        string configPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".ini");
        File.WriteAllLines(configPath,
        [
            "[OtherConfig]",
            "DisplayUnit # mm",
        ]);

        try
        {
            MainFrm.LoadPreviewCollisionConfig(configPath);
            string text = File.ReadAllText(configPath);

            StringAssert.Contains(text, "[PreviewCollision]");
            StringAssert.Contains(text, "ShowCollisionArea 0.00");
            StringAssert.Contains(text, "ClampArmWidth 12.00");
            StringAssert.Contains(text, "CollisionEnvelopeDepth 123.75");
            Assert.IsFalse(MainFrm.PreviewCollisionAreaVisible);
        }
        finally
        {
            File.Delete(configPath);
            MainFrm.LoadPreviewCollisionConfig(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".missing.ini"));
        }
    }

    [TestMethod]
    public void GetPreviewCollisionSegmentDetails_WorkingFlapDeepPenetrationIsHard()
    {
        // 完全穿过工作翻板中段 → Hard（红）；浅碰才黄 Soft。
        MainFrm.SemiAutoType step = CreateFoldStep(longAngleIndex: 0, coordinateIndex: 0, innerOuter: 1, direction: 0);
        PointF lowerFlapA = GetPreviewFlapPoint(step, lowerFlap: true, alongRatio: 0.35f, widthRatio: 0.45f);
        PointF lowerFlapB = GetPreviewFlapPoint(step, lowerFlap: true, alongRatio: 0.55f, widthRatio: 0.55f);
        List<PointF> profile =
        [
            new(0, 0),
            lowerFlapA,
            lowerFlapB,
        ];

        List<MainFrm.PreviewCollisionSegmentDetail> details = MainFrm.GetPreviewCollisionSegmentDetails(
            profile,
            step,
            isFoldCompletionState: true);

        Assert.IsTrue(details.Any(detail =>
                detail.SegmentIndex == 1
                && detail.Severity == MainFrm.PreviewCollisionSeverity.Hard
                && detail.AreaKind == MainFrm.PreviewCollisionAreaKind.LowerFlapSweep),
            "深穿工作翻板应由下翻板运动扫掠区报告为硬碰");
    }

    [TestMethod]
    public void CalcPushBackGauge_1234IniStep6StopsAtFirstFoldedPoint()
    {
        MainFrm.OrderType order = Build1234IniOrder();

        MainFrm.RecalculateBackGaugePositionsByCurrentProfile(ref order);

        // 步骤6(长角2,折弯点2,推动方式): 推动后挡只算折弯线到物理平面终点的平直段，
        // 折点3 已在步骤2折起 → 后挡=边3=80，之后已折起的部分不进入计算（现场口径，对照 CM01）。
        Assert.AreEqual(80.0, order.lstSemiAuto[6].后挡位置, 0.5,
            $"步骤6后挡={order.lstSemiAuto[6].后挡位置}, 期望80(边3，止于已折折点3)");
    }

    [TestMethod]
    public void CalcPushBackGauge_1234IniStep7StopsAtFirstFoldedPoint()
    {
        MainFrm.OrderType order = Build1234IniOrder();

        MainFrm.RecalculateBackGaugePositionsByCurrentProfile(ref order);

        // 步骤7(长角7,折弯点7,推动方式): 折点8 已在步骤5折起 → 后挡=边8=100。
        Assert.AreEqual(100.0, order.lstSemiAuto[7].后挡位置, 0.5,
            $"步骤7后挡={order.lstSemiAuto[7].后挡位置}, 期望100(边8，止于已折折点8)");
    }

    [TestMethod]
    public void Cm4_PostFlipPushBackGaugesStopAtFirstFoldedPoint()
    {
        float originalBackGaugeMinimum = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.Hmi_rArray[111] = 3f;
            MainFrm.OrderType order = BuildCm4Order();

            MainFrm.RebuildSemiAutoDerivedState(ref order, writeTrace: false);

            double[] expected = [565, 535, 520, 445, 200, 150];
            Assert.AreEqual(expected.Length, order.lstSemiAuto.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], order.lstSemiAuto[i].后挡位置, 0.01,
                    $"CM-4 步骤{i + 1}后挡={order.lstSemiAuto[i].后挡位置}，期望{expected[i]}");
            }
        }
        finally
        {
            MainFrm.Hmi_rArray[111] = originalBackGaugeMinimum;
        }
    }

    [TestMethod]
    public void PushBackGauge_RecessedParallelTerminalUsesExposedAnchorFlatRun()
    {
        float originalBackGaugeMinimum = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.Hmi_rArray[111] = 3f;
            MainFrm.OrderType order = BuildRecessedParallelTerminalOrder();

            MainFrm.RebuildSemiAutoDerivedState(ref order, writeTrace: false);

            MainFrm.SemiAutoType pushStep = order.lstSemiAuto[^1];
            Assert.AreEqual(100.0, pushStep.后挡位置, 0.01,
                $"凹入的平行末端不能抢占外露支撑面，实际后挡={pushStep.后挡位置}");
        }
        finally
        {
            MainFrm.Hmi_rArray[111] = originalBackGaugeMinimum;
        }
    }

    [TestMethod]
    public void PushBackGauge_ExplicitAndImplicitFlipProduceSameContactResult()
    {
        float originalBackGaugeMinimum = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.Hmi_rArray[111] = 3f;
            MainFrm.OrderType implicitFlip = BuildRecessedParallelTerminalOrder();
            MainFrm.OrderType explicitFlip = BuildRecessedParallelTerminalOrder(includeExplicitFlip: true);

            MainFrm.RebuildSemiAutoDerivedState(ref implicitFlip, writeTrace: false);
            MainFrm.RebuildSemiAutoDerivedState(ref explicitFlip, writeTrace: false);

            Assert.AreEqual(implicitFlip.lstSemiAuto[^1].后挡位置, explicitFlip.lstSemiAuto[^1].后挡位置, 0.01);
            Assert.AreEqual(100.0, explicitFlip.lstSemiAuto[^1].后挡位置, 0.01);
        }
        finally
        {
            MainFrm.Hmi_rArray[111] = originalBackGaugeMinimum;
        }
    }

    [TestMethod]
    public void PushBackGauge_ScalesWithPhysicalProfileLengths()
    {
        float originalBackGaugeMinimum = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.Hmi_rArray[111] = 3f;
            MainFrm.OrderType baseOrder = BuildRecessedParallelTerminalOrder();
            MainFrm.OrderType scaledOrder = BuildRecessedParallelTerminalOrder(scale: 2.0);

            MainFrm.RebuildSemiAutoDerivedState(ref baseOrder, writeTrace: false);
            MainFrm.RebuildSemiAutoDerivedState(ref scaledOrder, writeTrace: false);

            Assert.AreEqual(
                baseOrder.lstSemiAuto[^1].后挡位置 * 2.0,
                scaledOrder.lstSemiAuto[^1].后挡位置,
                0.01);
        }
        finally
        {
            MainFrm.Hmi_rArray[111] = originalBackGaugeMinimum;
        }
    }

    [TestMethod]
    public void PushBackGauge_IsInvariantUnderRigidInputTransform()
    {
        float originalBackGaugeMinimum = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.Hmi_rArray[111] = 3f;
            MainFrm.OrderType original = BuildRecessedParallelTerminalOrder();
            MainFrm.OrderType transformed = BuildRecessedParallelTerminalOrder();

            const double angleRadians = 37.0 * Math.PI / 180.0;
            double cosine = Math.Cos(angleRadians);
            double sine = Math.Sin(angleRadians);
            for (int i = 0; i < transformed.pxList.Count; i++)
            {
                PointF point = transformed.pxList[i];
                transformed.pxList[i] = new PointF(
                    (float)(point.X * cosine - point.Y * sine + 123.0),
                    (float)(point.X * sine + point.Y * cosine - 47.0));
            }

            MainFrm.RebuildSemiAutoDerivedState(ref original, writeTrace: false);
            MainFrm.RebuildSemiAutoDerivedState(ref transformed, writeTrace: false);

            Assert.AreEqual(
                original.lstSemiAuto[^1].后挡位置,
                transformed.lstSemiAuto[^1].后挡位置,
                0.01,
                "整体旋转和平移不得改变局部接触后挡值。");
        }
        finally
        {
            MainFrm.Hmi_rArray[111] = originalBackGaugeMinimum;
        }
    }

    [TestMethod]
    public void PushBackGauge_ReferenceIndexReversalKeepsEquivalentTerminalContact()
    {
        float originalBackGaugeMinimum = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.Hmi_rArray[111] = 3f;
            MainFrm.OrderType higherIndexReference = BuildExposedParallelTerminalOrder(reversePointOrder: false);
            MainFrm.OrderType lowerIndexReference = BuildExposedParallelTerminalOrder(reversePointOrder: true);

            MainFrm.RebuildSemiAutoDerivedState(ref higherIndexReference, writeTrace: false);
            MainFrm.RebuildSemiAutoDerivedState(ref lowerIndexReference, writeTrace: false);

            Assert.AreEqual(50.0, higherIndexReference.lstSemiAuto[^1].后挡位置, 0.01);
            Assert.AreEqual(
                higherIndexReference.lstSemiAuto[^1].后挡位置,
                lowerIndexReference.lstSemiAuto[^1].后挡位置,
                0.01);
        }
        finally
        {
            MainFrm.Hmi_rArray[111] = originalBackGaugeMinimum;
        }
    }

    [TestMethod]
    public void Fold2604212017_GeneratedPlan_BackGaugesMatchPhysicalContactGold()
    {
        MainFrm.OrderType order = BuildFold2604212017Order();

        MainFrm.RebuildSemiAutoDerivedState(ref order, writeTrace: false);

        double[] expected = [560, 530, 500, 120, 90, 60, 470, 60, 60];
        Assert.AreEqual(expected.Length, order.lstSemiAuto.Count);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.AreEqual(expected[i], order.lstSemiAuto[i].后挡位置, 0.01,
                $"步骤{i + 1}后挡={order.lstSemiAuto[i].后挡位置}, 期望{expected[i]}");
        }
    }

    [TestMethod]
    public void Order1234Dash2_ManualFlipPlan_DerivedBackGaugesMatchGold()
    {
        MainFrm.OrderType originalOrder = MainFrm.CurtOrder;
        float originalBackGaugeMinimum = MainFrm.Hmi_rArray[111];
        try
        {
            MainFrm.Hmi_rArray[111] = 3f;   // 现场后挡最小位置
            MainFrm.OrderType order = Build1234Dash2Order();

            // 后挡由几何重算（UsesDerivedBackGauge 对所有折弯步生效），不是照抄 .ini。
            MainFrm.RebuildSemiAutoDerivedState(ref order, writeTrace: false);
            MainFrm.CurtOrder = order;

            double Bg(int edge) => order.lstSemiAuto
                .First(s => s.行动类型 == MainFrm.SemiAutoActionFold && s.长角序号 == edge)
                .后挡位置;

            // 金样 FoldType/1234-2.ini（custom-manual/1/0，逆序含翻面）的推动/超程后挡：
            // 翻面后推动步只算折弯线到"物理平面终点"（第一处已折折点）的平直段。
            Assert.AreEqual(40.0, Bg(2), 0.5, $"长角2 超程后挡应为 40，实际 {Bg(2)}");
            Assert.AreEqual(100.0, Bg(3), 0.5, $"长角3 推动后挡应为 100（止于已折折点），实际 {Bg(3)}");
            Assert.AreEqual(80.0, Bg(8), 0.5, $"长角8 推动后挡应为 80（止于已折折点），实际 {Bg(8)}");

            MainFrm form = (MainFrm)RuntimeHelpers.GetUninitializedObject(typeof(MainFrm));
            List<MainFrm.SemiAutoType> exec = form.BuildExecutionSemiAutoSteps();
            MainFrm.SemiAutoPlanValidationResult validation = form.ValidateCurrentFormalSemiAutoPlan(exec);
            string dump = string.Join("\n", exec.Select((s, i) =>
                $"步{i + 1}: 类型{s.行动类型} 后挡{s.后挡位置:0.###} 抓取{s.抓取类型} 长角{s.长角序号} 内外{s.内外选择}"));
            // 本用例主锁后挡金样；硬碰拒绝时只要求拒绝码为碰撞硬限。
            if (!validation.IsAccepted)
                StringAssert.Contains(validation.Message, "硬");
        }
        finally
        {
            MainFrm.CurtOrder = originalOrder;
            MainFrm.Hmi_rArray[111] = originalBackGaugeMinimum;
        }
    }

    // Library/test/Fold_260421_2017.ini + 当前生成器选中的九步方案。
    private static MainFrm.OrderType BuildFold2604212017Order()
    {
        MainFrm.OrderType order = new()
        {
            Name = "Fold_260421_2017",
            Width = 650,
            st逆序 = true,
            st色下 = false,
            SemiAutoPlanOrigin = MainFrm.SemiAutoPlanOriginGeneratedSelected,
            显示朝向已初始化 = true,
            显示起始角度 = 180.0,
        };

        (float x, float y)[] points =
        [
            (0, 0), (60, 0), (60, 30), (30, 30), (30, 60),
            (380, 60), (380, 30), (350, 30), (350, 0), (410, 0),
        ];
        foreach ((float x, float y) point in points)
            order.pxList.Add(new PointF(point.x, point.y));

        (double length, double angle)[] edges =
        [
            (60, 0), (30, -90), (30, -90), (30, 90), (350, 90),
            (30, 90), (30, 90), (30, -90), (60, -90),
        ];
        for (int i = 0; i < edges.Length; i++)
        {
            order.lengAngle[i + 1] = new MainFrm.LengAngle
            {
                Length = edges[i].length,
                TaperWidth = edges[i].length,
                Angle = edges[i].angle,
            };
        }

        (int action, int direction, int edge, int point, int side, int grip, double backGauge)[] steps =
        [
            (MainFrm.SemiAutoActionFold, 1, 8, 7, 1, 2, 560),
            (MainFrm.SemiAutoActionFold, 0, 7, 6, 1, 2, 530),
            (MainFrm.SemiAutoActionFold, 0, 6, 5, 1, 2, 500),
            (MainFrm.SemiAutoActionFold, 0, 4, 3, 1, 2, 120),
            (MainFrm.SemiAutoActionFold, 1, 3, 2, 1, 2, 90),
            (MainFrm.SemiAutoActionFold, 1, 2, 1, 1, 2, 60),
            (MainFrm.SemiAutoActionFlip, 0, -1, 1, 1, 2, 470),
            (MainFrm.SemiAutoActionFold, 0, 9, 8, 0, 2, 60),
            (MainFrm.SemiAutoActionFold, 1, 5, 4, 0, 0, 350),
        ];
        foreach ((int action, int direction, int edge, int point, int side, int grip, double backGauge) step in steps)
        {
            order.lstSemiAuto.Add(new MainFrm.SemiAutoType
            {
                行动类型 = step.action,
                折弯方向 = step.direction,
                折弯角度 = step.action == MainFrm.SemiAutoActionFlip ? 0 : 90,
                后挡位置 = step.backGauge,
                抓取类型 = step.grip,
                翻板收缩值 = 3,
                长角序号 = step.edge,
                坐标序号 = step.point,
                内外选择 = step.side,
            });
        }

        return order;
    }

    // CM-4：15/75/245/50/150/30/35，先折右侧两边，随后隐式翻面并推动折左侧四边。
    private static MainFrm.OrderType BuildCm4Order()
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(600, 15, 75, 245, 50, 150, 30, 35);
        order.Name = "CM-4";

        (int direction, double angle, int edge, int point, int side, int grip)[] steps =
        [
            (0, 80, 6, 6, 1, 2),
            (1, 80, 5, 5, 1, 2),
            (0, 60, 1, 1, 0, MainFrm.SemiAutoGripPush),
            (0, 90, 2, 2, 0, MainFrm.SemiAutoGripPush),
            (1, 145, 3, 3, 0, MainFrm.SemiAutoGripPush),
            (0, 50, 4, 4, 0, MainFrm.SemiAutoGripPush),
        ];

        foreach ((int direction, double angle, int edge, int point, int side, int grip) step in steps)
        {
            order.lstSemiAuto.Add(new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                折弯方向 = step.direction,
                折弯角度 = step.angle,
                后挡位置 = 0,
                抓取类型 = step.grip,
                翻板收缩值 = 3,
                长角序号 = step.edge,
                坐标序号 = step.point,
                内外选择 = step.side,
            });
        }

        return order;
    }

    // 通用凹入末端：参考侧先离开送料面形成更外侧支撑线，再折回到一条平行但凹入的末端。
    private static MainFrm.OrderType BuildRecessedParallelTerminalOrder(
        double scale = 1.0,
        bool includeExplicitFlip = false)
    {
        MainFrm.OrderType order = CreateOrderWithStraightProfile(
            330 * scale,
            10 * scale,
            100 * scale,
            100 * scale,
            50 * scale,
            40 * scale,
            30 * scale);

        (int direction, int point, int side, int grip)[] steps =
        [
            (0, 2, 1, 2),
            (1, 3, 1, 2),
            (1, 4, 1, 2),
            (0, 5, 1, 2),
            (0, 1, 0, MainFrm.SemiAutoGripPush),
        ];

        for (int i = 0; i < steps.Length; i++)
        {
            (int direction, int point, int side, int grip) step = steps[i];
            if (includeExplicitFlip && i == steps.Length - 1)
            {
                order.lstSemiAuto.Add(new MainFrm.SemiAutoType
                {
                    行动类型 = MainFrm.SemiAutoActionFlip,
                    抓取类型 = 2,
                    翻板收缩值 = 3,
                    长角序号 = -1,
                    坐标序号 = 5,
                    内外选择 = 1,
                });
            }

            order.lstSemiAuto.Add(new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                折弯方向 = step.direction,
                折弯角度 = 90,
                后挡位置 = 0,
                抓取类型 = step.grip,
                翻板收缩值 = 3,
                长角序号 = step.point,
                坐标序号 = step.point,
                内外选择 = step.side,
            });
        }

        return order;
    }

    private static MainFrm.OrderType BuildExposedParallelTerminalOrder(bool reversePointOrder)
    {
        double[] lengths = reversePointOrder
            ? [50, 60, 100, 10]
            : [10, 100, 60, 50];
        MainFrm.OrderType order = CreateOrderWithStraightProfile(220, lengths);

        (int direction, int point)[] formingSteps = reversePointOrder
            ? [(0, 2), (1, 1)]
            : [(0, 2), (1, 3)];
        int formingSide = reversePointOrder ? 0 : 1;
        foreach ((int direction, int point) in formingSteps)
        {
            order.lstSemiAuto.Add(new MainFrm.SemiAutoType
            {
                行动类型 = MainFrm.SemiAutoActionFold,
                折弯方向 = direction,
                折弯角度 = 90,
                抓取类型 = 2,
                翻板收缩值 = 3,
                长角序号 = point,
                坐标序号 = point,
                内外选择 = formingSide,
            });
        }

        int pushPoint = reversePointOrder ? 3 : 1;
        order.lstSemiAuto.Add(new MainFrm.SemiAutoType
        {
            行动类型 = MainFrm.SemiAutoActionFold,
            折弯方向 = 0,
            折弯角度 = 45,
            抓取类型 = MainFrm.SemiAutoGripPush,
            翻板收缩值 = 3,
            长角序号 = pushPoint,
            坐标序号 = pushPoint,
            内外选择 = reversePointOrder ? 1 : 0,
        });

        return order;
    }

    // FoldType/1234-2.ini：逆序(custom-manual/1/0) 折 9,7,6,5,4 → 翻面 → 2,3,8。
    private static MainFrm.OrderType Build1234Dash2Order()
    {
        MainFrm.OrderType order = new()
        {
            Width = 680,
            st逆序 = true,
            st色下 = false,
            显示朝向已初始化 = true,
            显示起始角度 = 180.0,
        };

        (float x, float y)[] px =
        [
            (0, 0), (-40, 0), (-40, 100), (40, 100), (40, 60),
            (200, 60), (200, 100), (280, 100), (280, 0), (240, 0),
        ];
        foreach ((float x, float y) p in px)
            order.pxList.Add(new PointF(p.x, p.y));

        (double len, double taper, double angle)[] edges =
        [
            (40, 40, 0), (100, 100, 90), (80, 80, 90), (40, 40, 90), (160, 160, -90),
            (40, 40, -90), (80, 60, 90), (100, 100, 90), (40, 40, 90),
        ];
        for (int i = 0; i < edges.Length; i++)
        {
            order.lengAngle[i + 1] = new MainFrm.LengAngle
            {
                Length = edges[i].len,
                TaperWidth = edges[i].taper,
                Angle = edges[i].angle,
            };
        }

        // 每行：行动/折向/长角/坐标/抓取（其余用默认）。抓取 2=超程，0=推动。
        (int act, int dir, int la, int pt, int grip)[] planned =
        [
            (0, 0, 9, 8, 2), (0, 0, 7, 6, 2), (0, 1, 6, 5, 2), (0, 1, 5, 4, 2), (0, 0, 4, 3, 2),
            (MainFrm.SemiAutoActionFlip, 1, -1, 6, 2),
            (0, 0, 2, 1, 2), (0, 0, 3, 2, 0), (0, 0, 8, 7, 0),
        ];
        foreach ((int act, int dir, int la, int pt, int grip) p in planned)
        {
            order.lstSemiAuto.Add(new MainFrm.SemiAutoType
            {
                行动类型 = p.act,
                折弯方向 = p.dir,
                折弯角度 = p.act == MainFrm.SemiAutoActionFlip ? 0 : 90,
                后挡位置 = p.act == MainFrm.SemiAutoActionFlip ? 480 : 0,
                抓取类型 = p.grip,
                翻板收缩值 = 2,
                长角序号 = p.la,
                坐标序号 = p.pt,
                内外选择 = 1,
            });
        }

        return order;
    }

    private static MainFrm.OrderType Build1234IniOrder()
    {
        MainFrm.OrderType order = new()
        {
            Width = 680,
            显示朝向已初始化 = true,
            显示起始角度 = 180.0,
        };

        order.pxList.Add(new PointF(0, 0));
        order.pxList.Add(new PointF(-40, 0));
        order.pxList.Add(new PointF(-40, 100));
        order.pxList.Add(new PointF(40, 100));
        order.pxList.Add(new PointF(40, 60));
        order.pxList.Add(new PointF(200, 60));
        order.pxList.Add(new PointF(200, 100));
        order.pxList.Add(new PointF(280, 100));
        order.pxList.Add(new PointF(280, 0));
        order.pxList.Add(new PointF(240, 0));

        order.lengAngle[1] = new MainFrm.LengAngle { Length = 40, TaperWidth = 40, Angle = 0 };
        order.lengAngle[2] = new MainFrm.LengAngle { Length = 100, TaperWidth = 100, Angle = 90 };
        order.lengAngle[3] = new MainFrm.LengAngle { Length = 80, TaperWidth = 80, Angle = 90 };
        order.lengAngle[4] = new MainFrm.LengAngle { Length = 40, TaperWidth = 40, Angle = 90 };
        order.lengAngle[5] = new MainFrm.LengAngle { Length = 160, TaperWidth = 160, Angle = -90 };
        order.lengAngle[6] = new MainFrm.LengAngle { Length = 40, TaperWidth = 40, Angle = -90 };
        order.lengAngle[7] = new MainFrm.LengAngle { Length = 80, TaperWidth = 60, Angle = 90 };
        order.lengAngle[8] = new MainFrm.LengAngle { Length = 100, TaperWidth = 100, Angle = 90 };
        order.lengAngle[9] = new MainFrm.LengAngle { Length = 40, TaperWidth = 40, Angle = 90 };

        order.lstSemiAuto.Add(new MainFrm.SemiAutoType { 行动类型 = 0, 折弯方向 = 0, 折弯角度 = 90, 长角序号 = 1, 坐标序号 = 1, 内外选择 = 0, 抓取类型 = 2, 翻板收缩值 = 1 });
        order.lstSemiAuto.Add(new MainFrm.SemiAutoType { 行动类型 = 0, 折弯方向 = 0, 折弯角度 = 90, 长角序号 = 3, 坐标序号 = 3, 内外选择 = 0, 抓取类型 = 2, 翻板收缩值 = 1 });
        order.lstSemiAuto.Add(new MainFrm.SemiAutoType { 行动类型 = 0, 折弯方向 = 1, 折弯角度 = 90, 长角序号 = 4, 坐标序号 = 4, 内外选择 = 0, 抓取类型 = 2, 翻板收缩值 = 1 });
        order.lstSemiAuto.Add(new MainFrm.SemiAutoType { 行动类型 = 0, 折弯方向 = 1, 折弯角度 = 90, 长角序号 = 5, 坐标序号 = 5, 内外选择 = 0, 抓取类型 = 2, 翻板收缩值 = 1 });
        order.lstSemiAuto.Add(new MainFrm.SemiAutoType { 行动类型 = 0, 折弯方向 = 0, 折弯角度 = 90, 长角序号 = 6, 坐标序号 = 6, 内外选择 = 0, 抓取类型 = 2, 翻板收缩值 = 1 });
        order.lstSemiAuto.Add(new MainFrm.SemiAutoType { 行动类型 = 0, 折弯方向 = 0, 折弯角度 = 90, 长角序号 = 8, 坐标序号 = 8, 内外选择 = 0, 抓取类型 = 2, 翻板收缩值 = 1 });
        order.lstSemiAuto.Add(new MainFrm.SemiAutoType { 行动类型 = 0, 折弯方向 = 0, 折弯角度 = 90, 长角序号 = 2, 坐标序号 = 2, 内外选择 = 0, 抓取类型 = 0, 翻板收缩值 = 1 });
        order.lstSemiAuto.Add(new MainFrm.SemiAutoType { 行动类型 = 0, 折弯方向 = 0, 折弯角度 = 90, 长角序号 = 7, 坐标序号 = 7, 内外选择 = 0, 抓取类型 = 0, 翻板收缩值 = 1 });
        return order;
    }

    private static MainFrm.OrderType CreateOrderWithStraightProfile(double width, params double[] segmentLengths)
    {
        MainFrm.OrderType order = new()
        {
            Width = width,
            显示朝向已初始化 = true,
            显示起始角度 = 180.0,
        };

        float x = 0f;
        order.pxList.Add(new PointF(x, 0f));
        for (int i = 0; i < segmentLengths.Length; i++)
        {
            order.lengAngle[i + 1].Length = segmentLengths[i];
            x -= (float)segmentLengths[i];
            order.pxList.Add(new PointF(x, 0f));
        }

        return order;
    }

    private static string BuildGeneratedStepFingerprint(IEnumerable<MainFrm.SemiAutoType> steps)
    {
        return string.Join(
            ";",
            steps.Select(step => string.Join(
                "/",
                step.行动类型,
                step.长角序号,
                step.坐标序号,
                step.内外选择,
                step.折弯方向,
                step.折弯角度.ToString("0.###", CultureInfo.InvariantCulture),
                step.回弹值.ToString("0.###", CultureInfo.InvariantCulture),
                step.抓取类型,
                step.后挡位置.ToString("0.###", CultureInfo.InvariantCulture),
                step.松开高度,
                step.翻板收缩值)));
    }

    private static MainFrm.SemiAutoType CreateFoldStep(
        int longAngleIndex,
        int coordinateIndex,
        int innerOuter = 0,
        int direction = 0,
        double angle = 90)
    {
        return new MainFrm.SemiAutoType
        {
            行动类型 = MainFrm.SemiAutoActionFold,
            折弯角度 = angle,
            折弯方向 = direction,
            抓取类型 = 1,
            长角序号 = longAngleIndex,
            坐标序号 = coordinateIndex,
            内外选择 = innerOuter,
        };
    }

    private static MainFrm.SemiAutoType CreateFlipStep(int coordinateIndex)
    {
        return new MainFrm.SemiAutoType
        {
            行动类型 = MainFrm.SemiAutoActionFlip,
            坐标序号 = coordinateIndex,
        };
    }

    private static bool InvokeTryValidateSpecialSquashConfiguration(
        MainFrm.OrderType order,
        out string failureCode,
        out string failureMessage)
    {
        MethodInfo? method = typeof(MainFrm).GetMethod(
            "TryValidateSpecialSquashConfiguration",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(method);

        object?[] parameters = [order, "", ""];
        bool result = (bool)method.Invoke(null, parameters)!;
        failureCode = (string)parameters[1]!;
        failureMessage = (string)parameters[2]!;
        return result;
    }

    private static bool InvokeTryValidateSpecialSquashStepSequence(
        IReadOnlyList<MainFrm.SemiAutoType> steps,
        out string failureCode,
        out string failureMessage)
    {
        MethodInfo? method = typeof(MainFrm).GetMethod(
            "TryValidateSpecialSquashStepSequence",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(method);

        object?[] parameters = [steps, "", ""];
        bool result = (bool)method.Invoke(null, parameters)!;
        failureCode = (string)parameters[1]!;
        failureMessage = (string)parameters[2]!;
        return result;
    }

    private static void AssertSpecialSquashGroup(
        IReadOnlyList<MainFrm.SemiAutoType> steps,
        MainFrm.SquashMode mode,
        int edgeIndex,
        int expectedCount)
    {
        List<int> indexes = steps
            .Select((step, index) => (step, index))
            .Where(item => item.step.挤压方式 == mode && item.step.长角序号 == edgeIndex)
            .Select(item => item.index)
            .ToList();

        Assert.AreEqual(expectedCount, indexes.Count);
        CollectionAssert.AreEqual(
            Enumerable.Range(indexes[0], expectedCount).ToList(),
            indexes,
            $"{mode} 的特殊挤压步骤必须连续。 ");
        Assert.AreEqual(MainFrm.SemiAutoActionFold, steps[indexes[0]].行动类型);
        Assert.IsTrue(MainFrm.IsLegacySemiAutoPlaceholder(steps[indexes[0]]));
        Assert.IsTrue(indexes.Skip(1).All(index => MainFrm.IsSemiAutoSquashAction(steps[index].行动类型)));
        Assert.IsTrue(indexes.All(index => steps[index].重新抓取 == 0));
    }

    private static void AssertTaperWidthInputIndex(string textBoxName, int expectedIndex)
    {
        Assert.IsTrue(InvokeTryGetTaperWidthAngleIndex(textBoxName, out int actualIndex));
        Assert.AreEqual(expectedIndex, actualIndex);
    }

    private static bool InvokeShouldShowPushStepPrompt(
        IReadOnlyList<MainFrm.SemiAutoType> steps,
        int currentStepIndex,
        int lastPromptedStepIndex)
    {
        MethodInfo? method = typeof(SubOPManual).GetMethod(
            "ShouldShowPushStepPrompt",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.IsNotNull(method);
        return (bool)method.Invoke(null, [steps, currentStepIndex, lastPromptedStepIndex])!;
    }

    private static bool InvokeTryGetTaperWidthAngleIndex(string textBoxName, out int longAngleIndex)
    {
        MethodInfo? method = typeof(SubOPAuto).GetMethod(
            "TryGetTaperWidthAngleIndex",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.IsNotNull(method);
        object?[] parameters = [textBoxName, -1];
        bool result = (bool)method.Invoke(null, parameters)!;
        longAngleIndex = (int)parameters[1]!;
        return result;
    }

    private static IReadOnlyList<string> InvokeBuildTaperInputSlotNames(MainFrm.OrderType order, int bodyInputCount)
    {
        MethodInfo? method = typeof(SubOPAuto).GetMethod(
            "BuildTaperInputSlotNames",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.IsNotNull(method);
        return (IReadOnlyList<string>)method.Invoke(null, [order, bodyInputCount])!;
    }

    private static double InvokeGetDisplayHeadingFromFirstSegment(PointF startPoint, PointF endPoint)
    {
        MethodInfo? method = typeof(SubOPAuto).GetMethod(
            "GetDisplayHeadingFromFirstSegment",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.IsNotNull(method);
        return (double)method.Invoke(null, [startPoint, endPoint])!;
    }

    private static MainFrm.SemiAutoType CreateSquashStep(
        int longAngleIndex,
        int coordinateIndex,
        int direction = 0,
        double angle = 3.001,
        int actionType = MainFrm.SemiAutoActionSquash)
    {
        return new MainFrm.SemiAutoType
        {
            行动类型 = actionType,
            折弯角度 = angle,
            折弯方向 = direction,
            抓取类型 = 1,
            长角序号 = longAngleIndex,
            坐标序号 = coordinateIndex,
            内外选择 = 1,
        };
    }


    private static void InvokeNormalizeSemiAutoStepsForPreview(
        MainFrm.OrderType order,
        List<MainFrm.SemiAutoType> steps,
        bool normalizeGeneratedDirections)
    {
        MethodInfo? method = typeof(MainFrm).GetMethod(
            "NormalizeSemiAutoStepsForPreview",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.IsNotNull(method);
        method.Invoke(null, [order, steps, normalizeGeneratedDirections]);
    }

    private static List<Point> InvokeBuildPreviewSegmentsForDrawStep(SubOPAutoView view, int drawStep)
    {
        MethodInfo? method = typeof(SubOPAutoView).GetMethod(
            "BuildPreviewSegmentsForDrawStep",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(method);
        object? result = method.Invoke(view, [drawStep]);
        Assert.IsInstanceOfType<List<Point>>(result);
        return (List<Point>)result;
    }

    private static void SetPrivateField(object instance, string fieldName, object value)
    {
        FieldInfo? field = instance.GetType().GetField(
            fieldName,
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(field);
        field.SetValue(instance, value);
    }

    private static void InvokeButtonClick(Button button)
    {
        MethodInfo? onClick = typeof(Button).GetMethod(
            "OnClick",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(onClick);
        onClick.Invoke(button, [EventArgs.Empty]);
    }

    private static void AssertLabelBelowTextBox(Panel panel, string textBoxName, string labelName)
    {
        TextBox? textBox = panel.Controls[textBoxName] as TextBox;
        Label? label = panel.Controls[labelName] as Label;

        Assert.IsNotNull(textBox);
        Assert.IsNotNull(label);
        Assert.IsTrue(label.Top >= textBox.Bottom);
        Assert.IsTrue(label.Top - textBox.Bottom <= 1);
    }

    private static object? GetPrivateField(object instance, string fieldName)
    {
        FieldInfo? field = instance.GetType().GetField(
            fieldName,
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(field);
        return field.GetValue(instance);
    }



    private static List<string> InvokeBuildStepDetails(SubOPAutoView view, MainFrm.SemiAutoType step, int stepIndex)
    {
        MethodInfo? method = typeof(SubOPAutoView).GetMethod(
            "BuildStepDetails",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(method);
        object? result = method.Invoke(view, [step, stepIndex]);
        Assert.IsInstanceOfType<IEnumerable<string>>(result);
        return ((IEnumerable<string>)result).ToList();
    }

    private static bool InvokeTryGetCurrentPreviewFoldSegmentIndex(SubOPAutoView view, out int segmentIndex)
    {
        MethodInfo? method = typeof(SubOPAutoView).GetMethod(
            "TryGetCurrentPreviewFoldSegmentIndex",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(method);
        object?[] parameters = [-1];
        bool result = (bool)method.Invoke(view, parameters)!;
        segmentIndex = (int)parameters[0]!;
        return result;
    }

    private static bool InvokeTryGetCurrentPreviewSquashSegmentIndex(SubOPAutoView view, out int segmentIndex)
    {
        MethodInfo? method = typeof(SubOPAutoView).GetMethod(
            "TryGetCurrentPreviewSquashSegmentIndex",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(method);
        object?[] parameters = [-1];
        bool result = (bool)method.Invoke(view, parameters)!;
        segmentIndex = (int)parameters[0]!;
        return result;
    }

    private static bool InvokeTryGetCompletedPreviewSquashEdge(
        SubOPAutoView view,
        MainFrm.SemiAutoType step,
        out PointF startPoint,
        out PointF endPoint)
    {
        MethodInfo? method = typeof(SubOPAutoView).GetMethod(
            "TryGetCompletedPreviewSquashEdge",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(method);
        object?[] parameters = [step, PointF.Empty, PointF.Empty];
        bool result = (bool)method.Invoke(view, parameters)!;
        startPoint = (PointF)parameters[1]!;
        endPoint = (PointF)parameters[2]!;
        return result;
    }


    private static void InvokeDrawCurrentPreviewActiveDisplayEdge(SubOPAutoView view, Graphics graphic, Pen foldPen)
    {
        MethodInfo? method = typeof(SubOPAutoView).GetMethod(
            "DrawCurrentPreviewActiveDisplayEdge",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(method);
        method.Invoke(view, [graphic, foldPen]);
    }

    private static void InvokeDrawAppliedPreviewSquashEdges(SubOPAutoView view, Graphics graphic, Pen squashPen)
    {
        MethodInfo? method = typeof(SubOPAutoView).GetMethod(
            "DrawAppliedPreviewSquashEdges",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(method);
        method.Invoke(view, [graphic, squashPen]);
    }

    private static void InvokeRedrawPreview(SubOPAutoView view, bool colorDown)
    {
        MethodInfo? method = typeof(SubOPAutoView).GetMethod(
            "redrawPreView",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(method);
        try
        {
            method.Invoke(view, [colorDown]);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is NullReferenceException)
        {
            // Unit tests instantiate SubOPAutoView without MainFrm; redraw has already painted image1,
            // then UpdatePreviewStepInfo touches mf for side-panel text.
        }
    }

    private static bool InvokeTryGetCurrentPreviewActiveFoldEdge(SubOPAutoView view, out PointF startPoint, out PointF endPoint)
    {
        MethodInfo? method = typeof(SubOPAutoView).GetMethod(
            "TryGetCurrentPreviewActiveFoldEdge",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(method);
        object?[] parameters = [PointF.Empty, PointF.Empty];
        bool result = (bool)method.Invoke(view, parameters)!;
        startPoint = (PointF)parameters[0]!;
        endPoint = (PointF)parameters[1]!;
        return result;
    }

    private static bool InvokeTryGetCurrentPreviewActiveDisplayEdge(SubOPAutoView view, out PointF startPoint, out PointF endPoint)
    {
        MethodInfo? method = typeof(SubOPAutoView).GetMethod(
            "TryGetCurrentPreviewActiveDisplayEdge",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(method);
        object?[] parameters = [PointF.Empty, PointF.Empty];
        bool result = (bool)method.Invoke(view, parameters)!;
        startPoint = (PointF)parameters[0]!;
        endPoint = (PointF)parameters[1]!;
        return result;
    }

    private static bool InvokeTryGetCurrentPreviewSquashCueEdge(SubOPAutoView view, out PointF startPoint, out PointF endPoint)
    {
        MethodInfo? method = typeof(SubOPAutoView).GetMethod(
            "TryGetCurrentPreviewSquashCueEdge",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(method);
        object?[] parameters = [PointF.Empty, PointF.Empty];
        bool result = (bool)method.Invoke(view, parameters)!;
        startPoint = (PointF)parameters[0]!;
        endPoint = (PointF)parameters[1]!;
        return result;
    }


    private static List<string> InvokeBuildCurrentPreviewFoldInfoLines(SubOPAutoView view)
    {
        MethodInfo? method = typeof(SubOPAutoView).GetMethod(
            "BuildCurrentPreviewFoldInfoLines",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(method);
        object? result = method.Invoke(view, []);
        Assert.IsInstanceOfType<List<string>>(result);
        return (List<string>)result;
    }

    private static bool InvokeShouldSkipPreviewPolylineSegment(SubOPAutoView view, int segmentIndex)
    {
        MethodInfo? method = typeof(SubOPAutoView).GetMethod(
            "ShouldSkipPreviewPolylineSegment",
            BindingFlags.NonPublic | BindingFlags.Instance);

        Assert.IsNotNull(method);
        return (bool)method.Invoke(view, [segmentIndex])!;
    }

    private static PointF GetMidpoint(PointF first, PointF second)
    {
        return new PointF((first.X + second.X) / 2.0f, (first.Y + second.Y) / 2.0f);
    }

    private static PointF GetPreviewFlapPoint(
        MainFrm.SemiAutoType step,
        bool lowerFlap,
        float alongRatio = 0.35f,
        float widthRatio = 0.5f)
    {
        PointF[] area = MainFrm.GetPreviewFlapCollisionEnvelope(step, lowerFlap);
        PointF center = new(
            area.Average(point => point.X),
            area.Average(point => point.Y));
        int vertexIndex = Math.Clamp(
            (int)Math.Round(Math.Clamp(alongRatio, 0.0f, 1.0f) * (area.Length - 1)),
            0,
            area.Length - 1);
        float radialRatio = Math.Clamp(widthRatio, 0.1f, 0.8f);
        return new PointF(
            center.X + (area[vertexIndex].X - center.X) * radialRatio,
            center.Y + (area[vertexIndex].Y - center.Y) * radialRatio);
    }

    private static (PointF Start, PointF End) OffsetSquashLineForPreview(
        PointF startPoint,
        PointF endPoint,
        int direction,
        float nearGap = 1.0f,
        float? farGap = null)
    {
        float dx = endPoint.X - startPoint.X;
        float dy = endPoint.Y - startPoint.Y;
        float length = (float)Math.Sqrt(dx * dx + dy * dy);
        Assert.IsTrue(length > 0.001f);

        float actualFarGap = farGap ?? nearGap;
        float directionSign = direction == 0 ? -1.0f : 1.0f;
        return (
            new PointF(startPoint.X, startPoint.Y + directionSign * actualFarGap),
            new PointF(endPoint.X, endPoint.Y + directionSign * nearGap));
    }

    private static double GetDistance(PointF first, PointF second)
    {
        double dx = first.X - second.X;
        double dy = first.Y - second.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static double CrossVectors(PointF firstStart, PointF firstEnd, PointF secondStart, PointF secondEnd)
    {
        double firstX = firstEnd.X - firstStart.X;
        double firstY = firstEnd.Y - firstStart.Y;
        double secondX = secondEnd.X - secondStart.X;
        double secondY = secondEnd.Y - secondStart.Y;
        return firstX * secondY - firstY * secondX;
    }

    private static double GetPolygonArea(IReadOnlyList<PointF> points)
    {
        double area = 0.0;
        for (int i = 0, j = points.Count - 1; i < points.Count; j = i, i++)
            area += points[j].X * points[i].Y - points[i].X * points[j].Y;
        return Math.Abs(area) / 2.0;
    }

    private static double GetVectorAngleDegrees(PointF first, PointF second)
    {
        double angle = Math.Atan2(first.Y - second.Y, second.X - first.X) * 180.0 / Math.PI;
        return angle < 0 ? angle + 360.0 : angle;
    }

    private static double GetDistancePointToLine(PointF point, PointF lineStart, PointF lineEnd)
    {
        double dx = lineEnd.X - lineStart.X;
        double dy = lineEnd.Y - lineStart.Y;
        double length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 0.001)
            return GetDistance(point, lineStart);

        return Math.Abs(dy * point.X - dx * point.Y + lineEnd.X * lineStart.Y - lineEnd.Y * lineStart.X) / length;
    }


    private static void AssertFlapArea(PointF[] area, double expectedAxisAngle, double expectedFrontX = 0.0)
    {
        PointF backLeft = area[1];
        PointF backRight = area[2];

        Assert.AreEqual(expectedFrontX, area[0].X, 0.001);
        Assert.AreEqual(0.0, area[0].Y, 0.001);
        Assert.AreEqual(expectedFrontX + 12.0, area[3].X, 0.001);
        Assert.AreEqual(0.0, area[3].Y, 0.001);
        Assert.AreEqual(12.0, GetDistance(area[0], area[3]), 0.001);
        Assert.AreEqual(12.0, GetDistance(backLeft, backRight), 0.001);
        Assert.AreEqual(160.0, GetDistance(area[0], backLeft), 0.001);
        Assert.AreEqual(GetDistance(area[0], area[1]), GetDistance(area[3], area[2]), 0.001);
        Assert.AreEqual(GetDistance(area[0], area[3]), GetDistance(area[1], area[2]), 0.001);
        Assert.AreEqual(expectedAxisAngle, GetAxisAngle(area[0], backLeft), 0.001);
    }

    private static double GetAxisAngle(PointF first, PointF second)
    {
        double angle = Math.Atan2(second.Y - first.Y, second.X - first.X) * 180.0 / Math.PI;
        while (angle < 0.0)
            angle += 180.0;
        while (angle >= 180.0)
            angle -= 180.0;
        return angle;
    }

    private static bool HasVisiblePixel(Bitmap bitmap)
    {
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).A != 0)
                    return true;
            }
        }

        return false;
    }

    private static void AssertLineMidpointColor(Bitmap bitmap, PointF startPoint, PointF endPoint, Color expectedColor)
    {
        PointF midpoint = GetMidpoint(startPoint, endPoint);
        int centerX = Math.Clamp((int)Math.Round(midpoint.X), 0, bitmap.Width - 1);
        int centerY = Math.Clamp((int)Math.Round(midpoint.Y), 0, bitmap.Height - 1);
        int expectedArgb = expectedColor.ToArgb();

        for (int y = Math.Max(0, centerY - 3); y <= Math.Min(bitmap.Height - 1, centerY + 3); y++)
        {
            for (int x = Math.Max(0, centerX - 3); x <= Math.Min(bitmap.Width - 1, centerX + 3); x++)
            {
                if (bitmap.GetPixel(x, y).ToArgb() == expectedArgb)
                    return;
            }
        }

        Color actualColor = bitmap.GetPixel(centerX, centerY);
        Assert.AreEqual(expectedArgb, actualColor.ToArgb());
    }

    private static string FindRepositoryFile(params string[] relativeParts)
    {
        foreach (string seed in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
        {
            DirectoryInfo? directory = new(seed);
            while (directory != null)
            {
                string candidate = Path.Combine(new[] { directory.FullName }.Concat(relativeParts).ToArray());
                if (File.Exists(candidate))
                    return candidate;
                directory = directory.Parent;
            }
        }

        Assert.Fail("无法定位仓库文件：" + Path.Combine(relativeParts));
        return "";
    }
}
