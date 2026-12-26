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
        /// <summary>MB. Half of what the first attempt weighed, on 25 December: 494.</summary>
        public const int MostForAPhone = 494 / 2;

        [MenuItem("Drawdown/Build Mac App")]
        public static void Mac() => Make(BuildTarget.StandaloneOSX, "Builds/Mac/Drawdown.app");

        [MenuItem("Drawdown/Build Windows Program")]
        public static void Windows() => Make(BuildTarget.StandaloneWindows64, "Builds/Windows/Drawdown.exe");

        /// <summary>One file that can be put on a phone with a cable. (Google Play wants another kind: "Build App Bundle" in Unity's own window.)</summary>
        [MenuItem("Drawdown/Build Android App")]
        public static void Android()
        {
            const string path = "Builds/Android/Drawdown.apk";
            var before = EditorUserBuildSettings.activeBuildTarget;
            EditorUserBuildSettings.buildAppBundle = false;
            try
            {
                Make(BuildTarget.Android, path);
            }
            finally
            {
                if (!Application.isBatchMode && EditorUserBuildSettings.activeBuildTarget != before) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(before), before);
            }
            float size = new FileInfo(path).Length / 1048576f;
            Debug.Log($"[Drawdown] The file for a phone: {size:F0} MB, at most {MostForAPhone}");
            if (size > MostForAPhone) throw new BuildFailedException($"The file for a phone has {size:F0} MB, and it may have {MostForAPhone}");
        }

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
