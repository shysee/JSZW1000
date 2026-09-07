using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace JSZW1000A
{
    internal sealed class RuntimeDiagnosticsCollector : IDisposable
    {
        private const long MaximumLogFileBytes = 5 * 1024 * 1024;
        private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan LogRetention = TimeSpan.FromDays(14);
        private static readonly object FileLock = new();
        private static RuntimeDiagnosticsCollector? current;
        private static string currentContext = "startup";
        private static int fatalMessageShown;
        private static int errorReportMessageShown;

        private readonly string sessionId = DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Environment.ProcessId;
        private readonly string diagnosticsDirectory;
        private readonly string eventLogPath;
        private readonly string heartbeatLogPath;
        private readonly string sessionMarkerPath;
        private readonly System.Threading.Timer heartbeatTimer;
        private bool disposed;

        private RuntimeDiagnosticsCollector()
        {
            diagnosticsDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "JSZW1000A",
                "Diagnostics");
            Directory.CreateDirectory(diagnosticsDirectory);
            DeleteExpiredLogs();

            string date = DateTime.Now.ToString("yyyyMMdd");
            eventLogPath = Path.Combine(diagnosticsDirectory, $"events-{date}.log");
            heartbeatLogPath = Path.Combine(diagnosticsDirectory, $"heartbeat-{date}.csv");
            sessionMarkerPath = Path.Combine(diagnosticsDirectory, "active-session.marker");

            if (File.Exists(sessionMarkerPath))
                RecordEvent("PREVIOUS_SESSION_UNCLEAN", ReadTextSafely(sessionMarkerPath));
            File.WriteAllText(
                sessionMarkerPath,
                $"session={sessionId}{Environment.NewLine}started={DateTimeOffset.Now:O}{Environment.NewLine}{BuildEnvironmentText()}",
                Encoding.UTF8);

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
            Application.ApplicationExit += OnApplicationExit;

            RecordEvent("SESSION_START", BuildEnvironmentText());
            heartbeatTimer = new System.Threading.Timer(
                _ => RecordHeartbeat(),
                null,
                TimeSpan.Zero,
                HeartbeatInterval);
        }

        public static RuntimeDiagnosticsCollector Start()
        {
            current ??= new RuntimeDiagnosticsCollector();
            return current;
        }

        public static void UpdateContext(string context)
        {
            if (!string.IsNullOrWhiteSpace(context))
                Volatile.Write(ref currentContext, SanitizeSingleLine(context));
        }

        public static void ShowFatalErrorMessage()
        {
            if (Interlocked.Exchange(ref fatalMessageShown, 1) != 0)
                return;

            string path = current?.diagnosticsDirectory ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "JSZW1000A",
                "Diagnostics");
            MessageBox.Show(
                $"程序发生未处理异常，诊断信息已保存。\r\n\r\n请重启 HMI，并将以下目录交给开发人员：\r\n{path}",
                "HMI 运行异常",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        public static void ShowErrorReportMessage()
        {
            if (Interlocked.Exchange(ref errorReportMessageShown, 1) != 0)
                return;

            string path = current?.diagnosticsDirectory ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "JSZW1000A",
                "Diagnostics");
            MessageBox.Show(
                $"程序运行中发生异常，错误报告已自动保存。\r\n\r\nHMI 将继续运行，不会因本提示自动关闭。\r\n请将以下目录提交给维护人员：\r\n{path}\r\n\r\n本次运行不再重复提示，后续异常仍会写入报告。",
                "HMI 错误报告",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        public void RecordException(string source, Exception exception)
        {
            RecordEvent(
                "EXCEPTION",
                $"source={SanitizeSingleLine(source)}{Environment.NewLine}" +
                $"context={Volatile.Read(ref currentContext)}{Environment.NewLine}" +
                BuildProcessSnapshotText() + Environment.NewLine +
                exception);
        }

        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            heartbeatTimer.Dispose();
            Application.ThreadException -= OnThreadException;
            AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
            TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
            Application.ApplicationExit -= OnApplicationExit;
            RecordEvent("SESSION_END", "normal=True");
            DeleteFileSafely(sessionMarkerPath);
            if (ReferenceEquals(current, this))
                current = null;
        }

        private void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            RecordException("Application.ThreadException", e.Exception);
            ShowErrorReportMessage();
        }

        private void OnUnhandledException(object? sender, UnhandledExceptionEventArgs e)
        {
            string details = e.ExceptionObject is Exception exception
                ? exception.ToString()
                : Convert.ToString(e.ExceptionObject) ?? "Unknown exception";
            RecordEvent(
                "UNHANDLED_EXCEPTION",
                $"terminating={e.IsTerminating}{Environment.NewLine}" +
                $"context={Volatile.Read(ref currentContext)}{Environment.NewLine}" +
                BuildProcessSnapshotText() + Environment.NewLine +
                details);
        }

        private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            RecordException("TaskScheduler.UnobservedTaskException", e.Exception);
            e.SetObserved();
        }

        private void OnApplicationExit(object? sender, EventArgs e)
        {
            RecordEvent("APPLICATION_EXIT", $"context={Volatile.Read(ref currentContext)}");
        }

        private void RecordHeartbeat()
        {
            try
            {
                using Process process = Process.GetCurrentProcess();
                process.Refresh();
                string line = string.Join(",",
                    DateTimeOffset.Now.ToString("O"),
                    sessionId,
                    process.WorkingSet64,
                    process.PrivateMemorySize64,
                    process.HandleCount,
                    process.Threads.Count,
                    GetGuiResourceCount(process.Handle, 0),
                    GetGuiResourceCount(process.Handle, 1),
                    CsvEscape(Volatile.Read(ref currentContext)));

                lock (FileLock)
                {
                    RotateIfNeeded(heartbeatLogPath);
                    if (!File.Exists(heartbeatLogPath))
                    {
                        File.AppendAllText(
                            heartbeatLogPath,
                            "timestamp,session,working_set_bytes,private_bytes,handles,threads,gdi_objects,user_objects,context" + Environment.NewLine,
                            Encoding.UTF8);
                    }
                    File.AppendAllText(heartbeatLogPath, line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch
            {
                // Diagnostics must never destabilize the HMI.
            }
        }

        private void RecordEvent(string eventType, string details)
        {
            try
            {
                string entry =
                    $"[{DateTimeOffset.Now:O}] type={eventType}; session={sessionId}; thread={Environment.CurrentManagedThreadId}" + Environment.NewLine +
                    details + Environment.NewLine +
                    new string('-', 80) + Environment.NewLine;

                lock (FileLock)
                {
                    RotateIfNeeded(eventLogPath);
                    File.AppendAllText(eventLogPath, entry, Encoding.UTF8);
                }
            }
            catch
            {
                // There is no safe fallback if the local diagnostics directory is unavailable.
            }
        }

        private string BuildEnvironmentText()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            return string.Join(Environment.NewLine,
                $"application={assembly.GetName().Name}",
                $"version={assembly.GetName().Version}",
                $"base_directory={AppContext.BaseDirectory}",
                $"os={RuntimeInformation.OSDescription}",
                $"framework={RuntimeInformation.FrameworkDescription}",
                $"architecture={RuntimeInformation.ProcessArchitecture}",
                $"processor_count={Environment.ProcessorCount}",
                $"interactive={Environment.UserInteractive}");
        }

        private static string BuildProcessSnapshotText()
        {
            try
            {
                using Process process = Process.GetCurrentProcess();
                process.Refresh();
                return string.Join(Environment.NewLine,
                    $"working_set_bytes={process.WorkingSet64}",
                    $"private_bytes={process.PrivateMemorySize64}",
                    $"handles={process.HandleCount}",
                    $"threads={process.Threads.Count}",
                    $"gdi_objects={GetGuiResourceCount(process.Handle, 0)}",
                    $"user_objects={GetGuiResourceCount(process.Handle, 1)}");
            }
            catch (Exception ex)
            {
                return $"process_snapshot_error={SanitizeSingleLine(ex.Message)}";
            }
        }

        private void RotateIfNeeded(string path)
        {
            if (!File.Exists(path) || new FileInfo(path).Length < MaximumLogFileBytes)
                return;

            string rotatedPath = Path.Combine(
                diagnosticsDirectory,
                Path.GetFileNameWithoutExtension(path) + "-" + DateTime.Now.ToString("HHmmssfff") + Path.GetExtension(path));
            File.Move(path, rotatedPath);
        }

        private void DeleteExpiredLogs()
        {
            DateTime cutoff = DateTime.Now - LogRetention;
            IEnumerable<string> paths = Directory.EnumerateFiles(diagnosticsDirectory, "events-*.log")
                .Concat(Directory.EnumerateFiles(diagnosticsDirectory, "heartbeat-*.csv"));
            foreach (string path in paths)
            {
                try
                {
                    if (File.GetLastWriteTime(path) < cutoff)
                        File.Delete(path);
                }
                catch
                {
                    // A locked or protected old log can be retained safely.
                }
            }
        }

        private static string SanitizeSingleLine(string value)
        {
            return value.Replace('\r', ' ').Replace('\n', ' ').Trim();
        }

        private static string CsvEscape(string value)
        {
            return '"' + value.Replace("\"", "\"\"") + '"';
        }

        private static string ReadTextSafely(string path)
        {
            try
            {
                return File.ReadAllText(path, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                return $"marker_read_error={SanitizeSingleLine(ex.Message)}";
            }
        }

        private static void DeleteFileSafely(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // A stale marker will be reported as an unclean session on the next start.
            }
        }

        private static int GetGuiResourceCount(IntPtr processHandle, int resourceType)
        {
            try
            {
                return GetGuiResources(processHandle, resourceType);
            }
            catch
            {
                return -1;
            }
        }

        [DllImport("user32.dll")]
        private static extern int GetGuiResources(IntPtr hProcess, int uiFlags);
    }
}
