using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace Drawdown.Tests
{
    public class TapeLabelTests
    {
        [Test]
        public void EveryLetterAndNumberCanBeWrittenByHand()
        {
            var missing = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 -'.".Where(c => !HandAlphabet.CanWrite(c));
            Assert.IsEmpty(new string(missing.ToArray()));
        }

        [Test]
        public void TheComputerCanSayWhatTheMicrophoneIsFor()
        {
            StringAssert.Contains("stays on this computer", PlayerSettings.macOS.microphoneUsageDescription);
        }

        [Test]
        public void EverythingOnThePageAboutTheMicrophoneCanBeWritten()
        {
            foreach (string line in VoicePage.Lines) Assert.IsEmpty(new string(line.Where(c => !HandAlphabet.CanWrite(c)).ToArray()), line);
        }

        [Test]
        public void EverySoundHasALabelAndSomethingToPlay()
        {
            var cues = AssetDatabase.FindAssets("t:SoundCue")
                .Select(id => AssetDatabase.LoadAssetAtPath<SoundCue>(AssetDatabase.GUIDToAssetPath(id))).ToArray();
            Assert.IsNotEmpty(cues, "there is no sound to record");
            foreach (var cue in cues)
            {
                Assert.IsNotEmpty(cue.label, cue.name);
                Assert.IsTrue(cue.label.All(HandAlphabet.CanWrite), cue.label);
                Assert.IsNotEmpty(cue.clips, cue.name);
                Assert.IsTrue(cue.clips.All(clip => clip != null), cue.name + " has an empty slot");
            }
        }
    }
}
