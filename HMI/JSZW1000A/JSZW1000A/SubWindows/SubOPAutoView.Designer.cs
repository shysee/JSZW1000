namespace JSZW1000A.SubWindows
{
    partial class SubOPAutoView
    {
        /// <summary> 
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposePreviewResources();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary> 
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            panel10 = new Panel();
            sw继续步骤 = new Button();
            lb步骤 = new Label();
            lb继续 = new Label();
            lb颜色面 = new Label();
            sw颜色面 = new Button();
            lb正逆序 = new Label();
            sw正逆序 = new Button();
            label20 = new Label();
            label27 = new Label();
            btn重置计数1 = new Button();
            txb计数 = new TextBox();
            label14 = new Label();
            btn装载材料 = new Button();
            sw分条开关 = new Button();
            txbSpringBtm = new TextBox();
            txbSpringTop = new TextBox();
            txb计算总宽 = new TextBox();
            lb分条关 = new Label();
            lb分条开 = new Label();
            label8 = new Label();
            label22 = new Label();
            label24 = new Label();
            label23 = new Label();
            label21 = new Label();
            label7 = new Label();
            pnlAuto = new Panel();
            pictureBox1 = new PictureBox();
            pnl左工具栏1 = new Panel();
            lblRuntimeMessagesTitle = new Label();
            rtbRuntimeMessages = new RichTextBox();
            lblPlanSummary = new Label();
            lblPreviewDrawStep = new Label();
            txtPreviewDrawStep = new TextBox();
            txtPreviewStartStep = new TextBox();
            btnNextPlan = new Button();
            btnPreviewTextMode = new Button();
            trackBar1 = new TrackBar();
            rtbPreviewPlan = new RichTextBox();
            lblFoldListTitle = new Label();
            lblPreviewSpeed = new Label();
            btnSetZero = new Button();
            btn自动预览 = new Button();
            lb自动预览 = new Label();
            lblPreviewStartStep = new Label();
            btnPreViewSt = new Button();
            lb下一操作提示 = new Label();
            label26 = new Label();
            timer1 = new System.Windows.Forms.Timer(components);
            tmr预览 = new System.Windows.Forms.Timer(components);
            panel10.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            pnl左工具栏1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)trackBar1).BeginInit();
            SuspendLayout();
            // 
            // panel10
            // 
            panel10.BackgroundImage = Properties.Resources.Auto1_Top;
            panel10.Controls.Add(sw继续步骤);
            panel10.Controls.Add(lb步骤);
            panel10.Controls.Add(lb继续);
            panel10.Controls.Add(lb颜色面);
            panel10.Controls.Add(sw颜色面);
            panel10.Controls.Add(lb正逆序);
            panel10.Controls.Add(sw正逆序);
            panel10.Controls.Add(label20);
            panel10.Controls.Add(label27);
            panel10.Controls.Add(btn重置计数1);
            panel10.Controls.Add(txb计数);
            panel10.Controls.Add(label14);
            panel10.Controls.Add(btn装载材料);
            panel10.Controls.Add(sw分条开关);
            panel10.Controls.Add(txbSpringBtm);
            panel10.Controls.Add(txbSpringTop);
            panel10.Controls.Add(txb计算总宽);
            panel10.Controls.Add(lb分条关);
            panel10.Controls.Add(lb分条开);
            panel10.Controls.Add(label8);
            panel10.Controls.Add(label22);
            panel10.Controls.Add(label24);
            panel10.Controls.Add(label23);
            panel10.Controls.Add(label21);
            panel10.Controls.Add(label7);
            panel10.Controls.Add(pnlAuto);
            panel10.Location = new Point(2, 2);
            panel10.Name = "panel10";
            panel10.Size = new Size(1516, 100);
            panel10.TabIndex = 2;
            // 
            // sw继续步骤
            // 
            sw继续步骤.FlatAppearance.BorderColor = Color.FromArgb(67, 67, 67);
            sw继续步骤.FlatAppearance.BorderSize = 0;
            sw继续步骤.FlatAppearance.MouseDownBackColor = Color.FromArgb(67, 67, 67);
            sw继续步骤.FlatAppearance.MouseOverBackColor = Color.FromArgb(67, 67, 67);
            sw继续步骤.FlatStyle = FlatStyle.Flat;
            sw继续步骤.Image = Properties.Resources.btm_2档开关1;
            sw继续步骤.Location = new Point(346, 17);
            sw继续步骤.Name = "sw继续步骤";
            sw继续步骤.Size = new Size(90, 66);
            sw继续步骤.TabIndex = 85;
            sw继续步骤.UseVisualStyleBackColor = true;
            sw继续步骤.Click += sw继续步骤_Click;
            // 
            // lb步骤
            // 
            lb步骤.AutoSize = true;
            lb步骤.BackColor = Color.Transparent;
            lb步骤.Font = new Font("宋体", 11.25F);
            lb步骤.ForeColor = Color.FromArgb(208, 208, 208);
            lb步骤.Location = new Point(303, 66);
            lb步骤.Name = "lb步骤";
            lb步骤.Size = new Size(37, 15);
            lb步骤.TabIndex = 84;
            lb步骤.Text = "步骤";
            // 
            // lb继续
            // 
            lb继续.BackColor = Color.Transparent;
            lb继续.Font = new Font("宋体", 11.25F);
            lb继续.ForeColor = Color.FromArgb(208, 208, 208);
            lb继续.Location = new Point(273, 18);
            lb继续.Name = "lb继续";
            lb继续.Size = new Size(70, 15);
            lb继续.TabIndex = 83;
            lb继续.Text = "连续";
            lb继续.TextAlign = ContentAlignment.TopRight;
            // 
            // lb颜色面
            // 
            lb颜色面.AutoSize = true;
            lb颜色面.BackColor = Color.Transparent;
            lb颜色面.Font = new Font("微软雅黑", 10.5F);
            lb颜色面.ForeColor = Color.White;
            lb颜色面.Location = new Point(1137, 72);
            lb颜色面.Name = "lb颜色面";
            lb颜色面.Size = new Size(65, 20);
            lb颜色面.TabIndex = 81;
            lb颜色面.Text = "颜色向上";
            // 
            // sw颜色面
            // 
            sw颜色面.BackgroundImage = Properties.Resources.sw_左右小开关0;
            sw颜色面.FlatAppearance.BorderSize = 0;
            sw颜色面.FlatStyle = FlatStyle.Flat;
            sw颜色面.Font = new Font("宋体", 11.25F);
            sw颜色面.ForeColor = Color.White;
            sw颜色面.Location = new Point(1127, 32);
            sw颜色面.Name = "sw颜色面";
            sw颜色面.Size = new Size(80, 40);
            sw颜色面.TabIndex = 82;
            sw颜色面.TextAlign = ContentAlignment.MiddleRight;
            sw颜色面.TextImageRelation = TextImageRelation.ImageBeforeText;
            sw颜色面.UseVisualStyleBackColor = true;
            // 
            // lb正逆序
            // 
            lb正逆序.AutoSize = true;
            lb正逆序.BackColor = Color.Transparent;
            lb正逆序.Font = new Font("微软雅黑", 10.5F);
            lb正逆序.ForeColor = Color.White;
            lb正逆序.Location = new Point(1036, 72);
            lb正逆序.Name = "lb正逆序";
            lb正逆序.Size = new Size(66, 20);
            lb正逆序.TabIndex = 79;
            lb正逆序.Text = "正序 A-B";
            // 
            // sw正逆序
            // 
            sw正逆序.BackgroundImage = Properties.Resources.sw_左右小开关0;
            sw正逆序.FlatAppearance.BorderSize = 0;
            sw正逆序.FlatStyle = FlatStyle.Flat;
            sw正逆序.Font = new Font("宋体", 11.25F);
            sw正逆序.ForeColor = Color.White;
            sw正逆序.Location = new Point(1030, 32);
            sw正逆序.Name = "sw正逆序";
            sw正逆序.Size = new Size(80, 40);
            sw正逆序.TabIndex = 80;
            sw正逆序.TextAlign = ContentAlignment.MiddleRight;
            sw正逆序.TextImageRelation = TextImageRelation.ImageBeforeText;
            sw正逆序.UseVisualStyleBackColor = true;
            // 
            // label20
            // 
            label20.AutoSize = true;
            label20.BackColor = Color.Transparent;
            label20.Font = new Font("宋体", 11.25F);
            label20.ForeColor = Color.FromArgb(208, 208, 208);
            label20.Location = new Point(1127, 13);
            label20.Name = "label20";
            label20.Size = new Size(90, 15);
            label20.TabIndex = 77;
            label20.Text = "上料颜色面:";
            // 
            // label27
            // 
            label27.AutoSize = true;
            label27.BackColor = Color.Transparent;
            label27.Font = new Font("宋体", 11.25F);
            label27.ForeColor = Color.FromArgb(208, 208, 208);
            label27.Location = new Point(1027, 13);
            label27.Name = "label27";
            label27.Size = new Size(75, 15);
            label27.TabIndex = 78;
            label27.Text = "折弯顺序:";
            // 
            // btn重置计数1
            // 
            btn重置计数1.BackgroundImage = Properties.Resources.bg_小按钮;
            btn重置计数1.FlatAppearance.BorderSize = 0;
            btn重置计数1.FlatStyle = FlatStyle.Flat;
            btn重置计数1.Font = new Font("宋体", 11.25F);
            btn重置计数1.ForeColor = Color.FromArgb(208, 208, 208);
            btn重置计数1.Image = Properties.Resources.ResetCount;
            btn重置计数1.Location = new Point(1343, 23);
            btn重置计数1.Name = "btn重置计数1";
            btn重置计数1.Size = new Size(101, 59);
            btn重置计数1.TabIndex = 76;
            btn重置计数1.Text = " 重置\r\n 计数";
            btn重置计数1.TextAlign = ContentAlignment.MiddleRight;
            btn重置计数1.TextImageRelation = TextImageRelation.ImageBeforeText;
            btn重置计数1.UseVisualStyleBackColor = true;
            // 
            // txb计数
            // 
            txb计数.BackColor = Color.FromArgb(104, 110, 114);
            txb计数.BorderStyle = BorderStyle.FixedSingle;
            txb计数.Font = new Font("Calibri", 20F);
            txb计数.ForeColor = Color.White;
            txb计数.Location = new Point(1450, 39);
            txb计数.Name = "txb计数";
            txb计数.ReadOnly = true;
            txb计数.Size = new Size(48, 40);
            txb计数.TabIndex = 75;
            txb计数.Text = "6";
            // 
            // label14
            // 
            label14.AutoSize = true;
            label14.BackColor = Color.Transparent;
            label14.Font = new Font("宋体", 11.25F);
            label14.ForeColor = Color.FromArgb(208, 208, 208);
            label14.Location = new Point(1450, 18);
            label14.Name = "label14";
            label14.Size = new Size(45, 15);
            label14.TabIndex = 74;
            label14.Text = "计数:";
            // 
            // btn装载材料
            // 
            btn装载材料.BackgroundImage = Properties.Resources.bg_中按钮1;
            btn装载材料.FlatAppearance.BorderSize = 0;
            btn装载材料.FlatStyle = FlatStyle.Flat;
            btn装载材料.Font = new Font("宋体", 11.25F);
            btn装载材料.ForeColor = Color.White;
            btn装载材料.Image = Properties.Resources.LoadMaterial;
            btn装载材料.Location = new Point(136, 26);
            btn装载材料.Name = "btn装载材料";
            btn装载材料.Size = new Size(113, 54);
            btn装载材料.TabIndex = 51;
            btn装载材料.Text = " 装载\r\n 材料";
            btn装载材料.TextAlign = ContentAlignment.MiddleRight;
            btn装载材料.TextImageRelation = TextImageRelation.ImageBeforeText;
            btn装载材料.UseVisualStyleBackColor = true;
            btn装载材料.MouseDown += btn装载材料_MouseDown;
            btn装载材料.MouseUp += btn装载材料_MouseUp;
            // 
            // sw分条开关
            // 
            sw分条开关.FlatAppearance.BorderColor = Color.FromArgb(67, 67, 67);
            sw分条开关.FlatAppearance.BorderSize = 0;
            sw分条开关.FlatAppearance.MouseDownBackColor = Color.FromArgb(67, 67, 67);
            sw分条开关.FlatAppearance.MouseOverBackColor = Color.FromArgb(67, 67, 67);
            sw分条开关.FlatStyle = FlatStyle.Flat;
            sw分条开关.Image = Properties.Resources.btm_分条开关0;
            sw分条开关.Location = new Point(526, 15);
            sw分条开关.Name = "sw分条开关";
            sw分条开关.Size = new Size(90, 66);
            sw分条开关.TabIndex = 40;
            sw分条开关.UseVisualStyleBackColor = true;
            sw分条开关.Click += sw分条开关_Click;
            // 
            // txbSpringBtm
            // 
            txbSpringBtm.Font = new Font("Calibri", 15F);
            txbSpringBtm.Location = new Point(719, 55);
            txbSpringBtm.Name = "txbSpringBtm";
            txbSpringBtm.Size = new Size(52, 32);
            txbSpringBtm.TabIndex = 48;
            txbSpringBtm.Text = "2.00";
            txbSpringBtm.Visible = false;
            txbSpringBtm.KeyDown += txbSpringTop_KeyDown;
            // 
            // txbSpringTop
            // 
            txbSpringTop.Font = new Font("Calibri", 15F);
            txbSpringTop.Location = new Point(719, 12);
            txbSpringTop.Name = "txbSpringTop";
            txbSpringTop.Size = new Size(52, 32);
            txbSpringTop.TabIndex = 48;
            txbSpringTop.Text = "3.00";
            txbSpringTop.Visible = false;
            txbSpringTop.KeyDown += txbSpringTop_KeyDown;
            // 
            // txb计算总宽
            // 
            txb计算总宽.BackColor = Color.FromArgb(104, 110, 114);
            txb计算总宽.BorderStyle = BorderStyle.FixedSingle;
            txb计算总宽.Font = new Font("Calibri", 14.25F);
            txb计算总宽.ForeColor = Color.White;
            txb计算总宽.Location = new Point(830, 41);
            txb计算总宽.Name = "txb计算总宽";
            txb计算总宽.Size = new Size(59, 31);
            txb计算总宽.TabIndex = 48;
            txb计算总宽.Text = "1";
            // 
            // lb分条关
            // 
            lb分条关.AutoSize = true;
            lb分条关.BackColor = Color.Transparent;
            lb分条关.Font = new Font("宋体", 11.25F);
            lb分条关.ForeColor = Color.FromArgb(208, 208, 208);
            lb分条关.Location = new Point(500, 70);
            lb分条关.Name = "lb分条关";
            lb分条关.Size = new Size(22, 15);
            lb分条关.TabIndex = 39;
            lb分条关.Text = "关";
            // 
            // lb分条开
            // 
            lb分条开.AutoSize = true;
            lb分条开.BackColor = Color.Transparent;
            lb分条开.Font = new Font("宋体", 11.25F);
            lb分条开.ForeColor = Color.FromArgb(208, 208, 208);
            lb分条开.Location = new Point(485, 40);
            lb分条开.Name = "lb分条开";
            lb分条开.Size = new Size(37, 15);
            lb分条开.TabIndex = 38;
            lb分条开.Text = "分条";
            // 
            // label8
            // 
            label8.AutoSize = true;
            label8.BackColor = Color.Transparent;
            label8.Font = new Font("宋体", 11.25F);
            label8.ForeColor = Color.FromArgb(208, 208, 208);
            label8.Location = new Point(895, 48);
            label8.Name = "label8";
            label8.Size = new Size(37, 15);
            label8.TabIndex = 27;
            label8.Text = "毫米";
            // 
            // label22
            // 
            label22.AutoSize = true;
            label22.BackColor = Color.Transparent;
            label22.Font = new Font("宋体", 11.25F);
            label22.ForeColor = Color.FromArgb(208, 208, 208);
            label22.Location = new Point(676, 55);
            label22.Name = "label22";
            label22.Size = new Size(37, 30);
            label22.TabIndex = 26;
            label22.Text = "底部\r\n回弹";
            label22.Visible = false;
            // 
            // label24
            // 
            label24.AutoSize = true;
            label24.BackColor = Color.Transparent;
            label24.Font = new Font("宋体", 15F);
            label24.ForeColor = Color.FromArgb(208, 208, 208);
            label24.Location = new Point(771, 58);
            label24.Name = "label24";
            label24.Size = new Size(29, 20);
            label24.TabIndex = 26;
            label24.Text = "°";
            label24.Visible = false;
            // 
            // label23
            // 
            label23.AutoSize = true;
            label23.BackColor = Color.Transparent;
            label23.Font = new Font("宋体", 15F);
            label23.ForeColor = Color.FromArgb(208, 208, 208);
            label23.Location = new Point(771, 10);
            label23.Name = "label23";
            label23.Size = new Size(29, 20);
            label23.TabIndex = 26;
            label23.Text = "°";
            label23.Visible = false;
            // 
            // label21
            // 
            label21.AutoSize = true;
            label21.BackColor = Color.Transparent;
            label21.Font = new Font("宋体", 11.25F);
            label21.ForeColor = Color.FromArgb(208, 208, 208);
            label21.Location = new Point(676, 13);
            label21.Name = "label21";
            label21.Size = new Size(37, 30);
            label21.TabIndex = 26;
            label21.Text = "顶部\r\n回弹";
            label21.Visible = false;
            // 
            // label7
            // 
            label7.AutoSize = true;
            label7.BackColor = Color.Transparent;
            label7.Font = new Font("宋体", 11.25F);
            label7.ForeColor = Color.FromArgb(208, 208, 208);
            label7.Location = new Point(827, 14);
            label7.Name = "label7";
            label7.Size = new Size(120, 15);
            label7.TabIndex = 26;
            label7.Text = "计算的板材宽度:";
            // 
            // pnlAuto
            // 
            pnlAuto.BackColor = Color.Transparent;
            pnlAuto.BackgroundImage = Properties.Resources.AutoOrig1_zh_CHS;
            pnlAuto.BackgroundImageLayout = ImageLayout.Zoom;
            pnlAuto.Location = new Point(22, 20);
            pnlAuto.Name = "pnlAuto";
            pnlAuto.Size = new Size(56, 56);
            pnlAuto.TabIndex = 4;
            pnlAuto.Click += pnlAuto_Click;
            pnlAuto.MouseDown += pnlAuto_MouseDown;
            pnlAuto.MouseUp += pnlAuto_MouseUp;
            // 
            // pictureBox1
            // 
            pictureBox1.BackColor = Color.Black;
            pictureBox1.Location = new Point(333, 102);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(1180, 805);
            pictureBox1.TabIndex = 50;
            pictureBox1.TabStop = false;
            // 
            // pnl左工具栏1
            // 
            pnl左工具栏1.BackgroundImage = Properties.Resources.Auto1_Left;
            pnl左工具栏1.Controls.Add(lblRuntimeMessagesTitle);
            pnl左工具栏1.Controls.Add(rtbRuntimeMessages);
            pnl左工具栏1.Controls.Add(lblPlanSummary);
            pnl左工具栏1.Controls.Add(lblPreviewDrawStep);
            pnl左工具栏1.Controls.Add(txtPreviewDrawStep);
            pnl左工具栏1.Controls.Add(txtPreviewStartStep);
            pnl左工具栏1.Controls.Add(btnNextPlan);
            pnl左工具栏1.Controls.Add(btnPreviewTextMode);
            pnl左工具栏1.Controls.Add(trackBar1);
            pnl左工具栏1.Controls.Add(rtbPreviewPlan);
            pnl左工具栏1.Controls.Add(lblFoldListTitle);
            pnl左工具栏1.Controls.Add(lblPreviewSpeed);
            pnl左工具栏1.Controls.Add(btnSetZero);
            pnl左工具栏1.Controls.Add(btn自动预览);
            pnl左工具栏1.Controls.Add(lb自动预览);
            pnl左工具栏1.Controls.Add(lblPreviewStartStep);
            pnl左工具栏1.Controls.Add(btnPreViewSt);
            pnl左工具栏1.Location = new Point(2, 101);
            pnl左工具栏1.Name = "pnl左工具栏1";
            pnl左工具栏1.Size = new Size(330, 809);
            pnl左工具栏1.TabIndex = 3;
            pnl左工具栏1.Visible = false;
            // 
            // lblRuntimeMessagesTitle
            // 
            lblRuntimeMessagesTitle.AutoSize = true;
            lblRuntimeMessagesTitle.BackColor = Color.Transparent;
            lblRuntimeMessagesTitle.Font = new Font("Microsoft YaHei UI", 15.75F);
            lblRuntimeMessagesTitle.ForeColor = Color.FromArgb(208, 208, 208);
            lblRuntimeMessagesTitle.Location = new Point(12, 621);
            lblRuntimeMessagesTitle.Name = "lblRuntimeMessagesTitle";
            lblRuntimeMessagesTitle.Size = new Size(59, 28);
            lblRuntimeMessagesTitle.TabIndex = 57;
            lblRuntimeMessagesTitle.Text = "错误:";
            lblRuntimeMessagesTitle.Visible = false;
            // 
            // rtbRuntimeMessages
            // 
            rtbRuntimeMessages.BackColor = Color.FromArgb(138, 138, 138);
            rtbRuntimeMessages.BorderStyle = BorderStyle.None;
            rtbRuntimeMessages.Font = new Font("新宋体", 12F);
            rtbRuntimeMessages.ForeColor = Color.LightYellow;
            rtbRuntimeMessages.Location = new Point(12, 652);
            rtbRuntimeMessages.Name = "rtbRuntimeMessages";
            rtbRuntimeMessages.ScrollBars = RichTextBoxScrollBars.None;
            rtbRuntimeMessages.Size = new Size(307, 143);
            rtbRuntimeMessages.TabIndex = 56;
            rtbRuntimeMessages.Text = "";
            rtbRuntimeMessages.Visible = false;
            // 
            // lblPlanSummary
            // 
            lblPlanSummary.AutoSize = true;
            lblPlanSummary.BackColor = Color.Transparent;
            lblPlanSummary.Font = new Font("Microsoft YaHei UI", 15.75F);
            lblPlanSummary.ForeColor = Color.FromArgb(208, 208, 208);
            lblPlanSummary.Location = new Point(120, 18);
            lblPlanSummary.Name = "lblPlanSummary";
            lblPlanSummary.Size = new Size(207, 28);
            lblPlanSummary.TabIndex = 53;
            lblPlanSummary.Text = "当前1/21  RP：1000";
            // 
            // lblPreviewDrawStep
            // 
            lblPreviewDrawStep.AutoSize = true;
            lblPreviewDrawStep.BackColor = Color.Transparent;
            lblPreviewDrawStep.Font = new Font("Microsoft YaHei UI", 12F);
            lblPreviewDrawStep.ForeColor = Color.FromArgb(208, 208, 208);
            lblPreviewDrawStep.Location = new Point(8, 474);
            lblPreviewDrawStep.Name = "lblPreviewDrawStep";
            lblPreviewDrawStep.Size = new Size(84, 21);
            lblPreviewDrawStep.TabIndex = 0;
            lblPreviewDrawStep.Text = "DrawStep";
            // 
            // txtPreviewDrawStep
            // 
            txtPreviewDrawStep.Font = new Font("Calibri", 13F);
            txtPreviewDrawStep.Location = new Point(92, 472);
            txtPreviewDrawStep.Name = "txtPreviewDrawStep";
            txtPreviewDrawStep.Size = new Size(48, 29);
            txtPreviewDrawStep.TabIndex = 48;
            txtPreviewDrawStep.Text = "1";
            // 
            // txtPreviewStartStep
            // 
            txtPreviewStartStep.Font = new Font("Calibri", 13F);
            txtPreviewStartStep.Location = new Point(92, 432);
            txtPreviewStartStep.Name = "txtPreviewStartStep";
            txtPreviewStartStep.Size = new Size(48, 29);
            txtPreviewStartStep.TabIndex = 48;
            txtPreviewStartStep.Text = "1";
            // 
            // btnNextPlan
            // 
            btnNextPlan.BackgroundImage = Properties.Resources.bg_中按钮;
            btnNextPlan.FlatAppearance.BorderSize = 0;
            btnNextPlan.FlatStyle = FlatStyle.Flat;
            btnNextPlan.Font = new Font("宋体", 11.25F);
            btnNextPlan.ForeColor = Color.FromArgb(208, 208, 208);
            btnNextPlan.Location = new Point(216, 449);
            btnNextPlan.Name = "btnNextPlan";
            btnNextPlan.Size = new Size(111, 57);
            btnNextPlan.TabIndex = 58;
            btnNextPlan.Text = "下一个方案";
            btnNextPlan.UseVisualStyleBackColor = true;
            btnNextPlan.Click += btnNextPlan_Click;
            // 
            // btnPreviewTextMode
            // 
            btnPreviewTextMode.BackgroundImage = Properties.Resources.bg_中按钮;
            btnPreviewTextMode.FlatAppearance.BorderSize = 0;
            btnPreviewTextMode.FlatStyle = FlatStyle.Flat;
            btnPreviewTextMode.Font = new Font("宋体", 9.5F);
            btnPreviewTextMode.ForeColor = Color.FromArgb(208, 208, 208);
            btnPreviewTextMode.Location = new Point(216, 398);
            btnPreviewTextMode.Name = "btnPreviewTextMode";
            btnPreviewTextMode.Size = new Size(109, 57);
            btnPreviewTextMode.TabIndex = 59;
            btnPreviewTextMode.Text = "结构说明";
            btnPreviewTextMode.UseVisualStyleBackColor = true;
            btnPreviewTextMode.Click += btnPreviewTextMode_Click;
            // 
            // trackBar1
            // 
            trackBar1.BackColor = Color.FromArgb(64, 64, 64);
            trackBar1.Location = new Point(71, 572);
            trackBar1.Maximum = 1200;
            trackBar1.Minimum = 200;
            trackBar1.Name = "trackBar1";
            trackBar1.Size = new Size(257, 45);
            trackBar1.SmallChange = 200;
            trackBar1.TabIndex = 51;
            trackBar1.TickStyle = TickStyle.TopLeft;
            trackBar1.Value = 800;
            trackBar1.Scroll += trackBar1_Scroll;
            // 
            // rtbPreviewPlan
            // 
            rtbPreviewPlan.BackColor = Color.FromArgb(136, 136, 136);
            rtbPreviewPlan.Font = new Font("Microsoft YaHei UI", 10F);
            rtbPreviewPlan.ForeColor = Color.Black;
            rtbPreviewPlan.Location = new Point(15, 56);
            rtbPreviewPlan.Name = "rtbPreviewPlan";
            rtbPreviewPlan.ScrollBars = RichTextBoxScrollBars.Vertical;
            rtbPreviewPlan.Size = new Size(304, 336);
            rtbPreviewPlan.TabIndex = 52;
            rtbPreviewPlan.Text = "";
            // 
            // lblFoldListTitle
            // 
            lblFoldListTitle.AutoSize = true;
            lblFoldListTitle.BackColor = Color.Transparent;
            lblFoldListTitle.Font = new Font("Microsoft YaHei UI", 15.75F);
            lblFoldListTitle.ForeColor = Color.FromArgb(208, 208, 208);
            lblFoldListTitle.Location = new Point(15, 18);
            lblFoldListTitle.Name = "lblFoldListTitle";
            lblFoldListTitle.Size = new Size(101, 28);
            lblFoldListTitle.TabIndex = 0;
            lblFoldListTitle.Text = "折弯列表:";
            // 
            // lblPreviewSpeed
            // 
            lblPreviewSpeed.AutoSize = true;
            lblPreviewSpeed.BackColor = Color.Transparent;
            lblPreviewSpeed.Font = new Font("Microsoft YaHei UI", 12F);
            lblPreviewSpeed.ForeColor = Color.FromArgb(208, 208, 208);
            lblPreviewSpeed.Location = new Point(15, 572);
            lblPreviewSpeed.Name = "lblPreviewSpeed";
            lblPreviewSpeed.Size = new Size(52, 42);
            lblPreviewSpeed.TabIndex = 0;
            lblPreviewSpeed.Text = "速 度 \r\n调 节";
            // 
            // btnSetZero
            // 
            btnSetZero.BackgroundImage = Properties.Resources.bg_中按钮1;
            btnSetZero.FlatAppearance.BorderSize = 0;
            btnSetZero.FlatStyle = FlatStyle.Flat;
            btnSetZero.Font = new Font("宋体", 11.25F);
            btnSetZero.ForeColor = Color.FromArgb(208, 208, 208);
            btnSetZero.Image = Properties.Resources.ResetCount;
            btnSetZero.Location = new Point(217, 512);
            btnSetZero.Name = "btnSetZero";
            btnSetZero.Size = new Size(111, 54);
            btnSetZero.TabIndex = 41;
            btnSetZero.Text = " 重置\r\n 步骤";
            btnSetZero.TextAlign = ContentAlignment.MiddleRight;
            btnSetZero.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnSetZero.UseVisualStyleBackColor = true;
            btnSetZero.Click += btnSetZero_Click;
            // 
            // btn自动预览
            // 
            btn自动预览.BackgroundImage = Properties.Resources.sw_左右小开关0;
            btn自动预览.FlatAppearance.BorderSize = 0;
            btn自动预览.FlatStyle = FlatStyle.Flat;
            btn自动预览.Font = new Font("宋体", 11.25F);
            btn自动预览.ForeColor = Color.White;
            btn自动预览.Location = new Point(15, 526);
            btn自动预览.Name = "btn自动预览";
            btn自动预览.Size = new Size(80, 40);
            btn自动预览.TabIndex = 50;
            btn自动预览.TextAlign = ContentAlignment.MiddleRight;
            btn自动预览.TextImageRelation = TextImageRelation.ImageBeforeText;
            btn自动预览.UseVisualStyleBackColor = true;
            btn自动预览.Click += btn自动预览_Click;
            // 
            // lb自动预览
            // 
            lb自动预览.AutoSize = true;
            lb自动预览.BackColor = Color.Transparent;
            lb自动预览.Font = new Font("Microsoft YaHei UI", 12F);
            lb自动预览.ForeColor = Color.FromArgb(208, 208, 208);
            lb自动预览.Location = new Point(18, 502);
            lb自动预览.Name = "lb自动预览";
            lb自动预览.Size = new Size(74, 21);
            lb自动预览.TabIndex = 0;
            lb自动预览.Text = "点动预览";
            // 
            // lblPreviewStartStep
            // 
            lblPreviewStartStep.AutoSize = true;
            lblPreviewStartStep.BackColor = Color.Transparent;
            lblPreviewStartStep.Font = new Font("Microsoft YaHei UI", 12F);
            lblPreviewStartStep.ForeColor = Color.FromArgb(208, 208, 208);
            lblPreviewStartStep.Location = new Point(25, 434);
            lblPreviewStartStep.Name = "lblPreviewStartStep";
            lblPreviewStartStep.Size = new Size(58, 21);
            lblPreviewStartStep.TabIndex = 0;
            lblPreviewStartStep.Text = "开始步";
            // 
            // btnPreViewSt
            // 
            btnPreViewSt.BackgroundImage = Properties.Resources.bg_中按钮1;
            btnPreViewSt.FlatAppearance.BorderSize = 0;
            btnPreViewSt.FlatStyle = FlatStyle.Flat;
            btnPreViewSt.Font = new Font("宋体", 11.25F);
            btnPreViewSt.ForeColor = Color.FromArgb(208, 208, 208);
            btnPreViewSt.Image = Properties.Resources.ResetCount;
            btnPreViewSt.Location = new Point(98, 512);
            btnPreViewSt.Name = "btnPreViewSt";
            btnPreViewSt.Size = new Size(115, 54);
            btnPreViewSt.TabIndex = 41;
            btnPreViewSt.Text = "运行";
            btnPreViewSt.TextAlign = ContentAlignment.MiddleRight;
            btnPreViewSt.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnPreViewSt.UseVisualStyleBackColor = true;
            btnPreViewSt.Click += btnPreViewSt_Click;
            // 
            // lb下一操作提示
            // 
            lb下一操作提示.AutoSize = true;
            lb下一操作提示.Font = new Font("Microsoft YaHei UI", 25F);
            lb下一操作提示.ForeColor = Color.White;
            lb下一操作提示.Location = new Point(122, 17);
            lb下一操作提示.Name = "lb下一操作提示";
            lb下一操作提示.Size = new Size(190, 45);
            lb下一操作提示.TabIndex = 50;
            lb下一操作提示.Text = "下一操作示";
            lb下一操作提示.Visible = false;
            // 
            // label26
            // 
            label26.AutoSize = true;
            label26.BackColor = Color.Transparent;
            label26.Font = new Font("Microsoft YaHei UI", 15.75F);
            label26.ForeColor = Color.FromArgb(208, 208, 208);
            label26.Location = new Point(15, 18);
            label26.Name = "label26";
            label26.Size = new Size(101, 28);
            label26.TabIndex = 0;
            label26.Text = "操作提示:";
            label26.Visible = false;
            // 
            // timer1
            // 
            timer1.Enabled = true;
            timer1.Interval = 500;
            timer1.Tick += timer1_Tick;
            // 
            // tmr预览
            // 
            tmr预览.Interval = 500;
            tmr预览.Tick += tmr预览_Tick;
            // 
            // SubOPAutoView
            // 
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.Black;
            Controls.Add(panel10);
            Controls.Add(pnl左工具栏1);
            Controls.Add(pictureBox1);
            Name = "SubOPAutoView";
            Size = new Size(1516, 909);
            Load += SubOPAutoView_Load;
            panel10.ResumeLayout(false);
            panel10.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            pnl左工具栏1.ResumeLayout(false);
            pnl左工具栏1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)trackBar1).EndInit();
            ResumeLayout(false);

        }

        #endregion
        private Panel panel10;
        private Panel pnl左工具栏1;
        private Panel pnlAuto;
        private Label lblPreviewStartStep;
        private Label lblPreviewSpeed;
        private Button sw分条开关;
        private Label lb分条关;
        private Label lb分条开;
        private TextBox txb计算总宽;
        private Label label8;
        private Label label7;
        private System.Windows.Forms.Timer timer1;
        private TextBox txbSpringBtm;
        private TextBox txbSpringTop;
        private Label label22;
        private Label label24;
        private Label label23;
        private Label label21;
        private Button btn装载材料;
        private TextBox txtPreviewDrawStep;
        private Label lblPreviewDrawStep;
        private Label lb自动预览;
        private Label label26;
        private Label lb下一操作提示;
        private System.Windows.Forms.Timer tmr预览;
        private Button btn自动预览;
        private TrackBar trackBar1;
        private Button btn重置计数1;
        private TextBox txb计数;
        private Label label14;
        private Label lb正逆序;
        private Button sw正逆序;
        private Label label20;
        private Label label27;
        private Button sw继续步骤;
        private Label lb步骤;
        private Label lb继续;
        private PictureBox pictureBox1;
        private Label lb颜色面;
        private Button sw颜色面;
        private RichTextBox rtbPreviewPlan;
        private TextBox txtPreviewStartStep;
        private Label lblFoldListTitle;
        private Label lblPlanSummary;
        private Button btnSetZero;
        private Button btnPreViewSt;
        private Label lblRuntimeMessagesTitle;
        private RichTextBox rtbRuntimeMessages;
        private Button btnNextPlan;
        private Button btnPreviewTextMode;
    }
}
