namespace JSZW1000A.SubWindows
{
    partial class OutFeedSettingControl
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
            lblTitle = new Label();
            lblHint = new Label();
            lblEnable = new Label();
            lblValveValidated = new Label();
            lblEnableReadback = new Label();
            lblValveReadback = new Label();
            btnEnableSwitch = new Button();
            btnValveSwitch = new Button();
            dgvParameters = new DataGridView();
            colParameter = new DataGridViewTextBoxColumn();
            colValue = new DataGridViewTextBoxColumn();
            colUnit = new DataGridViewTextBoxColumn();
            colReadback = new DataGridViewTextBoxColumn();
            colState = new DataGridViewTextBoxColumn();
            lblStatus = new Label();
            btnReload = new Button();
            btnApply = new Button();
            btnClose = new Button();
            refreshTimer = new System.Windows.Forms.Timer(components);
            ((System.ComponentModel.ISupportInitialize)dgvParameters).BeginInit();
            SuspendLayout();
            // 
            // lblTitle
            // 
            lblTitle.Font = new Font("Microsoft YaHei UI", 20F, FontStyle.Bold);
            lblTitle.ForeColor = Color.White;
            lblTitle.Location = new Point(24, 20);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(720, 42);
            lblTitle.TabIndex = 0;
            lblTitle.Text = "出料平台参数";
            // 
            // lblHint
            // 
            lblHint.Font = new Font("Microsoft YaHei UI", 10.5F);
            lblHint.ForeColor = Color.FromArgb(174, 184, 192);
            lblHint.Location = new Point(24, 66);
            lblHint.Name = "lblHint";
            lblHint.Size = new Size(720, 44);
            lblHint.TabIndex = 1;
            lblHint.Text = "参数先暂存，点击应用后由 PLC 整组校验；无效值不会覆盖当前持久参数。";
            // 
            // enable controls
            // 
            lblEnable.Font = lblValveValidated.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            lblEnable.ForeColor = lblValveValidated.ForeColor = Color.White;
            lblEnable.Location = new Point(760, 22);
            lblValveValidated.Location = new Point(1030, 22);
            lblEnable.Name = "lblEnable";
            lblValveValidated.Name = "lblValveValidated";
            lblEnable.Size = new Size(175, 25);
            lblValveValidated.Size = new Size(215, 25);
            lblEnable.Text = "功能启用";
            lblValveValidated.Text = "坡度阀已验证";
            btnEnableSwitch.BackgroundImage = Properties.Resources.sw_左右小开关0;
            btnValveSwitch.BackgroundImage = Properties.Resources.sw_左右小开关0;
            btnEnableSwitch.BackgroundImageLayout = btnValveSwitch.BackgroundImageLayout = ImageLayout.Zoom;
            btnEnableSwitch.FlatAppearance.BorderSize = btnValveSwitch.FlatAppearance.BorderSize = 0;
            btnEnableSwitch.FlatStyle = btnValveSwitch.FlatStyle = FlatStyle.Flat;
            btnEnableSwitch.Location = new Point(940, 15);
            btnValveSwitch.Location = new Point(1250, 15);
            btnEnableSwitch.Name = "btnEnableSwitch";
            btnValveSwitch.Name = "btnValveSwitch";
            btnEnableSwitch.Size = btnValveSwitch.Size = new Size(80, 40);
            btnEnableSwitch.TabIndex = 2;
            btnValveSwitch.TabIndex = 3;
            btnEnableSwitch.UseVisualStyleBackColor = btnValveSwitch.UseVisualStyleBackColor = true;
            btnEnableSwitch.Click += btnEnableSwitch_Click;
            btnValveSwitch.Click += btnValveSwitch_Click;
            lblEnableReadback.Font = lblValveReadback.Font = new Font("Microsoft YaHei UI", 9F);
            lblEnableReadback.ForeColor = lblValveReadback.ForeColor = Color.FromArgb(160, 204, 238);
            lblEnableReadback.Location = new Point(790, 58);
            lblValveReadback.Location = new Point(1100, 58);
            lblEnableReadback.Name = "lblEnableReadback";
            lblValveReadback.Name = "lblValveReadback";
            lblEnableReadback.Size = lblValveReadback.Size = new Size(230, 22);
            lblEnableReadback.Text = lblValveReadback.Text = "实际：关";
            // 
            // dgvParameters
            // 
            dgvParameters.AllowUserToAddRows = false;
            dgvParameters.AllowUserToDeleteRows = false;
            dgvParameters.AllowUserToResizeRows = false;
            dgvParameters.BackgroundColor = Color.FromArgb(43, 48, 52);
            dgvParameters.BorderStyle = BorderStyle.FixedSingle;
            dgvParameters.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(62, 68, 73);
            dgvParameters.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvParameters.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            dgvParameters.ColumnHeadersHeight = 38;
            dgvParameters.Columns.AddRange(new DataGridViewColumn[] { colParameter, colValue, colUnit, colReadback, colState });
            dgvParameters.DefaultCellStyle.BackColor = Color.FromArgb(52, 57, 61);
            dgvParameters.DefaultCellStyle.ForeColor = Color.White;
            dgvParameters.DefaultCellStyle.SelectionBackColor = Color.FromArgb(38, 91, 145);
            dgvParameters.DefaultCellStyle.SelectionForeColor = Color.White;
            dgvParameters.EnableHeadersVisualStyles = false;
            dgvParameters.GridColor = Color.FromArgb(79, 86, 91);
            dgvParameters.Location = new Point(24, 120);
            dgvParameters.MultiSelect = false;
            dgvParameters.Name = "dgvParameters";
            dgvParameters.RowHeadersVisible = false;
            dgvParameters.RowTemplate.Height = 30;
            dgvParameters.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgvParameters.Size = new Size(1400, 570);
            dgvParameters.TabIndex = 4;
            dgvParameters.CellValueChanged += dgvParameters_CellValueChanged;
            dgvParameters.CurrentCellDirtyStateChanged += dgvParameters_CurrentCellDirtyStateChanged;
            // 
            // columns
            // 
            colParameter.HeaderText = "参数";
            colParameter.Name = "colParameter";
            colParameter.ReadOnly = true;
            colParameter.Width = 430;
            colValue.HeaderText = "编辑值";
            colValue.Name = "colValue";
            colValue.Width = 210;
            colUnit.HeaderText = "单位";
            colUnit.Name = "colUnit";
            colUnit.ReadOnly = true;
            colUnit.Width = 120;
            colReadback.HeaderText = "PLC 回读";
            colReadback.Name = "colReadback";
            colReadback.ReadOnly = true;
            colReadback.Width = 210;
            colState.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colState.HeaderText = "状态";
            colState.Name = "colState";
            colState.ReadOnly = true;
            // 
            // status and buttons
            // 
            lblStatus.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            lblStatus.ForeColor = Color.FromArgb(208, 208, 208);
            lblStatus.Location = new Point(24, 710);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(820, 46);
            lblStatus.TabIndex = 5;
            lblStatus.Text = "等待 PLC 参数回读";
            btnReload.BackgroundImage = Properties.Resources.bg_大按钮;
            btnApply.BackgroundImage = Properties.Resources.bg_大按钮;
            btnClose.BackgroundImage = Properties.Resources.bg_大按钮;
            btnReload.FlatAppearance.BorderSize = btnApply.FlatAppearance.BorderSize = btnClose.FlatAppearance.BorderSize = 0;
            btnReload.FlatStyle = btnApply.FlatStyle = btnClose.FlatStyle = FlatStyle.Flat;
            btnReload.Font = btnApply.Font = btnClose.Font = new Font("Microsoft YaHei UI", 10.5F);
            btnReload.ForeColor = btnApply.ForeColor = btnClose.ForeColor = Color.White;
            btnReload.Location = new Point(900, 705);
            btnApply.Location = new Point(1080, 705);
            btnClose.Location = new Point(1260, 705);
            btnReload.Name = "btnReload";
            btnApply.Name = "btnApply";
            btnClose.Name = "btnClose";
            btnReload.Size = btnApply.Size = btnClose.Size = new Size(161, 55);
            btnReload.TabIndex = 6;
            btnApply.TabIndex = 7;
            btnClose.TabIndex = 8;
            btnReload.Text = "重新读取";
            btnApply.Text = "应用参数";
            btnClose.Text = "关闭";
            btnReload.UseVisualStyleBackColor = btnApply.UseVisualStyleBackColor = btnClose.UseVisualStyleBackColor = true;
            btnReload.Click += btnReload_Click;
            btnApply.Click += btnApply_Click;
            btnClose.Click += btnClose_Click;
            // 
            // refreshTimer
            // 
            refreshTimer.Interval = 500;
            refreshTimer.Tick += refreshTimer_Tick;
            // 
            // OutFeedSettingControl
            // 
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(36, 41, 45);
            BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(lblTitle);
            Controls.Add(lblHint);
            Controls.Add(lblEnable);
            Controls.Add(lblValveValidated);
            Controls.Add(lblEnableReadback);
            Controls.Add(lblValveReadback);
            Controls.Add(btnEnableSwitch);
            Controls.Add(btnValveSwitch);
            Controls.Add(dgvParameters);
            Controls.Add(lblStatus);
            Controls.Add(btnReload);
            Controls.Add(btnApply);
            Controls.Add(btnClose);
            Name = "OutFeedSettingControl";
            Size = new Size(1450, 780);
            Visible = false;
            ((System.ComponentModel.ISupportInitialize)dgvParameters).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private Label lblTitle;
        private Label lblHint;
        private Label lblEnable;
        private Label lblValveValidated;
        private Label lblEnableReadback;
        private Label lblValveReadback;
        private Button btnEnableSwitch;
        private Button btnValveSwitch;
        private DataGridView dgvParameters;
        private DataGridViewTextBoxColumn colParameter;
        private DataGridViewTextBoxColumn colValue;
        private DataGridViewTextBoxColumn colUnit;
        private DataGridViewTextBoxColumn colReadback;
        private DataGridViewTextBoxColumn colState;
        private Label lblStatus;
        private Button btnReload;
        private Button btnApply;
        private Button btnClose;
        private System.Windows.Forms.Timer refreshTimer;
    }
}
