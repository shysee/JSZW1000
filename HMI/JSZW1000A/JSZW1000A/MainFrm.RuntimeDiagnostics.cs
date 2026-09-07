namespace JSZW1000A
{
    public partial class MainFrm
    {
        private string runtimeDiagnosticText = string.Empty;
        private readonly RuntimeDiagnosticEventTracker runtimeDiagnosticEventTracker = new();

        private void RefreshRuntimeDiagnostics()
        {
            string activePage = gpbSubWin.Controls.Count > 0
                ? gpbSubWin.Controls[0].GetType().Name
                : "None";
            RuntimeDiagnosticsCollector.UpdateContext(
                $"page={activePage}; order={CurtOrder.Name}; steps={CurtOrder.lstSemiAuto.Count}; ads={AdsConn}");

            if (!RuntimeDiagnosticProtocol.TryRead(Hmi_iArray, out RuntimeDiagnosticSnapshot snapshot))
            {
                runtimeDiagnosticEventTracker.Reset();
                return;
            }

            if (!runtimeDiagnosticEventTracker.ShouldPublish(snapshot))
                return;

            AddRuntimeMessage(RuntimeDiagnosticProtocol.BuildEventText(snapshot));
        }

        private void RenderRuntimeMessageArea()
        {
            string displayText = GetRuntimeMessagesSnapshot();
            if (!string.Equals(richMsgInfo.Text, displayText, StringComparison.Ordinal))
                richMsgInfo.Text = displayText;

            richMsgInfo.SelectAll();
            richMsgInfo.SelectionColor = Color.LightYellow;
            richMsgInfo.Select(0, 0);
            richMsgInfo.ScrollToCaret();
        }
    }
}
