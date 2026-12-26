using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown.Tests
{
    /// <summary>What the computer sees of the game before it runs.</summary>
    public class ProgramTests
    {
        [Test]
        public void ItHasAPictureOfItsOwn()
        {
            var icons = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Application);
            Assert.IsNotEmpty(icons);
            Assert.IsTrue(icons.All(i => i != null && i.width >= 256), "in a folder it looks like any other");
        }

        /// <summary>Older and weaker cards know Direct3D 11 as well, and one kind less is a smaller download.</summary>
        [Test]
        public void OnWindowsItAsksForWhatEveryCardKnows() =>
            CollectionAssert.AreEqual(new[] { GraphicsDeviceType.Direct3D11 }, PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64));

        [Test]
        public void ItOpensOnTheWholeScreenAndCanBeAWindow()
        {
            Assert.AreEqual(FullScreenMode.FullScreenWindow, PlayerSettings.fullScreenMode);
            Assert.IsTrue(PlayerSettings.defaultIsNativeResolution && PlayerSettings.allowFullscreenSwitch && PlayerSettings.resizableWindow);
            Assert.GreaterOrEqual(PlayerSettings.defaultScreenWidth, 1280);
        }

        [Test]
        public void ItsNameAndNumberAreThere()
        {
            Assert.AreEqual("Drawdown", PlayerSettings.productName);
            StringAssert.IsMatch(@"^0\.12\.\d+$", PlayerSettings.bundleVersion);
        }
    }
}
