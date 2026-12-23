using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Drawdown.EditorTools
{
    public static class MacBuild
    {
        [MenuItem("Drawdown/Build Mac App")]
        public static void Build()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { GreyboxStreetBuilder.ScenePath },
                locationPathName = "Builds/Mac/Drawdown.app",
                target = BuildTarget.StandaloneOSX
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Mac build failed: " + report.summary.totalErrors + " errors");
            Debug.Log("[Drawdown] Build succeeded");
        }
    }
}
