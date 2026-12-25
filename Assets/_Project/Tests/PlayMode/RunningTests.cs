using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>Whoever wants her to run gets her to run, however they press the key.</summary>
    public class RunningTests : PlayedStory
    {
        const float Runs = 4.3f, Walks = 2.2f; // metres a second

        IEnumerator OnTheStreet()
        {
            yield return Begin();
            Put(new Vector3(0f, 0.1f, 3f), 180f);
            yield return Wait(0.3f);
        }

        [UnityTest]
        public IEnumerator SheRunsWithEitherShiftKey([Values(Key.LeftShift, Key.RightShift)] Key shift)
        {
            yield return OnTheStreet();
            Hold(Key.W, shift);
            yield return Wait(1.5f);
            Assert.Greater(wren.Speed, Runs, "she does not run with " + shift);
        }

        [UnityTest]
        public IEnumerator ShePressesShiftFirstAndThenWalksOff()
        {
            yield return OnTheStreet();
            Hold(Key.LeftShift);
            yield return Wait(0.5f);
            Hold(Key.LeftShift, Key.W);
            yield return Wait(1.5f);
            Assert.Greater(wren.Speed, Runs);
        }

        [UnityTest]
        public IEnumerator OneTapIsEnoughAndSheRunsUntilSheStops()
        {
            yield return OnTheStreet();
            Hold(Key.W);
            yield return Wait(0.5f);
            Assert.Less(wren.Speed, Walks);
            Hold(Key.W, Key.LeftShift);
            yield return Wait(0.1f);
            Hold(Key.W);
            yield return Wait(1.5f);
            Assert.Greater(wren.Speed, Runs, "she has forgotten it as soon as the key was let go");
            LetGo();
            yield return Wait(0.6f);
            Hold(Key.W);
            yield return Wait(1f);
            Assert.Less(wren.Speed, Walks, "she should walk again after she has stood still");
        }

        [UnityTest]
        public IEnumerator WhoHoldsItLongerWalksAgainWhenTheyLetGo()
        {
            yield return OnTheStreet();
            Hold(Key.W, Key.LeftShift);
            yield return Wait(1f);
            Hold(Key.W);
            yield return Wait(1f);
            Assert.Less(wren.Speed, Walks);
        }

        [UnityTest]
        public IEnumerator SheGetsUpToRunWhenSheSneaks()
        {
            yield return OnTheStreet();
            yield return Press(Key.C);
            yield return Wait(0.4f);
            Assert.AreEqual(Stance.Crouching, wren.Stance);
            Hold(Key.W, Key.LeftShift);
            yield return Wait(1.5f);
            Assert.AreEqual(Stance.Standing, wren.Stance, "she still sneaks");
            Assert.Greater(wren.Speed, Runs);
        }
    }
}
