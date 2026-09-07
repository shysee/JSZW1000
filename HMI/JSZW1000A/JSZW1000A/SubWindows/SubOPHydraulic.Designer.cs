namespace JSZW1000A.SubWindows
{
    partial class SubOPHydraulic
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
            lblTitle = new Label();
            dgvParameters = new DataGridView();
            btnReadPlc = new Button();
            btnDownloadPlc = new Button();
            btnSaveExcel = new Button();
            btnLoadExcel = new Button();
            btnRestoreDefault = new Button();
            btnBack = new Button();
            lblHint = new Label();
            ((System.ComponentModel.ISupportInitialize)dgvParameters).BeginInit();
            SuspendLayout();
            // 
            // lblTitle
            // 
            lblTitle.BackColor = Color.Transparent;
            lblTitle.Font = new Font("Microsoft YaHei UI", 22F, FontStyle.Bold);
            lblTitle.ForeColor = Color.FromArgb(96, 176, 255);
            lblTitle.Location = new Point(40, 28);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(540, 48);
            lblTitle.TabIndex = 0;
            lblTitle.Text = "液压动作调试";
            // 
            // dgvParameters
            // 
            dgvParameters.AllowUserToAddRows = false;
            dgvParameters.AllowUserToDeleteRows = false;
            dgvParameters.AllowUserToResizeRows = false;
            dgvParameters.BackgroundColor = Color.FromArgb(33, 40, 48);
            dgvParameters.BorderStyle = BorderStyle.None;
            dgvParameters.ColumnHeadersHeight = 42;
            dgvParameters.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvParameters.EnableHeadersVisualStyles = false;
            dgvParameters.GridColor = Color.FromArgb(74, 86, 98);
            dgvParameters.Location = new Point(40, 98);
            dgvParameters.MultiSelect = false;
            dgvParameters.Name = "dgvParameters";
            dgvParameters.RowHeadersVisible = false;
            dgvParameters.RowTemplate.Height = 34;
            dgvParameters.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgvParameters.Size = new Size(1200, 728);
            dgvParameters.TabIndex = 1;
            dgvParameters.CellEndEdit += dgvParameters_CellEndEdit;
            dgvParameters.CellValidating += dgvParameters_CellValidating;
            dgvParameters.DataError += dgvParameters_DataError;
            // 
            // btnReadPlc
            // 
            btnReadPlc.BackgroundImage = Properties.Resources.bg_大按钮;
            btnReadPlc.BackgroundImageLayout = ImageLayout.Stretch;
            btnReadPlc.FlatAppearance.BorderSize = 0;
            btnReadPlc.FlatStyle = FlatStyle.Flat;
            btnReadPlc.Font = new Font("宋体", 11F);
            btnReadPlc.ForeColor = Color.White;
            btnReadPlc.Location = new Point(1272, 122);
            btnReadPlc.Name = "btnReadPlc";
            btnReadPlc.Size = new Size(170, 58);
            btnReadPlc.TabIndex = 2;
            btnReadPlc.Text = "从PLC读取";
            btnReadPlc.UseVisualStyleBackColor = true;
            btnReadPlc.Click += btnReadPlc_Click;
            // 
            // btnDownloadPlc
            // 
            btnDownloadPlc.BackgroundImage = Properties.Resources.bg_大按钮;
            btnDownloadPlc.BackgroundImageLayout = ImageLayout.Stretch;
            btnDownloadPlc.FlatAppearance.BorderSize = 0;
            btnDownloadPlc.FlatStyle = FlatStyle.Flat;
            btnDownloadPlc.Font = new Font("宋体", 11F);
            btnDownloadPlc.ForeColor = Color.White;
            btnDownloadPlc.Location = new Point(1272, 198);
            btnDownloadPlc.Name = "btnDownloadPlc";
            btnDownloadPlc.Size = new Size(170, 58);
            btnDownloadPlc.TabIndex = 3;
            btnDownloadPlc.Text = "下载到PLC";
            btnDownloadPlc.UseVisualStyleBackColor = true;
            btnDownloadPlc.Click += btnDownloadPlc_Click;
            // 
            // btnSaveExcel
            // 
            btnSaveExcel.BackgroundImage = Properties.Resources.bg_大按钮;
            btnSaveExcel.BackgroundImageLayout = ImageLayout.Stretch;
            btnSaveExcel.FlatAppearance.BorderSize = 0;
            btnSaveExcel.FlatStyle = FlatStyle.Flat;
            btnSaveExcel.Font = new Font("宋体", 11F);
            btnSaveExcel.ForeColor = Color.White;
            btnSaveExcel.Location = new Point(1272, 294);
            btnSaveExcel.Name = "btnSaveExcel";
            btnSaveExcel.Size = new Size(170, 58);
            btnSaveExcel.TabIndex = 4;
            btnSaveExcel.Text = "保存Excel";
            btnSaveExcel.UseVisualStyleBackColor = true;
            btnSaveExcel.Click += btnSaveExcel_Click;
            // 
            // btnLoadExcel
            // 
            btnLoadExcel.BackgroundImage = Properties.Resources.bg_大按钮;
            btnLoadExcel.BackgroundImageLayout = ImageLayout.Stretch;
            btnLoadExcel.FlatAppearance.BorderSize = 0;
            btnLoadExcel.FlatStyle = FlatStyle.Flat;
            btnLoadExcel.Font = new Font("宋体", 11F);
            btnLoadExcel.ForeColor = Color.White;
            btnLoadExcel.Location = new Point(1272, 370);
            btnLoadExcel.Name = "btnLoadExcel";
            btnLoadExcel.Size = new Size(170, 58);
            btnLoadExcel.TabIndex = 5;
            btnLoadExcel.Text = "导入Excel";
            btnLoadExcel.UseVisualStyleBackColor = true;
            btnLoadExcel.Click += btnLoadExcel_Click;
            // 
            // btnRestoreDefault
            // 
            btnRestoreDefault.BackgroundImage = Properties.Resources.bg_大按钮;
            btnRestoreDefault.BackgroundImageLayout = ImageLayout.Stretch;
            btnRestoreDefault.FlatAppearance.BorderSize = 0;
            btnRestoreDefault.FlatStyle = FlatStyle.Flat;
            btnRestoreDefault.Font = new Font("宋体", 11F);
            btnRestoreDefault.ForeColor = Color.White;
            btnRestoreDefault.Location = new Point(1272, 466);
            btnRestoreDefault.Name = "btnRestoreDefault";
            btnRestoreDefault.Size = new Size(170, 58);
            btnRestoreDefault.TabIndex = 6;
            btnRestoreDefault.Text = "恢复默认";
            btnRestoreDefault.UseVisualStyleBackColor = true;
            btnRestoreDefault.Click += btnRestoreDefault_Click;
            // 
            // btnBack
            // 
            btnBack.BackgroundImage = Properties.Resources.bg_大按钮;
            btnBack.BackgroundImageLayout = ImageLayout.Stretch;
            btnBack.FlatAppearance.BorderSize = 0;
            btnBack.FlatStyle = FlatStyle.Flat;
            btnBack.Font = new Font("宋体", 11F);
            btnBack.ForeColor = Color.White;
            btnBack.Location = new Point(1272, 766);
            btnBack.Name = "btnBack";
            btnBack.Size = new Size(170, 60);
            btnBack.TabIndex = 7;
            btnBack.Text = "返回设置";
            btnBack.UseVisualStyleBackColor = true;
            btnBack.Click += btnBack_Click;
            // 
            // lblHint
            // 
            lblHint.BackColor = Color.Transparent;
            lblHint.Font = new Font("Microsoft YaHei UI", 10F);
            lblHint.ForeColor = Color.FromArgb(208, 208, 208);
            lblHint.Location = new Point(610, 36);
            lblHint.Name = "lblHint";
            lblHint.Size = new Size(832, 40);
            lblHint.TabIndex = 8;
            lblHint.Text = "速度项写入已有 AdvPara；压力项写入 AdvPara[80..95]，PLC 按动作阶段独立取值。";
            lblHint.TextAlign = ContentAlignment.MiddleRight;
            // 
            // SubOPHydraulic
            // 
            AutoScaleMode = AutoScaleMode.None;
            BackgroundImage = Properties.Resources.bg_main_big;
            Controls.Add(lblHint);
            Controls.Add(btnBack);
            Controls.Add(btnRestoreDefault);
            Controls.Add(btnLoadExcel);
            Controls.Add(btnSaveExcel);
            Controls.Add(btnDownloadPlc);
            Controls.Add(btnReadPlc);
            Controls.Add(dgvParameters);
            Controls.Add(lblTitle);
            Name = "SubOPHydraulic";
            Size = new Size(1516, 909);
            Load += SubOPHydraulic_Load;
            ((System.ComponentModel.ISupportInitialize)dgvParameters).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private Label lblTitle;
        private DataGridView dgvParameters;
        private Button btnReadPlc;
        private Button btnDownloadPlc;
        private Button btnSaveExcel;
        private Button btnLoadExcel;
        private Button btnRestoreDefault;
        private Button btnBack;
        private Label lblHint;
    }
}
