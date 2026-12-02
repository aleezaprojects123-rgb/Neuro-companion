// ============================================================
// NeuroCompanionWindowsBuild.cs — Unity 6.3 LTS (Editor only)
// Builds the Windows x86_64 desktop player from the existing
// scenes in Build Settings (SampleScene). The packaged backend is
// produced separately by Backend\packaging\build_backend_bundle.py
// into the same release folder (see Backend\docs\DESKTOP_RELEASE.md).
//
// Menu:      NeuroCompanion > Build Windows Release
// Batch:     Unity.exe -batchmode -quit -projectPath <project>
//              -executeMethod NeuroCompanion.EditorTools.NeuroCompanionWindowsBuild.BuildFromCommandLine
//              -releaseDir D:\NeuroCompanion_Release\NeuroCompanion
// ============================================================

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NeuroCompanion.EditorTools
{
    public static class NeuroCompanionWindowsBuild
    {
        public const string DefaultReleaseDir = @"D:\NeuroCompanion_Release\NeuroCompanion";

        [MenuItem("NeuroCompanion/Build Windows Release")]
        public static void BuildFromMenu() => Build(DefaultReleaseDir);

        public static void BuildFromCommandLine()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-releaseDir");
            string dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : DefaultReleaseDir;
            bool ok = Build(dir);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool Build(string releaseDir)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("[WindowsBuild] No scenes are enabled in Build Settings.");
                return false;
            }

            // One NeuroCompanion window at a time: it owns the local backend. Applied for the
            // build only; the project's own setting is restored afterwards.
            bool singleInstance = PlayerSettings.forceSingleInstance;
            PlayerSettings.forceSingleInstance = true;
            try
            {
                Directory.CreateDirectory(releaseDir);
                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = Path.Combine(releaseDir, "NeuroCompanion.exe"),
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                Debug.Log($"[WindowsBuild] Result: {summary.result}, scenes: {string.Join(", ", scenes)}, " +
                          $"size: {summary.totalSize / (1024 * 1024)} MB, errors: {summary.totalErrors}, " +
                          $"warnings: {summary.totalWarnings}, time: {summary.totalTime}");

                // Multithreaded "graphics jobs" crash some Intel integrated GPU drivers (tested:
                // Intel HD Graphics 520, driver 26.20.100.6999) while the device is created.
                // The editor never uses them, so the player is set to render the same way.
                if (summary.result == BuildResult.Succeeded) DisableGraphicsJobs(releaseDir);

                // Burst debug symbols are for developers only.
                string burstDebug = Path.Combine(releaseDir, "NeuroCompanion_BurstDebugInformation_DoNotShip");
                if (Directory.Exists(burstDebug)) Directory.Delete(burstDebug, true);

                return summary.result == BuildResult.Succeeded;
            }
            finally
            {
                PlayerSettings.forceSingleInstance = singleInstance;
                AssetDatabase.SaveAssets();
            }
        }

        private static void DisableGraphicsJobs(string releaseDir)
        {
            string bootConfig = Path.Combine(releaseDir, "NeuroCompanion_Data", "boot.config");
            if (!File.Exists(bootConfig)) return;
            var lines = File.ReadAllLines(bootConfig)
                .Where(l => !l.StartsWith("gfx-threading-mode="))
                .Select(l => l.StartsWith("gfx-enable-gfx-jobs=") ? "gfx-enable-gfx-jobs=0" : l)
                .ToArray();
            File.WriteAllLines(bootConfig, lines);
            Debug.Log("[WindowsBuild] Graphics jobs disabled in boot.config.");
        }
    }
}
