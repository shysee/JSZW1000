namespace JSZW1000A
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            using RuntimeDiagnosticsCollector diagnostics = RuntimeDiagnosticsCollector.Start();
            try
            {
                ApplicationConfiguration.Initialize();
                LocalizationManager.InitializeFromConfig();
                DisplayUnitManager.InitializeFromConfig();
                Application.Run(new MainFrm());
            }
            catch (Exception ex)
            {
                diagnostics.RecordException("Main", ex);
                RuntimeDiagnosticsCollector.ShowFatalErrorMessage();
            }
        }
    }
}
