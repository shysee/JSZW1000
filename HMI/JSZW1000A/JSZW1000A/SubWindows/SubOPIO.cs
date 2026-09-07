using System.Globalization;

namespace JSZW1000A.SubWindows
{
    public partial class SubOPIO : UserControl
    {
        private sealed record IoPoint(string Symbol, string ChineseName);

        private sealed record IoModule(string Terminal, string ModuleType, IoPoint[] Points);

        private static readonly IoModule[] Jszw400DigitalInputModules =
        {
            new("Term 4", "EL1008", new[]
            {
                new IoPoint("In_pedal1_UnClamp", "脚踏1－钳口放松"),
                new IoPoint("In_pedal1_Clamp", "脚踏1－钳口夹紧"),
                new IoPoint("In_pedal1_Slitter", "脚踏1－拉刀"),
                new IoPoint("In_pedal1_SlitterBack", "脚踏1－拉刀返回"),
                new IoPoint("In_pedal1_Fold", "脚踏1－折弯"),
                new IoPoint("In_pedal1_Gripper", "脚踏1－后定位夹钳"),
                new IoPoint("In_swOperator", "操作员开关"),
                new IoPoint("In_btnReset", "复位按钮")
            }),
            new("Term 5", "EL1008", new[]
            {
                new IoPoint("In_sigSlitLmt0", "拉刀原点停止接近"),
                new IoPoint("In_sigSlitSlw0", "拉刀原点慢速接近"),
                new IoPoint("In_sigSlitSlw1", "拉刀前进慢速接近"),
                new IoPoint("In_sigSlitLmt1", "拉刀前进停止接近"),
                new IoPoint("In_sigTopApron_FoldHome", "上翻板折弯原点"),
                new IoPoint("In_sigTopApron_SlideFWD", "上翻板滑动前进"),
                new IoPoint("In_sigBtmApron_FoldHome", "下翻板折弯原点"),
                new IoPoint("In_sigBtmApron_SlideFWD", "下翻板滑动前进")
            }),
            new("Term 6", "EL1008", new[]
            {
                new IoPoint("In_sigClampMute", "钳口静音接近"),
                new IoPoint("In_sigGaugingRear", "板厚接近开关3"),
                new IoPoint("In_sigGaugingMid", "板厚接近开关2"),
                new IoPoint("In_sigGaugingFrnt", "板厚接近开关1"),
                new IoPoint("In_sigBoardPresent", "有板检测"),
                new IoPoint("In_bak35", "备用2"),
                new IoPoint("In_SigSheetDetect1", "板材检测1"),
                new IoPoint("In_SigSheetDetect2", "板材检测2")
            }),
            new("Term 7", "EL1008", new[]
            {
                new IoPoint("In_swLC_Enable", "激光光幕校准开关"),
                new IoPoint("In_sigLaserFinger", "激光传感器"),
                new IoPoint("In_sigLC_VShort", "垂直光幕（短）"),
                new IoPoint("In_sigLC_VLong", "垂直光幕（长）"),
                new IoPoint("In_sigLC_H", "水平光幕"),
                new IoPoint("In_EMG_RopeStop", "拉绳限位"),
                new IoPoint("In_sigPumpJam", "油泵堵塞报警"),
                new IoPoint("In_sigLubeJam", "润滑堵塞报警")
            }),
            new("Term 8", "EL1008", new[]
            {
                new IoPoint("In_EMG_MainCabinet", "操作台急停"),
                new IoPoint("In_EMG_HandleCabinet", "主控柜急停"),
                new IoPoint("In_PowerON", "电源启动"),
                new IoPoint("In_VltA_Running", "油泵变频A启动"),
                new IoPoint("In_VltB_Running", "油泵变频B启动"),
                new IoPoint("In_Vlt_Alarm", "变频无报警"),
                new IoPoint("In_PumpLow_Alarm", "油泵液位低"),
                new IoPoint("In_VltSlitter_Running", "拉刀变频启动")
            })
        };

        private static readonly IoModule[] Jszw400DigitalOutputModules =
        {
            new("Term 9", "EL2008", new[]
            {
                new IoPoint("Out_ApronBtm_SlideFWD", "下翻板滑动前移"),
                new IoPoint("Out_ApronBtm_SlideBWD", "下翻板滑动后移"),
                new IoPoint("Out_ApronBtm_FoldFWD", "下翻板折弯前进"),
                new IoPoint("Out_ApronBtm_FoldBWD", "下翻板折弯返回"),
                new IoPoint("Out_ApronTop_SlideFWD", "上翻板滑动前移"),
                new IoPoint("Out_ApronTop_SlideBWD", "上翻板滑动后移"),
                new IoPoint("Out_ApronTop_FoldFWD", "上翻板折弯前进"),
                new IoPoint("Out_ApronTop_FoldBWD", "上翻板折弯返回")
            }),
            new("Term 10", "EL2008", new[]
            {
                new IoPoint("Out_ClampUp", "钳口放松"),
                new IoPoint("Out_ClampDown", "钳口夹紧"),
                new IoPoint("Out_SuctionCup1Vent", "上料吸盘1放气"),
                new IoPoint("Out_SuctionCup1Suction", "上料吸盘1吸气"),
                new IoPoint("Out_PumpA_Load_Ligh", "泵B卸荷－轻型"),
                new IoPoint("Out_PumpA_Load_Heav", "泵B卸荷－重型"),
                new IoPoint("Out_PumpB_Load_Ligh", "泵A卸荷－轻型"),
                new IoPoint("Out_PumpB_Load_Heav", "泵A卸荷－重型")
            }),
            new("Term 11", "EL2008", new[]
            {
                new IoPoint("Out_GaugingF_Ext", "板厚调整油缸1伸出"),
                new IoPoint("Out_GaugingF_Rtn", "板厚调整油缸1缩回"),
                new IoPoint("Out_GaugingR_Ext", "板厚调整油缸2伸出"),
                new IoPoint("Out_GaugingR_Rtn", "板厚调整油缸2缩回"),
                new IoPoint("Out_Gripper", "后定位夹钳气缸夹紧"),
                new IoPoint("Out_Gripper2", "后定位夹钳气缸夹紧2"),
                new IoPoint("Out_GripperDatum_S0", "挡板气缸1伸出"),
                new IoPoint("Out_GripperDatum_S1", "挡板气缸2伸出")
            }),
            new("Term 12", "EL2008", new[]
            {
                new IoPoint("Out_PumpA_ST", "油泵A正转"),
                new IoPoint("Out_PumpB_ST", "油泵B正转"),
                new IoPoint("Out_SlitterFwd", "拉刀正转"),
                new IoPoint("Out_SlitterBwd", "拉刀反转"),
                new IoPoint("Out_SlitterSpeed", "拉刀高低速"),
                new IoPoint("Out_LubePump", "润滑泵"),
                new IoPoint("Out_SuctionCup2Vent", "上料吸盘2放气"),
                new IoPoint("Out_SuctionCup2Suction", "上料吸盘2吸气")
            }),
            new("Term 13", "EL2008", new[]
            {
                new IoPoint("Out_OpLed_Red", "操作员指示灯－红"),
                new IoPoint("Out_OpLed_Yellow", "操作员指示灯－黄"),
                new IoPoint("Out_OpLed_Green", "操作员指示灯－绿"),
                new IoPoint("Out_OpLed_Beep", "操作员指示灯蜂鸣器"),
                new IoPoint("Out_Led_Red", "灯条－红"),
                new IoPoint("Out_Led_Yellow", "灯条－黄"),
                new IoPoint("Out_Led_Green", "灯条－绿"),
                new IoPoint("Out_Gripper3", "后定位夹钳气缸夹紧3")
            }),
            new("Term 15", "EL2008", new[]
            {
                new IoPoint("Out_FlipCupVent1", "翻转吸盘1放气"),
                new IoPoint("Out_FlipCupSuction1", "翻转吸盘1吸气"),
                new IoPoint("Out_FlipCupVent2", "翻转吸盘2放气"),
                new IoPoint("Out_FlipCupSuction2", "翻转吸盘2吸气"),
                new IoPoint("Out_bak54", "备用54"),
                new IoPoint("Out_bak55", "备用55"),
                new IoPoint("Out_bak56", "备用56"),
                new IoPoint("Out_EMG_RopeStop", "拉绳急停断电")
            })
        };

        private static readonly IoModule[] Jszw400AnalogInputModules =
        {
            new("Term 16", "EL3004", new[]
            {
                new IoPoint("ANALOG_in_TopApronFold", "上翻板角度位移"),
                new IoPoint("ANALOG_in_TopApronSlide", "上翻板滑动位移"),
                new IoPoint("ANALOG_in_BtmApronFold", "下翻板角度位移"),
                new IoPoint("ANALOG_in_BtmApronSlide", "下翻板滑动位移")
            }),
            new("Term 17", "EL3004", new[]
            {
                new IoPoint("ANALOG_in_ClampHeight", "钳口高度位移"),
                new IoPoint("ANALOG_in_PumpPress", "压力传感器"),
                new IoPoint("ANALOG_in_bak23", "模拟量备用23"),
                new IoPoint("ANALOG_in_bak24", "模拟量备用24")
            }),
            new("Term 19", "EL3024", new[]
            {
                new IoPoint("ANALOG_in_PumpTemp", "油箱温度"),
                new IoPoint("ANALOG_in_LiquidHeight", "液位高度"),
                new IoPoint("ANALOG_in_bak43", "模拟量备用43"),
                new IoPoint("ANALOG_in_bak44", "模拟量备用44")
            })
        };

        private static readonly IoModule[] Jszw400AnalogOutputModules =
        {
            new("Term 18", "EL4004", new[]
            {
                new IoPoint("ANALOG_out_PumpA", "油泵A输出"),
                new IoPoint("ANALOG_out_PumpB", "油泵B输出"),
                new IoPoint("ANALOG_out_bak3", "模拟量输出备用3"),
                new IoPoint("ANALOG_out_bak4", "模拟量输出备用4")
            })
        };

        private static readonly IoModule[] DigitalInputModules =
        {
            new("Term 2", "EL1008", new[]
            {
                new IoPoint("In_pedal1_UnClamp", "脚踏1－钳口放松"),
                new IoPoint("In_pedal1_Clamp", "脚踏1－钳口夹紧"),
                new IoPoint("In_pedal1_Fold", "脚踏1－折弯"),
                new IoPoint("In_pedal1_Gripper", "脚踏1－后定位夹钳"),
                new IoPoint("In_pedal1_Slitter", "脚踏1－拉刀"),
                new IoPoint("In_pedal1_SlitterBack", "脚踏1－拉刀返回"),
                new IoPoint("In_pedal2_UnClamp", "脚踏2－钳口放松"),
                new IoPoint("In_pedal2_Clamp", "脚踏2－钳口夹紧")
            }),
            new("Term 3", "EL1008", new[]
            {
                new IoPoint("In_pedal2_Slitter", "脚踏2－拉刀"),
                new IoPoint("In_pedal2_SlitterBack", "脚踏2－拉刀返回"),
                new IoPoint("In_pedal2_Gripper", "脚踏2－后定位夹钳"),
                new IoPoint("In_EMG_HandleCabinet", "主控柜急停"),
                new IoPoint("In_EMG_MainCabinet", "操作台急停"),
                new IoPoint("In_swOperator", "操作员开关"),
                new IoPoint("In_btnReset", "复位按钮"),
                new IoPoint("In_PowerON", "电源启动")
            }),
            new("Term 4", "EL1008", new[]
            {
                new IoPoint("In_sigSlitLmt0", "拉刀原点停止接近"),
                new IoPoint("In_sigSlitSlw0", "拉刀原点慢速接近"),
                new IoPoint("In_sigSlitLmt1", "拉刀前进停止接近"),
                new IoPoint("In_sigSlitSlw1", "拉刀前进慢速接近"),
                new IoPoint("In_sigTopApron_FoldHome", "上翻板折弯原点"),
                new IoPoint("In_sigTopApron_SlideFWD", "上翻板滑动前进"),
                new IoPoint("In_sigBtmApron_FoldHome", "下翻板折弯原点"),
                new IoPoint("In_sigBtmApron_SlideFWD", "下翻板滑动前进")
            }),
            new("Term 5", "EL1008", new[]
            {
                new IoPoint("In_sigClampMute", "钳口静音接近"),
                new IoPoint("In_sigGaugingFrnt", "板厚接近开关1"),
                new IoPoint("In_sigGaugingMid", "板厚接近开关2"),
                new IoPoint("In_sigGaugingRear", "板厚接近开关3"),
                new IoPoint("In_sigBoardPresent", "有板检测"),
                new IoPoint("In_sigBtm_SlideFWD2", "下翻板滑动前进2"),
                new IoPoint("In_bak36", "备用36"),
                new IoPoint("In_bak37", "备用37")
            }),
            new("Term 6", "EL1008", new[]
            {
                new IoPoint("In_swLC_Enable", "激光光幕校准开关"),
                new IoPoint("In_sigLaserFinger", "激光传感器"),
                new IoPoint("In_sigLC_VShort", "垂直光幕（短）"),
                new IoPoint("In_sigLC_VLong", "垂直光幕（长）"),
                new IoPoint("In_sigLC_H", "水平光幕"),
                new IoPoint("In_EMG_RopeStop", "拉绳限位"),
                new IoPoint("In_bak46", "备用46"),
                new IoPoint("In_bak47", "备用47")
            }),
            new("Term 7", "EL1008", new[]
            {
                new IoPoint("In_OutFeedLift_UpLimit", "出料升降伺服上行程限位 E5.0"),
                new IoPoint("In_OutFeedLift_DownLimit", "出料升降伺服下行程限位 E5.1"),
                new IoPoint("In_OutFeedPush_Work", "出料平台伸出限位 E5.2"),
                new IoPoint("In_OutFeedPush_Base", "出料平台缩回限位 E5.3"),
                new IoPoint("In_bak54", "备用54"),
                new IoPoint("In_bak55", "备用55"),
                new IoPoint("In_bak56", "备用56"),
                new IoPoint("In_bak57", "备用57")
            })
        };

        private static readonly IoModule[] DigitalOutputModules =
        {
            new("Term 8", "EL2008", new[]
            {
                new IoPoint("Out_ApronTop_SlideFWD", "上翻板滑动前移"),
                new IoPoint("Out_ApronTop_SlideBWD", "上翻板滑动后移"),
                new IoPoint("Out_ApronTop_FoldFWD", "上翻板折弯前进"),
                new IoPoint("Out_ApronTop_FoldBWD", "上翻板折弯返回"),
                new IoPoint("Out_ApronBtm_SlideFWD", "下翻板滑动前移"),
                new IoPoint("Out_ApronBtm_SlideBWD", "下翻板滑动后移"),
                new IoPoint("Out_ApronBtm_FoldFWD", "下翻板折弯前进"),
                new IoPoint("Out_ApronBtm_FoldBWD", "下翻板折弯返回")
            }),
            new("Term 9", "EL2008", new[]
            {
                new IoPoint("Out_ClampUp", "钳口放松"),
                new IoPoint("Out_ClampDown", "钳口夹紧"),
                new IoPoint("Out_bak12", "备用12"),
                new IoPoint("Out_bak13", "备用13"),
                new IoPoint("Out_bak14", "备用14"),
                new IoPoint("Out_PumpA", "泵A卸荷"),
                new IoPoint("Out_bak16", "备用16"),
                new IoPoint("Out_PumpB", "泵B卸荷")
            }),
            new("Term 10", "EL2008", new[]
            {
                new IoPoint("Out_GaugingF_Ext", "板厚调整油缸1伸出"),
                new IoPoint("Out_GaugingF_Rtn", "板厚调整油缸1缩回"),
                new IoPoint("Out_GaugingR_Ext", "板厚调整油缸2伸出"),
                new IoPoint("Out_GaugingR_Rtn", "板厚调整油缸2缩回"),
                new IoPoint("Out_Gripper", "后定位夹钳气缸夹紧"),
                new IoPoint("Out_bak25", "备用25"),
                new IoPoint("Out_GripperDatum_S0", "挡板气缸1伸出"),
                new IoPoint("Out_GripperDatum_S1", "挡板气缸2伸出")
            }),
            new("Term 11", "EL2008", new[]
            {
                new IoPoint("Out_SlitterFwd", "拉刀前进"),
                new IoPoint("Out_SlitterBwd", "拉刀后退"),
                new IoPoint("Out_SlitterSpeed", "拉刀高低速"),
                new IoPoint("Out_LubePump", "润滑泵"),
                new IoPoint("Out_OutFeedSlopeLift", "出料平台台面坡度气缸 Q3.4"),
                new IoPoint("Out_OutFeedPush_Work", "出料平台伸出气缸 Q3.5"),
                new IoPoint("Out_OutFeedPush_Base", "出料平台缩回气缸 Q3.6"),
                new IoPoint("Out_bak37", "备用37")
            }),
            new("Term 12", "EL2008", new[]
            {
                new IoPoint("Out_OpLed_Red", "操作员指示灯－红"),
                new IoPoint("Out_OpLed_Yellow", "操作员指示灯－黄"),
                new IoPoint("Out_OpLed_Green", "操作员指示灯－绿"),
                new IoPoint("Out_OpLed_Beep", "操作员指示灯－蜂鸣器"),
                new IoPoint("Out_ClampLed_Red", "钳口指示灯－红"),
                new IoPoint("Out_ClampLed_Yellow", "钳口指示灯－黄"),
                new IoPoint("Out_ClampLed_Green", "钳口指示灯－绿"),
                new IoPoint("Out_EMG_RopeStop", "拉绳急停断电")
            }),
            new("Term 13", "EL2008", new[]
            {
                new IoPoint("Out_SuctionCup1Vent", "上料吸盘1放气"),
                new IoPoint("Out_SuctionCup1Suction", "上料吸盘1吸气"),
                new IoPoint("Out_SuctionCup2Vent", "上料吸盘2放气"),
                new IoPoint("Out_SuctionCup2Suction", "上料吸盘2吸气"),
                new IoPoint("Out_FlipCupVent1", "翻转吸盘1放气"),
                new IoPoint("Out_FlipCupSuction1", "翻转吸盘1吸气"),
                new IoPoint("Out_FlipCupVent2", "翻转吸盘2放气"),
                new IoPoint("Out_FlipCupSuction2", "翻转吸盘2吸气")
            })
        };

        private static readonly IoModule[] AnalogInputModules =
        {
            new("Term 14", "EL3004", new[]
            {
                new IoPoint("ANALOG_in_TopApronFold", "上翻板角度位移"),
                new IoPoint("ANALOG_in_TopApronSlide", "上翻板滑动位移"),
                new IoPoint("ANALOG_in_BtmApronFold", "下翻板角度位移"),
                new IoPoint("ANALOG_in_BtmApronSlide", "下翻板滑动位移")
            }),
            new("Term 15", "EL3004", new[]
            {
                new IoPoint("ANALOG_in_ClampHeight", "钳口高度位移"),
                new IoPoint("ANALOG_in_PumpPress", "压力传感器"),
                new IoPoint("ANALOG_in_bak23", "模拟量备用23"),
                new IoPoint("ANALOG_in_BtmApronSlide2", "下翻板滑动位移2")
            }),
            new("Term 16", "EL3024", new[]
            {
                new IoPoint("ANALOG_in_PumpTemp", "油箱温度"),
                new IoPoint("ANALOG_in_LiquidHeight", "液位高度"),
                new IoPoint("ANALOG_in_bak43", "模拟量备用43"),
                new IoPoint("ANALOG_in_bak44", "模拟量备用44")
            })
        };

        private static readonly IoModule[] AnalogOutputModules =
        {
            new("Term 17", "EL4004", new[]
            {
                new IoPoint("ANALOG_out_PumpB_Press", "油泵B油压"),
                new IoPoint("ANALOG_out_PumpB_Flow", "油泵B流量"),
                new IoPoint("ANALOG_out_PumpA_Press", "油泵A油压"),
                new IoPoint("ANALOG_out_PumpA_Flow", "油泵A流量")
            })
        };

        private readonly MainFrm mainForm;
        private readonly IoMachineVariant machineVariant;
        private readonly IoModule[] activeDigitalInputModules;
        private readonly IoModule[] activeDigitalOutputModules;
        private readonly IoModule[] activeAnalogInputModules;
        private readonly IoModule[] activeAnalogOutputModules;
        private bool showAnalog;
        private bool showProcessSteps;
        private int moduleIndex;

        public SubOPIO(MainFrm mainForm)
        {
            this.mainForm = mainForm;
            machineVariant = IoMachineVariantResolver.FromConfiguredMachine(
                MainFrm.ConfigData[MainFrm.L1_GlobalSwitch + 9]);
            bool useJszw400 = machineVariant == IoMachineVariant.Jszw400;
            activeDigitalInputModules = useJszw400 ? Jszw400DigitalInputModules : DigitalInputModules;
            activeDigitalOutputModules = useJszw400 ? Jszw400DigitalOutputModules : DigitalOutputModules;
            activeAnalogInputModules = useJszw400 ? Jszw400AnalogInputModules : AnalogInputModules;
            activeAnalogOutputModules = useJszw400 ? Jszw400AnalogOutputModules : AnalogOutputModules;
            InitializeComponent();
            ApplyLanguage();
            RenderCurrentModules();
        }

        private void SubOPIO_Load(object sender, EventArgs e)
        {
            refreshTimer.Start();
            RefreshSignalValues();
        }

        private void btnDigital_Click(object sender, EventArgs e)
        {
            showAnalog = false;
            showProcessSteps = false;
            moduleIndex = 0;
            RenderCurrentModules();
        }

        private void btnAnalog_Click(object sender, EventArgs e)
        {
            showAnalog = true;
            showProcessSteps = false;
            moduleIndex = 0;
            RenderCurrentModules();
        }

        private void btnProcessSteps_Click(object sender, EventArgs e)
        {
            showProcessSteps = true;
            moduleIndex = 0;
            RenderCurrentModules();
        }

        private void btnPrevious_Click(object sender, EventArgs e)
        {
            moduleIndex = Math.Max(0, moduleIndex - 1);
            RenderCurrentModules();
        }

        private void btnNext_Click(object sender, EventArgs e)
        {
            moduleIndex = Math.Min(GetPageCount() - 1, moduleIndex + 1);
            RenderCurrentModules();
        }

        private void refreshTimer_Tick(object sender, EventArgs e)
        {
            if (Visible)
                RefreshSignalValues();
        }

        private void RenderCurrentModules()
        {
            btnDigital.ForeColor = !showProcessSteps && !showAnalog
                ? Color.FromArgb(96, 176, 255)
                : Color.White;
            btnAnalog.ForeColor = !showProcessSteps && showAnalog
                ? Color.FromArgb(96, 176, 255)
                : Color.White;
            btnProcessSteps.ForeColor = showProcessSteps
                ? Color.FromArgb(96, 176, 255)
                : Color.White;

            if (showProcessSteps)
            {
                SetIoModuleControlsVisible(false);
                RenderProcessSteps();
                return;
            }

            SetIoModuleControlsVisible(true);
            dgvProcessSteps.Visible = false;
            IoModule[] leftModules = showAnalog ? activeAnalogInputModules : activeDigitalInputModules;
            IoModule[] rightModules = showAnalog ? activeAnalogOutputModules : activeDigitalOutputModules;
            RenderModule(dgvInputs, lblInputModule, GetModule(leftModules, moduleIndex));
            RenderModule(dgvOutputs, lblOutputModule, GetModule(rightModules, moduleIndex));

            btnPrevious.Enabled = moduleIndex > 0;
            btnNext.Enabled = moduleIndex < GetPageCount() - 1;
            lblPage.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0}/{1}",
                moduleIndex + 1,
                GetPageCount());

            RefreshSignalValues();
        }

        private void SetIoModuleControlsVisible(bool visible)
        {
            lblInputTitle.Visible = visible;
            lblOutputTitle.Visible = visible;
            lblInputModule.Visible = visible;
            lblOutputModule.Visible = visible;
            dgvInputs.Visible = visible;
            dgvOutputs.Visible = visible;
            btnPrevious.Visible = visible;
            btnNext.Visible = visible;
            lblPage.Visible = visible;
        }

        private void RenderProcessSteps()
        {
            dgvProcessSteps.Rows.Clear();
            foreach (IoProcessStep processStep in IoProcessStepMap.GetEntries(machineVariant))
            {
                dgvProcessSteps.Rows.Add(
                    GetProcessStepDescription(processStep),
                    string.Format(CultureInfo.InvariantCulture, "[{0}]", processStep.HmiIndex),
                    processStep.PlcPath,
                    "—");
            }

            dgvProcessSteps.Visible = true;
            dgvProcessSteps.BringToFront();
            RefreshSignalValues();
        }

        private void RenderModule(DataGridView grid, Label header, IoModule? module)
        {
            grid.Rows.Clear();
            header.Text = module == null
                ? GetText("NotInstalled")
                : string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}  {1}",
                    module.Terminal,
                    module.ModuleType);

            if (module == null)
                return;

            for (int i = 0; i < module.Points.Length; i++)
            {
                IoPoint point = module.Points[i];
                grid.Rows.Add(
                    string.Format(CultureInfo.InvariantCulture, "CH{0}", i + 1),
                    point.Symbol,
                    GetPointDescription(point),
                    "—");
            }
        }

        private void RefreshSignalValues()
        {
            if (!MainFrm.AdsConn)
            {
                lblConnection.Text = GetText("Disconnected");
                lblConnection.ForeColor = Color.FromArgb(255, 96, 96);
                if (showProcessSteps)
                    SetProcessStepsUnavailable();
                else
                {
                    SetUnavailable(dgvInputs);
                    SetUnavailable(dgvOutputs);
                }
                return;
            }

            if (showProcessSteps)
            {
                bool processReadsSucceeded = RefreshProcessStepValues();
                if (processReadsSucceeded)
                {
                    lblConnection.Text = GetText("Connected");
                    lblConnection.ForeColor = Color.FromArgb(88, 214, 141);
                }
                else
                {
                    lblConnection.Text = string.Format(
                        CultureInfo.CurrentCulture,
                        "{0}: {1}",
                        GetText("ReadFailed"),
                        mainForm.LastIoReadError);
                    lblConnection.ForeColor = Color.FromArgb(255, 191, 71);
                }
                return;
            }

            bool allReadsSucceeded = true;
            allReadsSucceeded &= RefreshGridValues(
                dgvInputs,
                GetModule(showAnalog ? activeAnalogInputModules : activeDigitalInputModules, moduleIndex),
                showAnalog);
            allReadsSucceeded &= RefreshGridValues(
                dgvOutputs,
                GetModule(showAnalog ? activeAnalogOutputModules : activeDigitalOutputModules, moduleIndex),
                showAnalog);

            if (allReadsSucceeded)
            {
                lblConnection.Text = GetText("Connected");
                lblConnection.ForeColor = Color.FromArgb(88, 214, 141);
            }
            else
            {
                lblConnection.Text = string.Format(
                    CultureInfo.CurrentCulture,
                    "{0}: {1}",
                    GetText("ReadFailed"),
                    mainForm.LastIoReadError);
                lblConnection.ForeColor = Color.FromArgb(255, 191, 71);
            }
        }

        private bool RefreshProcessStepValues()
        {
            bool allSucceeded = true;
            IoProcessStep[] processSteps = IoProcessStepMap.GetEntries(machineVariant);
            for (int i = 0; i < processSteps.Length && i < dgvProcessSteps.Rows.Count; i++)
            {
                IoProcessStep processStep = processSteps[i];
                DataGridViewCell stepCell = dgvProcessSteps.Rows[i].Cells[3];
                bool succeeded = mainForm.TryReadPlcInt16(
                    $"GVL.Hmi_iArray[{processStep.HmiIndex}]",
                    out short value);
                allSucceeded &= succeeded;
                stepCell.Value = succeeded
                    ? value.ToString(CultureInfo.InvariantCulture)
                    : "—";
                stepCell.Style.ForeColor = succeeded
                    ? Color.FromArgb(96, 176, 255)
                    : Color.FromArgb(255, 191, 71);
                stepCell.Style.BackColor = Color.FromArgb(33, 40, 48);
            }

            return allSucceeded;
        }

        private void SetProcessStepsUnavailable()
        {
            foreach (DataGridViewRow row in dgvProcessSteps.Rows)
            {
                DataGridViewCell stepCell = row.Cells[3];
                stepCell.Value = "—";
                stepCell.Style.ForeColor = Color.FromArgb(255, 191, 71);
                stepCell.Style.BackColor = Color.FromArgb(33, 40, 48);
            }
        }

        private bool RefreshGridValues(DataGridView grid, IoModule? module, bool analog)
        {
            if (module == null)
                return true;

            bool allSucceeded = true;
            for (int i = 0; i < module.Points.Length && i < grid.Rows.Count; i++)
            {
                DataGridViewCell stateCell = grid.Rows[i].Cells[3];
                bool succeeded;

                if (analog)
                {
                    succeeded = mainForm.TryReadIoInt16(module.Points[i].Symbol, out short value);
                    stateCell.Value = succeeded
                        ? value.ToString(CultureInfo.InvariantCulture)
                        : "—";
                    stateCell.Style.ForeColor = succeeded
                        ? Color.FromArgb(96, 176, 255)
                        : Color.FromArgb(255, 191, 71);
                }
                else
                {
                    succeeded = mainForm.TryReadIoBool(module.Points[i].Symbol, out bool value);
                    stateCell.Value = succeeded ? (value ? "ON" : "OFF") : "—";
                    stateCell.Style.ForeColor = !succeeded
                        ? Color.FromArgb(255, 191, 71)
                        : value
                            ? Color.FromArgb(88, 214, 141)
                            : Color.FromArgb(190, 198, 206);
                    stateCell.Style.BackColor = succeeded && value
                        ? Color.FromArgb(38, 78, 59)
                        : Color.FromArgb(33, 40, 48);
                }

                allSucceeded &= succeeded;
            }

            return allSucceeded;
        }

        private static void SetUnavailable(DataGridView grid)
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                DataGridViewCell stateCell = row.Cells[3];
                stateCell.Value = "—";
                stateCell.Style.ForeColor = Color.FromArgb(255, 191, 71);
                stateCell.Style.BackColor = Color.FromArgb(33, 40, 48);
            }
        }

        private void ApplyLanguage()
        {
            LocalizationManager.ApplyResources(this);
            bool chinese = LocalizationManager.CurrentLanguage == AppLanguage.ZhCn;
            Font pageFont = new(chinese ? "Microsoft YaHei UI" : "Calibri", 11F);
            dgvInputs.DefaultCellStyle.Font = pageFont;
            dgvOutputs.DefaultCellStyle.Font = pageFont;
            dgvProcessSteps.DefaultCellStyle.Font = pageFont;
            lblTitle.Font = new Font(chinese ? "Microsoft YaHei UI" : "Calibri", 22F, FontStyle.Bold);

            lblTitle.Text = string.Format(
                CultureInfo.CurrentCulture,
                "{0} - {1}",
                GetText("Title"),
                machineVariant == IoMachineVariant.Jszw400 ? "JSZW400" : "JSZW1000B");
            lblInputTitle.Text = GetText("Inputs");
            lblOutputTitle.Text = GetText("Outputs");
            btnDigital.Text = GetText("Digital");
            btnAnalog.Text = GetText("Analog");
            btnProcessSteps.Text = GetText("ProcessSteps");
            btnPrevious.Text = GetText("Previous");
            btnNext.Text = GetText("Next");
            colInputChannel.HeaderText = colOutputChannel.HeaderText = GetText("Channel");
            colInputSymbol.HeaderText = colOutputSymbol.HeaderText = GetText("Symbol");
            colInputDescription.HeaderText = colOutputDescription.HeaderText = GetText("Description");
            colInputState.HeaderText = colOutputState.HeaderText = GetText("State");
            colProcessUnit.HeaderText = GetText("ProcessUnit");
            colProcessIndex.HeaderText = GetText("ArrayIndex");
            colProcessPath.HeaderText = GetText("PlcPath");
            colProcessStep.HeaderText = GetText("CurrentStep");
        }

        private int GetPageCount()
        {
            return showAnalog
                ? Math.Max(activeAnalogInputModules.Length, activeAnalogOutputModules.Length)
                : Math.Max(activeDigitalInputModules.Length, activeDigitalOutputModules.Length);
        }

        private static IoModule? GetModule(IoModule[] modules, int index)
        {
            return index >= 0 && index < modules.Length ? modules[index] : null;
        }

        private static string GetPointDescription(IoPoint point)
        {
            return LocalizationManager.CurrentLanguage == AppLanguage.ZhCn
                ? point.ChineseName
                : point.Symbol;
        }

        private static string GetProcessStepDescription(IoProcessStep processStep)
        {
            return LocalizationManager.CurrentLanguage == AppLanguage.ZhCn
                ? processStep.ChineseName
                : processStep.PlcPath;
        }

        private static string GetText(string key)
        {
            return Strings.Get($"SubOPIO.{key}", key);
        }
    }
}
