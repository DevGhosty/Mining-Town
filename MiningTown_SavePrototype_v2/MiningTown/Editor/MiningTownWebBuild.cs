using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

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

            // The default Unity template leaves browser save synchronization disabled.
            string indexPath = Path.Combine(arguments[outputArgument], "index.html");
            string index = File.ReadAllText(indexPath);
            const string saveSetting = "config.autoSyncPersistentDataPath = true;";
            string disabledSetting = "// " + saveSetting;
            if (!index.Contains(disabledSetting))
            {
                throw new BuildFailedException("Check the save synchronization setting in the Unity WebGL template.");
            }
            File.WriteAllText(indexPath, index.Replace(disabledSetting, saveSetting));
        }
    }
}
