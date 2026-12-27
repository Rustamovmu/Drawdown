using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>From the first evening on she has a pistol and a knife, and whoever plays finds out how to draw them.</summary>
    public class WhatSheStartsWithTests : PlayedStory
    {
        Armed armed;

        Weapon Hers(Weapon.Kind kind) => armed.Rack.Single(w => w.Is == kind && w.Made == Weapon.Make.Plain);

        IEnumerator Evening()
        {
            yield return Begin();
            armed = wren.GetComponent<Armed>();
        }

        [UnityTest]
        public IEnumerator SheHasALoadedPistolAndAKnife()
        {
            yield return Evening();
            Assert.IsTrue(Hers(Weapon.Kind.Pistol).Hers, "she has no pistol");
            Assert.AreEqual(8, Hers(Weapon.Kind.Pistol).Loaded);
            Assert.GreaterOrEqual(Hers(Weapon.Kind.Pistol).Spare, 8);
            Assert.IsTrue(Hers(Weapon.Kind.Knife).Hers, "she has no knife");
            Assert.AreEqual(2, armed.Rack.Count(w => w.Hers), "everything else has to be found");
            Assert.IsNull(armed.InHand, "she walks about her own street with a gun in her hand");
            Assert.IsTrue(wren.GetComponent<RecorderCarrier>().Holding);
        }

        [UnityTest]
        public IEnumerator TheScreenSaysHowToDrawItUntilSheHas()
        {
            yield return Evening();
            yield return Until(() => Prompt() == "DRAW YOUR PISTOL", 4f, "nobody tells her that she has one");
            yield return Press(Key.X);
            Assert.AreSame(Hers(Weapon.Kind.Pistol), armed.InHand);
            yield return Press(Key.X);
            yield return Wait(1f);
            Assert.IsNull(armed.InHand);
            Assert.AreNotEqual("DRAW YOUR PISTOL", Prompt(), "she knows that by now");
        }

        [UnityTest]
        public IEnumerator SheChangesToTheKnifeAndBack()
        {
            yield return Evening();
            yield return Press(Key.X);
            yield return Press(Key.Digit2);
            Assert.AreSame(Hers(Weapon.Kind.Knife), armed.InHand);
            yield return Press(Key.Digit2);
            Assert.AreSame(Hers(Weapon.Kind.Pistol), armed.InHand);
        }

        [UnityTest]
        public IEnumerator WhoeverTakesAimDrawsIt()
        {
            yield return Evening();
            var mouse = InputSystem.AddDevice<Mouse>("Test mouse");
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
            yield return Wait(0.8f);
            Weapon inHand = armed.InHand;
            bool aiming = armed.Aiming;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
            InputSystem.RemoveDevice(mouse);
            Assert.AreSame(Hers(Weapon.Kind.Pistol), inHand);
            Assert.IsTrue(aiming, "she only holds it");
        }

        [UnityTest]
        public IEnumerator AnOlderEveningGetsThemToo()
        {
            yield return Continue(Story.Fact.MetOdell);
            armed = wren.GetComponent<Armed>();
            Assert.IsTrue(Hers(Weapon.Kind.Pistol).Hers && Hers(Weapon.Kind.Knife).Hers, "whoever plays on has nothing");
        }

        [UnityTest]
        public IEnumerator WhatSheHasShotStaysShot()
        {
            chapter.Continue(new SavedGame { happened = Story.Fact.MetOdell, weapons = new[] { new SavedGame.Arm { kind = Weapon.Kind.Pistol, loaded = 1, spare = 0 }, new SavedGame.Arm { kind = Weapon.Kind.Knife } } });
            yield return Wait(0.2f);
            armed = wren.GetComponent<Armed>();
            Assert.AreEqual(1, Hers(Weapon.Kind.Pistol).Loaded);
            Assert.AreEqual(0, Hers(Weapon.Kind.Pistol).Spare);
        }

        [UnityTest]
        public IEnumerator WithThatPistolSheCanEndOneOfThem()
        {
            yield return Continue(Story.Fact.MetOdell);
            armed = wren.GetComponent<Armed>();
            var one = Object.FindObjectsByType<Drowned>(FindObjectsSortMode.None).Single(d => d.name == "The Drowned 1");
            Vector3 at = one.transform.position;
            Put(at + Vector3.back * 7f + Vector3.up * 0.3f, 0f);
            yield return Wait(0.3f);
            yield return Press(Key.X);
            wren.GetComponent<PlayerInputReader>().enabled = false; // the test takes aim
            int shots = 0;
            armed.Fired += (_, __) => shots++;
            for (int i = 0; i < 30 * 8 && !one.Dead; i++)
            {
                Vector3 eye = wren.transform.position + Vector3.up * 1.5f;
                armed.Point(true, eye, one.transform.position + Vector3.up * 1.2f - eye);
                wren.Tick(Vector2.zero, false, false, 0f, Step);
                armed.Trigger();
                yield return null;
            }
            Assert.IsTrue(one.Dead, "it still stands after " + shots + " shots");
            Assert.LessOrEqual(shots, 5);
        }

        [UnityTest]
        public IEnumerator SheCanAlsoDrawItWhenTheEveningGoesOn()
        {
            chapter.Continue(new SavedGame { happened = Story.Fact.MetOdell, weapons = new[] { new SavedGame.Arm { kind = Weapon.Kind.Pistol, loaded = 3, spare = 6 }, new SavedGame.Arm { kind = Weapon.Kind.Knife } } });
            yield return Until(() => chapter.Now == Chapter.Part.Playing, 5f, "it does not go on");
            yield return Wait(1f);
            yield return Press(Key.X);
            yield return Wait(0.3f);
            Assert.IsNotNull(wren.GetComponent<Armed>().InHand, "she has it, and cannot get at it");
            Assert.AreEqual(Weapon.Kind.Pistol, wren.GetComponent<Armed>().InHand.Is);
        }
    }
}
