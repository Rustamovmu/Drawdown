using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AssetImporters;

namespace Drawdown.Tests
{
    public class ModelImportTests
    {
        const string Models = "Assets/_Project/Art/PellLake/Models";

        [Test]
        public void EveryModelImportsWithoutLosingAnything()
        {
            string[] paths = AssetDatabase.FindAssets("t:Model", new[] { Models })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.IsNotEmpty(paths);

            var problems =
                from path in paths
                let log = AssetImporter.GetImportLog(path)
                where log != null
                from entry in log.logEntries
                where (entry.flags & (ImportLogFlags.Warning | ImportLogFlags.Error)) != 0
                select entry.message;
            Assert.IsEmpty(problems.Distinct().ToArray());
        }
    }
}
