using System.Globalization;

namespace JSZW1000A.SubWindows
{
    public partial class OutFeedManualControl : UserControl
    {
        public event EventHandler? CloseRequested;

        private const int ManualPushWorkIndex = 231;
        private const int ManualPushBaseIndex = 232;
        private const int ManualLiftUpIndex = 233;
        private const int ManualLiftDownIndex = 234;
        private const int ManualSlopeUpIndex = 235;
        private const int ManualRollerFwdIndex = 236;
        private const int ManualRollerRevIndex = 237;
        private const int AlarmAckIndex = 242;
        private const int ClearConfirmIndex = 243;

        private const int AvailableIndex = 250;
        private const int FaultIndex = 255;
        private const int PushWorkIndex = 256;
        private const int PushBaseIndex = 257;
        private const int SlopeUpIndex = 258;
        private const int RollerRunningIndex = 259;
        private const int LiftLowIndex = 260;
        private const int LiftWorkIndex = 261;
        private const int ClearRequiredIndex = 262;
        private const int ErrorCodeIndex = 242;

        private const int LiftActualIndex = 240;
        private const int RollerActualIndex = 241;
        private const int RollerActualSpeedIndex = 242;

        private readonly HashSet<int> activePulses = new();
        private MainFrm? mainForm;

        public OutFeedManualControl()
        {
            InitializeComponent();
            ApplyLocalization();
        }

        public void Bind(MainFrm owner)
        {
            mainForm = owner;
            RefreshFromPlc();
            refreshTimer.Enabled = true;
        }

        public void ApplyLocalization()
        {
            bool chinese = MainFrm.Lang == 0;
            Font buttonFont = chinese ? new Font("宋体", 10.5F) : new Font("Calibri", 9.5F);
            Font titleFont = new(chinese ? "Microsoft YaHei UI" : "Calibri", chinese ? 16F : 13F, FontStyle.Bold);
            Font groupFont = new(chinese ? "Microsoft YaHei UI" : "Calibri", chinese ? 14F : 11F, FontStyle.Bold);
            Font labelFont = new(chinese ? "Microsoft YaHei UI" : "Calibri", chinese ? 10F : 9F);

            lblOutFeedTitle.Font = titleFont;
            gbxLift.Font = gbxRoller.Font = gbxCylinder.Font = groupFont;
            foreach (Label label in new[]
            {
                lblLiftStateCaption, lblLiftUpperLimit, lblLiftLowerLimit,
                lblRollerStateCaption, lblRollerRunning,
                lblCylinderStateCaption, lblPushWorkLimit, lblPushBaseLimit, lblSlopeCommand,
                lblOutFeedInterlock
            })
            {
                label.Font = labelFont;
            }

            lblOutFeedTitle.Text = Strings.Get("OutFeed.Title");
            gbxLift.Text = Strings.Get("OutFeed.Mechanism.Lift");
            gbxRoller.Text = Strings.Get("OutFeed.Mechanism.Roller");
            gbxCylinder.Text = Strings.Get("OutFeed.Manual.CylinderTitle");
            lblLiftStateCaption.Text = lblRollerStateCaption.Text = lblCylinderStateCaption.Text = Strings.Get("OutFeed.Manual.State");
            lblLiftUpperLimit.Text = Strings.Get("OutFeed.Manual.UpperLimit");
            lblLiftLowerLimit.Text = Strings.Get("OutFeed.Manual.LowerLimit");
            lblRollerRunning.Text = Strings.Get("OutFeed.Manual.RollerRunning");
            lblPushWorkLimit.Text = Strings.Get("OutFeed.Manual.ExtendedLimit");
            lblPushBaseLimit.Text = Strings.Get("OutFeed.Manual.RetractedLimit");
            lblSlopeCommand.Text = Strings.Get("OutFeed.Manual.SlopeCommand");

            btnOutFeedLiftUp.Text = Strings.Get("OutFeed.Action.LiftUp");
            btnOutFeedLiftDown.Text = Strings.Get("OutFeed.Action.LiftDown");
            btnOutFeedRollerFwd.Text = Strings.Get("OutFeed.Action.RollerForward");
            btnOutFeedRollerRev.Text = Strings.Get("OutFeed.Action.RollerReverse");
            btnOutFeedExtend.Text = Strings.Get("OutFeed.Action.Extend");
            btnOutFeedRetract.Text = Strings.Get("OutFeed.Action.Retract");
            btnOutFeedSlopeUp.Text = Strings.Get("OutFeed.Action.SlopeUp");
            btnOutFeedClearConfirm.Text = Strings.Get("OutFeed.Action.ClearConfirm");
            btnOutFeedAck.Text = Strings.Get("OutFeed.Action.Ack");
            btnOutFeedClose.Text = Strings.Get("OutFeed.Action.Close");

            foreach (Button button in new[]
            {
                btnOutFeedLiftUp, btnOutFeedLiftDown,
                btnOutFeedRollerFwd, btnOutFeedRollerRev,
                btnOutFeedExtend, btnOutFeedRetract, btnOutFeedSlopeUp,
                btnOutFeedClearConfirm, btnOutFeedAck, btnOutFeedClose
            })
            {
                button.Font = buttonFont;
            }

            RefreshFromPlc();
        }

        public void RefreshFromPlc()
        {
            if (IsDisposed)
                return;

            bool connected = MainFrm.AdsConn;
            if (!connected)
                ReleaseCommands();

            bool available = connected && MainFrm.Hmi_bArray[AvailableIndex];
            bool fault = MainFrm.Hmi_bArray[FaultIndex];
            bool clearRequired = MainFrm.Hmi_bArray[ClearRequiredIndex];
            bool manualMode = MainFrm.Hmi_iArray[20] == 3;
            bool manualEnabled = connected && manualMode && available && !fault;

            if (!connected)
            {
                SetSummary(Strings.Get("OutFeed.Status.Disconnected"), Color.FromArgb(70, 76, 81));
            }
            else if (fault)
            {
                SetSummary(Strings.Format("OutFeed.Status.Fault", MainFrm.Hmi_iArray[ErrorCodeIndex]), Color.FromArgb(148, 45, 45));
            }
            else if (!manualMode)
            {
                SetSummary(Strings.Get("OutFeed.Manual.ModeRequired"), Color.FromArgb(154, 103, 20));
            }
            else if (available)
            {
                SetSummary(Strings.Get("OutFeed.Manual.Ready"), Color.FromArgb(38, 112, 72));
            }
            else
            {
                SetSummary(Strings.Get("OutFeed.Status.Unavailable"), Color.FromArgb(70, 76, 81));
            }

            lblLiftActual.Text = string.Format(
                CultureInfo.InvariantCulture,
                Strings.Get("OutFeed.Actual.Lift"),
                MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[LiftActualIndex]),
                MainFrm.GetLengthUnitLabel());
            lblLiftState.Text = GetLiftState();
            SetLamp(picLiftUpperLimit, MainFrm.Hmi_bArray[LiftWorkIndex]);
            SetLamp(picLiftLowerLimit, MainFrm.Hmi_bArray[LiftLowIndex]);

            lblRollerActual.Text = string.Format(
                CultureInfo.InvariantCulture,
                Strings.Get("OutFeed.Actual.Roller"),
                MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[RollerActualIndex]),
                MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[RollerActualSpeedIndex]),
                MainFrm.GetLengthUnitLabel());
            lblRollerState.Text = MainFrm.Hmi_bArray[RollerRunningIndex]
                ? Strings.Get("OutFeed.State.Running")
                : Strings.Get("OutFeed.State.Stopped");
            SetLamp(picRollerRunning, MainFrm.Hmi_bArray[RollerRunningIndex]);

            lblCylinderState.Text = string.Format(
                CultureInfo.InvariantCulture,
                Strings.Get("OutFeed.Manual.CylinderState"),
                GetPushState(),
                MainFrm.Hmi_bArray[SlopeUpIndex] ? Strings.Get("OutFeed.State.Slope") : Strings.Get("OutFeed.State.Flat"));
            SetLamp(picPushWorkLimit, MainFrm.Hmi_bArray[PushWorkIndex]);
            SetLamp(picPushBaseLimit, MainFrm.Hmi_bArray[PushBaseIndex]);
            SetLamp(picSlopeCommand, MainFrm.Hmi_bArray[SlopeUpIndex]);

            btnOutFeedExtend.Enabled = manualEnabled && MainFrm.Hmi_bArray[LiftLowIndex] && !MainFrm.Hmi_bArray[SlopeUpIndex];
            btnOutFeedRetract.Enabled = manualEnabled && MainFrm.Hmi_bArray[LiftLowIndex]
                && !MainFrm.Hmi_bArray[SlopeUpIndex] && !clearRequired;
            btnOutFeedLiftUp.Enabled = manualEnabled && MainFrm.Hmi_bArray[PushWorkIndex];
            btnOutFeedLiftDown.Enabled = manualEnabled && !MainFrm.Hmi_bArray[SlopeUpIndex]
                && !MainFrm.Hmi_bArray[RollerRunningIndex];
            btnOutFeedSlopeUp.Enabled = manualEnabled && MainFrm.Hmi_bArray[PushWorkIndex] && MainFrm.Hmi_bArray[LiftWorkIndex];
            btnOutFeedRollerFwd.Enabled = manualEnabled && MainFrm.Hmi_bArray[PushWorkIndex] && MainFrm.Hmi_bArray[LiftWorkIndex];
            btnOutFeedRollerRev.Enabled = btnOutFeedRollerFwd.Enabled;
            btnOutFeedClearConfirm.Enabled = connected && manualMode && clearRequired;
            btnOutFeedAck.Enabled = connected && fault;

            if (clearRequired)
            {
                lblOutFeedInterlock.Text = Strings.Get("OutFeed.Warning.ClearRequired");
                lblOutFeedInterlock.ForeColor = Color.Gold;
            }
            else if (manualEnabled)
            {
                lblOutFeedInterlock.Text = Strings.Get("OutFeed.Manual.InterlockReady");
                lblOutFeedInterlock.ForeColor = Color.LightGreen;
            }
            else
            {
                lblOutFeedInterlock.Text = Strings.Get("OutFeed.Manual.InterlockBlocked");
                lblOutFeedInterlock.ForeColor = Color.FromArgb(208, 208, 208);
            }
        }

        public void ReleaseCommands()
        {
            foreach (int index in new[]
            {
                ManualPushWorkIndex, ManualPushBaseIndex,
                ManualLiftUpIndex, ManualLiftDownIndex,
                ManualSlopeUpIndex, ManualRollerFwdIndex, ManualRollerRevIndex
            })
            {
                WriteBit(index, false);
            }
        }

        private static void SetLamp(PictureBox lamp, bool active)
        {
            lamp.Image = active ? Properties.Resources.LED_green : Properties.Resources.LED_whiteS;
        }

        private void SetSummary(string text, Color background)
        {
            lblOutFeedSummary.Text = text;
            lblOutFeedSummary.BackColor = background;
        }

        private string GetPushState()
        {
            if (MainFrm.Hmi_bArray[PushWorkIndex]) return Strings.Get("OutFeed.State.Extended");
            if (MainFrm.Hmi_bArray[PushBaseIndex]) return Strings.Get("OutFeed.State.Retracted");
            return Strings.Get("OutFeed.State.Between");
        }

        private string GetLiftState()
        {
            if (MainFrm.Hmi_bArray[LiftWorkIndex]) return Strings.Get("OutFeed.State.WorkHeight");
            if (MainFrm.Hmi_bArray[LiftLowIndex]) return Strings.Get("OutFeed.State.Low");
            return Strings.Get("OutFeed.State.Between");
        }

        private void OutFeedMomentary_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && sender is Button { Enabled: true, Tag: int index })
                WriteBit(index, true);
        }

        private void OutFeedMomentary_MouseUp(object? sender, MouseEventArgs e)
        {
            if (sender is Button { Tag: int index })
                WriteBit(index, false);
        }

        private void OutFeedMomentary_MouseLeave(object? sender, EventArgs e)
        {
            if (sender is Button { Tag: int index })
                WriteBit(index, false);
        }

        private async void btnOutFeedAck_Click(object? sender, EventArgs e)
        {
            await PulseBitAsync(AlarmAckIndex);
        }

        private async void btnOutFeedClearConfirm_Click(object? sender, EventArgs e)
        {
            await PulseBitAsync(ClearConfirmIndex);
        }

        private void btnOutFeedClose_Click(object? sender, EventArgs e)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        private async Task PulseBitAsync(int index)
        {
            if (!activePulses.Add(index))
                return;

            try
            {
                WriteBit(index, true);
                await Task.Delay(250);
            }
            finally
            {
                WriteBit(index, false);
                activePulses.Remove(index);
            }
        }

        private void WriteBit(int index, bool value)
        {
            if (MainFrm.Hmi_bArray[index] == value)
                return;

            MainFrm.Hmi_bArray[index] = value;
            if (mainForm is { IsDisposed: false })
                mainForm.AdsWritePlc1Bit(index, value);
        }

        private void refreshTimer_Tick(object? sender, EventArgs e)
        {
            RefreshFromPlc();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            refreshTimer.Enabled = Visible && mainForm is { IsDisposed: false };
            if (!Visible)
                ReleaseCommands();
        }
    }
}
