// ============================================================
// BackendAutoStarter.cs — Unity 6.3 LTS
// Ensures the local FastAPI + Gemini backend is running on
// 127.0.0.1:8000.
//
//  • In the Editor (Play Mode): unchanged — starts Backend\venv's
//    uvicorn if nothing is listening on port 8000.
//  • In the Windows desktop build (NeuroCompanion.exe): starts the
//    packaged backend that ships next to the exe
//      Backend\runtime\pythonw.exe Backend\app\nc_desktop_server.py
//    hidden, waits for GET /health, and stops it when the
//    application closes. The backend process is placed in a Windows
//    job object that kills it if NeuroCompanion ends for any reason,
//    and the backend also watches the application's process id, so
//    no backend is left running. Only the process started here is
//    ever stopped.
// ============================================================

using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;

namespace NeuroCompanion.Backend
{
    public static class BackendAutoStarter
    {
        public enum StartupState { NotStarted, Starting, Ready, Failed }

        public const string HealthUrl = "http://127.0.0.1:8000/health";
        // A cold start on a slow PC (just booted, antivirus scanning, little free memory) can take
        // well over a minute while the garden is loading at the same time.
        public const float StartupTimeoutSeconds = 240f;

        /// <summary>Desktop build only: whether the backend is ready, still starting, or failed.</summary>
        public static StartupState State { get; private set; } = StartupState.NotStarted;

        /// <summary>A short message for the person using the app when startup failed.</summary>
        public static string FailureMessage { get; private set; }

        private static bool _launchInProgress = false;
        private static float _lastAttemptTime = -999f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void OnBeforeSceneLoad()
        {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            StartPackagedBackend();
#else
            EnsureRunning();
#endif
        }

        public static void EnsureRunning()
        {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            if (State == StartupState.Failed) StartPackagedBackend();
#elif UNITY_EDITOR_WIN
            if (_launchInProgress) return;

            float now = Time.realtimeSinceStartup;
            if (now - _lastAttemptTime < 10f) return;
            _lastAttemptTime = now;
            _launchInProgress = true;

            string dataPath = Application.dataPath;

            Task.Run(() =>
            {
                try
                {
                    if (IsPortOpen("127.0.0.1", 8000, 200))
                    {
                        return;
                    }

                    string backendDir = FindBackendDirectory(dataPath);
                    if (string.IsNullOrEmpty(backendDir))
                    {
                        UnityEngine.Debug.LogWarning("[BackendAutoStarter] Backend folder not found; skipping auto-launch.");
                        return;
                    }

                    string venvPython = Path.Combine(backendDir, "venv", "Scripts", "python.exe");
                    string mainPy = Path.Combine(backendDir, "main.py");

                    if (!File.Exists(venvPython) || !File.Exists(mainPy))
                    {
                        UnityEngine.Debug.LogWarning($"[BackendAutoStarter] venv python or main.py missing in {backendDir}");
                        return;
                    }

                    var startInfo = new ProcessStartInfo
                    {
                        FileName = venvPython,
                        Arguments = "-m uvicorn main:app --host 127.0.0.1 --port 8000",
                        WorkingDirectory = backendDir,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };

                    Process.Start(startInfo);
                    UnityEngine.Debug.Log("[BackendAutoStarter] FastAPI + Gemini backend was offline — auto-started on http://127.0.0.1:8000");
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogWarning("[BackendAutoStarter] Could not auto-start backend: " + ex.Message);
                }
                finally
                {
                    _launchInProgress = false;
                }
            });
#endif
        }

        // ------------------------------------------------------------------
        // Desktop build: packaged backend
        // ------------------------------------------------------------------

        private static Process _ownedBackend;
        private static IntPtr _job = IntPtr.Zero;
        private static bool _quitHooked;

        /// <summary>
        /// Starts the packaged backend (if no healthy backend is already running) and waits
        /// for it in the background. Safe to call again after a failure ("Try again").
        /// </summary>
        public static void StartPackagedBackend()
        {
            if (State == StartupState.Starting || State == StartupState.Ready) return;
            State = StartupState.Starting;
            FailureMessage = null;

            if (!_quitHooked)
            {
                _quitHooked = true;
                Application.quitting += StopOwnedBackend;
            }

            string exeDir = Path.GetDirectoryName(Application.dataPath);
            Task.Run(() => StartAndWait(exeDir));
        }

        private static void StartAndWait(string exeDir)
        {
            try
            {
                // Another NeuroCompanion backend already running (e.g. a second window): reuse it.
                if (IsHealthy())
                {
                    UnityEngine.Debug.Log("[BackendAutoStarter] A NeuroCompanion backend is already running; using it.");
                    State = StartupState.Ready;
                    return;
                }
                if (IsPortOpen("127.0.0.1", 8000, 300))
                {
                    // Something is listening but not answering /health yet: give it a moment.
                    if (WaitForHealth(15f, null)) { State = StartupState.Ready; return; }
                    Fail("Another program is using the connection NeuroCompanion needs (port 8000). " +
                         "Please close it and try again.");
                    return;
                }

                string backendDir = Path.Combine(exeDir, "Backend");
                string python = Path.Combine(backendDir, "runtime", "pythonw.exe");
                string server = Path.Combine(backendDir, "app", "nc_desktop_server.py");
                if (!File.Exists(python) || !File.Exists(server))
                {
                    Fail("Some NeuroCompanion files are missing (Backend folder). Please reinstall NeuroCompanion.");
                    return;
                }

                var startInfo = new ProcessStartInfo
                {
                    FileName = python,
                    Arguments = $"-B \"{server}\" --parent-pid {Process.GetCurrentProcess().Id}",
                    WorkingDirectory = Path.Combine(backendDir, "app"),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                // The bundled runtime must not pick up a Python installed on this computer.
                startInfo.EnvironmentVariables.Remove("PYTHONPATH");
                startInfo.EnvironmentVariables.Remove("PYTHONHOME");
                startInfo.EnvironmentVariables["PYTHONDONTWRITEBYTECODE"] = "1";

                Process process = Process.Start(startInfo);
                _ownedBackend = process;
                AddToKillOnCloseJob(process);
                UnityEngine.Debug.Log($"[BackendAutoStarter] Started packaged backend (pid {process.Id}).");

                if (WaitForHealth(StartupTimeoutSeconds, process))
                {
                    State = StartupState.Ready;
                    UnityEngine.Debug.Log("[BackendAutoStarter] Backend is ready.");
                    return;
                }

                if (process.HasExited)
                {
                    // Exit code 3: the backend found port 8000 taken (see nc_desktop_server.py).
                    Fail(process.ExitCode == 3
                        ? "Another program is using the connection NeuroCompanion needs (port 8000). Please close it and try again."
                        : "NeuroCompanion's services could not start. Please try again. " +
                          "If this keeps happening, see the log in %LOCALAPPDATA%\\NeuroCompanion\\logs.");
                }
                else
                {
                    StopOwnedBackend();
                    Fail("NeuroCompanion's services are taking too long to start. Please try again.");
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning("[BackendAutoStarter] Backend startup failed: " + ex.Message);
                Fail("NeuroCompanion's services could not start. Please try again.");
            }
        }

        private static void Fail(string message)
        {
            FailureMessage = message;
            State = StartupState.Failed;
            UnityEngine.Debug.LogWarning("[BackendAutoStarter] " + message);
        }

        private static bool WaitForHealth(float seconds, Process process)
        {
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed.TotalSeconds < seconds)
            {
                if (process != null && process.HasExited) return false;
                if (IsHealthy()) return true;
                System.Threading.Thread.Sleep(400);
            }
            return false;
        }

        /// <summary>True when GET /health answers like the NeuroCompanion backend.</summary>
        private static bool IsHealthy()
        {
            try
            {
                var request = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(HealthUrl);
                request.Timeout = 1500;
                request.Proxy = null;
                using (var response = (System.Net.HttpWebResponse)request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    string body = reader.ReadToEnd();
                    return response.StatusCode == System.Net.HttpStatusCode.OK
                           && body.Contains("\"status\"") && body.Contains("model_version");
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Stops the backend this application started. Never touches any other process.</summary>
        public static void StopOwnedBackend()
        {
            Process process = _ownedBackend;
            _ownedBackend = null;
            try
            {
                if (process != null && !process.HasExited)
                {
                    process.Kill();
                    process.WaitForExit(3000);
                    UnityEngine.Debug.Log("[BackendAutoStarter] Backend stopped.");
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning("[BackendAutoStarter] Could not stop backend: " + ex.Message);
            }
            finally
            {
                process?.Dispose();
                if (_job != IntPtr.Zero) { CloseHandle(_job); _job = IntPtr.Zero; }
                if (State == StartupState.Ready) State = StartupState.NotStarted;
            }
        }

        // ---- Windows job object: the backend ends whenever NeuroCompanion ends ----

        private const int JobObjectExtendedLimitInformation = 9;
        private const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x2000;

        [StructLayout(LayoutKind.Sequential)]
        private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
        {
            public long PerProcessUserTimeLimit;
            public long PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize;
            public UIntPtr MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass;
            public uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IO_COUNTERS
        {
            public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount;
            public ulong ReadTransferCount, WriteTransferCount, OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
            public IO_COUNTERS IoInfo;
            public UIntPtr ProcessMemoryLimit;
            public UIntPtr JobMemoryLimit;
            public UIntPtr PeakProcessMemoryUsed;
            public UIntPtr PeakJobMemoryUsed;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateJobObject(IntPtr attributes, string name);

        [DllImport("kernel32.dll")]
        private static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref JOBOBJECT_EXTENDED_LIMIT_INFORMATION info, uint length);

        [DllImport("kernel32.dll")]
        private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        private static void AddToKillOnCloseJob(Process process)
        {
            try
            {
                if (_job == IntPtr.Zero)
                {
                    _job = CreateJobObject(IntPtr.Zero, null);
                    var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
                    info.BasicLimitInformation.LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;
                    SetInformationJobObject(_job, JobObjectExtendedLimitInformation, ref info,
                        (uint)Marshal.SizeOf(typeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION)));
                }
                if (!AssignProcessToJobObject(_job, process.Handle))
                    UnityEngine.Debug.LogWarning("[BackendAutoStarter] Could not attach backend to job; relying on its parent watch.");
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning("[BackendAutoStarter] Job object unavailable: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------

        private static bool IsPortOpen(string host, int port, int timeoutMs)
        {
            try
            {
                using (var client = new TcpClient())
                {
                    var result = client.BeginConnect(host, port, null, null);
                    bool success = result.AsyncWaitHandle.WaitOne(TimeSpan.FromMilliseconds(timeoutMs));
                    if (!success) return false;
                    client.EndConnect(result);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static string FindBackendDirectory(string dataPath)
        {
            try
            {
                DirectoryInfo dir = new DirectoryInfo(dataPath);
                for (int i = 0; i < 6 && dir != null; i++)
                {
                    string candidate = Path.Combine(dir.FullName, "Backend");
                    if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "main.py")))
                    {
                        return candidate;
                    }
                    dir = dir.Parent;
                }
            }
            catch { }

            const string fallbackPath = @"D:\NeuroCompanion\Backend";
            return Directory.Exists(fallbackPath) ? fallbackPath : null;
        }
    }
}
