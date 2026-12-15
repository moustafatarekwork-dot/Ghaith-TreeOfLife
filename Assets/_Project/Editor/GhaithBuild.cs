using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Ghaith.EditorTools
{
    /// <summary>Menu: Ghaith ▸ Build Mac App. Output goes to Builds/Mac/Ghaith.app.</summary>
    public static class GhaithBuild
    {
        [MenuItem("Ghaith/Build Mac App")]
        public static void BuildMac()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Project/Scenes/00_MainMenu.unity", "Assets/_Project/Scenes/10_AncientForest.unity", "Assets/_Project/Scenes/11_ValleyOfPlants.unity", "Assets/_Project/Scenes/12_RootCave.unity", "Assets/_Project/Scenes/13_LittleFarmer.unity", "Assets/_Project/Scenes/14_TreeOfLife.unity", "Assets/_Project/Scenes/15_RestoredWorld.unity" },
                locationPathName = "Builds/Mac/Ghaith.app",
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None,
            };
            PlayerSettings.companyName = "Ghiras Team";
            PlayerSettings.productName = "Ghaith - The Tree of Life";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.runInBackground = true;
            // Universal app: runs on Apple Silicon and Intel Macs.
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[Ghaith] Build result: " + report.summary.result + ", errors: " + report.summary.totalErrors);
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>Menu: Ghaith ▸ Build Windows. Output: Builds/Windows/Ghaith.exe (needs Windows Build Support in Unity Hub).</summary>
        [MenuItem("Ghaith/Build Windows")]
        public static void BuildWindows()
        {
            var options = new BuildPlayerOptions
            {
                scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
                locationPathName = "Builds/Windows/Ghaith.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            PlayerSettings.companyName = "Ghiras Team";
            PlayerSettings.productName = "Ghaith - The Tree of Life";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.runInBackground = true;
            // Built on an Apple Silicon Mac, Unity would otherwise pick ARM64; most Windows PCs need x64.
            UnityEditor.WindowsStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64;
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[Ghaith] Windows build result: " + report.summary.result + ", errors: " + report.summary.totalErrors);
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
