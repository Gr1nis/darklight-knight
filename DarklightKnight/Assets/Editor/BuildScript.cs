using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DarklightKnight.Editor
{
    public static class BuildScript
    {
        private static readonly string[] ProductionScenes =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/HubLobby.unity",
            "Assets/Scenes/DungeonRun.unity"
        };

        [MenuItem("DarklightKnight/Build Windows x64 (.exe)")]
        public static void BuildWindows64Menu()
        {
            BuildWindows64(true);
        }

        public static void BuildWindows64Batch()
        {
            BuildWindows64(false);
        }

        private static void BuildWindows64(bool interactive)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                const string msg =
                    "Модуль Windows Build Support (Mono) не установлен для Unity 6000.3.11f1.\n\n" +
                    "Как установить:\n" +
                    "1. Откройте Unity Hub -> Installs -> 6000.3.11f1 -> шестерёнка -> Add Modules.\n" +
                    "2. Отметьте 'Windows Build Support (Mono)' и нажмите Install.\n" +
                    "3. Перезапустите Unity Editor и снова выберите:\n" +
                    "   DarklightKnight -> Build Windows x64 (.exe)";

                Debug.LogError("DarklightKnight BuildScript: Windows Build Support (Mono) is not installed for this Editor.");
                if (interactive)
                {
                    EditorUtility.DisplayDialog("Darklight Knight — Нужен модуль Windows", msg, "OK");
                }
                return;
            }

            bool missingScene = false;
            for (int i = 0; i < ProductionScenes.Length; i++)
            {
                if (!File.Exists(ProductionScenes[i]))
                {
                    missingScene = true;
                    break;
                }
            }

            if (missingScene || !File.Exists("Assets/Data/.audit_v1_built"))
            {
                Debug.Log("DarklightKnight BuildScript: Production scenes or audit marker missing — running FullGameBuilder.BuildCompleteGame()...");
                FullGameBuilder.BuildCompleteGame();
            }

            // Sync EditorBuildSettings.scenes to production scenes only (exclude TestRoom.unity)
            EditorBuildSettingsScene[] buildScenes = new EditorBuildSettingsScene[ProductionScenes.Length];
            for (int i = 0; i < ProductionScenes.Length; i++)
            {
                buildScenes[i] = new EditorBuildSettingsScene(ProductionScenes[i], true);
            }
            EditorBuildSettings.scenes = buildScenes;

            // Enforce clean release Windows Standalone PlayerSettings
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.companyName = "Darklight Studio";
            PlayerSettings.productName = "Darklight Knight";
            PlayerSettings.runInBackground = false;
            AssetDatabase.SaveAssets();

            string buildsRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds"));
            string outputDir = Path.Combine(buildsRoot, "Windows");
            string exePath = Path.Combine(outputDir, "DarklightKnight.exe");
            string zipPath = Path.Combine(buildsRoot, "DarklightKnight_Windows_x64.zip");

            try
            {
                if (Directory.Exists(outputDir))
                {
                    Directory.Delete(outputDir, true);
                }
                Directory.CreateDirectory(outputDir);
            }
            catch (IOException ex)
            {
                Debug.LogError($"DarklightKnight BuildScript: Failed to prepare output directory '{outputDir}': {ex.Message}");
                if (interactive)
                {
                    EditorUtility.DisplayDialog("Ошибка сборки", $"Не удалось очистить папку:\n{outputDir}\n\n{ex.Message}", "OK");
                }
                return;
            }

            BuildPlayerOptions buildOptions = new BuildPlayerOptions
            {
                scenes = ProductionScenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            Debug.Log($"DarklightKnight BuildScript: Building Windows x64 release to '{exePath}'...");
            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                string err = $"Сборка Windows x64 завершилась с результатом: {summary.result} (ошибок: {summary.totalErrors}). Подробности в Console.";
                Debug.LogError($"DarklightKnight BuildScript: {err}");
                if (interactive)
                {
                    EditorUtility.DisplayDialog("Darklight Knight — Ошибка сборки", err, "OK");
                }
                return;
            }

            // Strip Unity non-shippable debug folders if generated
            DeleteDirIfExists(Path.Combine(outputDir, "DarklightKnight_BurstDebugInformation_DoNotShip"));
            DeleteDirIfExists(Path.Combine(outputDir, "DarklightKnight_BackUpThisFolder_ButDontShipItWithYourGame"));

            // Create clean transfer-ready ZIP archive (single DarklightKnight/ root folder)
            try
            {
                CreateZipFromDirectory(outputDir, zipPath, "DarklightKnight");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"DarklightKnight BuildScript: Windows build succeeded, but ZIP packaging failed: {ex.Message}");
            }

            double buildMb = GetDirectorySizeBytes(outputDir) / (1024.0 * 1024.0);
            double zipMb = File.Exists(zipPath) ? new FileInfo(zipPath).Length / (1024.0 * 1024.0) : 0.0;
            string doneMsg =
                $"Windows x64 сборка готова!\n\n" +
                $"Время: {summary.totalTime.TotalSeconds:0.1} сек\n" +
                $"Папка: {outputDir} ({buildMb:0.1} МБ)\n" +
                $"Архив: {zipPath} ({zipMb:0.1} МБ)\n\n" +
                $"Скопируйте архив на Windows, распакуйте и запустите DarklightKnight.exe.";

            Debug.Log($"DarklightKnight BuildScript: {doneMsg}");

            if (interactive)
            {
                EditorUtility.RevealInFinder(File.Exists(zipPath) ? zipPath : exePath);
                EditorUtility.DisplayDialog("Darklight Knight — Сборка завершена", doneMsg, "OK");
            }
        }

        private static void DeleteDirIfExists(string path)
        {
            if (Directory.Exists(path))
            {
                try
                {
                    Directory.Delete(path, true);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"DarklightKnight BuildScript: Could not delete '{path}': {ex.Message}");
                }
            }
        }

        private static void CreateZipFromDirectory(string sourceDir, string zipPath, string rootFolderName)
        {
            if (File.Exists(zipPath))
            {
                File.Delete(zipPath);
            }

            string normalizedSource = Path.GetFullPath(sourceDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string[] files = Directory.GetFiles(normalizedSource, "*", SearchOption.AllDirectories);

            using (FileStream zipStream = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (ZipArchive archive = new ZipArchive(zipStream, ZipArchiveMode.Create))
            {
                for (int i = 0; i < files.Length; i++)
                {
                    string filePath = files[i];
                    string relativePath = filePath.Substring(normalizedSource.Length + 1).Replace('\\', '/');
                    string entryName = string.IsNullOrEmpty(rootFolderName)
                        ? relativePath
                        : $"{rootFolderName}/{relativePath}";

                    ZipArchiveEntry entry = archive.CreateEntry(entryName, System.IO.Compression.CompressionLevel.Optimal);
                    using (FileStream input = File.OpenRead(filePath))
                    using (Stream output = entry.Open())
                    {
                        input.CopyTo(output);
                    }
                }
            }
        }

        private static long GetDirectorySizeBytes(string dir)
        {
            long total = 0;
            if (!Directory.Exists(dir)) return 0;
            string[] files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++)
            {
                total += new FileInfo(files[i]).Length;
            }
            return total;
        }
    }
}
