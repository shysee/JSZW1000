//using static System.Windows.Forms.VisualStyles.VisualStyleElement;

using static JSZW1000A.MainFrm;

namespace JSZW1000A.SubWindows
{
    public partial class SubOPManual : UserControl
    {

        MainFrm mf;
        public SubOPManual(MainFrm fm1)
        {
            InitializeComponent(); setLang();
            this.mf = fm1;
        }

        bool dgvCellValEn = false;
        bool semiAutoGridDirty = false;
        List<SemiAutoType> activeSemiAutoExecutionSteps = new List<SemiAutoType>();
        int old步序 = -1;
        int lastPromptedPushStepIndex = -1;
        bool wholeResetUiActive = false;
        bool wholeResetPulsePending = false;
        DateTime wholeResetPulseStartedAt = DateTime.MinValue;
        string wholeResetStatusKey = "";
        bool wholeResetSawPlcActiveStatus = false;
        int wholeResetInitialPlcStatus = WholeResetStatusIdle;
        const int WholeResetStatusIndex = 23;
        const int WholeResetStatusIdle = 0;
        const int WholeResetStatusRequested = 1;
        const int WholeResetStatusRunning = 2;
        const int WholeResetStatusCompleted = 3;
        const int WholeResetStatusFailed = 4;
        const int WholeResetStatusTimeout = 5;
        const int WholeResetPulseMilliseconds = 250;

        private void ShowManualOperationError(string actionLabelKey, Exception ex)
        {
            string detail = string.IsNullOrWhiteSpace(ex.Message) ? ex.GetType().Name : ex.Message;
            MessageBox.Show(
                string.Format(
                    System.Globalization.CultureInfo.InvariantCulture,
                    Strings.Get("Manual.Error.ActionFailed"),
                    Strings.Get(actionLabelKey),
                    detail),
                Strings.Get("Common.ErrorTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private void SubOPManual_Load(object sender, EventArgs e)
        {

            dgvCellValEn = false;

            dataGridView1.ColumnHeadersVisible = false;
            txb手动折弯角.Text = Convert.ToString(MainFrm.Hmi_rArray[50]);
            txb后挡块定位.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[51]);
            txb顶部翻板定位.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[52]);
            txb底部翻板定位.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[53]);
            txb桌板定位.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[54]);
            if (MainFrm.Hmi_iArray[60] < 1)
                txb开始序.Text = Convert.ToString(1);
            else
                txb开始序.Text = Convert.ToString(MainFrm.Hmi_iArray[60]);


            TextBoxInputBehavior.AttachSelectAllOnFocus(txb手动折弯角);
            TextBoxInputBehavior.AttachSelectAllOnFocus(txb后挡块定位);
            TextBoxInputBehavior.AttachSelectAllOnFocus(txb顶部翻板定位);
            TextBoxInputBehavior.AttachSelectAllOnFocus(txb底部翻板定位);
            TextBoxInputBehavior.AttachSelectAllOnFocus(txb桌板定位);
            TextBoxInputBehavior.AttachSelectAllOnFocus(txb开始序);

            IReadOnlyList<SemiAutoType> displaySteps = mf.GetManualPageDisplaySteps();
            if (displaySteps.Count > 0)
                FillDataGrid(new List<SemiAutoType>(displaySteps));

            dgvCellValEn = true;
            SetSemiAutoGridDirty(false);
            ResetPushStepPromptTracking();
            timer500ms.Enabled = true;
            wholeResetStatusKey = "";

            txb开始序.Text = "1";
            MainFrm.Hmi_iArray[60] = Convert.ToInt16(txb开始序.Text);
            mf.AdsWritePlc1Int(60, MainFrm.Hmi_iArray[60]);

            txb底部翻板val2.Visible = lb底部翻板val2.Visible = lb底部翻板val22.Visible = lb底部翻板val11.Visible = (ConfigData[L1_GlobalSwitch + 9] > 400);
            btn翻面.Visible = (ConfigData[L1_GlobalSwitch + 7] > 0);
        }

        public void setLang()
        {
            LocalizationManager.ApplyResources(this);

            if (MainFrm.Lang == 0)
            {
                lb折弯模式点动.Font = lb折弯模式自动.Font = new System.Drawing.Font("宋体", 8F);
                label11.Font = label10.Font = label14.Font = label15.Font = lb连续.Font = lb步骤.Font = lb分条开.Font = lb分条关.Font = lb桌板打开.Font =
                    lb桌板关闭.Font = label20.Font = label21.Font = label22.Font = label23.Font = label24.Font = label25.Font = label26.Font =
                    label27.Font = label28.Font = label29.Font = label1.Font = label5.Font = label9.Font =
                    label4.Font = label6.Font = label7.Font = label8.Font = label3.Font = label2.Font = new System.Drawing.Font("宋体", 11.25F);
                lb连续.Font = lb步骤.Font = lb分条开.Font = lb分条关.Font = lb桌板打开.Font = lb桌板关闭.Font = lb分条点.Font = lb折弯点.Font =
                    lb连续.Font = lb连续.Font = lb连续.Font = lb连续.Font = lb连续.Font = lb连续.Font = new System.Drawing.Font("宋体", 11.25F);
                btn装载材料.Font = btn分条.Font = btn挤压.Font = btn开口挤压.Font = btn重置计数.Font = btn整机初始化.Font = btn后挡归原位.Font =
                    btn翻板向下.Font = btn分条机归原位.Font = btn移动后挡块.Font = btn滑动顶部翻板.Font = btn滑动底部翻板.Font = btn滑动双向翻板.Font = btn加载桌板.Font = new System.Drawing.Font("宋体", 11.25F);
                btn确认步骤表.Font = btn列表_之前插入.Font = btn列表_之后插入.Font = btn列表_清除.Font =
                   btn列表_上移.Font = btn列表_下移.Font = btn列表_复制.Font = btn列表_切换重新抓取.Font = new System.Drawing.Font("宋体", 10F);
                label20.Location = new Point(label20.Location.X, 330); label21.Location = new Point(label21.Location.X, 330); label22.Location = new Point(label22.Location.X, 330);
                label23.Location = new Point(label23.Location.X, 330); label24.Location = new Point(label24.Location.X, 330); label26.Location = new Point(label26.Location.X, 330);
            }
            else
            {
                lb折弯模式点动.Font = lb折弯模式自动.Font = new System.Drawing.Font("Calibri", 8F);
                label11.Font = label10.Font = label14.Font = label15.Font = lb连续.Font = lb步骤.Font = lb分条开.Font = lb分条关.Font = lb桌板打开.Font =
                    lb桌板关闭.Font = label20.Font = label21.Font = label22.Font = label23.Font = label24.Font = label25.Font = label26.Font =
                    label27.Font = label28.Font = label29.Font = label1.Font = label5.Font = label9.Font =
                    label4.Font = label6.Font = label7.Font = label8.Font = label3.Font = label2.Font = new System.Drawing.Font("Calibri", 10F);
                lb连续.Font = lb步骤.Font = lb分条开.Font = lb分条关.Font = lb桌板打开.Font = lb桌板关闭.Font = lb分条点.Font = lb折弯点.Font =
                    lb连续.Font = lb连续.Font = lb连续.Font = lb连续.Font = lb连续.Font = lb连续.Font = new System.Drawing.Font("Calibri", 10F);
                btn装载材料.Font = btn分条.Font = btn挤压.Font = btn开口挤压.Font = btn重置计数.Font = btn整机初始化.Font = btn后挡归原位.Font =
                    btn翻板向下.Font = btn分条机归原位.Font = btn移动后挡块.Font = btn滑动顶部翻板.Font = btn滑动底部翻板.Font = btn滑动双向翻板.Font = btn加载桌板.Font = new System.Drawing.Font("Calibri", 11F);
                btn确认步骤表.Font = btn列表_之前插入.Font = btn列表_之后插入.Font = btn列表_清除.Font =
                    btn列表_上移.Font = btn列表_下移.Font = btn列表_复制.Font = btn列表_切换重新抓取.Font = new System.Drawing.Font("Calibri", 10F);
                label20.Location = new Point(label20.Location.X, 315); label21.Location = new Point(label21.Location.X, 315); label22.Location = new Point(label22.Location.X, 315);
                label23.Location = new Point(label23.Location.X, 315); label24.Location = new Point(label24.Location.X, 315); label26.Location = new Point(label26.Location.X, 315);

            }
            string mm = MainFrm.GetLengthUnitLabel();
            label11.Text = Strings.Get("Manual.Label.StartSemiAuto");
            label14.Text = Strings.Get("Manual.Label.BackGaugeSwitch");
            label15.Text = Strings.Get("Manual.Label.PushStep");
            lb连续.Text = Strings.Get("Manual.Label.Continue");
            lb步骤.Text = Strings.Get("Manual.Label.Step");
            lb分条开.Text = Strings.Get("Manual.Label.Slit");
            lb分条关.Text = Strings.Get("Manual.Label.Off");
            lb桌板打开.Text = Strings.Get("Manual.Label.TableOn");
            lb桌板关闭.Text = Strings.Get("Manual.Label.TableOff");
            label21.Text = Strings.Get("Manual.Label.ActionType");
            label20.Text = Strings.Get("Manual.Label.FoldAngle");
            label22.Text = Strings.Get("Manual.Label.MaterialSpringback");
            label23.Text = Strings.Get("Manual.Label.BackGaugePosition");
            label24.Text = Strings.Get("Manual.Label.GripType");
            label25.Text = Strings.Get("Manual.Label.UnclampHeight");
            label26.Text = Strings.Get("Manual.Label.ApronRetract");
            label27.Text = Strings.Get("Manual.Label.Start");
            label28.Text = Strings.Get("Manual.Label.Next");
            label29.Text = Strings.Get("Manual.Label.Count");
            label1.Text = Strings.Get("Manual.Label.FoldMode");
            lb分条点.Text = Strings.Get("Manual.Label.SlitPoint");
            lb折弯点.Text = Strings.Get("Manual.Label.FoldPoint");
            label10.Text = Strings.Get("Manual.Label.StartManual");
            lb折弯模式点动.Text = Strings.Get("Manual.Label.Jog");
            lb折弯模式自动.Text = Strings.Get("Manual.Label.Auto");
            label5.Text = Strings.Get("Manual.Label.Angle");
            label9.Text = label4.Text = label6.Text = label7.Text = label8.Text = label3.Text = label2.Text = lb底部翻板val2.Text = mm;
            btn装载材料.Text = Strings.Get("Manual.Action.LoadMaterial");
            btn翻面.Text = Strings.Get("Manual.Action.Flip");
            btn分条.Text = Strings.Get("Manual.Action.Slit");
            btn挤压.Text = Strings.Get("Manual.Action.Squash");
            btn开口挤压.Text = Strings.Get("Manual.Action.OpenSquash");
            button9.Text = Strings.Get("Manual.Action.DownloadToPlc");
            btn列表_之前插入.Text = Strings.Get("Manual.Action.InsertBefore");
            btn列表_之后插入.Text = Strings.Get("Manual.Action.InsertAfter");
            btn列表_清除.Text = Strings.Get("Manual.Action.Delete");
            btn列表_上移.Text = Strings.Get("Manual.Action.MoveUp");
            btn列表_下移.Text = Strings.Get("Manual.Action.MoveDown");
            btn列表_复制.Text = Strings.Get("Manual.Action.Copy");
            btn列表_切换重新抓取.Text = Strings.Get("Manual.Action.ToggleRegrip");
            btn重置计数.Text = Strings.Get("Manual.Action.ResetCount");
            btn整机初始化.Text = Strings.Get("Manual.Action.MachineReset");
            btn后挡归原位.Text = Strings.Get("Manual.Action.BackGaugeHome");
            btn翻板向下.Text = Strings.Get("Manual.Action.ApronDown");
            btn分条机归原位.Text = Strings.Get("Manual.Action.SlitterHome");
            btn移动后挡块.Text = Strings.Get("Manual.Action.MoveBackGauge");
            btn滑动顶部翻板.Text = Strings.Get("Manual.Action.SlideTopApron");
            btn滑动底部翻板.Text = Strings.Get("Manual.Action.SlideBottomApron");
            btn滑动双向翻板.Text = Strings.Get("Manual.Action.SlideBothAprons");
            btn加载桌板.Text = Strings.Get("Manual.Action.MoveLoadingTables");
            UpdateOrderSummaryText();
            SetSemiAutoGridDirty(semiAutoGridDirty);





        }

        private void CommitGridEdits()
        {
            if (dataGridView1.IsCurrentCellDirty)
                dataGridView1.CommitEdit(DataGridViewDataErrorContexts.Commit);

            dataGridView1.EndEdit();
            Validate();
        }

        private void SetSemiAutoGridDirty(bool isDirty)
        {
            semiAutoGridDirty = isDirty;
            btn确认步骤表.ForeColor = isDirty ? Color.Gold : Color.PaleTurquoise;
            btn确认步骤表.Text = LocalizationText.ManualApplySteps(isDirty);
        }

        private void MarkSemiAutoGridDirty()
        {
            SetSemiAutoGridDirty(true);
        }

        private void PopulateOptionCells(DataGridViewRow row)
        {
            ((DataGridViewComboBoxCell)row.Cells[7]).Items.Add(LocalizationText.GripType(0));
            ((DataGridViewComboBoxCell)row.Cells[7]).Items.Add(LocalizationText.GripType(1));
            ((DataGridViewComboBoxCell)row.Cells[7]).Items.Add(LocalizationText.GripType(2));
            ((DataGridViewComboBoxCell)row.Cells[8]).Items.Add(LocalizationText.ReleaseHeight(0));
            ((DataGridViewComboBoxCell)row.Cells[8]).Items.Add(LocalizationText.ReleaseHeight(1));
            ((DataGridViewComboBoxCell)row.Cells[8]).Items.Add(LocalizationText.ReleaseHeight(2));
            ((DataGridViewComboBoxCell)row.Cells[8]).Items.Add(LocalizationText.ReleaseHeight(3));
            ((DataGridViewComboBoxCell)row.Cells[9]).Items.Add("1");
            ((DataGridViewComboBoxCell)row.Cells[9]).Items.Add("2");
            ((DataGridViewComboBoxCell)row.Cells[9]).Items.Add("3");
            ((DataGridViewComboBoxCell)row.Cells[9]).Items.Add("4");
        }

        public bool HasGridSteps()
        {
            return dataGridView1.RowCount > 0;
        }

        public bool HasUnconfirmedGridDraft()
        {
            return semiAutoGridDirty;
        }

        public void LoadGridFromCurrentOrder()
        {
            LoadGridFromSteps(MainFrm.CurtOrder.lstSemiAuto);
        }

        public void LoadGridFromSteps(IReadOnlyList<SemiAutoType> steps)
        {
            dgvCellValEn = false;
            dataGridView1.Rows.Clear();
            if (steps.Count > 0)
                FillDataGrid(new List<SemiAutoType>(steps));
            dgvCellValEn = true;
            SetSemiAutoGridDirty(false);
            activeSemiAutoExecutionSteps.Clear();
            ResetPushStepPromptTracking();
        }

        List<SemiAutoType> lstSemiAuto2 = new List<SemiAutoType>();

        /* 挤压不作为单独步骤的函数
        void FillDataGrid2(List<SemiAutoType> odr)
        {
            //int i = 0;
            //while (odr[i].折弯角度 != 0)
            dataGridView1.Rows.Clear();
            for (int i = 0; i < odr.Count; i++)
            {
                DataGridViewRow row = new DataGridViewRow();
                row.CreateCells(dataGridView1);
                ((DataGridViewComboBoxCell)row.Cells[7]).Items.Add(Strings.Get("Manual.Grip.Push"));
                ((DataGridViewComboBoxCell)row.Cells[7]).Items.Add(Strings.Get("Manual.Grip.Grip"));
                ((DataGridViewComboBoxCell)row.Cells[7]).Items.Add(Strings.Get("Manual.Grip.OverGrip"));
                ((DataGridViewComboBoxCell)row.Cells[8]).Items.Add(Strings.Get("Manual.Release.Low"));
                ((DataGridViewComboBoxCell)row.Cells[8]).Items.Add(Strings.Get("Manual.Release.Medium"));
                ((DataGridViewComboBoxCell)row.Cells[8]).Items.Add(Strings.Get("Manual.Release.High"));
                ((DataGridViewComboBoxCell)row.Cells[8]).Items.Add(Strings.Get("Manual.Release.Maximum"));
                ((DataGridViewComboBoxCell)row.Cells[9]).Items.Add("1");
                ((DataGridViewComboBoxCell)row.Cells[9]).Items.Add("2");
                ((DataGridViewComboBoxCell)row.Cells[9]).Items.Add("3");
                ((DataGridViewComboBoxCell)row.Cells[9]).Items.Add("4");

                row.Cells[0].Value = odr[i].折弯序号 + ".";

                if (odr[i].行动类型 == 3)
                {
                    row.Cells[1].Tag = 4;
                    row.Cells[1].Value = global::JSZW1000A.Properties.Resources.Slit7;
                    row.Cells[2].Value = Strings.Get("Manual.Step.Slit");
                    row.Cells[3].Value = global::JSZW1000A.Properties.Resources.null0;
                    row.Cells[4].Value = "";
                }
                else if (odr[i].行动类型 == 0 && odr[i].折弯方向 == 0)  //向上折弯
                {
                    row.Cells[1].Tag = 1;
                    row.Cells[1].Value = global::JSZW1000A.Properties.Resources.BottomApron4;
                    if (odr[i].折弯角度 < 30)
                        row.Cells[2].Value = 30.0;
                    else
                        row.Cells[2].Value = Convert.ToString(odr[i].折弯角度);
                    row.Cells[3].Value = global::JSZW1000A.Properties.Resources.SB;
                    row.Cells[4].Value = Convert.ToString(odr[i].回弹值);
                }
                else if (odr[i].行动类型 == 0 && odr[i].折弯方向 == 1)  //向下折弯
                {
                    row.Cells[1].Tag = 2;
                    row.Cells[1].Value = global::JSZW1000A.Properties.Resources.TopApron4;
                    if (odr[i].折弯角度 < 30)
                        row.Cells[2].Value = 30.0;
                    else
                        row.Cells[2].Value = Convert.ToString(odr[i].折弯角度);
                    row.Cells[3].Value = global::JSZW1000A.Properties.Resources.SB1;
                    row.Cells[4].Value = Convert.ToString(odr[i].回弹值);
                }
                else if (odr[i].行动类型 == 1)
                {
                    //row.Cells[1].Tag = 3;
                    //row.Cells[1].Value = global::JSZW1000A.Properties.Resources.Squash;
                    //row.Cells[2].Value = "挤压";
                    //row.Cells[3].Value = global::JSZW1000A.Properties.Resources.null0;
                    //row.Cells[4].Value = "";
                }
                row.Cells[5].Value = MainFrm.FormatDisplayLength(odr[i].后挡位置);
                row.Cells[10].Value = (odr[i].折弯方向 == 1) ? global::JSZW1000A.Properties.Resources.RetractBA
                                                                          : global::JSZW1000A.Properties.Resources.RetractTA;

                switch (odr[i].抓取类型)
                {
                    case 0:
                        row.Cells[6].Value = global::JSZW1000A.Properties.Resources.Gripper1;
                        break;
                    case 1:
                        row.Cells[6].Value = global::JSZW1000A.Properties.Resources.Gripper2;
                        break;
                    case 2:
                        row.Cells[6].Value = global::JSZW1000A.Properties.Resources.Gripper3;
                        break;
                    default:
                        break;
                }

                ((DataGridViewComboBoxCell)row.Cells[7]).Value = ((DataGridViewComboBoxCell)row.Cells[7]).Items[odr[i].抓取类型];
                ((DataGridViewComboBoxCell)row.Cells[8]).Value = ((DataGridViewComboBoxCell)row.Cells[8]).Items[odr[i].松开高度];
                ((DataGridViewComboBoxCell)row.Cells[9]).Value = ((DataGridViewComboBoxCell)row.Cells[9]).Items[odr[i].翻板收缩值];

                if (odr[i].重新抓取 == 0)
                {
                    row.DefaultCellStyle.ForeColor = Color.Black;
                    row.DefaultCellStyle.SelectionForeColor = Color.White;
                }
                else
                {
                    row.DefaultCellStyle.ForeColor = Color.Yellow;
                    row.DefaultCellStyle.SelectionForeColor = Color.Yellow;
                }

                //添加的行作为第一行
                dataGridView1.Rows.Add(row);

                //本行为挤压前折弯,需要增加以下挤压条目
                DataGridViewRow row_sq = new DataGridViewRow();
                row_sq.CreateCells(dataGridView1);
                ((DataGridViewComboBoxCell)row_sq.Cells[7]).Items.Add(Strings.Get("Manual.Grip.Push"));
                ((DataGridViewComboBoxCell)row_sq.Cells[7]).Items.Add(Strings.Get("Manual.Grip.Grip"));
                ((DataGridViewComboBoxCell)row_sq.Cells[7]).Items.Add(Strings.Get("Manual.Grip.OverGrip"));
                ((DataGridViewComboBoxCell)row_sq.Cells[8]).Items.Add(Strings.Get("Manual.Release.Low"));
                ((DataGridViewComboBoxCell)row_sq.Cells[8]).Items.Add(Strings.Get("Manual.Release.Medium"));
                ((DataGridViewComboBoxCell)row_sq.Cells[8]).Items.Add(Strings.Get("Manual.Release.High"));
                ((DataGridViewComboBoxCell)row_sq.Cells[8]).Items.Add(Strings.Get("Manual.Release.Maximum"));
                ((DataGridViewComboBoxCell)row_sq.Cells[9]).Items.Add("1");
                ((DataGridViewComboBoxCell)row_sq.Cells[9]).Items.Add("2");
                ((DataGridViewComboBoxCell)row_sq.Cells[9]).Items.Add("3");
                ((DataGridViewComboBoxCell)row_sq.Cells[9]).Items.Add("4");
                if (odr[i].折弯角度 == 3.001)  //异常折弯角度表示挤压
                {
                    row_sq.Cells[1].Tag = 3;
                    row_sq.Cells[1].Value = global::JSZW1000A.Properties.Resources.Squash;
                    row_sq.Cells[2].Value = Strings.Get("Manual.Step.Squash");
                    row_sq.Cells[3].Value = global::JSZW1000A.Properties.Resources.null0;
                    row_sq.Cells[4].Value = "";

                    double d1 = (odr[i].折弯方向 == 0) ? Hmi_rArray[115] : Hmi_rArray[116];
                    row_sq.Cells[5].Value = MainFrm.FormatDisplayLength(odr[i].后挡位置 + (-1) * d1);
                    row_sq.Cells[6].Value = row.Cells[6].Value;
                    ((DataGridViewComboBoxCell)row_sq.Cells[7]).Value = ((DataGridViewComboBoxCell)row_sq.Cells[7]).Items[odr[i].抓取类型];
                    int ix = (odr[i].操作提示 == 1) ? 2 : odr[i].松开高度;
                    ((DataGridViewComboBoxCell)row_sq.Cells[8]).Value = ((DataGridViewComboBoxCell)row_sq.Cells[8]).Items[ix];
                    ((DataGridViewComboBoxCell)row_sq.Cells[9]).Value = ((DataGridViewComboBoxCell)row_sq.Cells[9]).Items[odr[i].翻板收缩值];
                    row_sq.Cells[10].Value = row.Cells[10].Value;
                    dataGridView1.Rows.Add(row_sq);
                }
                else if (odr[i].折弯角度 == 3.99)
                {
                    row_sq.Cells[1].Tag = 3;
                    row_sq.Cells[1].Value = global::JSZW1000A.Properties.Resources.Squash;
                    row_sq.Cells[2].Value = Strings.Get("Manual.Step.Squash");
                    row_sq.Cells[3].Value = global::JSZW1000A.Properties.Resources.null0;
                    row_sq.Cells[4].Value = "";

                    double d1 = (odr[i].折弯方向 == 0) ? Hmi_rArray[115] : Hmi_rArray[116];
                    row_sq.Cells[5].Value = MainFrm.FormatDisplayLength(odr[i].后挡位置 + (-1) * d1);
                    row_sq.Cells[6].Value = row.Cells[6].Value;
                    ((DataGridViewComboBoxCell)row_sq.Cells[7]).Value = ((DataGridViewComboBoxCell)row_sq.Cells[7]).Items[odr[i].抓取类型];
                    int ix = (odr[i].操作提示 == 1) ? 2 : odr[i].松开高度;
                    ((DataGridViewComboBoxCell)row_sq.Cells[8]).Value = ((DataGridViewComboBoxCell)row_sq.Cells[8]).Items[ix];
                    ((DataGridViewComboBoxCell)row_sq.Cells[9]).Value = ((DataGridViewComboBoxCell)row_sq.Cells[9]).Items[odr[i].翻板收缩值];
                    row_sq.Cells[10].Value = row.Cells[10].Value;
                    dataGridView1.Rows.Add(row_sq);
                }
            }
        }
        */

        void FillDataGrid(List<SemiAutoType> odr)
        {
            //int i = 0;
            //while (odr[i].折弯角度 != 0)
            dataGridView1.Rows.Clear();
            for (int i = 0; i < odr.Count; i++)
            {
                DataGridViewRow row = new DataGridViewRow();
                row.CreateCells(dataGridView1);
                PopulateOptionCells(row);

                row.Cells[0].Value = odr[i].折弯序号 + ".";

                if (odr[i].行动类型 == 3)
                {
                    row.Cells[1].Tag = 5;
                    row.Cells[1].Value = global::JSZW1000A.Properties.Resources.Slit7;
                    row.Cells[2].Value = LocalizationText.ManualStepAction(MainFrm.SemiAutoActionSlit);
                    row.Cells[3].Value = global::JSZW1000A.Properties.Resources.null0;
                    row.Cells[4].Value = "";
                }
                else if (odr[i].行动类型 == 0 && odr[i].折弯方向 == 0)  //向上折弯
                {
                    row.Cells[1].Tag = 1;
                    row.Cells[1].Value = global::JSZW1000A.Properties.Resources.BottomApron4;
                    if (odr[i].折弯角度 < 30)
                        row.Cells[2].Value = 30.0;
                    else
                        row.Cells[2].Value = Convert.ToString(odr[i].折弯角度);
                    row.Cells[3].Value = global::JSZW1000A.Properties.Resources.SB;
                    row.Cells[4].Value = Convert.ToString(odr[i].回弹值);
                }
                else if (odr[i].行动类型 == 0 && odr[i].折弯方向 == 1)  //向下折弯
                {
                    row.Cells[1].Tag = 2;
                    row.Cells[1].Value = global::JSZW1000A.Properties.Resources.TopApron4;
                    if (odr[i].折弯角度 < 30)
                        row.Cells[2].Value = 30.0;
                    else
                        row.Cells[2].Value = Convert.ToString(odr[i].折弯角度);
                    row.Cells[3].Value = global::JSZW1000A.Properties.Resources.SB1;
                    row.Cells[4].Value = Convert.ToString(odr[i].回弹值);
                }
                else if (odr[i].行动类型 == 1)
                {
                    row.Cells[1].Tag = 3;
                    row.Cells[1].Value = global::JSZW1000A.Properties.Resources.Squash;
                    row.Cells[2].Value = LocalizationText.ManualStepAction(MainFrm.SemiAutoActionSquash);
                    row.Cells[3].Value = global::JSZW1000A.Properties.Resources.null0;
                    row.Cells[4].Value = "";
                }
                else if (odr[i].行动类型 == 2)      //open squash
                {
                    row.Cells[1].Tag = 4;
                    row.Cells[1].Value = global::JSZW1000A.Properties.Resources.SquashOpen;
                    row.Cells[2].Value = LocalizationText.ManualStepAction(MainFrm.SemiAutoActionOpenSquash);
                    row.Cells[3].Value = global::JSZW1000A.Properties.Resources.null0;
                    row.Cells[4].Value = "";
                }
                else if (odr[i].行动类型 == MainFrm.SemiAutoActionFlip
                    || odr[i].行动类型 == MainFrm.SemiAutoActionFlipLegacy)      //flip
                {
                    row.Cells[1].Tag = 8;
                    row.Cells[1].Value = global::JSZW1000A.Properties.Resources.Flip;
                    row.Cells[2].Value = LocalizationText.ManualStepAction(MainFrm.SemiAutoActionFlip);
                    row.Cells[3].Value = global::JSZW1000A.Properties.Resources.null0;
                    row.Cells[4].Value = "";
                }
                row.Cells[5].Value = MainFrm.FormatDisplayLength(odr[i].后挡位置);
                row.Cells[5].Tag = odr[i].锥度斜率;
                row.Cells[10].Value = (odr[i].折弯方向 == 1) ? global::JSZW1000A.Properties.Resources.RetractBA
                                                                          : global::JSZW1000A.Properties.Resources.RetractTA;
                row.Tag = odr[i];

                switch (odr[i].抓取类型)
                {
                    case 0:
                        row.Cells[6].Value = global::JSZW1000A.Properties.Resources.Gripper1;
                        break;
                    case 1:
                        row.Cells[6].Value = global::JSZW1000A.Properties.Resources.Gripper2;
                        break;
                    case 2:
                        row.Cells[6].Value = global::JSZW1000A.Properties.Resources.Gripper3;
                        break;
                    default:
                        break;
                }

                ((DataGridViewComboBoxCell)row.Cells[7]).Value = ((DataGridViewComboBoxCell)row.Cells[7]).Items[odr[i].抓取类型];
                ((DataGridViewComboBoxCell)row.Cells[8]).Value = ((DataGridViewComboBoxCell)row.Cells[8]).Items[odr[i].松开高度];
                ((DataGridViewComboBoxCell)row.Cells[9]).Value = ((DataGridViewComboBoxCell)row.Cells[9]).Items[odr[i].翻板收缩值];

                if (odr[i].重新抓取 == 0)
                {
                    row.DefaultCellStyle.ForeColor = Color.Black;
                    row.DefaultCellStyle.SelectionForeColor = Color.White;
                }
                else
                {
                    row.DefaultCellStyle.ForeColor = Color.Yellow;
                    row.DefaultCellStyle.SelectionForeColor = Color.Yellow;
                }

                //添加的行作为第一行
                dataGridView1.Rows.Add(row);

            }
        }



        void InsertRow(int i)
        {
            //dataGridView1.Rows.Clear();
            DataGridViewRow dr = new DataGridViewRow();
            dr.CreateCells(dataGridView1);
            PopulateOptionCells(dr);


            dr.Cells[0].Value = (i + 1).ToString() + ".";
            dr.Cells[1].Value = global::JSZW1000A.Properties.Resources.BottomApron4;
            dr.Cells[1].Tag = 1;
            dr.Cells[2].Value = "179";       //"179.0°"
            dr.Cells[3].Value = global::JSZW1000A.Properties.Resources.SB;
            dr.Cells[4].Value = "3";
            dr.Cells[5].Value = MainFrm.FormatDisplayLength(500);
            dr.Cells[6].Value = global::JSZW1000A.Properties.Resources.Gripper2;
            ((DataGridViewComboBoxCell)dr.Cells[7]).Value = ((DataGridViewComboBoxCell)dr.Cells[7]).Items[1];
            ((DataGridViewComboBoxCell)dr.Cells[8]).Value = ((DataGridViewComboBoxCell)dr.Cells[8]).Items[0];
            ((DataGridViewComboBoxCell)dr.Cells[9]).Value = ((DataGridViewComboBoxCell)dr.Cells[9]).Items[3];
            dr.Cells[10].Value = global::JSZW1000A.Properties.Resources.RetractTA;
            dr.Tag = new MainFrm.SemiAutoType();

            dr.Cells[3].Tag = 1;
            dr.Cells[6].Tag = 1;
            dr.Cells[10].Tag = 1;

            //添加的行作为第一行
            dataGridView1.Rows.Insert(i, dr);
        }

        private double GetInsertedSpecialBasePos(int rowIndex)
        {
            if (rowIndex > 0 && TryGetRowBackGauge(rowIndex - 1, out double prevPos))
                return prevPos;

            return MainFrm.CurtOrder.Width;
        }

        private bool TryGetRowBackGauge(int rowIndex, out double pos)
        {
            pos = 0;
            if (rowIndex < 0 || rowIndex >= dataGridView1.RowCount)
                return false;

            string text = (Convert.ToString(dataGridView1.Rows[rowIndex].Cells[5].Value) ?? string.Empty).Trim();
            return MainFrm.TryParseDisplayLength(text, out pos);
        }

        private int GetReferenceFoldDirection(int rowIndex)
        {
            for (int i = rowIndex - 1; i >= 0; i--)
            {
                int tag = Convert.ToInt16(dataGridView1.Rows[i].Cells[1].Tag);
                if (tag == 1)
                    return 0;
                if (tag == 2)
                    return 1;
            }

            return 0;
        }

        private double GetInsertedSpecialOffset(int actionTag, int foldDir)
        {
            if (actionTag == 3)
                return (foldDir == 0) ? MainFrm.Hmi_rArray[115] : MainFrm.Hmi_rArray[116];
            if (actionTag == 4)
                return (foldDir == 0) ? MainFrm.Hmi_rArray[118] : MainFrm.Hmi_rArray[119];

            return 0;
        }

        private void ApplyInsertedActionBackGauge(int rowIndex, int actionTag)
        {
            if (rowIndex < 0 || rowIndex >= dataGridView1.RowCount)
                return;

            double basePos = GetInsertedSpecialBasePos(rowIndex);
            double targetPos = basePos;

            if (actionTag == 3 || actionTag == 4)
            {
                int foldDir = GetReferenceFoldDirection(rowIndex);
                targetPos = basePos + GetInsertedSpecialOffset(actionTag, foldDir);
            }

            dataGridView1.Rows[rowIndex].Cells[5].Value = MainFrm.FormatDisplayLength(targetPos);
        }

        private void ApplyInsertedActionFollowPreviousRow(int rowIndex)
        {
            if (rowIndex <= 0 || rowIndex >= dataGridView1.RowCount)
                return;

            dataGridView1.Rows[rowIndex].Cells[6].Value = dataGridView1.Rows[rowIndex - 1].Cells[6].Value;

            var currentGrip = (DataGridViewComboBoxCell)dataGridView1.Rows[rowIndex].Cells[7];
            var previousGrip = (DataGridViewComboBoxCell)dataGridView1.Rows[rowIndex - 1].Cells[7];
            currentGrip.Value = previousGrip.Value;

            var currentRelease = (DataGridViewComboBoxCell)dataGridView1.Rows[rowIndex].Cells[8];
            var previousRelease = (DataGridViewComboBoxCell)dataGridView1.Rows[rowIndex - 1].Cells[8];
            currentRelease.Value = previousRelease.Value;
        }

        private void dataGridView1_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            //int k = ((DataGridViewComboBoxCell)this.dataGridView1.Rows[0].Cells[4]).RowIndex;
            if (dgvCellValEn)
            {
                MarkSemiAutoGridDirty();
                cancelMode();
            }
        }

        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            keystep = 0;
            pnlQuickInput.Visible = false;
            int i = e.RowIndex;

            if (e.ColumnIndex == 1)// "行动类型"
            {
                if (Convert.ToInt16(this.dataGridView1.Rows[i].Cells[1].Tag) == 1)
                {
                    this.dataGridView1.Rows[i].Cells[1].Value = global::JSZW1000A.Properties.Resources.TopApron4;
                    this.dataGridView1.Rows[i].Cells[1].Tag = 2;
                    this.dataGridView1.Rows[i].Cells[3].Value = global::JSZW1000A.Properties.Resources.SB1;
                    this.dataGridView1.Rows[i].Cells[4].Value = MainFrm.SpringTop;
                    this.dataGridView1.Rows[i].Cells[10].Value = global::JSZW1000A.Properties.Resources.RetractBA;
                }
                else
                {
                    this.dataGridView1.Rows[i].Cells[1].Value = global::JSZW1000A.Properties.Resources.BottomApron4;
                    this.dataGridView1.Rows[i].Cells[1].Tag = 1;
                    this.dataGridView1.Rows[i].Cells[3].Value = global::JSZW1000A.Properties.Resources.SB;
                    this.dataGridView1.Rows[i].Cells[4].Value = MainFrm.SpringBtm;
                    this.dataGridView1.Rows[i].Cells[10].Value = global::JSZW1000A.Properties.Resources.RetractTA;
                }
                MarkSemiAutoGridDirty();
                cancelMode();
            }

            //if (Convert.ToString(dataGridView1.Rows[i + 1].Cells[0].Value) == "" )
            //    dataGridView1.Rows[i + 1].Selected = true;
            //else if (Convert.ToString(dataGridView1.Rows[i].Cells[0].Value) == "")
            //    dataGridView1.Rows[i - 1].Selected = true;


        }

        private void dataGridView1_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            if (dataGridView1.CurrentCell == null || e.Control is not System.Windows.Forms.ComboBox comboBox)
                return;

            int row = dataGridView1.CurrentCell.RowIndex;
            //判断相应的列
            if (dataGridView1.CurrentCell == dataGridView1[7, row] && dataGridView1.CurrentCell.RowIndex != -1)
            {
                //给这个DataGridViewComboBoxCell加上下拉事件
                comboBox.SelectedIndexChanged += new EventHandler(ComboBox_SelectedIndexChanged);
            }
            if (dataGridView1.CurrentCell == dataGridView1[8, 0] && dataGridView1.CurrentCell.RowIndex != -1)
            {
                //给这个DataGridViewComboBoxCell加上下拉事件
                comboBox.SelectedIndexChanged += new EventHandler(ComboBox_SelectedIndexChanged);
            }
            if (dataGridView1.CurrentCell == dataGridView1[9, 0] && dataGridView1.CurrentCell.RowIndex != -1)
            {
                //给这个DataGridViewComboBoxCell加上下拉事件
                comboBox.SelectedIndexChanged += new EventHandler(ComboBox_SelectedIndexChanged);
            }
        }

        public void ComboBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (sender is not System.Windows.Forms.ComboBox combox || dataGridView1.CurrentCell == null)
                return;

            int row = dataGridView1.CurrentCell.RowIndex;
            //这里比较重要
            combox.Leave += new EventHandler(combox_Leave);
            try
            {
                if (dataGridView1.CurrentCell == dataGridView1[7, row] && dataGridView1.CurrentCell.RowIndex != -1)   //抓取类型
                {
                    if (combox.SelectedIndex == 2)
                        this.dataGridView1.Rows[row].Cells[6].Value = global::JSZW1000A.Properties.Resources.Gripper3;
                    else if (combox.SelectedIndex == 1)
                        this.dataGridView1.Rows[row].Cells[6].Value = global::JSZW1000A.Properties.Resources.Gripper2;
                    else
                        this.dataGridView1.Rows[row].Cells[6].Value = global::JSZW1000A.Properties.Resources.Gripper1;
                }
            }
            catch (Exception ex)
            {
                ShowManualOperationError("Manual.Label.GripType", ex);
            }
        }

        //（这一步比较重要，如果不加，会导致selectedchanged事件一直触发）
        /// <summary>
        /// 离开combox时，把事件删除
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public void combox_Leave(object? sender, EventArgs e)
        {
            if (sender is not System.Windows.Forms.ComboBox combox)
                return;

            //做完处理，须撤销动态事件
            combox.SelectedIndexChanged -= new EventHandler(ComboBox_SelectedIndexChanged);
        }


        private void btnManFoldMode_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_bArray[45] = !MainFrm.Hmi_bArray[45];
            mf.AdsWritePlc1Bit(45, MainFrm.Hmi_bArray[45]);
            MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 1] = Convert.ToSingle(MainFrm.Hmi_bArray[45]);
            mf.wrtConfigFile("[ManualOldSelect]", 1);
        }

        private void btn基准分条折弯_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_bArray[46] = !MainFrm.Hmi_bArray[46];
            btn基准分条折弯.Image = MainFrm.Hmi_bArray[46] ? global::JSZW1000A.Properties.Resources.btm_2档开关1 : global::JSZW1000A.Properties.Resources.btm_2档开关0;
            mf.AdsWritePlc1Bit(46, MainFrm.Hmi_bArray[46]);
            MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 2] = Convert.ToSingle(MainFrm.Hmi_bArray[46]);
            mf.wrtConfigFile("[ManualOldSelect]", 2);
        }

        private void btn整机初始化_MouseDown(object sender, MouseEventArgs e)
        {
            Button btn = (Button)sender;
            if (btn.Name == "btn后挡归原位") { MainFrm.Hmi_bArray[42] = true; mf.AdsWritePlc(); }
            else if (btn.Name == "btn翻板向下") { MainFrm.Hmi_bArray[43] = true; mf.AdsWritePlc(); }
            else if (btn.Name == "btn分条机归原位") { MainFrm.Hmi_bArray[44] = true; mf.AdsWritePlc(); }
            else if (btn.Name == "btn移动后挡块") { MainFrm.Hmi_bArray[47] = true; mf.AdsWritePlc(); }
            else if (btn.Name == "btn滑动顶部翻板")
            {
                MainFrm.Hmi_bArray[48] = true;
                mf.AdsWritePlc();
            }
            else if (btn.Name == "btn滑动底部翻板") { MainFrm.Hmi_bArray[49] = true; mf.AdsWritePlc(); }
            else if (btn.Name == "btn滑动双向翻板") { MainFrm.Hmi_bArray[50] = true; mf.AdsWritePlc(); }
            else if (btn.Name == "btn加载桌板") { MainFrm.Hmi_bArray[51] = true; mf.AdsWritePlc(); }
        }

        private void btn整机初始化_MouseUp(object sender, MouseEventArgs e)
        {
            Button btn = (Button)sender;
            if (btn.Name == "btn后挡归原位") { MainFrm.Hmi_bArray[42] = false; mf.AdsWritePlc(); }
            else if (btn.Name == "btn翻板向下") { MainFrm.Hmi_bArray[43] = false; mf.AdsWritePlc(); }
            else if (btn.Name == "btn分条机归原位") { MainFrm.Hmi_bArray[44] = false; mf.AdsWritePlc(); }
            else if (btn.Name == "btn移动后挡块") { MainFrm.Hmi_bArray[47] = false; mf.AdsWritePlc(); }
            else if (btn.Name == "btn滑动顶部翻板") { MainFrm.Hmi_bArray[48] = false; mf.AdsWritePlc(); }
            else if (btn.Name == "btn滑动底部翻板") { MainFrm.Hmi_bArray[49] = false; mf.AdsWritePlc(); }
            else if (btn.Name == "btn滑动双向翻板") { MainFrm.Hmi_bArray[50] = false; mf.AdsWritePlc(); }
            else if (btn.Name == "btn加载桌板") { MainFrm.Hmi_bArray[51] = false; mf.AdsWritePlc(); }
        }

        private void btn整机初始化_Click(object sender, EventArgs e)
        {
            RequestLegacyMachineReset();
            return;
        }

        private void RequestLegacyMachineReset()
        {
            if (!MainFrm.AdsConn)
            {
                mf.AddRuntimeMessage(Strings.Get("Manual.MachineReset.Blocked.PlcOffline"));
                return;
            }

            wholeResetUiActive = false;
            wholeResetPulsePending = true;
            wholeResetPulseStartedAt = DateTime.Now;
            wholeResetSawPlcActiveStatus = false;
            SetWholeResetButtonsEnabled(true);
            ApplyLegacyMachineResetCommandState(MainFrm.Hmi_bArray);
            mf.AdsWritePlc();
        }

        internal static void ApplyLegacyMachineResetCommandState(bool[] commands)
        {
            ArgumentNullException.ThrowIfNull(commands);
            if (commands.Length <= 53)
                throw new ArgumentException("Manual command array is incomplete.", nameof(commands));

            commands[41] = true;

        }

        private void RequestWholeMachineReset()
        {
            if (wholeResetUiActive)
            {
                mf.AddRuntimeMessage(Strings.Get("Manual.MachineReset.Blocked.Busy"));
                return;
            }

            if (!MainFrm.AdsConn)
            {
                mf.AddRuntimeMessage(Strings.Get("Manual.MachineReset.Blocked.PlcOffline"));
                return;
            }

            if (MainFrm.Hmi_iArray[20] != 3)
            {
                mf.AddRuntimeMessage(Strings.Get("Manual.MachineReset.Blocked.Mode"));
                return;
            }

            DialogAsk dlgTips = new DialogAsk("", Strings.Get("Manual.MachineReset.Confirm"));
            dlgTips.StartPosition = FormStartPosition.Manual;
            dlgTips.Location = new Point(500, 200);
            if (dlgTips.ShowDialog() != DialogResult.OK)
                return;

            wholeResetUiActive = true;
            wholeResetPulsePending = true;
            wholeResetSawPlcActiveStatus = false;
            wholeResetInitialPlcStatus = MainFrm.Hmi_iArray[WholeResetStatusIndex];
            wholeResetPulseStartedAt = DateTime.Now;
            SetWholeResetButtonsEnabled(false);
            SetWholeResetStatus("Manual.MachineReset.StatusRequested");
            MainFrm.Hmi_bArray[41] = true;
            mf.AdsWritePlc();
        }

        private void button9_Click(object sender, EventArgs e)
        {
            CommitGridEdits();
            if (semiAutoGridDirty)
                ApplyGridSnapshotToOrder();

            for (int i = 0; i < MainFrm.Hmi_iSemiAuto.Length; i++)
            {
                MainFrm.Hmi_iSemiAuto[i] = 0;
            }

            下载存生产数据();
            if (!mf.TryApproveSemiAutoPlanForProduction(activeSemiAutoExecutionSteps))
                return;

            mf.AdsWritePlc_SemiAuto();
        }

        private void btn确认步骤表_Click(object sender, EventArgs e)
        {
            CommitGridEdits();
            ApplyGridSnapshotToOrder();
        }

        private void 下载存生产数据()
        {
            List<SemiAutoType> executionSteps = mf.BuildExecutionSemiAutoSteps(CurtOrder.lstSemiAuto);
            activeSemiAutoExecutionSteps = executionSteps;
            MainFrm.PackSemiAutoStepsToPlc(executionSteps, MainFrm.Hmi_iSemiAuto);
        }

        //for (int i = 0; i<CurtOrder.lstSemiAuto.Count; i++)
        //    {
        //        str += CurtOrder.lstSemiAuto[i].行动类型.ToString() + "/" + CurtOrder.lstSemiAuto[i].折弯方向.ToString() + "/" + CurtOrder.lstSemiAuto[i].折弯角度.ToString() + "/";
        //        str += CurtOrder.lstSemiAuto[i].回弹值.ToString() + "/" + CurtOrder.lstSemiAuto[i].后挡位置.ToString() + "/" + CurtOrder.lstSemiAuto[i].抓取类型.ToString() + "/";
        //        str += CurtOrder.lstSemiAuto[i].松开高度.ToString() + "/" + CurtOrder.lstSemiAuto[i].翻板收缩值.ToString() + ",";
        //    }
        public List<SemiAutoType> BuildGridSemiAutoSnapshot()
        {
            List<SemiAutoType> oldSemiAuto = new List<SemiAutoType>(CurtOrder.lstSemiAuto);
            List<SemiAutoType> steps = new List<SemiAutoType>();

            for (int i = 0; i < dataGridView1.RowCount; i++)
            {
                SemiAutoType odrSemi = new SemiAutoType();
                odrSemi.折弯序号 = (i + 1);
                if (Convert.ToInt16(dataGridView1[1, i].Tag) == 1)
                {
                    odrSemi.行动类型 = 0;
                    odrSemi.折弯方向 = 0;
                }
                else if (Convert.ToInt16(dataGridView1[1, i].Tag) == 2)
                {
                    odrSemi.行动类型 = 0;
                    odrSemi.折弯方向 = 1;
                }
                else if (Convert.ToInt16(dataGridView1[1, i].Tag) == 3)     //挤压
                {
                    odrSemi.行动类型 = 1;
                    if (dataGridView1.Rows[i].Tag is MainFrm.SemiAutoType rowMetaSquash && rowMetaSquash.行动类型 == odrSemi.行动类型)
                        odrSemi.折弯方向 = rowMetaSquash.折弯方向;
                    else if (i < oldSemiAuto.Count && oldSemiAuto[i].行动类型 == odrSemi.行动类型)
                        odrSemi.折弯方向 = oldSemiAuto[i].折弯方向;
                    else if (steps.Count > 0)
                        odrSemi.折弯方向 = steps[steps.Count - 1].折弯方向;
                    else
                        odrSemi.折弯方向 = 0;
                }
                else if (Convert.ToInt16(dataGridView1[1, i].Tag) == 4)     //开口挤压
                {
                    odrSemi.行动类型 = 2;
                    if (dataGridView1.Rows[i].Tag is MainFrm.SemiAutoType rowMetaOpenSquash && rowMetaOpenSquash.行动类型 == odrSemi.行动类型)
                        odrSemi.折弯方向 = rowMetaOpenSquash.折弯方向;
                    else if (i < oldSemiAuto.Count && oldSemiAuto[i].行动类型 == odrSemi.行动类型)
                        odrSemi.折弯方向 = oldSemiAuto[i].折弯方向;
                    else if (steps.Count > 0)
                        odrSemi.折弯方向 = steps[steps.Count - 1].折弯方向;
                    else
                        odrSemi.折弯方向 = 0;
                }
                else if (Convert.ToInt16(dataGridView1[1, i].Tag) == 5)     //分条
                {
                    odrSemi.行动类型 = 3;
                    odrSemi.折弯方向 = 0;
                }
                else if (Convert.ToInt16(dataGridView1[1, i].Tag) == MainFrm.SemiAutoActionFlip
                    || Convert.ToInt16(dataGridView1[1, i].Tag) == MainFrm.SemiAutoActionFlipLegacy)     //翻面
                {
                    odrSemi.行动类型 = MainFrm.SemiAutoActionFlip;
                    odrSemi.折弯方向 = 1;
                }

                string str = (Convert.ToString(dataGridView1[2, i].Value) ?? "").Replace("°", "").Trim();
                string str1 = (Convert.ToString(dataGridView1[4, i].Value) ?? "").Replace("°", "").Trim();
                if (str == "分切" || str == "SLIT" || str == "翻面" || str == "FLIP")
                {
                    odrSemi.折弯角度 = 888;
                    odrSemi.回弹值 = 0;
                }
                else if (str == "挤压" || str == "开口挤压" || str == "SQUASH" || str == "OPEN SQUASH")
                {
                    odrSemi.折弯角度 = 1.0;
                    odrSemi.回弹值 = 0;
                }
                else
                {
                    odrSemi.折弯角度 = Convert.ToDouble(str);
                    odrSemi.回弹值 = Convert.ToDouble(str1);
                }
                string str2 = (Convert.ToString(dataGridView1[5, i].Value) ?? "").Trim();
                odrSemi.后挡位置 = MainFrm.ParseDisplayLengthOrZero(str2);
                odrSemi.锥度斜率 = Convert.ToDouble(dataGridView1[5, i].Tag);

                string s = Convert.ToString(((DataGridViewComboBoxCell)this.dataGridView1.Rows[i].Cells[7]).Value) ?? "";
                if (s == "推动" || s == "PUSH") odrSemi.抓取类型 = 0;
                else if (s == "抓取" || s == "GRIP") odrSemi.抓取类型 = 1;
                else if (s == "超程抓取" || s == "OVERGRIP") odrSemi.抓取类型 = 2;

                string s2 = Convert.ToString(((DataGridViewComboBoxCell)this.dataGridView1.Rows[i].Cells[8]).Value) ?? "";
                if (s2 == "低" || s2 == "LOW") odrSemi.松开高度 = 0;
                else if (s2 == "中" || s2 == "Medium") odrSemi.松开高度 = 1;
                else if (s2 == "高" || s2 == "HIGH") odrSemi.松开高度 = 2;
                else if (s2 == "最大" || s2 == "MAX") odrSemi.松开高度 = 3;


                odrSemi.翻板收缩值 = Convert.ToInt16(((DataGridViewComboBoxCell)this.dataGridView1.Rows[i].Cells[9]).Value) - 1;

                if (dataGridView1.Rows[i].DefaultCellStyle.ForeColor == Color.Yellow)
                    odrSemi.重新抓取 = 1;
                else
                    odrSemi.重新抓取 = 0;

                if (dataGridView1.Rows[i].Tag is MainFrm.SemiAutoType rowMeta)
                {
                    odrSemi.长角序号 = rowMeta.长角序号;
                    odrSemi.坐标序号 = rowMeta.坐标序号;
                    odrSemi.is色下 = rowMeta.is色下;
                    odrSemi.操作提示 = rowMeta.操作提示;
                    odrSemi.内外选择 = rowMeta.内外选择;
                }
                else if (i < oldSemiAuto.Count)
                {
                    odrSemi.长角序号 = oldSemiAuto[i].长角序号;
                    odrSemi.坐标序号 = oldSemiAuto[i].坐标序号;
                    odrSemi.is色下 = oldSemiAuto[i].is色下;
                    odrSemi.操作提示 = oldSemiAuto[i].操作提示;
                    odrSemi.内外选择 = oldSemiAuto[i].内外选择;
                }
                else
                {
                    odrSemi.长角序号 = 0;
                    odrSemi.坐标序号 = 0;
                    odrSemi.is色下 = false;
                    odrSemi.操作提示 = 0;
                    odrSemi.内外选择 = 0;
                }

                // 翻面只是工件姿态变化，不属于任何实体边；避免它在锥度重算时扣减边宽。
                if (odrSemi.行动类型 == MainFrm.SemiAutoActionFlip)
                    odrSemi.长角序号 = -1;

                steps.Add(odrSemi);
            }

            return steps;
        }

        public void ApplyGridSnapshotToOrder()
        {
            List<SemiAutoType> steps = BuildGridSemiAutoSnapshot();
            mf.ApplyManualSemiAutoSnapshot(steps);
            if (CurtOrder.lstSemiAuto.Count != dataGridView1.RowCount)
            {
                LoadGridFromCurrentOrder();
                SetSemiAutoGridDirty(false);
                return;
            }

            for (int i = 0; i < CurtOrder.lstSemiAuto.Count && i < dataGridView1.RowCount; i++)
            {
                dataGridView1.Rows[i].Cells[5].Value = MainFrm.FormatDisplayLength(CurtOrder.lstSemiAuto[i].后挡位置);
                dataGridView1.Rows[i].Cells[5].Tag = CurtOrder.lstSemiAuto[i].锥度斜率;
                dataGridView1.Rows[i].Tag = CurtOrder.lstSemiAuto[i];
            }

            SetSemiAutoGridDirty(false);
        }

        public void reGeSemiData()
        {
            ApplyGridSnapshotToOrder();
        }


        private void sw继续步骤_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_bArray[61] = !MainFrm.Hmi_bArray[61];
            sw继续步骤.Image = MainFrm.Hmi_bArray[61] ? global::JSZW1000A.Properties.Resources.btm_2档开关1 : global::JSZW1000A.Properties.Resources.btm_2档开关0;
            mf.AdsWritePlc1Bit(61, MainFrm.Hmi_bArray[61]);
        }

        private void sw分条开关_Click(object sender, EventArgs e)
        {
            string s0 = "";
            if (!MainFrm.Hmi_bArray[62])
                s0 = Strings.Get("Common.ConfirmEnableSlitter");

            DialogAsk dlgTips = new DialogAsk("", s0);
            dlgTips.StartPosition = FormStartPosition.Manual;
            dlgTips.Location = new Point(500, 200);
            if ((!MainFrm.Hmi_bArray[62] && dlgTips.ShowDialog() == DialogResult.OK) || MainFrm.Hmi_bArray[62])
            {
                MainFrm.Hmi_bArray[62] = !MainFrm.Hmi_bArray[62];
                sw分条开关.Image = MainFrm.Hmi_bArray[62] ? global::JSZW1000A.Properties.Resources.btm_分条开关1 : global::JSZW1000A.Properties.Resources.btm_分条开关0;
                mf.AdsWritePlc1Bit(62, MainFrm.Hmi_bArray[62]);
            }
        }

        private void sw后档块开关_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_bArray[63] = !MainFrm.Hmi_bArray[63];
            sw后档块开关.BackgroundImage = MainFrm.Hmi_bArray[63] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            mf.AdsWritePlc1Bit(63, MainFrm.Hmi_bArray[63]);
        }

        private void sw推动连续_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_bArray[64] = !MainFrm.Hmi_bArray[64];
            sw推动连续.BackgroundImage = MainFrm.Hmi_bArray[64] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            mf.AdsWritePlc1Bit(64, MainFrm.Hmi_bArray[64]);
        }

        void 列表_更改序号及选中行(int SNstart, int selrow)
        {
            //更改序号并重新选择
            for (int j = SNstart; j < dataGridView1.RowCount; j++)
            {
                dataGridView1[0, j].Value = (j + 1).ToString() + ".";
            }
            dataGridView1.ClearSelection();
            dataGridView1.Rows[selrow].Selected = true;
            dataGridView1.CurrentCell = dataGridView1.Rows[selrow].Cells[0];
        }

        private void btn列表_之前插入_Click(object sender, EventArgs e)
        {
            if (dataGridView1.RowCount > 0 && dataGridView1.CurrentRow != null)
            {
                int currentIndex = dataGridView1.CurrentRow.Index;
                InsertRow(currentIndex);
                列表_更改序号及选中行(currentIndex + 1, currentIndex);
            }
            else
            {
                InsertRow(0);
            }
            MarkSemiAutoGridDirty();
            cancelMode();
        }

        private void btn列表_之后插入_Click(object sender, EventArgs e)
        {
            if (dataGridView1.RowCount > 0 && dataGridView1.CurrentRow != null)
            {
                int currentIndex = dataGridView1.CurrentRow.Index;
                InsertRow(currentIndex + 1);
                列表_更改序号及选中行(currentIndex, currentIndex + 1);
            }
            else
            {
                InsertRow(0);
            }
            MarkSemiAutoGridDirty();
            cancelMode();
        }

        private void btn列表_清除_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow == null || dataGridView1.CurrentRow.Index < 0)
                return;

            dataGridView1.Rows.Remove(dataGridView1.CurrentRow);
            if (dataGridView1.CurrentRow == null)       //删除之后为空,跳出
                return;
            if (dataGridView1.CurrentRow != null)
                列表_更改序号及选中行(dataGridView1.CurrentRow.Index, dataGridView1.CurrentRow.Index);
            MarkSemiAutoGridDirty();
            cancelMode();
        }

        private void btn列表_上移_Click(object sender, EventArgs e)
        {
            try
            {
                DataGridViewSelectedRowCollection dgvsrc = dataGridView1.SelectedRows;//获取选中行的集合
                if (dgvsrc.Count > 0)
                {
                    int index = dataGridView1.SelectedRows[0].Index;//获取当前选中行的索引
                    if (index > 0)//如果该行不是第一行
                    {
                        DataGridViewRow dgvr = dataGridView1.Rows[index - dgvsrc.Count];//获取选中行的上一行
                        dataGridView1.Rows.RemoveAt(index - dgvsrc.Count);//删除原选中行的上一行
                        dataGridView1.Rows.Insert((index), dgvr);//将选中行的上一行插入到选中行的后面
                        for (int i = 0; i < dgvsrc.Count; i++)//选中移动后的行
                        {
                            dataGridView1.Rows[index - i - 1].Selected = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowManualOperationError("Manual.Action.MoveUp", ex);
            }

            if (dataGridView1.CurrentRow != null)
                列表_更改序号及选中行(dataGridView1.CurrentRow.Index, dataGridView1.CurrentRow.Index);
            MarkSemiAutoGridDirty();
            cancelMode();
        }

        private void btn列表_下移_Click(object sender, EventArgs e)
        {
            try
            {
                DataGridViewSelectedRowCollection dgvsrc = dataGridView1.SelectedRows;//获取选中行的集合
                if (dgvsrc.Count > 0)
                {
                    int index = dataGridView1.SelectedRows[0].Index;//获取当前选中行的索引
                    if (index >= 0 & (dataGridView1.RowCount - 1) != index)//如果该行不是最后一行
                    {
                        DataGridViewRow dgvr = dataGridView1.Rows[index + 1];//获取选中行的下一行
                        dataGridView1.Rows.RemoveAt(index + 1);//删除原选中行的上一行
                        dataGridView1.Rows.Insert((index + 1 - dgvsrc.Count), dgvr);//将选中行的上一行插入到选中行的后面
                        for (int i = 0; i < dgvsrc.Count; i++)//选中移动后的行
                        {
                            dataGridView1.Rows[index + 1 - i].Selected = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowManualOperationError("Manual.Action.MoveDown", ex);
            }

            if (dataGridView1.CurrentRow != null)
                列表_更改序号及选中行(dataGridView1.CurrentRow.Index - 1, dataGridView1.CurrentRow.Index);
            MarkSemiAutoGridDirty();
            cancelMode();
        }

        private void btn列表_复制_Click(object sender, EventArgs e)
        {
            DataGridViewRow dr = new DataGridViewRow();
            dr.CreateCells(dataGridView1);
            PopulateOptionCells(dr);

            int i = dataGridView1.SelectedCells[0].RowIndex;
            dr.Cells[0].Value = (dataGridView1.RowCount + 1).ToString();
            dr.Cells[1].Value = dataGridView1.Rows[i].Cells[1].Value;
            dr.Cells[2].Value = dataGridView1.Rows[i].Cells[2].Value;
            dr.Cells[3].Value = dataGridView1.Rows[i].Cells[3].Value;
            dr.Cells[4].Value = dataGridView1.Rows[i].Cells[4].Value;
            dr.Cells[5].Value = dataGridView1.Rows[i].Cells[5].Value;
            dr.Cells[6].Value = dataGridView1.Rows[i].Cells[6].Value;
            ((DataGridViewComboBoxCell)dr.Cells[7]).Value = ((DataGridViewComboBoxCell)dataGridView1.Rows[i].Cells[7]).Value;
            ((DataGridViewComboBoxCell)dr.Cells[8]).Value = ((DataGridViewComboBoxCell)dataGridView1.Rows[i].Cells[8]).Value;
            ((DataGridViewComboBoxCell)dr.Cells[9]).Value = ((DataGridViewComboBoxCell)dataGridView1.Rows[i].Cells[9]).Value;
            dr.Cells[10].Value = dataGridView1.Rows[i].Cells[10].Value;
            dr.Tag = dataGridView1.Rows[i].Tag;

            //添加的行作为第一行
            dataGridView1.Rows.Add(dr);
            MarkSemiAutoGridDirty();
            cancelMode();
        }

        private void txb手动折弯角_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                MainFrm.Hmi_rArray[50] = Convert.ToSingle(txb手动折弯角.Text);
                mf.AdsWritePlc1float(50, MainFrm.Hmi_rArray[50]);
                MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 3] = MainFrm.Hmi_rArray[50];
                mf.wrtConfigFile("[ManualOldSelect]", 3);

            }
        }

        private void txb后挡块定位_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                MainFrm.Hmi_rArray[51] = MainFrm.ParseDisplayLengthFloatOrZero(txb后挡块定位.Text);
                txb后挡块定位.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[51]);
                mf.AdsWritePlc1float(51, MainFrm.Hmi_rArray[51]);
                MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 4] = MainFrm.Hmi_rArray[51];
                mf.wrtConfigFile("[ManualOldSelect]", 4);
            }
        }

        private void txb顶部翻板定位_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                MainFrm.Hmi_rArray[52] = MainFrm.ParseDisplayLengthFloatOrZero(txb顶部翻板定位.Text);
                txb顶部翻板定位.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[52]);
                mf.AdsWritePlc1float(52, MainFrm.Hmi_rArray[52]);
                MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 5] = MainFrm.Hmi_rArray[52];
                mf.wrtConfigFile("[ManualOldSelect]", 5);
            }
        }

        private void txb底部翻板定位_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                MainFrm.Hmi_rArray[53] = MainFrm.ParseDisplayLengthFloatOrZero(txb底部翻板定位.Text);
                txb底部翻板定位.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[53]);
                mf.AdsWritePlc1float(53, MainFrm.Hmi_rArray[53]);
                MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 6] = MainFrm.Hmi_rArray[53];
                mf.wrtConfigFile("[ManualOldSelect]", 6);
            }
        }

        private void txb桌板定位_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                MainFrm.Hmi_rArray[54] = MainFrm.ParseDisplayLengthFloatOrZero(txb桌板定位.Text);
                txb桌板定位.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[54]);
                mf.AdsWritePlc1float(54, MainFrm.Hmi_rArray[54]);
                MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 7] = MainFrm.Hmi_rArray[54];
                mf.wrtConfigFile("[ManualOldSelect]", 7);
            }
        }

        private void SubOPManual_VisibleChanged(object sender, EventArgs e)
        {
            if (this.Visible)
            {

                txb手动折弯角.Text = MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 3].ToString();
                txb底部翻板定位.Text = MainFrm.FormatDisplayLength(MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 4]);
                txb顶部翻板定位.Text = MainFrm.FormatDisplayLength(MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 5]);
                txb桌板定位.Text = MainFrm.FormatDisplayLength(MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 5]);
            }
        }

        private void dataGridView1_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            if (e.ColumnIndex == 2)
            {
                pnlQuickInput.Visible = true;
            }
            if (e.ColumnIndex == 5)
            {
                txbActiveTxb = (DataGridViewTextBoxCell)dataGridView1.Rows[e.RowIndex].Cells[5];
                PopCal();
            }
        }



        private void btn挤压_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow == null)
                return;
            this.dataGridView1.CurrentRow.Cells[1].Tag = 3;
            this.dataGridView1.CurrentRow.Cells[1].Value = global::JSZW1000A.Properties.Resources.Squash;
            this.dataGridView1.CurrentRow.Cells[2].Value = LocalizationText.ManualStepAction(MainFrm.SemiAutoActionSquash);
            this.dataGridView1.CurrentRow.Cells[3].Value = global::JSZW1000A.Properties.Resources.null0;
            this.dataGridView1.CurrentRow.Cells[4].Value = "";
            ApplyInsertedActionBackGauge(this.dataGridView1.CurrentRow.Index, 3);
            ApplyInsertedActionFollowPreviousRow(this.dataGridView1.CurrentRow.Index);
            MarkSemiAutoGridDirty();
            cancelMode();
        }
        private void btn开口挤压_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow == null)
                return;
            this.dataGridView1.CurrentRow.Cells[1].Tag = 4;
            this.dataGridView1.CurrentRow.Cells[1].Value = global::JSZW1000A.Properties.Resources.SquashOpen;
            this.dataGridView1.CurrentRow.Cells[2].Value = LocalizationText.ManualStepAction(MainFrm.SemiAutoActionOpenSquash);
            this.dataGridView1.CurrentRow.Cells[3].Value = global::JSZW1000A.Properties.Resources.null0;
            this.dataGridView1.CurrentRow.Cells[4].Value = "";
            ApplyInsertedActionBackGauge(this.dataGridView1.CurrentRow.Index, 4);
            ApplyInsertedActionFollowPreviousRow(this.dataGridView1.CurrentRow.Index);
            MarkSemiAutoGridDirty();
            cancelMode();
        }

        private void btn分条_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow == null)
                return;
            this.dataGridView1.CurrentRow.Cells[1].Tag = 5;
            this.dataGridView1.CurrentRow.Cells[1].Value = global::JSZW1000A.Properties.Resources.Slit7;
            this.dataGridView1.CurrentRow.Cells[2].Value = LocalizationText.ManualStepAction(MainFrm.SemiAutoActionSlit);
            this.dataGridView1.CurrentRow.Cells[3].Value = global::JSZW1000A.Properties.Resources.null0;
            this.dataGridView1.CurrentRow.Cells[4].Value = "";
            ApplyInsertedActionBackGauge(this.dataGridView1.CurrentRow.Index, 5);
            ApplyInsertedActionFollowPreviousRow(this.dataGridView1.CurrentRow.Index);
            MarkSemiAutoGridDirty();
            cancelMode();
        }


        private void btn翻面_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow == null)
                return;
            this.dataGridView1.CurrentRow.Cells[1].Tag = MainFrm.SemiAutoActionFlip;
            this.dataGridView1.CurrentRow.Cells[1].Value = global::JSZW1000A.Properties.Resources.Flip;
            this.dataGridView1.CurrentRow.Cells[2].Value = LocalizationText.ManualStepAction(MainFrm.SemiAutoActionFlip);
            this.dataGridView1.CurrentRow.Cells[3].Value = global::JSZW1000A.Properties.Resources.null0;
            this.dataGridView1.CurrentRow.Cells[4].Value = "";
            this.dataGridView1.CurrentRow.Cells[5].Value = dataGridView1.Rows[dataGridView1.CurrentRow.Index - 1].Cells[5].Value;


            this.dataGridView1.CurrentRow.Cells[6].Value = dataGridView1.Rows[dataGridView1.CurrentRow.Index - 1].Cells[6].Value;
            ((DataGridViewComboBoxCell)dataGridView1.CurrentRow.Cells[7]).Value = ((DataGridViewComboBoxCell)dataGridView1.Rows[dataGridView1.CurrentRow.Index - 1].Cells[7]).Value;
            MarkSemiAutoGridDirty();
            cancelMode();
        }

        private static bool ShouldShowPushStepPrompt(
            IReadOnlyList<SemiAutoType> executionSteps,
            int currentStepIndex,
            int lastPromptedStepIndex)
        {
            if (currentStepIndex < 0
                || currentStepIndex >= executionSteps.Count
                || currentStepIndex == lastPromptedStepIndex)
            {
                return false;
            }

            SemiAutoType step = executionSteps[currentStepIndex];
            bool isPushableAction = step.行动类型 == MainFrm.SemiAutoActionFold
                || step.行动类型 == MainFrm.SemiAutoActionSquash
                || step.行动类型 == MainFrm.SemiAutoActionOpenSquash;

            return isPushableAction && step.抓取类型 == MainFrm.SemiAutoGripPush;
        }

        private void ResetPushStepPromptTracking()
        {
            old步序 = -1;
            lastPromptedPushStepIndex = -1;
        }

        private void ShowPushStepPromptIfNeeded(int currentStepIndex)
        {
            if (!ShouldShowPushStepPrompt(
                    activeSemiAutoExecutionSteps,
                    currentStepIndex,
                    lastPromptedPushStepIndex))
            {
                return;
            }

            lastPromptedPushStepIndex = currentStepIndex;
            mf.AddRuntimeMessageResource(
                "Manual.Prompt.PushRequired.Message",
                currentStepIndex + 1);
        }

        private void timer500ms_Tick(object sender, EventArgs e)
        {
            //if (dataGridView1.Rows.Count >0)
            //    label30.Text = Convert.ToString(dataGridView1.CurrentRow.Index);
            txb顶部翻板val.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[27]);
            txb底部翻板val.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[29]);
            txb底部翻板val2.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[39]);
            txb桌板定位val.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[26]);
            txb计数.Text = Hmi_iArray[62].ToString();
            txb下一步序.Text = (MainFrm.Hmi_iArray[61] + 2).ToString();

            //this.Invoke(new Action(() =>
            //{
            //    if (b1 && dataGridView1.Rows.Count > 0 && (MainFrm.Hmi_iArray[61]) < dataGridView1.Rows.Count)
            //    {
            //        dataGridView1.ClearSelection();
            //        dataGridView1.Rows[MainFrm.Hmi_iArray[61]].Selected = true;
            //        b1 = false;
            //    }
            //}));
            int currentStepIndex = MainFrm.Hmi_iArray[61];
            if (currentStepIndex != old步序)
            {
                if (currentStepIndex < old步序)
                    lastPromptedPushStepIndex = -1;

                if (dataGridView1.Rows.Count > 0
                    && currentStepIndex >= 0
                    && currentStepIndex < dataGridView1.Rows.Count)
                {
                    dataGridView1.ClearSelection();
                    dataGridView1.Rows[currentStepIndex].Selected = true;
                }

                old步序 = currentStepIndex;
                ShowPushStepPromptIfNeeded(currentStepIndex);
            }

            pnlManual.BackgroundImage = MainFrm.Hmi_iArray[20] == 3 ? global::JSZW1000A.Properties.Resources.Manual1 : global::JSZW1000A.Properties.Resources.Manual;
            txb手动折弯角.Visible = MainFrm.Hmi_bArray[45];
            label5.Visible = MainFrm.Hmi_bArray[45];

            btnManFoldMode.BackgroundImage = MainFrm.Hmi_bArray[45] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            lb折弯模式自动.ForeColor = MainFrm.Hmi_bArray[45] ? Color.FromArgb(96, 176, 255) : Color.White;

            btn基准分条折弯.Image = MainFrm.Hmi_bArray[46] ? global::JSZW1000A.Properties.Resources.btm_2档开关1 : global::JSZW1000A.Properties.Resources.btm_2档开关0;
            lb分条点.ForeColor = MainFrm.Hmi_bArray[46] ? Color.FromArgb(96, 176, 255) : Color.White;
            lb折弯点.ForeColor = !MainFrm.Hmi_bArray[46] ? Color.FromArgb(96, 176, 255) : Color.White;

            pnl半自动开关.BackgroundImage = MainFrm.Hmi_iArray[20] == 4 ? global::JSZW1000A.Properties.Resources.Bike1 : global::JSZW1000A.Properties.Resources.Bike;

            sw后档块开关.BackgroundImage = MainFrm.Hmi_bArray[63] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            lb后挡块开关.Text = LocalizationText.OnOff(MainFrm.Hmi_bArray[63]);
            lb后挡块开关.ForeColor = MainFrm.Hmi_bArray[63] ? Color.FromArgb(96, 176, 255) : Color.White;

            sw推动连续.BackgroundImage = MainFrm.Hmi_bArray[64] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            lb重复开关.Text = LocalizationText.OnOff(MainFrm.Hmi_bArray[64]);
            lb重复开关.ForeColor = MainFrm.Hmi_bArray[64] ? Color.FromArgb(96, 176, 255) : Color.White;

            sw继续步骤.Image = MainFrm.Hmi_bArray[61] ? global::JSZW1000A.Properties.Resources.btm_2档开关1 : global::JSZW1000A.Properties.Resources.btm_2档开关0;
            lb连续.ForeColor = MainFrm.Hmi_bArray[61] ? Color.FromArgb(96, 176, 255) : Color.White;
            lb步骤.ForeColor = !MainFrm.Hmi_bArray[61] ? Color.FromArgb(96, 176, 255) : Color.White;

            sw分条开关.Image = MainFrm.Hmi_bArray[62] ? global::JSZW1000A.Properties.Resources.btm_分条开关1 : global::JSZW1000A.Properties.Resources.btm_分条开关0;
            lb分条开.ForeColor = MainFrm.Hmi_bArray[62] ? Color.FromArgb(96, 176, 255) : Color.White;
            lb分条关.ForeColor = !MainFrm.Hmi_bArray[62] ? Color.FromArgb(96, 176, 255) : Color.White;

            sw桌板开关.Image = MainFrm.Hmi_bArray[66] ? global::JSZW1000A.Properties.Resources.btm_2档开关1 : global::JSZW1000A.Properties.Resources.btm_2档开关0;
            lb桌板打开.ForeColor = MainFrm.Hmi_bArray[66] ? Color.FromArgb(96, 176, 255) : Color.White;
            lb桌板关闭.ForeColor = !MainFrm.Hmi_bArray[66] ? Color.FromArgb(96, 176, 255) : Color.White;

            UpdateOrderSummaryText();

            UpdateWholeResetUi();


        }

        private void UpdateOrderSummaryText()
        {
            if (string.IsNullOrEmpty(MainFrm.CurtOrder.Name))
            {
                label12.Text = "";
                return;
            }

            label12.Text = string.Format(
                Strings.Get("Manual.Label.OrderSummary", "Name: {0}  Length: {1}"),
                MainFrm.CurtOrder.Name,
                MainFrm.FormatDisplayLengthWithUnit(MainFrm.CurtOrder.Width));
        }

        private void UpdateWholeResetUi()
        {
            if (wholeResetPulsePending && (DateTime.Now - wholeResetPulseStartedAt).TotalMilliseconds >= WholeResetPulseMilliseconds)
            {
                MainFrm.Hmi_bArray[41] = false;
                mf.AdsWritePlc();
                wholeResetPulsePending = false;
            }

            if (!wholeResetUiActive)
            {
                SetWholeResetButtonsEnabled(true);
                wholeResetStatusKey = "";
                return;
            }

            SetWholeResetButtonsEnabled(false);
            int plcStatus = MainFrm.Hmi_iArray[WholeResetStatusIndex];

            if (plcStatus == WholeResetStatusRequested || plcStatus == WholeResetStatusRunning)
                wholeResetSawPlcActiveStatus = true;

            switch (plcStatus)
            {
                case WholeResetStatusRequested:
                    SetWholeResetStatus("Manual.MachineReset.StatusRequested");
                    return;
                case WholeResetStatusRunning:
                    SetWholeResetStatus("Manual.MachineReset.StatusRunning");
                    return;
                case WholeResetStatusCompleted:
                    if (IsFreshWholeResetTerminalStatus(plcStatus))
                    {
                        FinishWholeReset("Manual.MachineReset.StatusCompleted");
                        return;
                    }
                    break;
                case WholeResetStatusFailed:
                    if (IsFreshWholeResetTerminalStatus(plcStatus))
                    {
                        FinishWholeReset("Manual.MachineReset.StatusFailed");
                        return;
                    }
                    break;
                case WholeResetStatusTimeout:
                    if (IsFreshWholeResetTerminalStatus(plcStatus))
                    {
                        FinishWholeReset("Manual.MachineReset.StatusTimeout");
                        return;
                    }
                    break;
                case WholeResetStatusIdle:
                    if (wholeResetSawPlcActiveStatus)
                    {
                        FinishWholeReset("Manual.MachineReset.StatusIdle");
                        return;
                    }
                    break;
            }

            if (wholeResetPulsePending)
                SetWholeResetStatus("Manual.MachineReset.StatusRequested");
        }

        private bool IsFreshWholeResetTerminalStatus(int plcStatus)
        {
            return wholeResetSawPlcActiveStatus || plcStatus != wholeResetInitialPlcStatus;
        }

        private void FinishWholeReset(string statusKey)
        {
            if (wholeResetPulsePending)
            {
                MainFrm.Hmi_bArray[41] = false;
                mf.AdsWritePlc();
            }

            wholeResetUiActive = false;
            wholeResetPulsePending = false;
            wholeResetSawPlcActiveStatus = false;
            SetWholeResetButtonsEnabled(true);
            SetWholeResetStatus(statusKey);
        }

        private void SetWholeResetButtonsEnabled(bool enabled)
        {
            btn整机初始化.Enabled = enabled;
            btn后挡归原位.Enabled = enabled;
            btn翻板向下.Enabled = enabled;
            btn分条机归原位.Enabled = enabled;
            btn移动后挡块.Enabled = enabled;
            btn滑动顶部翻板.Enabled = enabled;
            btn滑动底部翻板.Enabled = enabled;
            btn滑动双向翻板.Enabled = enabled;
            btn加载桌板.Enabled = enabled;
        }

        private void SetWholeResetStatus(string statusKey)
        {
            if (wholeResetStatusKey == statusKey)
                return;

            wholeResetStatusKey = statusKey;
            string logKey = statusKey switch
            {
                "Manual.MachineReset.StatusRequested" => "Manual.MachineReset.Log.Requested",
                "Manual.MachineReset.StatusRunning" => "Manual.MachineReset.Log.Running",
                "Manual.MachineReset.StatusCompleted" => "Manual.MachineReset.Log.Completed",
                "Manual.MachineReset.StatusFailed" => "Manual.MachineReset.Log.Failed",
                "Manual.MachineReset.StatusTimeout" => "Manual.MachineReset.Log.Timeout",
                _ => ""
            };

            if (!string.IsNullOrEmpty(logKey))
                mf.AddRuntimeMessage(Strings.Get(logKey));
        }


        private void pnlManual_MouseDown(object sender, MouseEventArgs e)
        {
            MainFrm.Hmi_bArray[40] = true;
            mf.AdsWritePlc1Bit(40, MainFrm.Hmi_bArray[40]);
        }

        private void pnlManual_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_iArray[0] = 3;
            //MainFrm.Hmi_bArray[40] = true;
            //MainFrm.Hmi_bArray[60] = false;
            mf.AdsWritePlc1Int(0, MainFrm.Hmi_iArray[0]);
        }

        private void pnlManual_MouseUp(object sender, MouseEventArgs e)
        {
            MainFrm.Hmi_bArray[40] = false;
            mf.AdsWritePlc1Bit(40, MainFrm.Hmi_bArray[40]);
        }

        private void pnl半自动开关_MouseDown(object sender, MouseEventArgs e)
        {
            if (!SlitterValid())
                return;

            //MainFrm.Hmi_bArray[61] = false;
            mf.AdsWritePlc1Bit(40, MainFrm.Hmi_bArray[40]);
            MainFrm.Hmi_iArray[0] = 4;
            mf.AdsWritePlc1Int(0, MainFrm.Hmi_iArray[0]);

        }

        private void pnl半自动开关_MouseUp(object sender, MouseEventArgs e)
        {
            if (!SlitterValid())
                return;

            MainFrm.Hmi_bArray[60] = true;
            mf.AdsWritePlc1Bit(60, MainFrm.Hmi_bArray[60]);
        }

        private void pnl半自动开关_Click(object sender, EventArgs e)
        {
            CommitGridEdits();
            if (semiAutoGridDirty)
                ApplyGridSnapshotToOrder();

            ResetPushStepPromptTracking();


            for (int i = 0; i < MainFrm.Hmi_iSemiAuto.Length; i++)
            {
                MainFrm.Hmi_iSemiAuto[i] = 0;
            }

            if (!SlitterValid())
                return;

            if (!mf.TryApproveSemiAutoPlanForProduction(activeSemiAutoExecutionSteps))
                return;

            mf.AdsWritePlc_SemiAuto();

            //MainFrm.Hmi_bArray[60] = false;
            //mf.AdsWritePlc1Bit(60, MainFrm.Hmi_bArray[60]);
            //MainFrm.Hmi_iArray[0] = 4;
            ////MainFrm.Hmi_bArray[40] = false;
            ////MainFrm.Hmi_bArray[60] = true;
            //mf.AdsWritePlc1Int(0, MainFrm.Hmi_iArray[0]);
        }

        private bool SlitterValid()
        {
            CommitGridEdits();
            下载存生产数据();
            if ((Convert.ToInt16(dataGridView1[1, 0].Tag) == 5 && MainFrm.Hmi_bArray[62])
                    || (MainFrm.Hmi_iSemiAuto[0] != 3 && !MainFrm.Hmi_bArray[62]))
                return true;
            else
            {
                mf.ShowTips(1, 0);
                return false;

            }


        }

        private void sw桌板开关_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_bArray[66] = !MainFrm.Hmi_bArray[66];
            sw桌板开关.Image = MainFrm.Hmi_bArray[66] ? global::JSZW1000A.Properties.Resources.btm_2档开关1 : global::JSZW1000A.Properties.Resources.btm_2档开关0;
            mf.AdsWritePlc1Bit(66, MainFrm.Hmi_bArray[66]);
        }
        private FrmCalculator? dlgCal;
        private void txb后挡块定位_Click(object sender, EventArgs e)
        {
            //FrmCalculator dlgParaMachine = new FrmCalculator(this);
            //dlgParaMachine.StartPosition = FormStartPosition.Manual;
            //dlgParaMachine.Location = new Point(945, 30);
            //dlgParaMachine.TopMost= true;
            //dlgParaMachine.Show();
            ////float f = Convert.ToSingle(PopCal(945, 30, txb后挡块定位.Text));
            ////txb后挡块定位.Text = f.ToString("F2");
            //txbActiveTxb = txb后挡块定位;
            //txb后挡块定位.Focus();
            txbActiveTxb = txb后挡块定位;
            PopCal();
        }

        public string InCal = "";
        private string PopCal(int cx, int cy, string val)
        {
            string str1 = "";
            FrmCalculator dlgParaMachine = new FrmCalculator(this);
            dlgParaMachine.StartPosition = FormStartPosition.Manual;
            dlgParaMachine.Location = new Point(cx, cy);

            if (dlgParaMachine.ShowDialog() == DialogResult.OK)
            {
                if (dlgParaMachine.getval() == "")
                    str1 = val;
                else
                    str1 = dlgParaMachine.getval();
            }
            else
            {
                str1 = val;
            }
            dlgParaMachine.Dispose();
            return str1;
        }

        private Object? txbActiveTxb;
        int keystep = 0;
        public void sendkey(string InCal0)
        {
            if (txbActiveTxb is TextBox TB)
            {
                TB.Focus();
                if (InCal0 == "CLR")
                {
                    TB.Text = "0";
                }
                else if (InCal0 == "ENTER")
                {
                    SendKeys.Send("{" + InCal0 + "}");
                }
                else
                {
                    SendKeys.Send("{" + InCal0 + "}");
                }

            }

            if (txbActiveTxb is DataGridViewTextBoxCell DTB)
            {
                //dataGridView1.CurrentCell = DTB;
                //dataGridView1.BeginEdit(false);
                string s = Convert.ToString(DTB.Value) ?? "0";
                if (s.Length == 0)
                    s = "0";
                if (InCal0 == "CLR")
                {
                    DTB.Value = "0";
                }
                else if (InCal0 == "ENTER")
                {
                    keystep = 0;
                }
                else if (InCal0 == "BACKSPACE")
                {
                    DTB.Value = s.Substring(0, s.Length - 1);
                }
                else if (InCal0 == "-" && s.Substring(0, 1) == "-")
                {
                    DTB.Value = s.Substring(1);
                }
                else if (InCal0 == "-" && s.Substring(0, 1) != "-")
                {
                    DTB.Value = "-" + DTB.Value;
                }
                else if (s.Substring(0, 1) == "0")
                {
                    DTB.Value = s.Substring(1) + InCal0;       //去掉第一个0
                }
                else
                //DTB.Value += InCal0;
                {
                    string s1 = "";

                    dataGridView1.EndEdit();

                    if (keystep == 0)
                        s1 = "";
                    else
                        s1 = Convert.ToString(DTB.Value) ?? string.Empty;
                    //MessageBox.Show(s1);
                    keystep++;
                    var arr = s1.ToArray();
                    foreach (var c in arr)
                    {
                        SendKeys.Send("{" + c + "}");
                    }

                    SendKeys.Send("{" + InCal0 + "}");
                    //timer1.Enabled = true;

                }

                //DTB.Value = "9";
                dataGridView1.EndEdit();
            }


        }

        private void txb顶部翻板定位_Click(object sender, EventArgs e)
        {
            txbActiveTxb = txb顶部翻板定位;
            //txbActiveTxb = (DataGridViewTextBoxCell)dataGridView1.Rows[1].Cells[7];
            PopCal();
        }

        private void PopCal()
        {
            if (dlgCal == null || dlgCal.IsDisposed)
            {
                dlgCal = new FrmCalculator(this);
                dlgCal.StartPosition = FormStartPosition.Manual;
                dlgCal.Location = new Point(945, 30);
                dlgCal.TopMost = true;
                dlgCal.Show();
            }
        }

        private void button10_Click_1(object sender, EventArgs e)
        {
            dlgCal?.Dispose();
        }

        private void button12_MouseDown(object sender, MouseEventArgs e)
        {
            Hmi_bArray[52] = true;
            mf.AdsWritePlc();
        }

        private void button12_MouseUp(object sender, MouseEventArgs e)
        {
            Hmi_bArray[52] = false;
            mf.AdsWritePlc();
        }

        private void button13_MouseDown(object sender, MouseEventArgs e)
        {
            Hmi_bArray[53] = true;
            mf.AdsWritePlc();
        }

        private void button13_MouseUp(object sender, MouseEventArgs e)
        {
            Hmi_bArray[53] = false;
            mf.AdsWritePlc();
        }

        private void button12_Click(object sender, EventArgs e)
        {

        }

        private void button15_MouseDown(object sender, MouseEventArgs e)
        {
            Hmi_bArray[101] = true;
            mf.AdsWritePlc();
        }

        private void button15_MouseUp(object sender, MouseEventArgs e)
        {
            Hmi_bArray[101] = false;
            mf.AdsWritePlc();
        }

        private void button14_MouseDown(object sender, MouseEventArgs e)
        {
            Hmi_bArray[102] = true;
            mf.AdsWritePlc();
        }

        private void button14_MouseUp(object sender, MouseEventArgs e)
        {
            Hmi_bArray[102] = false;
            mf.AdsWritePlc();
        }

        private void button16_MouseDown(object sender, MouseEventArgs e)
        {
            Hmi_bArray[103] = true;
            mf.AdsWritePlc();
        }

        private void button16_MouseUp(object sender, MouseEventArgs e)
        {
            Hmi_bArray[103] = false;
            mf.AdsWritePlc();
        }

        private void button17_MouseDown(object sender, MouseEventArgs e)
        {
            Hmi_bArray[104] = true;
            mf.AdsWritePlc();
        }

        private void button17_MouseUp(object sender, MouseEventArgs e)
        {
            Hmi_bArray[104] = false;
            mf.AdsWritePlc();
        }

        private void button18_MouseDown(object sender, MouseEventArgs e)
        {
            Hmi_bArray[105] = true;
            mf.AdsWritePlc();
        }

        private void button18_MouseUp(object sender, MouseEventArgs e)
        {
            Hmi_bArray[105] = false;
            mf.AdsWritePlc();
        }

        private void button19_MouseDown(object sender, MouseEventArgs e)
        {
            Hmi_bArray[106] = true;
            mf.AdsWritePlc();
        }

        private void button19_MouseUp(object sender, MouseEventArgs e)
        {
            Hmi_bArray[106] = false;
            mf.AdsWritePlc();
        }

        private void button20_MouseDown(object sender, MouseEventArgs e)
        {
            Hmi_bArray[107] = true;
            mf.AdsWritePlc();
        }

        private void button20_MouseUp(object sender, MouseEventArgs e)
        {
            Hmi_bArray[107] = false;
            mf.AdsWritePlc();
        }

        private void button21_MouseDown(object sender, MouseEventArgs e)
        {
            Hmi_bArray[108] = true;
            mf.AdsWritePlc();
        }

        private void button21_MouseUp(object sender, MouseEventArgs e)
        {
            Hmi_bArray[108] = false;
            mf.AdsWritePlc();
        }

        private void btn装载材料_MouseDown(object sender, MouseEventArgs e)
        {
            Hmi_bArray[67] = true;
            mf.AdsWritePlc1Bit(67, Hmi_bArray[67]);
        }

        private void btn装载材料_MouseUp(object sender, MouseEventArgs e)
        {
            Hmi_bArray[67] = false;
            mf.AdsWritePlc1Bit(67, Hmi_bArray[67]);
        }

        private void btn重置计数_MouseDown(object sender, MouseEventArgs e)
        {
            Hmi_bArray[65] = true;
            mf.AdsWritePlc1Bit(65, Hmi_bArray[65]);
        }

        private void btn重置计数_MouseUp(object sender, MouseEventArgs e)
        {
            Hmi_bArray[65] = false;
            mf.AdsWritePlc1Bit(65, Hmi_bArray[65]);
        }
        private void btmClrCount_Click(object sender, EventArgs e)
        {
            Hmi_iArray[62] = 0;
        }

        private void txb底部翻板定位_Click(object sender, EventArgs e)
        {
            txbActiveTxb = txb底部翻板定位;
            PopCal();
        }

        private void txb手动折弯角_Click(object sender, EventArgs e)
        {
            txbActiveTxb = txb手动折弯角;
            PopCal();
        }

        private void txb桌板定位_Click(object sender, EventArgs e)
        {
            txbActiveTxb = txb桌板定位;
            PopCal();
        }

        private void btn列表_切换重新抓取_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow == null)
                return;

            int i = dataGridView1.CurrentRow.Index;
            if (dataGridView1.Rows[i].DefaultCellStyle.ForeColor == Color.Yellow)
            {
                dataGridView1.Rows[i].DefaultCellStyle.ForeColor = Color.Black;
                dataGridView1.Rows[i].DefaultCellStyle.SelectionForeColor = Color.White;
            }
            else
            {
                dataGridView1.Rows[i].DefaultCellStyle.ForeColor = Color.Yellow;
                dataGridView1.Rows[i].DefaultCellStyle.SelectionForeColor = Color.Yellow;
            }
            MarkSemiAutoGridDirty();
        }

        private void dataGridView1_CellErrorTextNeeded(object sender, DataGridViewCellErrorTextNeededEventArgs e)
        {

        }

        private void btnPreAngle1_Click(object sender, EventArgs e)
        {
            System.Windows.Forms.Button btn = (System.Windows.Forms.Button)sender;
            //if (btn.Name == "btnPreAngle1") { textBox1.Text = "{3}"; }
            //else if (btn.Name == "btnPreAngle2") { textBox1.Text = "{4}"; }
            //else if (btn.Name == "btnPreAngle3") { textBox1.Text = "{5}"; }
            //else if (btn.Name == "btnPreAngle4") { textBox1.Text = "{6}"; }
            //else if (btn.Name == "btnPreAngle5") { textBox1.Text = "{7}"; }
            //else if (btn.Name == "btnPreAngle6") { textBox1.Text = "{8}"; }
            //else if (btn.Name == "btnPreAngle7") { textBox1.Text = "{9}"; }
            //else if (btn.Name == "btnPreAngle8") { textBox1.Text = "{.}"; }
            //else if (btn.Name == "btnPreAngle9") { textBox1.Text = "{CLR}"; }
            //else if (btn.Name == "btnPreAngle10") { textBox1.Text = "{BACKSPACE}"; }
            //else if (btn.Name == "btnPreAngle11") { textBox1.Text = "-"; }
            //else if (btn.Name == "btnPreAngle12") { textBox1.Text = "-"; }


            if (dataGridView1.CurrentRow != null)
                dataGridView1.CurrentRow.Cells[2].Value = btn.Text;
            pnlQuickInput.Visible = false;
        }

        private void panel2_Paint(object sender, PaintEventArgs e)
        {

        }

        private void txb开始序_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                MainFrm.Hmi_iArray[60] = Convert.ToInt16(txb开始序.Text);
                mf.AdsWritePlc1Int(60, MainFrm.Hmi_iArray[60]);
                cancelMode();

            }
        }

        private void cancelMode()   //取消半自动模式,进入手动模式
        {
            MainFrm.Hmi_iArray[0] = 3;
            mf.AdsWritePlc1Int(0, MainFrm.Hmi_iArray[0]);
        }

        
    }
}
