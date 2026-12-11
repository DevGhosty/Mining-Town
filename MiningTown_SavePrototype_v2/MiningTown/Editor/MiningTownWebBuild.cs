using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;

namespace MiningTown.Editor
{
    public static class MiningTownWebBuild
    {
        public static void Build()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int outputArgument = Array.IndexOf(arguments, "-customBuildPath") + 1;
            if (outputArgument == 0 || outputArgument >= arguments.Length)
            {
                throw new BuildFailedException("Pass the WebGL output directory with -customBuildPath.");
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
            {
                throw new BuildFailedException("Enable the Mining Town demo scene in Build Settings.");
            }

            BuildReport report = BuildPipeline.BuildPlayer(scenes, arguments[outputArgument], BuildTarget.WebGL, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException("Mining Town WebGL build failed: " + report.summary.result);
            }
        }

        [PostProcessBuild]
        private static void ConfigureWebPlayer(BuildTarget target, string outputPath)
        {
            if (target != BuildTarget.WebGL)
            {
                return;
            }

            string indexPath = Path.Combine(outputPath, "index.html");
            string index = File.ReadAllText(indexPath);
            const string saveSetting = "config.autoSyncPersistentDataPath = true;";
            string disabledSetting = "// " + saveSetting;
            const string fixedWidth = "fullscreenContainer.style.width = \"960px\";";
            const string fixedHeight = "fullscreenContainer.style.height = \"600px\";";
            if (!index.Contains(disabledSetting) || !index.Contains(fixedWidth) || !index.Contains(fixedHeight))
            {
                throw new BuildFailedException("Check the save and sizing settings in the default Unity WebGL template.");
            }

            // Fit the 960 × 600 frame to the window while leaving room for the 38 px footer.
            const string fitWidth = "fullscreenContainer.style.width = \"min(960px, 100vw, calc((100dvh - 38px) * 1.6))\";";
            const string aspectRatio = "fullscreenContainer.style.aspectRatio = \"8 / 5\";";
            index = index.Replace(disabledSetting, saveSetting)
                .Replace(fixedWidth, fitWidth)
                .Replace(fixedHeight, aspectRatio)
                .Replace("tabindex=\"-1\"", "tabindex=\"0\" aria-label=\"Mining Town game\"");
            File.WriteAllText(indexPath, index);
        }
    }
}
