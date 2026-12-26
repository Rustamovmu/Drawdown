using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>The finished game, for each kind of computer.</summary>
    public static class Builds
    {
        [MenuItem("Drawdown/Build Mac App")]
        public static void Mac() => Make(BuildTarget.StandaloneOSX, "Builds/Mac/Drawdown.app");

        [MenuItem("Drawdown/Build Windows Program")]
        public static void Windows() => Make(BuildTarget.StandaloneWindows64, "Builds/Windows/Drawdown.exe");

        static void Make(BuildTarget target, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { GreyboxStreetBuilder.ScenePath },
                locationPathName = path,
                target = target
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException(target + ": the build failed with " + report.summary.totalErrors + " errors");
            Debug.Log($"[Drawdown] Build succeeded: {target}, {report.summary.totalSize / 1048576} MB, {report.summary.totalTime.TotalSeconds:F0} s");
        }
    }
}
