namespace JSZW1000A
{
    public partial class FrmOutFeed : Form
    {
        public FrmOutFeed()
        {
            InitializeComponent();
        }

        public FrmOutFeed(MainFrm owner) : this()
        {
            outFeedManualControl.Bind(owner);
        }

        private void outFeedManualControl_CloseRequested(object? sender, EventArgs e)
        {
            Close();
        }

        private void FrmOutFeed_FormClosed(object? sender, FormClosedEventArgs e)
        {
            outFeedManualControl.ReleaseCommands();
        }
    }
}
