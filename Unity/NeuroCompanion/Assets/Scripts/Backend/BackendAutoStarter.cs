// ============================================================
// BackendAutoStarter.cs — Unity 6.3 LTS
// Automatically ensures the local FastAPI + Gemini backend is
// running on 127.0.0.1:8000 when Unity enters Play Mode.
// ============================================================

using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;

namespace NeuroCompanion.Backend
{
    public static class BackendAutoStarter
    {
        private static bool _launchInProgress = false;
        private static float _lastAttemptTime = -999f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void OnBeforeSceneLoad()
        {
            EnsureRunning();
        }

        public static void EnsureRunning()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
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
