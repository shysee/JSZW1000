using System.Globalization;

namespace JSZW1000A.SubWindows
{
    public partial class OutFeedSettingControl : UserControl
    {
        public event EventHandler? CloseRequested;

        private const int EnableStageIndex = 270;
        private const int ValveStageIndex = 271;
        private const int ApplyIndex = 272;
        private const int EnableReadbackIndex = 280;
        private const int ValveReadbackIndex = 281;
        private const int ApplyStatusIndex = 299;

        private static readonly ParameterDefinition[] Definitions =
        {
            new("Setting.OutFeed.LiftLow", 270, 285, ParameterKind.Length, -100000, 100000),
            new("Setting.OutFeed.LiftWork", 271, 286, ParameterKind.Length, -100000, 100000),
            new("Setting.OutFeed.LiftSoftMin", 272, 287, ParameterKind.Length, -100000, 100000),
            new("Setting.OutFeed.LiftSoftMax", 273, 288, ParameterKind.Length, -100000, 100000),
            new("Setting.OutFeed.LiftVelocity", 274, 289, ParameterKind.Speed, 0.001, 5000),
            new("Setting.OutFeed.LiftAcceleration", 275, 290, ParameterKind.Acceleration, 0.001, 50000),
            new("Setting.OutFeed.LiftDeceleration", 276, 291, ParameterKind.Acceleration, 0.001, 50000),
            new("Setting.OutFeed.LiftJogVelocity", 277, 292, ParameterKind.Speed, 0.001, 5000),
            new("Setting.OutFeed.LiftTolerance", 278, 293, ParameterKind.Length, 0.001, 100),
            new("Setting.OutFeed.RollerVelocity", 279, 294, ParameterKind.Speed, 0.001, 5000),
            new("Setting.OutFeed.RollerJogVelocity", 280, 295, ParameterKind.Speed, 0.001, 5000),
            new("Setting.OutFeed.RollerDistance", 281, 296, ParameterKind.Length, 0.001, 100000),
            new("Setting.OutFeed.RollerTime", 282, 297, ParameterKind.Seconds, 0.05, 600),
            new("Setting.OutFeed.PushTimeout", 270, 285, ParameterKind.Milliseconds, 100, 32767),
            new("Setting.OutFeed.LiftTimeout", 271, 286, ParameterKind.Milliseconds, 100, 32767),
            new("Setting.OutFeed.RollerTimeout", 272, 287, ParameterKind.Milliseconds, 100, 32767),
            new("Setting.OutFeed.TransferTimeout", 273, 288, ParameterKind.Milliseconds, 100, 32767),
            new("Setting.OutFeed.SlopeUpDelay", 274, 289, ParameterKind.Milliseconds, 10, 32767),
            new("Setting.OutFeed.SlopeDownDelay", 275, 290, ParameterKind.Milliseconds, 10, 32767),
            new("Setting.OutFeed.SensorConfirmTime", 276, 291, ParameterKind.Milliseconds, 10, 5000),
        };

        private MainFrm? mainForm;
        private bool suppressGridEvents;
        private bool editorDirty;
        private bool applyPending;
        private bool enableStaged;
        private bool valveStaged;
        private bool connectionWasAvailable;

        public OutFeedSettingControl()
        {
            InitializeComponent();
            BuildRows();
            ApplyLocalization();
        }

        public void Bind(MainFrm owner)
        {
            mainForm = owner;
            if (MainFrm.AdsConn)
                LoadFromReadback();
            else
                SetDisconnectedState();
            refreshTimer.Enabled = Visible;
        }

        public void ApplyLocalization()
        {
            lblTitle.Text = Strings.Get("Setting.OutFeed.Title");
            lblHint.Text = Strings.Get("Setting.OutFeed.Hint");
            lblEnable.Text = Strings.Get("Setting.OutFeed.Enable");
            lblValveValidated.Text = Strings.Get("Setting.OutFeed.ValveValidated");
            btnApply.Text = Strings.Get("Setting.OutFeed.Apply");
            btnReload.Text = Strings.Get("Setting.OutFeed.Reload");
            btnClose.Text = Strings.Get("OutFeed.Action.Close");
            colParameter.HeaderText = Strings.Get("Setting.OutFeed.Column.Parameter");
            colValue.HeaderText = Strings.Get("Setting.OutFeed.Column.Value");
            colUnit.HeaderText = Strings.Get("Setting.OutFeed.Column.Unit");
            colReadback.HeaderText = Strings.Get("Setting.OutFeed.Column.Readback");
            colState.HeaderText = Strings.Get("Setting.OutFeed.Column.State");

            for (int i = 0; i < Definitions.Length && i < dgvParameters.Rows.Count; i++)
            {
                dgvParameters.Rows[i].Cells[colParameter.Index].Value = Strings.Get(Definitions[i].ResourceKey);
                dgvParameters.Rows[i].Cells[colUnit.Index].Value = GetUnit(Definitions[i].Kind);
            }
            RefreshSwitchVisuals();
        }

        public void LoadFromReadback()
        {
            if (!MainFrm.AdsConn)
            {
                SetDisconnectedState();
                return;
            }

            connectionWasAvailable = true;
            suppressGridEvents = true;
            try
            {
                enableStaged = MainFrm.Hmi_bArray[EnableReadbackIndex];
                valveStaged = MainFrm.Hmi_bArray[ValveReadbackIndex];
                for (int i = 0; i < Definitions.Length; i++)
                {
                    ParameterDefinition definition = Definitions[i];
                    double readback = GetReadback(definition);
                    dgvParameters.Rows[i].Cells[colValue.Index].Value = FormatValue(definition.Kind, readback);
                    dgvParameters.Rows[i].Cells[colReadback.Index].Value = FormatValue(definition.Kind, readback);
                    dgvParameters.Rows[i].Cells[colState.Index].Value = Strings.Get("Setting.OutFeed.State.Synced");
                }
                editorDirty = false;
                applyPending = false;
                lblStatus.Text = Strings.Get("Setting.OutFeed.Status.Loaded");
                lblStatus.ForeColor = Color.LightGreen;
            }
            finally
            {
                suppressGridEvents = false;
            }
            SetEditorEnabled(true);
            RefreshSwitchVisuals();
        }

        private void BuildRows()
        {
            suppressGridEvents = true;
            try
            {
                dgvParameters.Rows.Clear();
                foreach (ParameterDefinition definition in Definitions)
                {
                    int rowIndex = dgvParameters.Rows.Add();
                    DataGridViewRow row = dgvParameters.Rows[rowIndex];
                    row.Tag = definition;
                    row.Cells[colParameter.Index].Value = Strings.Get(definition.ResourceKey);
                    row.Cells[colUnit.Index].Value = GetUnit(definition.Kind);
                    row.Cells[colState.Index].Value = Strings.Get("Setting.OutFeed.State.Synced");
                }
            }
            finally
            {
                suppressGridEvents = false;
            }
        }

        private async void btnApply_Click(object? sender, EventArgs e)
        {
            if (!MainFrm.AdsConn)
            {
                SetDisconnectedState();
                MessageBox.Show(
                    Strings.Get("Setting.OutFeed.Error.Disconnected"),
                    Strings.Get("Common.ErrorTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            dgvParameters.EndEdit();
            if (!TryCollectValues(out Dictionary<ParameterDefinition, double> values))
                return;

            if (!ValidateRelationships(values))
                return;

            MainFrm.Hmi_bArray[EnableStageIndex] = enableStaged;
            MainFrm.Hmi_bArray[ValveStageIndex] = valveStaged;
            mainForm?.AdsWritePlc1Bit(EnableStageIndex, enableStaged);
            mainForm?.AdsWritePlc1Bit(ValveStageIndex, valveStaged);

            foreach ((ParameterDefinition definition, double value) in values)
            {
                if (definition.Kind == ParameterKind.Milliseconds)
                {
                    short milliseconds = checked((short)Math.Round(value, MidpointRounding.AwayFromZero));
                    MainFrm.Hmi_iArray[definition.StageIndex] = milliseconds;
                    mainForm?.AdsWritePlc1Int(definition.StageIndex, milliseconds);
                }
                else
                {
                    float plcValue = (float)value;
                    MainFrm.Hmi_rArray[definition.StageIndex] = plcValue;
                    mainForm?.AdsWritePlc1float(definition.StageIndex, plcValue);
                }
            }

            MainFrm.Hmi_iArray[ApplyStatusIndex] = 0;
            mainForm?.AdsWritePlc1Int(ApplyStatusIndex, 0);
            applyPending = true;
            SetEditorEnabled(true);
            lblStatus.Text = Strings.Get("Setting.OutFeed.Status.Pending");
            lblStatus.ForeColor = Color.FromArgb(96, 176, 255);
            await PulseApplyAsync();
        }

        private bool TryCollectValues(out Dictionary<ParameterDefinition, double> values)
        {
            values = new Dictionary<ParameterDefinition, double>();
            for (int i = 0; i < Definitions.Length; i++)
            {
                ParameterDefinition definition = Definitions[i];
                string text = Convert.ToString(dgvParameters.Rows[i].Cells[colValue.Index].Value, CultureInfo.CurrentCulture) ?? "";
                if (!TryParseValue(definition.Kind, text, out double value)
                    || value < definition.Minimum
                    || value > definition.Maximum)
                {
                    dgvParameters.CurrentCell = dgvParameters.Rows[i].Cells[colValue.Index];
                    dgvParameters.Rows[i].Cells[colState.Index].Value = Strings.Get("Setting.OutFeed.State.Invalid");
                    MessageBox.Show(
                        Strings.Format("Setting.OutFeed.Error.InvalidValue", Strings.Get(definition.ResourceKey)),
                        Strings.Get("Common.ErrorTitle"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return false;
                }
                values[definition] = value;
            }
            return true;
        }

        private bool ValidateRelationships(Dictionary<ParameterDefinition, double> values)
        {
            double liftLow = values[Definitions[0]];
            double liftWork = values[Definitions[1]];
            double softMin = values[Definitions[2]];
            double softMax = values[Definitions[3]];
            double rollerTimeSeconds = values[Definitions[12]];
            double rollerTimeoutMs = values[Definitions[15]];

            if (!(softMin < liftLow && liftLow < liftWork && liftWork < softMax))
            {
                MessageBox.Show(
                    Strings.Get("Setting.OutFeed.Error.LiftOrder"),
                    Strings.Get("Common.ErrorTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }

            if (rollerTimeSeconds * 1000 >= rollerTimeoutMs)
            {
                MessageBox.Show(
                    Strings.Get("Setting.OutFeed.Error.RollerTimeout"),
                    Strings.Get("Common.ErrorTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }

            if (enableStaged && !valveStaged)
            {
                MessageBox.Show(
                    Strings.Get("Setting.OutFeed.Error.ValveRequired"),
                    Strings.Get("Common.ErrorTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        private static bool TryParseValue(ParameterKind kind, string text, out double value)
        {
            if (kind is ParameterKind.Length or ParameterKind.Speed or ParameterKind.Acceleration)
                return MainFrm.TryParseDisplayLength(text, out value);

            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                || double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
        }

        private static string FormatValue(ParameterKind kind, double plcValue)
        {
            return kind switch
            {
                ParameterKind.Length or ParameterKind.Speed or ParameterKind.Acceleration => MainFrm.FormatDisplayLength(plcValue),
                ParameterKind.Milliseconds => plcValue.ToString("0", CultureInfo.InvariantCulture),
                _ => plcValue.ToString("0.###", CultureInfo.InvariantCulture)
            };
        }

        private static string GetUnit(ParameterKind kind)
        {
            string unit = MainFrm.GetLengthUnitLabel();
            return kind switch
            {
                ParameterKind.Length => unit,
                ParameterKind.Speed => unit + "/s",
                ParameterKind.Acceleration => unit + "/s²",
                ParameterKind.Seconds => "s",
                _ => "ms"
            };
        }

        private static double GetReadback(ParameterDefinition definition)
        {
            return definition.Kind == ParameterKind.Milliseconds
                ? Math.Max(0, (int)MainFrm.Hmi_iArray[definition.ReadbackIndex])
                : MainFrm.Hmi_rArray[definition.ReadbackIndex];
        }

        private void RefreshReadbackColumn()
        {
            suppressGridEvents = true;
            try
            {
                for (int i = 0; i < Definitions.Length; i++)
                {
                    ParameterDefinition definition = Definitions[i];
                    dgvParameters.Rows[i].Cells[colReadback.Index].Value = FormatValue(definition.Kind, GetReadback(definition));
                }
            }
            finally
            {
                suppressGridEvents = false;
            }
            RefreshSwitchVisuals();
        }

        private void SetDisconnectedState()
        {
            if (applyPending)
            {
                applyPending = false;
                editorDirty = true;
            }

            connectionWasAvailable = false;
            SetEditorEnabled(false);
            if (!editorDirty)
            {
                foreach (DataGridViewRow row in dgvParameters.Rows)
                    row.Cells[colState.Index].Value = Strings.Get("Setting.OutFeed.State.Offline");
            }
            RefreshSwitchVisuals();
            lblStatus.Text = Strings.Get("Setting.OutFeed.Status.Disconnected");
            lblStatus.ForeColor = Color.OrangeRed;
        }

        private void SetEditorEnabled(bool enabled)
        {
            bool canEdit = enabled && !applyPending;
            colValue.ReadOnly = !canEdit;
            btnEnableSwitch.Enabled = canEdit;
            btnValveSwitch.Enabled = canEdit;
            btnApply.Enabled = canEdit;
            btnReload.Enabled = canEdit;
        }

        private void RefreshSwitchVisuals()
        {
            btnEnableSwitch.BackgroundImage = enableStaged ? Properties.Resources.sw_左右小开关1 : Properties.Resources.sw_左右小开关0;
            btnValveSwitch.BackgroundImage = valveStaged ? Properties.Resources.sw_左右小开关1 : Properties.Resources.sw_左右小开关0;
            string enableReadback = MainFrm.AdsConn
                ? LocalizationText.OnOff(MainFrm.Hmi_bArray[EnableReadbackIndex])
                : Strings.Get("Setting.OutFeed.State.Offline");
            string valveReadback = MainFrm.AdsConn
                ? LocalizationText.OnOff(MainFrm.Hmi_bArray[ValveReadbackIndex])
                : Strings.Get("Setting.OutFeed.State.Offline");
            lblEnableReadback.Text = Strings.Format(
                "Setting.OutFeed.Readback.Format",
                enableReadback);
            lblValveReadback.Text = Strings.Format(
                "Setting.OutFeed.Readback.Format",
                valveReadback);
            lblEnableReadback.ForeColor = lblValveReadback.ForeColor = MainFrm.AdsConn
                ? Color.FromArgb(160, 204, 238)
                : Color.OrangeRed;
        }

        private void btnEnableSwitch_Click(object? sender, EventArgs e)
        {
            enableStaged = !enableStaged;
            editorDirty = true;
            RefreshSwitchVisuals();
        }

        private void btnValveSwitch_Click(object? sender, EventArgs e)
        {
            valveStaged = !valveStaged;
            editorDirty = true;
            RefreshSwitchVisuals();
        }

        private void dgvParameters_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
        {
            if (suppressGridEvents || e.RowIndex < 0 || e.ColumnIndex != colValue.Index)
                return;

            editorDirty = true;
            dgvParameters.Rows[e.RowIndex].Cells[colState.Index].Value = Strings.Get("Setting.OutFeed.State.Edited");
            lblStatus.Text = Strings.Get("Setting.OutFeed.Status.Edited");
            lblStatus.ForeColor = Color.Gold;
        }

        private void dgvParameters_CurrentCellDirtyStateChanged(object? sender, EventArgs e)
        {
            if (dgvParameters.IsCurrentCellDirty)
                dgvParameters.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }

        private void btnReload_Click(object? sender, EventArgs e)
        {
            if (!ConfirmDiscardIfDirty())
                return;
            LoadFromReadback();
        }

        private void btnClose_Click(object? sender, EventArgs e)
        {
            if (!ConfirmDiscardIfDirty())
                return;
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        private bool ConfirmDiscardIfDirty()
        {
            if (!editorDirty || applyPending)
                return true;

            return MessageBox.Show(
                Strings.Get("Setting.OutFeed.ConfirmDiscard"),
                Strings.Get("Setting.OutFeed.Title"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes;
        }

        private async Task PulseApplyAsync()
        {
            MainFrm.Hmi_bArray[ApplyIndex] = true;
            mainForm?.AdsWritePlc1Bit(ApplyIndex, true);
            try
            {
                await Task.Delay(250);
            }
            finally
            {
                MainFrm.Hmi_bArray[ApplyIndex] = false;
                mainForm?.AdsWritePlc1Bit(ApplyIndex, false);
            }
        }

        private void refreshTimer_Tick(object? sender, EventArgs e)
        {
            if (!MainFrm.AdsConn)
            {
                SetDisconnectedState();
                return;
            }

            bool reconnected = !connectionWasAvailable;
            connectionWasAvailable = true;
            SetEditorEnabled(true);
            if (reconnected && !editorDirty && !applyPending)
            {
                LoadFromReadback();
                return;
            }
            if (reconnected && editorDirty)
            {
                lblStatus.Text = Strings.Get("Setting.OutFeed.Status.Edited");
                lblStatus.ForeColor = Color.Gold;
            }

            RefreshReadbackColumn();
            if (!applyPending)
                return;

            int status = MainFrm.Hmi_iArray[ApplyStatusIndex];
            if (status == 1)
            {
                applyPending = false;
                editorDirty = false;
                LoadFromReadback();
                lblStatus.Text = Strings.Get("Setting.OutFeed.Status.Applied");
                lblStatus.ForeColor = Color.LightGreen;
            }
            else if (status == 2)
            {
                applyPending = false;
                SetEditorEnabled(true);
                lblStatus.Text = Strings.Get("Setting.OutFeed.Status.Rejected");
                lblStatus.ForeColor = Color.OrangeRed;
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            refreshTimer.Enabled = Visible && mainForm is { IsDisposed: false };
            if (Visible && mainForm != null)
                refreshTimer_Tick(this, EventArgs.Empty);
        }

        private sealed record ParameterDefinition(
            string ResourceKey,
            int StageIndex,
            int ReadbackIndex,
            ParameterKind Kind,
            double Minimum,
            double Maximum);

        private enum ParameterKind
        {
            Length,
            Speed,
            Acceleration,
            Seconds,
            Milliseconds
        }
    }
}
