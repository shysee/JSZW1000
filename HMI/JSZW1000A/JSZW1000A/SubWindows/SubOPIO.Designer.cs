namespace JSZW1000A.SubWindows
{
    partial class SubOPIO
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            lblTitle = new Label();
            lblConnection = new Label();
            btnDigital = new Button();
            btnAnalog = new Button();
            btnProcessSteps = new Button();
            btnPrevious = new Button();
            btnNext = new Button();
            lblPage = new Label();
            lblInputTitle = new Label();
            lblOutputTitle = new Label();
            lblInputModule = new Label();
            lblOutputModule = new Label();
            dgvInputs = new DataGridView();
            colInputChannel = new DataGridViewTextBoxColumn();
            colInputSymbol = new DataGridViewTextBoxColumn();
            colInputDescription = new DataGridViewTextBoxColumn();
            colInputState = new DataGridViewTextBoxColumn();
            dgvOutputs = new DataGridView();
            colOutputChannel = new DataGridViewTextBoxColumn();
            colOutputSymbol = new DataGridViewTextBoxColumn();
            colOutputDescription = new DataGridViewTextBoxColumn();
            colOutputState = new DataGridViewTextBoxColumn();
            dgvProcessSteps = new DataGridView();
            colProcessUnit = new DataGridViewTextBoxColumn();
            colProcessIndex = new DataGridViewTextBoxColumn();
            colProcessPath = new DataGridViewTextBoxColumn();
            colProcessStep = new DataGridViewTextBoxColumn();
            refreshTimer = new System.Windows.Forms.Timer(components);
            ((System.ComponentModel.ISupportInitialize)dgvInputs).BeginInit();
            ((System.ComponentModel.ISupportInitialize)dgvOutputs).BeginInit();
            ((System.ComponentModel.ISupportInitialize)dgvProcessSteps).BeginInit();
            SuspendLayout();
            // 
            // lblTitle
            // 
            lblTitle.BackColor = Color.Transparent;
            lblTitle.Font = new Font("Microsoft YaHei UI", 22F, FontStyle.Bold);
            lblTitle.ForeColor = Color.FromArgb(96, 176, 255);
            lblTitle.Location = new Point(36, 24);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(420, 48);
            lblTitle.TabIndex = 0;
            lblTitle.Text = "IO 信号检测";
            // 
            // lblConnection
            // 
            lblConnection.BackColor = Color.Transparent;
            lblConnection.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            lblConnection.ForeColor = Color.FromArgb(255, 96, 96);
            lblConnection.Location = new Point(1050, 30);
            lblConnection.Name = "lblConnection";
            lblConnection.Size = new Size(420, 36);
            lblConnection.TabIndex = 1;
            lblConnection.Text = "PLC 通信断开";
            lblConnection.TextAlign = ContentAlignment.MiddleRight;
            // 
            // btnDigital
            // 
            btnDigital.BackgroundImage = Properties.Resources.bg_中按钮;
            btnDigital.BackgroundImageLayout = ImageLayout.Stretch;
            btnDigital.FlatAppearance.BorderSize = 0;
            btnDigital.FlatStyle = FlatStyle.Flat;
            btnDigital.Font = new Font("Microsoft YaHei UI", 12F);
            btnDigital.ForeColor = Color.FromArgb(96, 176, 255);
            btnDigital.Location = new Point(36, 82);
            btnDigital.Name = "btnDigital";
            btnDigital.Size = new Size(132, 46);
            btnDigital.TabIndex = 2;
            btnDigital.Text = "数字量";
            btnDigital.UseVisualStyleBackColor = true;
            btnDigital.Click += btnDigital_Click;
            // 
            // btnAnalog
            // 
            btnAnalog.BackgroundImage = Properties.Resources.bg_中按钮;
            btnAnalog.BackgroundImageLayout = ImageLayout.Stretch;
            btnAnalog.FlatAppearance.BorderSize = 0;
            btnAnalog.FlatStyle = FlatStyle.Flat;
            btnAnalog.Font = new Font("Microsoft YaHei UI", 12F);
            btnAnalog.ForeColor = Color.White;
            btnAnalog.Location = new Point(178, 82);
            btnAnalog.Name = "btnAnalog";
            btnAnalog.Size = new Size(132, 46);
            btnAnalog.TabIndex = 3;
            btnAnalog.Text = "模拟量";
            btnAnalog.UseVisualStyleBackColor = true;
            btnAnalog.Click += btnAnalog_Click;
            // 
            // btnProcessSteps
            // 
            btnProcessSteps.BackgroundImage = Properties.Resources.bg_中按钮;
            btnProcessSteps.BackgroundImageLayout = ImageLayout.Stretch;
            btnProcessSteps.FlatAppearance.BorderSize = 0;
            btnProcessSteps.FlatStyle = FlatStyle.Flat;
            btnProcessSteps.Font = new Font("Microsoft YaHei UI", 12F);
            btnProcessSteps.ForeColor = Color.White;
            btnProcessSteps.Location = new Point(320, 82);
            btnProcessSteps.Name = "btnProcessSteps";
            btnProcessSteps.Size = new Size(160, 46);
            btnProcessSteps.TabIndex = 4;
            btnProcessSteps.Text = "流程步数";
            btnProcessSteps.UseVisualStyleBackColor = true;
            btnProcessSteps.Click += btnProcessSteps_Click;
            // 
            // btnPrevious
            // 
            btnPrevious.BackgroundImage = Properties.Resources.bg_中按钮;
            btnPrevious.BackgroundImageLayout = ImageLayout.Stretch;
            btnPrevious.FlatAppearance.BorderSize = 0;
            btnPrevious.FlatStyle = FlatStyle.Flat;
            btnPrevious.Font = new Font("Microsoft YaHei UI", 11F);
            btnPrevious.ForeColor = Color.White;
            btnPrevious.Location = new Point(1042, 82);
            btnPrevious.Name = "btnPrevious";
            btnPrevious.Size = new Size(150, 46);
            btnPrevious.TabIndex = 4;
            btnPrevious.Text = "上一模块";
            btnPrevious.UseVisualStyleBackColor = true;
            btnPrevious.Click += btnPrevious_Click;
            // 
            // btnNext
            // 
            btnNext.BackgroundImage = Properties.Resources.bg_中按钮;
            btnNext.BackgroundImageLayout = ImageLayout.Stretch;
            btnNext.FlatAppearance.BorderSize = 0;
            btnNext.FlatStyle = FlatStyle.Flat;
            btnNext.Font = new Font("Microsoft YaHei UI", 11F);
            btnNext.ForeColor = Color.White;
            btnNext.Location = new Point(1320, 82);
            btnNext.Name = "btnNext";
            btnNext.Size = new Size(150, 46);
            btnNext.TabIndex = 5;
            btnNext.Text = "下一模块";
            btnNext.UseVisualStyleBackColor = true;
            btnNext.Click += btnNext_Click;
            // 
            // lblPage
            // 
            lblPage.BackColor = Color.Transparent;
            lblPage.Font = new Font("Calibri", 13F, FontStyle.Bold);
            lblPage.ForeColor = Color.White;
            lblPage.Location = new Point(1198, 82);
            lblPage.Name = "lblPage";
            lblPage.Size = new Size(116, 46);
            lblPage.TabIndex = 6;
            lblPage.Text = "1/6";
            lblPage.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lblInputTitle
            // 
            lblInputTitle.BackColor = Color.Transparent;
            lblInputTitle.Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold);
            lblInputTitle.ForeColor = Color.White;
            lblInputTitle.Location = new Point(36, 146);
            lblInputTitle.Name = "lblInputTitle";
            lblInputTitle.Size = new Size(250, 40);
            lblInputTitle.TabIndex = 7;
            lblInputTitle.Text = "输入信号";
            // 
            // lblOutputTitle
            // 
            lblOutputTitle.BackColor = Color.Transparent;
            lblOutputTitle.Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold);
            lblOutputTitle.ForeColor = Color.White;
            lblOutputTitle.Location = new Point(766, 146);
            lblOutputTitle.Name = "lblOutputTitle";
            lblOutputTitle.Size = new Size(320, 40);
            lblOutputTitle.TabIndex = 8;
            lblOutputTitle.Text = "输出信号（只读）";
            // 
            // lblInputModule
            // 
            lblInputModule.BackColor = Color.Transparent;
            lblInputModule.Font = new Font("Calibri", 13F, FontStyle.Bold);
            lblInputModule.ForeColor = Color.FromArgb(96, 176, 255);
            lblInputModule.Location = new Point(428, 150);
            lblInputModule.Name = "lblInputModule";
            lblInputModule.Size = new Size(304, 32);
            lblInputModule.TabIndex = 9;
            lblInputModule.Text = "Term 2  EL1008";
            lblInputModule.TextAlign = ContentAlignment.MiddleRight;
            // 
            // lblOutputModule
            // 
            lblOutputModule.BackColor = Color.Transparent;
            lblOutputModule.Font = new Font("Calibri", 13F, FontStyle.Bold);
            lblOutputModule.ForeColor = Color.FromArgb(96, 176, 255);
            lblOutputModule.Location = new Point(1160, 150);
            lblOutputModule.Name = "lblOutputModule";
            lblOutputModule.Size = new Size(310, 32);
            lblOutputModule.TabIndex = 10;
            lblOutputModule.Text = "Term 8  EL2008";
            lblOutputModule.TextAlign = ContentAlignment.MiddleRight;
            // 
            // dgvInputs
            // 
            dgvInputs.AllowUserToAddRows = false;
            dgvInputs.AllowUserToDeleteRows = false;
            dgvInputs.AllowUserToResizeColumns = false;
            dgvInputs.AllowUserToResizeRows = false;
            dgvInputs.BackgroundColor = Color.FromArgb(33, 40, 48);
            dgvInputs.BorderStyle = BorderStyle.FixedSingle;
            dgvInputs.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgvInputs.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgvInputs.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                Alignment = DataGridViewContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(52, 63, 73),
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                SelectionBackColor = Color.FromArgb(52, 63, 73),
                SelectionForeColor = Color.White
            };
            dgvInputs.ColumnHeadersHeight = 44;
            dgvInputs.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvInputs.Columns.AddRange(new DataGridViewColumn[] { colInputChannel, colInputSymbol, colInputDescription, colInputState });
            dgvInputs.DefaultCellStyle = new DataGridViewCellStyle
            {
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                BackColor = Color.FromArgb(33, 40, 48),
                Font = new Font("Microsoft YaHei UI", 11F),
                ForeColor = Color.White,
                SelectionBackColor = Color.FromArgb(43, 58, 70),
                SelectionForeColor = Color.White
            };
            dgvInputs.EnableHeadersVisualStyles = false;
            dgvInputs.GridColor = Color.FromArgb(74, 86, 98);
            dgvInputs.Location = new Point(36, 194);
            dgvInputs.MultiSelect = false;
            dgvInputs.Name = "dgvInputs";
            dgvInputs.ReadOnly = true;
            dgvInputs.RowHeadersVisible = false;
            dgvInputs.RowTemplate.Height = 68;
            dgvInputs.ScrollBars = ScrollBars.None;
            dgvInputs.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvInputs.Size = new Size(696, 592);
            dgvInputs.TabIndex = 11;
            // 
            // input columns
            // 
            colInputChannel.HeaderText = "通道";
            colInputChannel.Name = "colInputChannel";
            colInputChannel.ReadOnly = true;
            colInputChannel.Width = 72;
            colInputSymbol.HeaderText = "PLC 变量";
            colInputSymbol.Name = "colInputSymbol";
            colInputSymbol.ReadOnly = true;
            colInputSymbol.Width = 238;
            colInputDescription.HeaderText = "信号说明";
            colInputDescription.Name = "colInputDescription";
            colInputDescription.ReadOnly = true;
            colInputDescription.Width = 278;
            colInputState.HeaderText = "状态";
            colInputState.Name = "colInputState";
            colInputState.ReadOnly = true;
            colInputState.Width = 105;
            // 
            // dgvOutputs
            // 
            dgvOutputs.AllowUserToAddRows = false;
            dgvOutputs.AllowUserToDeleteRows = false;
            dgvOutputs.AllowUserToResizeColumns = false;
            dgvOutputs.AllowUserToResizeRows = false;
            dgvOutputs.BackgroundColor = Color.FromArgb(33, 40, 48);
            dgvOutputs.BorderStyle = BorderStyle.FixedSingle;
            dgvOutputs.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgvOutputs.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgvOutputs.ColumnHeadersDefaultCellStyle = dgvInputs.ColumnHeadersDefaultCellStyle;
            dgvOutputs.ColumnHeadersHeight = 44;
            dgvOutputs.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvOutputs.Columns.AddRange(new DataGridViewColumn[] { colOutputChannel, colOutputSymbol, colOutputDescription, colOutputState });
            dgvOutputs.DefaultCellStyle = dgvInputs.DefaultCellStyle;
            dgvOutputs.EnableHeadersVisualStyles = false;
            dgvOutputs.GridColor = Color.FromArgb(74, 86, 98);
            dgvOutputs.Location = new Point(766, 194);
            dgvOutputs.MultiSelect = false;
            dgvOutputs.Name = "dgvOutputs";
            dgvOutputs.ReadOnly = true;
            dgvOutputs.RowHeadersVisible = false;
            dgvOutputs.RowTemplate.Height = 68;
            dgvOutputs.ScrollBars = ScrollBars.None;
            dgvOutputs.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvOutputs.Size = new Size(704, 592);
            dgvOutputs.TabIndex = 12;
            // 
            // output columns
            // 
            colOutputChannel.HeaderText = "通道";
            colOutputChannel.Name = "colOutputChannel";
            colOutputChannel.ReadOnly = true;
            colOutputChannel.Width = 72;
            colOutputSymbol.HeaderText = "PLC 变量";
            colOutputSymbol.Name = "colOutputSymbol";
            colOutputSymbol.ReadOnly = true;
            colOutputSymbol.Width = 238;
            colOutputDescription.HeaderText = "信号说明";
            colOutputDescription.Name = "colOutputDescription";
            colOutputDescription.ReadOnly = true;
            colOutputDescription.Width = 286;
            colOutputState.HeaderText = "状态";
            colOutputState.Name = "colOutputState";
            colOutputState.ReadOnly = true;
            colOutputState.Width = 105;
            // 
            // dgvProcessSteps
            // 
            dgvProcessSteps.AllowUserToAddRows = false;
            dgvProcessSteps.AllowUserToDeleteRows = false;
            dgvProcessSteps.AllowUserToResizeColumns = false;
            dgvProcessSteps.AllowUserToResizeRows = false;
            dgvProcessSteps.BackgroundColor = Color.FromArgb(33, 40, 48);
            dgvProcessSteps.BorderStyle = BorderStyle.FixedSingle;
            dgvProcessSteps.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgvProcessSteps.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgvProcessSteps.ColumnHeadersDefaultCellStyle = dgvInputs.ColumnHeadersDefaultCellStyle;
            dgvProcessSteps.ColumnHeadersHeight = 44;
            dgvProcessSteps.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvProcessSteps.Columns.AddRange(new DataGridViewColumn[] { colProcessUnit, colProcessIndex, colProcessPath, colProcessStep });
            dgvProcessSteps.DefaultCellStyle = dgvInputs.DefaultCellStyle;
            dgvProcessSteps.EnableHeadersVisualStyles = false;
            dgvProcessSteps.GridColor = Color.FromArgb(74, 86, 98);
            dgvProcessSteps.Location = new Point(36, 146);
            dgvProcessSteps.MultiSelect = false;
            dgvProcessSteps.Name = "dgvProcessSteps";
            dgvProcessSteps.ReadOnly = true;
            dgvProcessSteps.RowHeadersVisible = false;
            dgvProcessSteps.RowTemplate.Height = 37;
            dgvProcessSteps.ScrollBars = ScrollBars.Vertical;
            dgvProcessSteps.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvProcessSteps.Size = new Size(1434, 640);
            dgvProcessSteps.TabIndex = 13;
            dgvProcessSteps.Visible = false;
            // 
            // process columns
            // 
            colProcessUnit.HeaderText = "功能单元";
            colProcessUnit.Name = "colProcessUnit";
            colProcessUnit.ReadOnly = true;
            colProcessUnit.Width = 300;
            colProcessIndex.HeaderText = "数组索引";
            colProcessIndex.Name = "colProcessIndex";
            colProcessIndex.ReadOnly = true;
            colProcessIndex.Width = 140;
            colProcessPath.HeaderText = "PLC 路径";
            colProcessPath.Name = "colProcessPath";
            colProcessPath.ReadOnly = true;
            colProcessPath.Width = 820;
            colProcessStep.HeaderText = "当前 Step";
            colProcessStep.Name = "colProcessStep";
            colProcessStep.ReadOnly = true;
            colProcessStep.Width = 170;
            // 
            // refreshTimer
            // 
            refreshTimer.Interval = 500;
            refreshTimer.Tick += refreshTimer_Tick;
            // 
            // SubOPIO
            // 
            AutoScaleMode = AutoScaleMode.None;
            BackgroundImage = Properties.Resources.bg_main_big;
            Controls.Add(dgvProcessSteps);
            Controls.Add(dgvOutputs);
            Controls.Add(dgvInputs);
            Controls.Add(lblOutputModule);
            Controls.Add(lblInputModule);
            Controls.Add(lblOutputTitle);
            Controls.Add(lblInputTitle);
            Controls.Add(lblPage);
            Controls.Add(btnNext);
            Controls.Add(btnPrevious);
            Controls.Add(btnProcessSteps);
            Controls.Add(btnAnalog);
            Controls.Add(btnDigital);
            Controls.Add(lblConnection);
            Controls.Add(lblTitle);
            Name = "SubOPIO";
            Size = new Size(1516, 909);
            Load += SubOPIO_Load;
            ((System.ComponentModel.ISupportInitialize)dgvInputs).EndInit();
            ((System.ComponentModel.ISupportInitialize)dgvOutputs).EndInit();
            ((System.ComponentModel.ISupportInitialize)dgvProcessSteps).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private Label lblTitle;
        private Label lblConnection;
        private Button btnDigital;
        private Button btnAnalog;
        private Button btnProcessSteps;
        private Button btnPrevious;
        private Button btnNext;
        private Label lblPage;
        private Label lblInputTitle;
        private Label lblOutputTitle;
        private Label lblInputModule;
        private Label lblOutputModule;
        private DataGridView dgvInputs;
        private DataGridViewTextBoxColumn colInputChannel;
        private DataGridViewTextBoxColumn colInputSymbol;
        private DataGridViewTextBoxColumn colInputDescription;
        private DataGridViewTextBoxColumn colInputState;
        private DataGridView dgvOutputs;
        private DataGridViewTextBoxColumn colOutputChannel;
        private DataGridViewTextBoxColumn colOutputSymbol;
        private DataGridViewTextBoxColumn colOutputDescription;
        private DataGridViewTextBoxColumn colOutputState;
        private DataGridView dgvProcessSteps;
        private DataGridViewTextBoxColumn colProcessUnit;
        private DataGridViewTextBoxColumn colProcessIndex;
        private DataGridViewTextBoxColumn colProcessPath;
        private DataGridViewTextBoxColumn colProcessStep;
        private System.Windows.Forms.Timer refreshTimer;
    }
}
