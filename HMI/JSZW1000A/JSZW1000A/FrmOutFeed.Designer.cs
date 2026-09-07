namespace JSZW1000A
{
    partial class FrmOutFeed
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                components?.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            outFeedManualControl = new SubWindows.OutFeedManualControl();
            SuspendLayout();
            // 
            // outFeedManualControl
            // 
            outFeedManualControl.BackColor = Color.FromArgb(67, 67, 67);
            outFeedManualControl.Location = new Point(12, 12);
            outFeedManualControl.Name = "outFeedManualControl";
            outFeedManualControl.Size = new Size(936, 552);
            outFeedManualControl.TabIndex = 0;
            outFeedManualControl.CloseRequested += outFeedManualControl_CloseRequested;
            // 
            // FrmOutFeed
            // 
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(67, 67, 67);
            ClientSize = new Size(960, 576);
            Controls.Add(outFeedManualControl);
            FormBorderStyle = FormBorderStyle.None;
            Name = "FrmOutFeed";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Text = "出料装置";
            FormClosed += FrmOutFeed_FormClosed;
            ResumeLayout(false);
        }

        #endregion

        private SubWindows.OutFeedManualControl outFeedManualControl;
    }
}
