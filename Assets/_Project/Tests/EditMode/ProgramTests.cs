using System.Linq;
using System.Xml.Linq;
using Drawdown.EditorTools;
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
            StringAssert.IsMatch(@"^0\.17\.\d+$", PlayerSettings.bundleVersion);
        }

        [Test]
        public void APhoneIsHeldOnItsSideEitherWayRound()
        {
            Assert.AreEqual(UIOrientation.AutoRotation, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeLeft && PlayerSettings.allowedAutorotateToLandscapeRight);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown, "the street would be as wide as a door");
        }

        /// <summary>Since 31 August 2026 Google Play takes new programs only if they are made for Android 16, and only with 64 bits.</summary>
        [Test]
        public void GooglePlayWouldTakeIt()
        {
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
            Assert.AreEqual(AndroidArchitecture.ARM64, PlayerSettings.Android.targetArchitectures);
            Assert.GreaterOrEqual((int)PlayerSettings.Android.targetSdkVersion, 36);
            Assert.That((int)PlayerSettings.Android.minSdkVersion, Is.InRange(26, 30), "too old to be quick enough, or too new for most people");
            Assert.AreEqual("com.drawdownteam.drawdown", PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), "it can never be changed once somebody has it");
        }

        /// <summary>Android counts with whole numbers. Each version needs a higher one than the last.</summary>
        [Test]
        public void AndroidsNumberFollowsFromOurs()
        {
            int[] parts = PlayerSettings.bundleVersion.Split('.').Select(int.Parse).ToArray();
            Assert.AreEqual(parts[0] * 10000 + parts[1] * 100 + parts[2], PlayerSettings.Android.bundleVersionCode);
        }

        /// <summary>A phone that does not know Vulkan is too old for this town, and one kind of shader less is a smaller file.</summary>
        [Test]
        public void OnAndroidItAsksForVulkanAlone() =>
            CollectionAssert.AreEqual(new[] { GraphicsDeviceType.Vulkan }, PlayerSettings.GetGraphicsAPIs(BuildTarget.Android));

        /// <summary>Every maker cuts another shape out of it: a circle, a square, a drop. So the ground and what stands on it are two pictures.</summary>
        [Test]
        public void OnAPhoneItsPictureComesInTwoLayers()
        {
            var kinds = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android).ToDictionary(k => k.ToString().Split(' ')[0]);
            foreach (string kind in new[] { "Adaptive", "Round", "Legacy" })
                foreach (var icon in PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kinds[kind]))
                    Assert.IsTrue(icon.GetTextures().Take(icon.minLayerCount).Count(t => t != null) == icon.minLayerCount, kind + " " + icon.width + " has no picture");
        }

        /// <summary>The key a game is signed with belongs to whoever publishes it. Neither it nor its password may lie in a folder everybody can read.</summary>
        [Test]
        public void NobodysKeyIsInTheProject()
        {
            Assert.IsFalse(PlayerSettings.Android.useCustomKeystore);
            Assert.IsEmpty(PlayerSettings.Android.keystoreName);
            Assert.IsEmpty(System.IO.Directory.GetFiles(".", "*.keystore", System.IO.SearchOption.TopDirectoryOnly).Concat(System.IO.Directory.GetFiles("Assets", "*.*", System.IO.SearchOption.AllDirectories).Where(f => f.EndsWith(".keystore") || f.EndsWith(".jks"))));
        }

        /// <summary>The game may listen when the player wants it to. So the phone itself makes sure that nothing it hears can go anywhere.</summary>
        [Test]
        public void OnAPhoneItHasNoWayIntoTheInternet()
        {
            const string asked = "<?xml version=\"1.0\" encoding=\"utf-8\"?><manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"><uses-permission android:name=\"android.permission.INTERNET\" /><uses-permission android:name=\"android.permission.RECORD_AUDIO\" /><application /></manifest>";
            XNamespace android = "http://schemas.android.com/apk/res/android", tools = "http://schemas.android.com/tools";
            string once = PhonePermissions.WithoutInternet(asked);
            var wishes = XDocument.Parse(once).Root.Elements("uses-permission").ToDictionary(p => (string)p.Attribute(android + "name"), p => (string)p.Attribute(tools + "node"));
            Assert.AreEqual("remove", wishes["android.permission.INTERNET"], "other parts of the program could ask for it again");
            Assert.IsNull(wishes["android.permission.RECORD_AUDIO"]);
            Assert.AreEqual(2, wishes.Count);
            Assert.AreEqual(once, PhonePermissions.WithoutInternet(once), "twice is the same as once");
        }

        /// <summary>Models that are glued together cannot become simpler in the distance, and are stored twice.</summary>
        [Test]
        public void OnAPhoneNoModelsAreGluedTogether()
        {
            var file = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]).FindProperty("m_BuildTargetBatching");
            var glued = Enumerable.Range(0, file.arraySize).Select(i => file.GetArrayElementAtIndex(i)).ToDictionary(p => p.FindPropertyRelative("m_BuildTarget").stringValue, p => p.FindPropertyRelative("m_StaticBatching").boolValue);
            Assert.IsTrue(glued.TryGetValue("Android", out bool android) && !android);
            Assert.IsTrue(glued["Standalone"], "that is for phones only");
        }
    }
}
