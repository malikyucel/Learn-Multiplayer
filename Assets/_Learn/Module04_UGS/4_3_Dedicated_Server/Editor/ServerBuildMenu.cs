using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Learn.Module04.EditorTools
{
    // Ders 4.3: tek tıkla build. Menü: Learn > 4.3 ...
    // Build'ler proje kökündeki Builds/ klasörüne gider (git'e girmez).
    public static class ServerBuildMenu
    {
        const string Scene = "Assets/_Learn/Module04_UGS/4_3_Dedicated_Server/Scenes/4_3_Dedicated_Server.unity";
        const string ExeName = "LearnMultiplayer.exe";

        // Normal Windows build. Aynı .exe hem client hem (komut satırı argümanlarıyla) sunucu olur.
        [MenuItem("Learn/4.3 Build Windows (server + client)")]
        public static void BuildWindows()
        {
            string dir = Path.GetFullPath("Builds/4_3_Windows");
            if (!Build(dir, (int)StandaloneBuildSubtarget.Player)) return;

            WriteBat(dir, "Server.bat",
                $"\"%~dp0{ExeName}\" -batchmode -nographics -server -port 7777 -logFile -");
            WriteBat(dir, "Server_NoCap_KIR.bat",
                $"\"%~dp0{ExeName}\" -batchmode -nographics -server -port 7777 -nocap -logFile -");
            File.WriteAllText(Path.Combine(dir, "Client.bat"),
                $"@echo off\r\nstart \"\" \"%~dp0{ExeName}\" -screen-fullscreen 0 -screen-width 960 -screen-height 600\r\n");
            EditorUtility.RevealInFinder(Path.Combine(dir, "Server.bat"));
        }

        // Gerçek Dedicated Server hedefi. Unity Hub'dan "Windows Dedicated Server Build Support" modülü kurulu olmalı.
        [MenuItem("Learn/4.3 Build Windows Dedicated Server (modül gerekli)")]
        public static void BuildDedicated()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64)
                || !Directory.Exists(Path.Combine(EditorApplication.applicationContentsPath,
                       "PlaybackEngines/windowsstandalonesupport/Variations/win64_server_nondevelopment_mono")))
            {
                EditorUtility.DisplayDialog("4.3", "Windows Dedicated Server modülü kurulu değil.\n\n" +
                    "Unity Hub > Installs > bu sürüm > Add modules > \"Windows Dedicated Server Build Support\".", "Tamam");
                return;
            }

            string dir = Path.GetFullPath("Builds/4_3_DedicatedServer");
            if (!Build(dir, (int)StandaloneBuildSubtarget.Server)) return;
            // Dedicated server build'i bir konsol programıdır: -batchmode gerekmez, loglar pencereye yazılır.
            WriteBat(dir, "Server.bat", $"\"%~dp0{ExeName}\" -port 7777 -logFile -");
            EditorUtility.RevealInFinder(Path.Combine(dir, "Server.bat"));
        }

        static bool Build(string dir, int subtarget)
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = Path.Combine(dir, ExeName),
                target = BuildTarget.StandaloneWindows64,
                subtarget = subtarget,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[4.3] Build {s.result}: {dir}  süre={s.totalTime.TotalSeconds:F0} sn  boyut={s.totalSize / (1024 * 1024)} MB");
            return s.result == BuildResult.Succeeded;
        }

        static void WriteBat(string dir, string name, string command) =>
            File.WriteAllText(Path.Combine(dir, name), $"@echo off\r\n{command}\r\npause\r\n");
    }
}
