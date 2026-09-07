namespace JSZW1000A.SubWindows
{
    partial class OutFeedManualControl
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                components?.Dispose();
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            pnlHeader = new Panel();
            picTitleIcon = new PictureBox();
            lblOutFeedTitle = new Label();
            lblOutFeedSummary = new Label();
            btnOutFeedAck = new Button();
            btnOutFeedClose = new Button();
            gbxLift = new GroupBox();
            lblLiftActual = new Label();
            lblLiftStateCaption = new Label();
            lblLiftState = new Label();
            picLiftUpperLimit = new PictureBox();
            lblLiftUpperLimit = new Label();
            picLiftLowerLimit = new PictureBox();
            lblLiftLowerLimit = new Label();
            btnOutFeedLiftUp = new Button();
            btnOutFeedLiftDown = new Button();
            gbxRoller = new GroupBox();
            lblRollerActual = new Label();
            lblRollerStateCaption = new Label();
            lblRollerState = new Label();
            picRollerRunning = new PictureBox();
            lblRollerRunning = new Label();
            btnOutFeedRollerFwd = new Button();
            btnOutFeedRollerRev = new Button();
            gbxCylinder = new GroupBox();
            lblCylinderStateCaption = new Label();
            lblCylinderState = new Label();
            picPushWorkLimit = new PictureBox();
            lblPushWorkLimit = new Label();
            picPushBaseLimit = new PictureBox();
            lblPushBaseLimit = new Label();
            picSlopeCommand = new PictureBox();
            lblSlopeCommand = new Label();
            btnOutFeedExtend = new Button();
            btnOutFeedRetract = new Button();
            btnOutFeedSlopeUp = new Button();
            pnlFooter = new Panel();
            lblOutFeedInterlock = new Label();
            btnOutFeedClearConfirm = new Button();
            refreshTimer = new System.Windows.Forms.Timer(components);
            pnlHeader.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)picTitleIcon).BeginInit();
            gbxLift.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)picLiftUpperLimit).BeginInit();
            ((System.ComponentModel.ISupportInitialize)picLiftLowerLimit).BeginInit();
            gbxRoller.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)picRollerRunning).BeginInit();
            gbxCylinder.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)picPushWorkLimit).BeginInit();
            ((System.ComponentModel.ISupportInitialize)picPushBaseLimit).BeginInit();
            ((System.ComponentModel.ISupportInitialize)picSlopeCommand).BeginInit();
            pnlFooter.SuspendLayout();
            SuspendLayout();
            // 
            // pnlHeader
            // 
            pnlHeader.BackColor = Color.FromArgb(67, 67, 67);
            pnlHeader.BorderStyle = BorderStyle.FixedSingle;
            pnlHeader.Controls.Add(picTitleIcon);
            pnlHeader.Controls.Add(lblOutFeedTitle);
            pnlHeader.Controls.Add(lblOutFeedSummary);
            pnlHeader.Controls.Add(btnOutFeedAck);
            pnlHeader.Controls.Add(btnOutFeedClose);
            pnlHeader.Location = new Point(12, 8);
            pnlHeader.Name = "pnlHeader";
            pnlHeader.Size = new Size(912, 66);
            pnlHeader.TabIndex = 0;
            // 
            // picTitleIcon
            // 
            picTitleIcon.Image = Properties.Resources.Tables;
            picTitleIcon.Location = new Point(12, 12);
            picTitleIcon.Name = "picTitleIcon";
            picTitleIcon.Size = new Size(40, 40);
            picTitleIcon.SizeMode = PictureBoxSizeMode.Zoom;
            picTitleIcon.TabIndex = 0;
            picTitleIcon.TabStop = false;
            // 
            // lblOutFeedTitle
            // 
            lblOutFeedTitle.Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold);
            lblOutFeedTitle.ForeColor = Color.White;
            lblOutFeedTitle.Location = new Point(62, 10);
            lblOutFeedTitle.Name = "lblOutFeedTitle";
            lblOutFeedTitle.Size = new Size(190, 43);
            lblOutFeedTitle.TabIndex = 1;
            lblOutFeedTitle.Text = "出料平台";
            lblOutFeedTitle.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // lblOutFeedSummary
            // 
            lblOutFeedSummary.BackColor = Color.FromArgb(70, 76, 81);
            lblOutFeedSummary.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
            lblOutFeedSummary.ForeColor = Color.White;
            lblOutFeedSummary.Location = new Point(265, 11);
            lblOutFeedSummary.Name = "lblOutFeedSummary";
            lblOutFeedSummary.Size = new Size(360, 42);
            lblOutFeedSummary.TabIndex = 2;
            lblOutFeedSummary.Text = "PLC 通信断开";
            lblOutFeedSummary.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // btnOutFeedAck
            // 
            btnOutFeedAck.BackgroundImage = Properties.Resources.bg_中按钮;
            btnOutFeedAck.FlatAppearance.BorderSize = 0;
            btnOutFeedAck.FlatStyle = FlatStyle.Flat;
            btnOutFeedAck.ForeColor = Color.White;
            btnOutFeedAck.Location = new Point(659, 5);
            btnOutFeedAck.Name = "btnOutFeedAck";
            btnOutFeedAck.Size = new Size(113, 54);
            btnOutFeedAck.TabIndex = 3;
            btnOutFeedAck.Text = "确认报警";
            btnOutFeedAck.TextAlign = ContentAlignment.MiddleCenter;
            btnOutFeedAck.UseVisualStyleBackColor = true;
            btnOutFeedAck.Click += btnOutFeedAck_Click;
            // 
            // btnOutFeedClose
            // 
            btnOutFeedClose.BackgroundImage = Properties.Resources.bg_中按钮;
            btnOutFeedClose.FlatAppearance.BorderSize = 0;
            btnOutFeedClose.FlatStyle = FlatStyle.Flat;
            btnOutFeedClose.ForeColor = Color.White;
            btnOutFeedClose.Image = Properties.Resources.cancel40;
            btnOutFeedClose.ImageAlign = ContentAlignment.MiddleLeft;
            btnOutFeedClose.Location = new Point(785, 5);
            btnOutFeedClose.Name = "btnOutFeedClose";
            btnOutFeedClose.Size = new Size(113, 54);
            btnOutFeedClose.TabIndex = 4;
            btnOutFeedClose.Text = "关闭";
            btnOutFeedClose.TextAlign = ContentAlignment.MiddleRight;
            btnOutFeedClose.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnOutFeedClose.UseVisualStyleBackColor = true;
            btnOutFeedClose.Click += btnOutFeedClose_Click;
            // 
            // gbxLift
            // 
            gbxLift.Controls.Add(lblLiftActual);
            gbxLift.Controls.Add(lblLiftStateCaption);
            gbxLift.Controls.Add(lblLiftState);
            gbxLift.Controls.Add(picLiftUpperLimit);
            gbxLift.Controls.Add(lblLiftUpperLimit);
            gbxLift.Controls.Add(picLiftLowerLimit);
            gbxLift.Controls.Add(lblLiftLowerLimit);
            gbxLift.Controls.Add(btnOutFeedLiftUp);
            gbxLift.Controls.Add(btnOutFeedLiftDown);
            gbxLift.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
            gbxLift.ForeColor = Color.FromArgb(208, 208, 208);
            gbxLift.Location = new Point(12, 82);
            gbxLift.Name = "gbxLift";
            gbxLift.Size = new Size(292, 390);
            gbxLift.TabIndex = 1;
            gbxLift.TabStop = false;
            gbxLift.Text = "升降伺服";
            // 
            // lblLiftActual
            // 
            lblLiftActual.BackColor = Color.FromArgb(55, 55, 55);
            lblLiftActual.Font = new Font("Calibri", 15F, FontStyle.Bold);
            lblLiftActual.ForeColor = Color.FromArgb(160, 204, 238);
            lblLiftActual.Location = new Point(18, 43);
            lblLiftActual.Name = "lblLiftActual";
            lblLiftActual.Size = new Size(254, 45);
            lblLiftActual.TabIndex = 0;
            lblLiftActual.Text = "升降实际：0 mm";
            lblLiftActual.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lblLiftStateCaption
            // 
            lblLiftStateCaption.Font = new Font("Microsoft YaHei UI", 10F);
            lblLiftStateCaption.ForeColor = Color.FromArgb(208, 208, 208);
            lblLiftStateCaption.Location = new Point(18, 105);
            lblLiftStateCaption.Name = "lblLiftStateCaption";
            lblLiftStateCaption.Size = new Size(90, 25);
            lblLiftStateCaption.TabIndex = 1;
            lblLiftStateCaption.Text = "当前状态";
            // 
            // lblLiftState
            // 
            lblLiftState.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            lblLiftState.ForeColor = Color.White;
            lblLiftState.Location = new Point(112, 104);
            lblLiftState.Name = "lblLiftState";
            lblLiftState.Size = new Size(160, 26);
            lblLiftState.TabIndex = 2;
            lblLiftState.Text = "中间位";
            lblLiftState.TextAlign = ContentAlignment.MiddleRight;
            // 
            // picLiftUpperLimit
            // 
            picLiftUpperLimit.Image = Properties.Resources.LED_whiteS;
            picLiftUpperLimit.Location = new Point(24, 151);
            picLiftUpperLimit.Name = "picLiftUpperLimit";
            picLiftUpperLimit.Size = new Size(18, 18);
            picLiftUpperLimit.SizeMode = PictureBoxSizeMode.Zoom;
            picLiftUpperLimit.TabIndex = 3;
            picLiftUpperLimit.TabStop = false;
            // 
            // lblLiftUpperLimit
            // 
            lblLiftUpperLimit.Font = new Font("Microsoft YaHei UI", 10F);
            lblLiftUpperLimit.ForeColor = Color.FromArgb(208, 208, 208);
            lblLiftUpperLimit.Location = new Point(50, 147);
            lblLiftUpperLimit.Name = "lblLiftUpperLimit";
            lblLiftUpperLimit.Size = new Size(200, 26);
            lblLiftUpperLimit.TabIndex = 4;
            lblLiftUpperLimit.Text = "上限位 E5.0";
            // 
            // picLiftLowerLimit
            // 
            picLiftLowerLimit.Image = Properties.Resources.LED_whiteS;
            picLiftLowerLimit.Location = new Point(24, 187);
            picLiftLowerLimit.Name = "picLiftLowerLimit";
            picLiftLowerLimit.Size = new Size(18, 18);
            picLiftLowerLimit.SizeMode = PictureBoxSizeMode.Zoom;
            picLiftLowerLimit.TabIndex = 5;
            picLiftLowerLimit.TabStop = false;
            // 
            // lblLiftLowerLimit
            // 
            lblLiftLowerLimit.Font = new Font("Microsoft YaHei UI", 10F);
            lblLiftLowerLimit.ForeColor = Color.FromArgb(208, 208, 208);
            lblLiftLowerLimit.Location = new Point(50, 183);
            lblLiftLowerLimit.Name = "lblLiftLowerLimit";
            lblLiftLowerLimit.Size = new Size(200, 26);
            lblLiftLowerLimit.TabIndex = 6;
            lblLiftLowerLimit.Text = "下限位 E5.1";
            // 
            // btnOutFeedLiftUp
            // 
            btnOutFeedLiftUp.BackgroundImage = Properties.Resources.bg_中按钮;
            btnOutFeedLiftUp.FlatAppearance.BorderSize = 0;
            btnOutFeedLiftUp.FlatStyle = FlatStyle.Flat;
            btnOutFeedLiftUp.ForeColor = Color.White;
            btnOutFeedLiftUp.Image = Properties.Resources.MoveUp1;
            btnOutFeedLiftUp.ImageAlign = ContentAlignment.MiddleLeft;
            btnOutFeedLiftUp.Location = new Point(18, 284);
            btnOutFeedLiftUp.Name = "btnOutFeedLiftUp";
            btnOutFeedLiftUp.Size = new Size(113, 54);
            btnOutFeedLiftUp.TabIndex = 7;
            btnOutFeedLiftUp.Tag = 233;
            btnOutFeedLiftUp.Text = "伺服上升";
            btnOutFeedLiftUp.TextAlign = ContentAlignment.MiddleRight;
            btnOutFeedLiftUp.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnOutFeedLiftUp.UseVisualStyleBackColor = true;
            btnOutFeedLiftUp.MouseDown += OutFeedMomentary_MouseDown;
            btnOutFeedLiftUp.MouseLeave += OutFeedMomentary_MouseLeave;
            btnOutFeedLiftUp.MouseUp += OutFeedMomentary_MouseUp;
            // 
            // btnOutFeedLiftDown
            // 
            btnOutFeedLiftDown.BackgroundImage = Properties.Resources.bg_中按钮;
            btnOutFeedLiftDown.FlatAppearance.BorderSize = 0;
            btnOutFeedLiftDown.FlatStyle = FlatStyle.Flat;
            btnOutFeedLiftDown.ForeColor = Color.White;
            btnOutFeedLiftDown.Image = Properties.Resources.MoveDown1;
            btnOutFeedLiftDown.ImageAlign = ContentAlignment.MiddleLeft;
            btnOutFeedLiftDown.Location = new Point(159, 284);
            btnOutFeedLiftDown.Name = "btnOutFeedLiftDown";
            btnOutFeedLiftDown.Size = new Size(113, 54);
            btnOutFeedLiftDown.TabIndex = 8;
            btnOutFeedLiftDown.Tag = 234;
            btnOutFeedLiftDown.Text = "伺服下降";
            btnOutFeedLiftDown.TextAlign = ContentAlignment.MiddleRight;
            btnOutFeedLiftDown.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnOutFeedLiftDown.UseVisualStyleBackColor = true;
            btnOutFeedLiftDown.MouseDown += OutFeedMomentary_MouseDown;
            btnOutFeedLiftDown.MouseLeave += OutFeedMomentary_MouseLeave;
            btnOutFeedLiftDown.MouseUp += OutFeedMomentary_MouseUp;
            // 
            // gbxRoller
            // 
            gbxRoller.Controls.Add(lblRollerActual);
            gbxRoller.Controls.Add(lblRollerStateCaption);
            gbxRoller.Controls.Add(lblRollerState);
            gbxRoller.Controls.Add(picRollerRunning);
            gbxRoller.Controls.Add(lblRollerRunning);
            gbxRoller.Controls.Add(btnOutFeedRollerFwd);
            gbxRoller.Controls.Add(btnOutFeedRollerRev);
            gbxRoller.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
            gbxRoller.ForeColor = Color.FromArgb(208, 208, 208);
            gbxRoller.Location = new Point(322, 82);
            gbxRoller.Name = "gbxRoller";
            gbxRoller.Size = new Size(292, 390);
            gbxRoller.TabIndex = 2;
            gbxRoller.TabStop = false;
            gbxRoller.Text = "出料滚道";
            // 
            // lblRollerActual
            // 
            lblRollerActual.BackColor = Color.FromArgb(55, 55, 55);
            lblRollerActual.Font = new Font("Calibri", 13F, FontStyle.Bold);
            lblRollerActual.ForeColor = Color.FromArgb(160, 204, 238);
            lblRollerActual.Location = new Point(18, 43);
            lblRollerActual.Name = "lblRollerActual";
            lblRollerActual.Size = new Size(254, 56);
            lblRollerActual.TabIndex = 0;
            lblRollerActual.Text = "滚道：0 mm / 0 mm/s";
            lblRollerActual.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lblRollerStateCaption
            // 
            lblRollerStateCaption.Font = new Font("Microsoft YaHei UI", 10F);
            lblRollerStateCaption.ForeColor = Color.FromArgb(208, 208, 208);
            lblRollerStateCaption.Location = new Point(18, 116);
            lblRollerStateCaption.Name = "lblRollerStateCaption";
            lblRollerStateCaption.Size = new Size(90, 25);
            lblRollerStateCaption.TabIndex = 1;
            lblRollerStateCaption.Text = "当前状态";
            // 
            // lblRollerState
            // 
            lblRollerState.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            lblRollerState.ForeColor = Color.White;
            lblRollerState.Location = new Point(112, 115);
            lblRollerState.Name = "lblRollerState";
            lblRollerState.Size = new Size(160, 26);
            lblRollerState.TabIndex = 2;
            lblRollerState.Text = "停止";
            lblRollerState.TextAlign = ContentAlignment.MiddleRight;
            // 
            // picRollerRunning
            // 
            picRollerRunning.Image = Properties.Resources.LED_whiteS;
            picRollerRunning.Location = new Point(24, 164);
            picRollerRunning.Name = "picRollerRunning";
            picRollerRunning.Size = new Size(18, 18);
            picRollerRunning.SizeMode = PictureBoxSizeMode.Zoom;
            picRollerRunning.TabIndex = 3;
            picRollerRunning.TabStop = false;
            // 
            // lblRollerRunning
            // 
            lblRollerRunning.Font = new Font("Microsoft YaHei UI", 10F);
            lblRollerRunning.ForeColor = Color.FromArgb(208, 208, 208);
            lblRollerRunning.Location = new Point(50, 160);
            lblRollerRunning.Name = "lblRollerRunning";
            lblRollerRunning.Size = new Size(200, 26);
            lblRollerRunning.TabIndex = 4;
            lblRollerRunning.Text = "滚道运行反馈";
            // 
            // btnOutFeedRollerFwd
            // 
            btnOutFeedRollerFwd.BackgroundImage = Properties.Resources.bg_中按钮;
            btnOutFeedRollerFwd.FlatAppearance.BorderSize = 0;
            btnOutFeedRollerFwd.FlatStyle = FlatStyle.Flat;
            btnOutFeedRollerFwd.ForeColor = Color.White;
            btnOutFeedRollerFwd.Image = Properties.Resources.SendToSemi;
            btnOutFeedRollerFwd.ImageAlign = ContentAlignment.MiddleLeft;
            btnOutFeedRollerFwd.Location = new Point(18, 284);
            btnOutFeedRollerFwd.Name = "btnOutFeedRollerFwd";
            btnOutFeedRollerFwd.Size = new Size(113, 54);
            btnOutFeedRollerFwd.TabIndex = 5;
            btnOutFeedRollerFwd.Tag = 236;
            btnOutFeedRollerFwd.Text = "滚道正转";
            btnOutFeedRollerFwd.TextAlign = ContentAlignment.MiddleRight;
            btnOutFeedRollerFwd.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnOutFeedRollerFwd.UseVisualStyleBackColor = true;
            btnOutFeedRollerFwd.MouseDown += OutFeedMomentary_MouseDown;
            btnOutFeedRollerFwd.MouseLeave += OutFeedMomentary_MouseLeave;
            btnOutFeedRollerFwd.MouseUp += OutFeedMomentary_MouseUp;
            // 
            // btnOutFeedRollerRev
            // 
            btnOutFeedRollerRev.BackgroundImage = Properties.Resources.bg_中按钮;
            btnOutFeedRollerRev.FlatAppearance.BorderSize = 0;
            btnOutFeedRollerRev.FlatStyle = FlatStyle.Flat;
            btnOutFeedRollerRev.ForeColor = Color.White;
            btnOutFeedRollerRev.Image = Properties.Resources.ReverseColours1;
            btnOutFeedRollerRev.ImageAlign = ContentAlignment.MiddleLeft;
            btnOutFeedRollerRev.Location = new Point(159, 284);
            btnOutFeedRollerRev.Name = "btnOutFeedRollerRev";
            btnOutFeedRollerRev.Size = new Size(113, 54);
            btnOutFeedRollerRev.TabIndex = 6;
            btnOutFeedRollerRev.Tag = 237;
            btnOutFeedRollerRev.Text = "滚道反转";
            btnOutFeedRollerRev.TextAlign = ContentAlignment.MiddleRight;
            btnOutFeedRollerRev.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnOutFeedRollerRev.UseVisualStyleBackColor = true;
            btnOutFeedRollerRev.MouseDown += OutFeedMomentary_MouseDown;
            btnOutFeedRollerRev.MouseLeave += OutFeedMomentary_MouseLeave;
            btnOutFeedRollerRev.MouseUp += OutFeedMomentary_MouseUp;
            // 
            // gbxCylinder
            // 
            gbxCylinder.Controls.Add(lblCylinderStateCaption);
            gbxCylinder.Controls.Add(lblCylinderState);
            gbxCylinder.Controls.Add(picPushWorkLimit);
            gbxCylinder.Controls.Add(lblPushWorkLimit);
            gbxCylinder.Controls.Add(picPushBaseLimit);
            gbxCylinder.Controls.Add(lblPushBaseLimit);
            gbxCylinder.Controls.Add(picSlopeCommand);
            gbxCylinder.Controls.Add(lblSlopeCommand);
            gbxCylinder.Controls.Add(btnOutFeedExtend);
            gbxCylinder.Controls.Add(btnOutFeedRetract);
            gbxCylinder.Controls.Add(btnOutFeedSlopeUp);
            gbxCylinder.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold);
            gbxCylinder.ForeColor = Color.FromArgb(208, 208, 208);
            gbxCylinder.Location = new Point(632, 82);
            gbxCylinder.Name = "gbxCylinder";
            gbxCylinder.Size = new Size(292, 390);
            gbxCylinder.TabIndex = 3;
            gbxCylinder.TabStop = false;
            gbxCylinder.Text = "气缸动作";
            // 
            // lblCylinderStateCaption
            // 
            lblCylinderStateCaption.Font = new Font("Microsoft YaHei UI", 10F);
            lblCylinderStateCaption.ForeColor = Color.FromArgb(208, 208, 208);
            lblCylinderStateCaption.Location = new Point(18, 47);
            lblCylinderStateCaption.Name = "lblCylinderStateCaption";
            lblCylinderStateCaption.Size = new Size(90, 25);
            lblCylinderStateCaption.TabIndex = 0;
            lblCylinderStateCaption.Text = "当前状态";
            // 
            // lblCylinderState
            // 
            lblCylinderState.BackColor = Color.FromArgb(55, 55, 55);
            lblCylinderState.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            lblCylinderState.ForeColor = Color.FromArgb(160, 204, 238);
            lblCylinderState.Location = new Point(18, 76);
            lblCylinderState.Name = "lblCylinderState";
            lblCylinderState.Size = new Size(254, 42);
            lblCylinderState.TabIndex = 1;
            lblCylinderState.Text = "伸缩：中间位｜坡面：回平";
            lblCylinderState.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // picPushWorkLimit
            // 
            picPushWorkLimit.Image = Properties.Resources.LED_whiteS;
            picPushWorkLimit.Location = new Point(24, 137);
            picPushWorkLimit.Name = "picPushWorkLimit";
            picPushWorkLimit.Size = new Size(18, 18);
            picPushWorkLimit.SizeMode = PictureBoxSizeMode.Zoom;
            picPushWorkLimit.TabIndex = 2;
            picPushWorkLimit.TabStop = false;
            // 
            // lblPushWorkLimit
            // 
            lblPushWorkLimit.Font = new Font("Microsoft YaHei UI", 10F);
            lblPushWorkLimit.ForeColor = Color.FromArgb(208, 208, 208);
            lblPushWorkLimit.Location = new Point(50, 133);
            lblPushWorkLimit.Name = "lblPushWorkLimit";
            lblPushWorkLimit.Size = new Size(210, 26);
            lblPushWorkLimit.TabIndex = 3;
            lblPushWorkLimit.Text = "伸出限位 E5.2";
            // 
            // picPushBaseLimit
            // 
            picPushBaseLimit.Image = Properties.Resources.LED_whiteS;
            picPushBaseLimit.Location = new Point(24, 171);
            picPushBaseLimit.Name = "picPushBaseLimit";
            picPushBaseLimit.Size = new Size(18, 18);
            picPushBaseLimit.SizeMode = PictureBoxSizeMode.Zoom;
            picPushBaseLimit.TabIndex = 4;
            picPushBaseLimit.TabStop = false;
            // 
            // lblPushBaseLimit
            // 
            lblPushBaseLimit.Font = new Font("Microsoft YaHei UI", 10F);
            lblPushBaseLimit.ForeColor = Color.FromArgb(208, 208, 208);
            lblPushBaseLimit.Location = new Point(50, 167);
            lblPushBaseLimit.Name = "lblPushBaseLimit";
            lblPushBaseLimit.Size = new Size(210, 26);
            lblPushBaseLimit.TabIndex = 5;
            lblPushBaseLimit.Text = "缩回限位 E5.3";
            // 
            // picSlopeCommand
            // 
            picSlopeCommand.Image = Properties.Resources.LED_whiteS;
            picSlopeCommand.Location = new Point(24, 205);
            picSlopeCommand.Name = "picSlopeCommand";
            picSlopeCommand.Size = new Size(18, 18);
            picSlopeCommand.SizeMode = PictureBoxSizeMode.Zoom;
            picSlopeCommand.TabIndex = 6;
            picSlopeCommand.TabStop = false;
            // 
            // lblSlopeCommand
            // 
            lblSlopeCommand.Font = new Font("Microsoft YaHei UI", 10F);
            lblSlopeCommand.ForeColor = Color.FromArgb(208, 208, 208);
            lblSlopeCommand.Location = new Point(50, 201);
            lblSlopeCommand.Name = "lblSlopeCommand";
            lblSlopeCommand.Size = new Size(210, 26);
            lblSlopeCommand.TabIndex = 7;
            lblSlopeCommand.Text = "坡面顶升命令 Q3.4";
            // 
            // btnOutFeedExtend
            // 
            btnOutFeedExtend.BackgroundImage = Properties.Resources.bg_中按钮;
            btnOutFeedExtend.FlatAppearance.BorderSize = 0;
            btnOutFeedExtend.FlatStyle = FlatStyle.Flat;
            btnOutFeedExtend.ForeColor = Color.White;
            btnOutFeedExtend.Image = Properties.Resources.TopApronSlide2;
            btnOutFeedExtend.ImageAlign = ContentAlignment.MiddleLeft;
            btnOutFeedExtend.Location = new Point(18, 244);
            btnOutFeedExtend.Name = "btnOutFeedExtend";
            btnOutFeedExtend.Size = new Size(113, 54);
            btnOutFeedExtend.TabIndex = 8;
            btnOutFeedExtend.Tag = 231;
            btnOutFeedExtend.Text = "平台伸出";
            btnOutFeedExtend.TextAlign = ContentAlignment.MiddleRight;
            btnOutFeedExtend.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnOutFeedExtend.UseVisualStyleBackColor = true;
            btnOutFeedExtend.MouseDown += OutFeedMomentary_MouseDown;
            btnOutFeedExtend.MouseLeave += OutFeedMomentary_MouseLeave;
            btnOutFeedExtend.MouseUp += OutFeedMomentary_MouseUp;
            // 
            // btnOutFeedRetract
            // 
            btnOutFeedRetract.BackgroundImage = Properties.Resources.bg_中按钮;
            btnOutFeedRetract.FlatAppearance.BorderSize = 0;
            btnOutFeedRetract.FlatStyle = FlatStyle.Flat;
            btnOutFeedRetract.ForeColor = Color.White;
            btnOutFeedRetract.Image = Properties.Resources.BotApronSlide2;
            btnOutFeedRetract.ImageAlign = ContentAlignment.MiddleLeft;
            btnOutFeedRetract.Location = new Point(159, 244);
            btnOutFeedRetract.Name = "btnOutFeedRetract";
            btnOutFeedRetract.Size = new Size(113, 54);
            btnOutFeedRetract.TabIndex = 9;
            btnOutFeedRetract.Tag = 232;
            btnOutFeedRetract.Text = "平台缩回";
            btnOutFeedRetract.TextAlign = ContentAlignment.MiddleRight;
            btnOutFeedRetract.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnOutFeedRetract.UseVisualStyleBackColor = true;
            btnOutFeedRetract.MouseDown += OutFeedMomentary_MouseDown;
            btnOutFeedRetract.MouseLeave += OutFeedMomentary_MouseLeave;
            btnOutFeedRetract.MouseUp += OutFeedMomentary_MouseUp;
            // 
            // btnOutFeedSlopeUp
            // 
            btnOutFeedSlopeUp.BackgroundImage = Properties.Resources.bg_大按钮;
            btnOutFeedSlopeUp.FlatAppearance.BorderSize = 0;
            btnOutFeedSlopeUp.FlatStyle = FlatStyle.Flat;
            btnOutFeedSlopeUp.ForeColor = Color.White;
            btnOutFeedSlopeUp.Location = new Point(65, 313);
            btnOutFeedSlopeUp.Name = "btnOutFeedSlopeUp";
            btnOutFeedSlopeUp.Size = new Size(161, 55);
            btnOutFeedSlopeUp.TabIndex = 10;
            btnOutFeedSlopeUp.Tag = 235;
            btnOutFeedSlopeUp.Text = "坡面顶升";
            btnOutFeedSlopeUp.UseVisualStyleBackColor = true;
            btnOutFeedSlopeUp.MouseDown += OutFeedMomentary_MouseDown;
            btnOutFeedSlopeUp.MouseLeave += OutFeedMomentary_MouseLeave;
            btnOutFeedSlopeUp.MouseUp += OutFeedMomentary_MouseUp;
            // 
            // pnlFooter
            // 
            pnlFooter.BackColor = Color.FromArgb(60, 60, 60);
            pnlFooter.BorderStyle = BorderStyle.FixedSingle;
            pnlFooter.Controls.Add(lblOutFeedInterlock);
            pnlFooter.Controls.Add(btnOutFeedClearConfirm);
            pnlFooter.Location = new Point(12, 482);
            pnlFooter.Name = "pnlFooter";
            pnlFooter.Size = new Size(912, 58);
            pnlFooter.TabIndex = 4;
            // 
            // lblOutFeedInterlock
            // 
            lblOutFeedInterlock.Font = new Font("Microsoft YaHei UI", 10F);
            lblOutFeedInterlock.ForeColor = Color.FromArgb(208, 208, 208);
            lblOutFeedInterlock.Location = new Point(18, 8);
            lblOutFeedInterlock.Name = "lblOutFeedInterlock";
            lblOutFeedInterlock.Size = new Size(690, 40);
            lblOutFeedInterlock.TabIndex = 0;
            lblOutFeedInterlock.Text = "动作受限，请检查手动模式与机构位置。";
            lblOutFeedInterlock.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // btnOutFeedClearConfirm
            // 
            btnOutFeedClearConfirm.BackgroundImage = Properties.Resources.bg_大按钮;
            btnOutFeedClearConfirm.FlatAppearance.BorderSize = 0;
            btnOutFeedClearConfirm.FlatStyle = FlatStyle.Flat;
            btnOutFeedClearConfirm.ForeColor = Color.White;
            btnOutFeedClearConfirm.Image = Properties.Resources.tick1;
            btnOutFeedClearConfirm.ImageAlign = ContentAlignment.MiddleLeft;
            btnOutFeedClearConfirm.Location = new Point(735, 1);
            btnOutFeedClearConfirm.Name = "btnOutFeedClearConfirm";
            btnOutFeedClearConfirm.Size = new Size(161, 55);
            btnOutFeedClearConfirm.TabIndex = 1;
            btnOutFeedClearConfirm.Text = "确认已清板";
            btnOutFeedClearConfirm.TextAlign = ContentAlignment.MiddleRight;
            btnOutFeedClearConfirm.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnOutFeedClearConfirm.UseVisualStyleBackColor = true;
            btnOutFeedClearConfirm.Click += btnOutFeedClearConfirm_Click;
            // 
            // refreshTimer
            // 
            refreshTimer.Interval = 500;
            refreshTimer.Tick += refreshTimer_Tick;
            // 
            // OutFeedManualControl
            // 
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(67, 67, 67);
            Controls.Add(pnlFooter);
            Controls.Add(gbxCylinder);
            Controls.Add(gbxRoller);
            Controls.Add(gbxLift);
            Controls.Add(pnlHeader);
            Name = "OutFeedManualControl";
            Size = new Size(936, 552);
            pnlHeader.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)picTitleIcon).EndInit();
            gbxLift.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)picLiftUpperLimit).EndInit();
            ((System.ComponentModel.ISupportInitialize)picLiftLowerLimit).EndInit();
            gbxRoller.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)picRollerRunning).EndInit();
            gbxCylinder.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)picPushWorkLimit).EndInit();
            ((System.ComponentModel.ISupportInitialize)picPushBaseLimit).EndInit();
            ((System.ComponentModel.ISupportInitialize)picSlopeCommand).EndInit();
            pnlFooter.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private Panel pnlHeader;
        private PictureBox picTitleIcon;
        private Label lblOutFeedTitle;
        private Label lblOutFeedSummary;
        private Button btnOutFeedAck;
        private Button btnOutFeedClose;
        private GroupBox gbxLift;
        private Label lblLiftActual;
        private Label lblLiftStateCaption;
        private Label lblLiftState;
        private PictureBox picLiftUpperLimit;
        private Label lblLiftUpperLimit;
        private PictureBox picLiftLowerLimit;
        private Label lblLiftLowerLimit;
        private Button btnOutFeedLiftUp;
        private Button btnOutFeedLiftDown;
        private GroupBox gbxRoller;
        private Label lblRollerActual;
        private Label lblRollerStateCaption;
        private Label lblRollerState;
        private PictureBox picRollerRunning;
        private Label lblRollerRunning;
        private Button btnOutFeedRollerFwd;
        private Button btnOutFeedRollerRev;
        private GroupBox gbxCylinder;
        private Label lblCylinderStateCaption;
        private Label lblCylinderState;
        private PictureBox picPushWorkLimit;
        private Label lblPushWorkLimit;
        private PictureBox picPushBaseLimit;
        private Label lblPushBaseLimit;
        private PictureBox picSlopeCommand;
        private Label lblSlopeCommand;
        private Button btnOutFeedExtend;
        private Button btnOutFeedRetract;
        private Button btnOutFeedSlopeUp;
        private Panel pnlFooter;
        private Label lblOutFeedInterlock;
        private Button btnOutFeedClearConfirm;
        private System.Windows.Forms.Timer refreshTimer;
    }
}
