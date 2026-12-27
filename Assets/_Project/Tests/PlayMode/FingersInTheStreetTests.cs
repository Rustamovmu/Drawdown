using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Fact = Drawdown.Story.Fact;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Drawdown.Tests
{
    /// <summary>The same street, played with thumbs on glass.</summary>
    public class FingersInTheStreetTests : PlayedStory
    {
        static readonly string[] OnPagesOfTheirOwn = { "Keys", "How to drive", "Ten digits", "Put it away" };

        /// <summary>A screen of 16 to 9, a long phone, and a tablet.</summary>
        static readonly Vector2[] Screens = { new Vector2(1600f, 900f), new Vector2(1951f, 900f), new Vector2(1600f, 1200f) };

        Touchscreen glass;
        FingerScreen fingers;
        Mouse mouse;
        readonly Dictionary<int, Vector2> lies = new Dictionary<int, Vector2>();

        [UnitySetUp]
        public IEnumerator Unfold()
        {
            glass = InputSystem.AddDevice<Touchscreen>("Test glass");
            lies.Clear();
            fingers = Object.FindFirstObjectByType<FingerScreen>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator PutAway()
        {
            InputSystem.RemoveDevice(glass);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            mouse = null;
            yield return Press(Key.LeftArrow); // the next test begins with keys again
        }

        // ---- fingers ----

        Vector2 Whole => new Vector2(Screen.width, Screen.height);

        void Say(int id, TouchPhase phase, Vector2 at, Vector2 by) =>
            InputSystem.QueueStateEvent(glass, new TouchState { touchId = id, phase = phase, position = at, delta = by });

        void Down(int id, Vector2 at)
        {
            lies[id] = at;
            Say(id, TouchPhase.Began, at, Vector2.zero);
        }

        void Drag(int id, Vector2 to)
        {
            Say(id, TouchPhase.Moved, to, to - lies[id]);
            lies[id] = to;
        }

        void Up(int id)
        {
            Say(id, TouchPhase.Ended, lies[id], Vector2.zero);
            lies.Remove(id);
        }

        IEnumerator Touch(Vector2 at)
        {
            Down(9, at);
            yield return null;
            yield return null;
            Up(9);
            yield return null;
            yield return null;
        }

        Vector2 Of(FingerKey key)
        {
            Assert.IsTrue(fingers.Plan.Any(b => b.Key == key), "there is no button for " + key + ", only " + string.Join(" ", fingers.Plan.Select(b => b.Key)));
            return fingers.At(fingers.Plan.First(b => b.Key == key));
        }

        IEnumerator Touch(FingerKey key) => Touch(Of(key));

        /// <summary>The middle of the stick, and so far beside it in shares of the way to its ring.</summary>
        Vector2 Stick(float right = 0f, float up = 0f) => (fingers.Stick.Middle + new Vector2(right, up) * ThumbStick.Reach) * fingers.Scale;

        Vector2 RunningFigure => fingers.Stick.Sign * fingers.Scale;

        /// <summary>Whether the rest of the game is told that this one is held down.</summary>
        static bool Pressed(string control) => ((ButtonControl)InputSystem.GetDevice<FingerPad>()[control]).isPressed;

        /// <summary>Which way the rest of the game is told to go.</summary>
        static Vector2 Told() => ((Vector2Control)InputSystem.GetDevice<FingerPad>()["move"]).ReadValue();

        /// <summary>In the middle of what is written there.</summary>
        static Vector2 Written(string words)
        {
            var line = Object.FindObjectsByType<HandLettering>(FindObjectsSortMode.None).FirstOrDefault(l => l.Words.StartsWith(words) && l.GetComponentInParent<CanvasGroup>().alpha > 0.9f);
            Assert.IsNotNull(line, words + " is not on the screen");
            return line.rectTransform.TransformPoint(line.rectTransform.rect.center);
        }

        static Vector2 WhereItBegins(string words)
        {
            var line = Object.FindObjectsByType<HandLettering>(FindObjectsSortMode.None).First(l => l.Words.StartsWith(words) && l.GetComponentInParent<CanvasGroup>().alpha > 0.9f);
            return line.rectTransform.TransformPoint(new Vector2(line.rectTransform.rect.xMin, line.rectTransform.rect.center.y));
        }

        /// <summary>Playing, with the buttons on the glass.</summary>
        IEnumerator Playing()
        {
            yield return Begin();
            yield return Wait(1.6f);
            yield return Touch(Whole * new Vector2(0.6f, 0.6f));
            yield return Wait(0.5f);
            Assert.IsTrue(fingers.Shown, "nothing to touch");
        }

        static float Yaw => Camera.main.transform.eulerAngles.y;

        // ---- when they are there ----

        [UnityTest]
        public IEnumerator TheButtonsComeWithTheFirstTouchAndGoWithTheFirstKey()
        {
            yield return Begin();
            yield return Wait(1f);
            Assert.IsFalse(Fingers.On);
            Assert.IsFalse(fingers.Shown, "buttons, although somebody plays with keys");
            yield return Touch(Whole * new Vector2(0.6f, 0.6f));
            yield return Wait(0.5f);
            Assert.IsTrue(Fingers.On);
            Assert.IsTrue(fingers.Shown);
            Assert.IsTrue(Choices.Large, "small letters on a small screen");
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            yield return Press(Key.W);
            yield return Wait(0.5f);
            Assert.IsFalse(Fingers.On);
            Assert.IsFalse(fingers.Shown, "they stay although nobody touches them");
            Assert.IsFalse(Choices.Large);
        }

        [UnityTest]
        public IEnumerator TheyAreGoneWhileSheReadsTheMapOrTheEveningIsStopped()
        {
            yield return Playing();
            yield return Touch(FingerKey.Stop);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsTrue(chapter.Paused);
            Assert.IsFalse(fingers.Shown);
            var list = Object.FindFirstObjectByType<SignList>();
            Assert.IsNull(list.GetComponentInChildren<KeyList>(), "keys, for somebody who has none");
            string[] onThePage = list.GetComponentsInChildren<HandLettering>().Select(l => l.Words).ToArray();
            foreach (var (_, does) in SignList.Lines) CollectionAssert.Contains(onThePage, does);
            var known = SignList.Lines.Select(l => l.sign).ToArray();
            foreach (var sign in new[] { FingerSign.Walk, FingerSign.Run, FingerSign.Record, FingerSign.Play, FingerSign.Punch, FingerSign.Shoot, FingerSign.Map, FingerSign.Change, FingerSign.Throw }) CollectionAssert.Contains(known, sign);
        }

        /// <summary>A thumb that lands beside the stick and pulls inwards would go back on most phones, and stop the evening in the middle of a chase.</summary>
        [UnityTest]
        public IEnumerator TheEdgesOfTheGlassAreHersWhileSheWalksAndThePhonesDuringAPause()
        {
            Assert.IsFalse(Phone.KeepsEdges, "on the first page");
            yield return Playing();
            Assert.IsTrue(Phone.KeepsEdges);
            yield return Touch(FingerKey.Stop);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsTrue(chapter.Paused);
            Assert.IsFalse(Phone.KeepsEdges, "and how does one go back from here");
            yield return Touch(Written("GO ON"));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsFalse(chapter.Paused);
            Assert.IsTrue(Phone.KeepsEdges, "after the pause");
            yield return Press(Key.W);
            Assert.IsFalse(Phone.KeepsEdges, "for somebody who plays with keys");
        }

        /// <summary>The first thumb on a real phone came down a hair to the left of the word, and nothing happened.</summary>
        [UnityTest]
        public IEnumerator AThumbJustBesideTheFirstLetterStillMeansTheWord()
        {
            yield return Playing();
            yield return Touch(FingerKey.Stop);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Touch(WhereItBegins("SETTINGS") + Vector2.left * (12f * fingers.Scale));
            yield return new WaitForSecondsRealtime(0.4f);
            Written("BRIGHTNESS");
        }

        // ---- the thumbs ----

        [UnityTest]
        public IEnumerator TheLeftThumbWalksAndPastTheRingSheRuns()
        {
            yield return Playing();
            float yaw = Yaw, pitch = Camera.main.transform.eulerAngles.x;
            Vector3 from = wren.transform.position;
            Down(1, Stick());
            yield return null;
            Drag(1, Stick(0f, 0.8f));
            yield return Wait(1.2f);
            float walks = wren.Speed;
            Assert.Greater(walks, 0.8f, "she does not walk");
            Assert.Greater(Vector3.Dot(wren.transform.position - from, Camera.main.transform.forward), 0.5f, "not the way she looks");
            Assert.AreEqual(yaw, Yaw, 1f, "the thumb for walking turns the camera");
            Assert.AreEqual(0f, Mathf.DeltaAngle(pitch, Camera.main.transform.eulerAngles.x), 2.5f, "the thumb for walking tilts the camera");
            Drag(1, Stick(0f, 1.2f));
            yield return Wait(1f);
            Assert.Greater(wren.Speed, walks * 1.4f, "she does not run");
            Up(1);
            yield return Wait(0.8f);
            Assert.Less(wren.Speed, 0.1f, "she does not stop");
        }

        [UnityTest]
        public IEnumerator TheStickStaysInItsPlaceAndTheRestOfTheGlassLooksRound()
        {
            yield return Playing();
            var ring = (RectTransform)GameObject.Find("Ring of the stick").transform;
            Rect rests = Box(ring);
            foreach (Vector2 at in new[] { Stick(0.5f, 0.5f), Stick(-0.8f, -0.6f), Stick(1.2f, 0.2f) })
            {
                Down(1, at);
                yield return null;
                Drag(1, at + new Vector2(60f, 40f) * fingers.Scale);
                yield return null;
                yield return null;
                Assert.AreEqual(rests, Box(ring), "it has moved");
                Up(1);
                yield return Wait(0.3f);
            }
            float yaw = Yaw;
            Vector3 stood = wren.transform.position;
            Vector2 left = Whole * new Vector2(0.3f, 0.62f);
            Down(1, left);
            for (int i = 1; i <= 8; i++)
            {
                Drag(1, left + Vector2.right * (20f * i * fingers.Scale));
                yield return null;
            }
            Up(1);
            yield return Wait(0.4f);
            Assert.Greater(Mathf.DeltaAngle(yaw, Yaw), 15f, "a thumb on the left cannot look round");
            Assert.Less(Vector3.Distance(stood, wren.transform.position), 0.3f, "she walks although nobody touched the stick");
        }

        [UnityTest]
        public IEnumerator TheRightThumbLooksRoundAlsoWhileSheWalks()
        {
            yield return Playing();
            float yaw = Yaw;
            Vector2 right = Whole * new Vector2(0.6f, 0.65f);
            Down(1, Stick());
            Down(2, right);
            yield return null;
            Drag(1, Stick(0f, 0.8f));
            for (int i = 1; i <= 10; i++)
            {
                Drag(2, right + Vector2.right * (20f * i * fingers.Scale));
                yield return null;
            }
            yield return Wait(0.6f);
            float turned = Mathf.DeltaAngle(yaw, Yaw);
            Assert.That(turned, Is.InRange(25f, 60f), "two hundred units are a small turn");
            Assert.Greater(wren.Speed, 0.8f, "she stopped walking");
            Up(1);
            Up(2);
            yield return Wait(0.3f);
            Assert.AreEqual(turned, Mathf.DeltaAngle(yaw, Yaw), 2f, "it turns on by itself");
        }

        // ---- the view goes with her ----

        /// <summary>In the middle of the road, with nothing before her or behind her.</summary>
        IEnumerator OnTheRoad()
        {
            yield return Playing();
            Put(new Vector3(0f, 0.3f, 8f), 0f);
            wren.GetComponent<PlayerInputReader>().LookAlong(0f);
            yield return Wait(0.6f);
        }

        /// <summary>Round her, without the little that the picture itself lags behind.</summary>
        static float Orbit => Object.FindFirstObjectByType<AimCamera>().GetComponent<Unity.Cinemachine.CinemachineOrbitalFollow>().HorizontalAxis.Value;

        float SheFaces => Mathf.Abs(Mathf.DeltaAngle(Yaw, wren.transform.eulerAngles.y));

        [UnityTest]
        public IEnumerator PulledBackSheTurnsRoundAndTheViewComesBehindHerOnce()
        {
            yield return OnTheRoad();
            Vector3 from = wren.transform.position;
            Down(1, Stick());
            yield return null;
            Drag(1, Stick(0f, -0.8f));
            yield return Wait(1f);
            Assert.AreEqual(180f, Mathf.Abs(Yaw), 8f, "one looks her in the face");
            Assert.Less(SheFaces, 12f, "she does not look where the picture looks");
            yield return Wait(1.6f);
            Assert.AreEqual(180f, Mathf.Abs(Yaw), 5f, "it goes on turning");
            Vector3 went = wren.transform.position - from;
            Assert.Less(went.z, -2f, "she does not walk back");
            Assert.Less(Mathf.Abs(went.x), 0.8f, "she walks in a bow");
            Up(1);
            yield return Wait(0.4f);
            Down(1, Stick());
            yield return null;
            Drag(1, Stick(0f, 0.8f));
            yield return Wait(0.8f);
            Assert.AreEqual(180f, Mathf.Abs(Yaw), 5f, "ahead is somewhere else now");
            Up(1);
        }

        [UnityTest]
        public IEnumerator ToTheSideTheViewTurnsWithHer([Values(-1f, 1f)] float side)
        {
            yield return OnTheRoad();
            Down(1, Stick());
            yield return null;
            Drag(1, Stick(0.8f * side));
            yield return Wait(0.8f);
            Up(1);
            yield return Wait(0.3f);
            Assert.That(side * Mathf.DeltaAngle(0f, Yaw), Is.InRange(55f, 150f), "one does not see where she goes");
            Assert.Less(SheFaces, 50f);
        }

        [UnityTest]
        public IEnumerator WhileSheAimsTheStickStepsAsideAndTheSightStaysWhereItIs()
        {
            yield return OnTheRoad();
            yield return Touch(FingerKey.Draw);
            yield return Wait(1f);
            yield return Touch(FingerKey.Aim);
            yield return Wait(0.8f);
            float yaw = Yaw;
            foreach (Vector2 way in new[] { Vector2.left, Vector2.right, Vector2.down })
            {
                Vector3 from = wren.transform.position;
                Down(1, Stick());
                yield return null;
                Drag(1, Stick(way.x * 0.8f, way.y * 0.8f));
                yield return Wait(0.7f);
                Up(1);
                yield return Wait(0.3f);
                Vector3 went = Quaternion.Euler(0f, -yaw, 0f) * (wren.transform.position - from);
                Assert.Greater(Vector2.Dot(new Vector2(went.x, went.z), way), 0.6f, "she does not go " + way);
                Assert.AreEqual(0f, Mathf.DeltaAngle(yaw, Yaw), 1f, "the sight has gone away with " + way);
                Assert.Less(SheFaces, 12f, "she has turned away from what she aims at");
            }
        }

        [UnityTest]
        public IEnumerator WithKeysTheMouseAloneTurnsTheView()
        {
            yield return Begin();
            Put(new Vector3(0f, 0.3f, 8f), 0f);
            wren.GetComponent<PlayerInputReader>().LookAlong(0f);
            yield return Wait(0.6f);
            foreach (Key key in new[] { Key.A, Key.S })
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return Wait(0.9f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Wait(0.2f);
                Assert.AreEqual(0f, Orbit, 0.5f, "somebody else holds the mouse");
            }
        }

        [UnityTest]
        public IEnumerator SlidUpToTheRunningFigureSheRunsOnUntilTheStickIsTouched()
        {
            yield return Playing();
            Down(1, Stick());
            yield return null;
            Drag(1, Stick(0f, 0.8f));
            yield return Wait(1f);
            float walks = wren.Speed;
            Drag(1, Stick(0f, 1.2f));
            yield return Wait(0.2f);
            Assert.IsTrue(GameObject.Find("Runs on") != null, "nobody shows where to");
            Drag(1, RunningFigure);
            yield return Wait(0.5f);
            Up(1);
            yield return Wait(1.2f);
            Assert.Greater(wren.Speed, walks * 1.4f, "she has stopped");
            yield return Touch(Stick());
            yield return Wait(0.8f);
            Assert.Less(wren.Speed, 0.1f, "nobody can stop her");
            Down(1, Stick());
            yield return null;
            Drag(1, Stick(0f, 1.2f));
            yield return Wait(0.3f);
            Drag(1, RunningFigure);
            yield return null;
            Up(1);
            yield return Wait(0.9f);
            Assert.Less(wren.Speed, 0.1f, "she runs on although the thumb only slipped");
        }

        [UnityTest]
        public IEnumerator SheRunsOnThroughNoList()
        {
            yield return Playing();
            Down(1, Stick());
            yield return null;
            Drag(1, Stick(0f, 1.2f));
            yield return null;
            Drag(1, RunningFigure);
            yield return Wait(0.5f);
            Up(1);
            yield return Wait(0.3f);
            Assert.IsTrue(fingers.Stick.RunsOn);
            yield return Touch(FingerKey.Stop);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Touch(Written("GO ON"));
            yield return Wait(1f);
            Assert.IsFalse(fingers.Stick.RunsOn);
            Assert.Less(wren.Speed, 0.1f, "she runs away as soon as somebody goes on");
        }

        // ---- the buttons ----

        [UnityTest]
        public IEnumerator EachButtonDoesWhatItShows()
        {
            yield return Playing();
            var fists = wren.GetComponent<Fists>();
            var thrown = new List<Fists.Move>();
            fists.Threw += thrown.Add;
            for (int i = 1; i <= 4; i++)
            {
                yield return Touch(FingerKey.Strike);
                yield return Wait(0.7f);
                Assert.AreEqual(i, thrown.Count, "one touch is one blow");
            }
            CollectionAssert.AreEqual(new[] { Fists.Move.Jab, Fists.Move.Cross, Fists.Move.Kick, Fists.Move.Jab }, thrown, "one button for all of it");
            yield return Touch(FingerKey.Sneak);
            yield return Wait(0.3f);
            Assert.AreEqual(Stance.Crouching, wren.Stance);
            yield return Touch(FingerKey.Sneak);
            yield return Wait(0.3f);
            Assert.AreEqual(Stance.Standing, wren.Stance);
            bool lit = Torch.Hers.On;
            yield return Touch(FingerKey.Torch);
            Assert.AreNotEqual(lit, Torch.Hers.On);
            Down(3, Of(FingerKey.Jump));
            yield return Wait(0.2f);
            Assert.IsTrue(wren.Airborne || wren.Doing == PlayerMotor.Act.Climbing, "she does not jump");
            Up(3);
        }

        [UnityTest]
        public IEnumerator SheRecordsForAsLongAsTheThumbStaysThereAndCanLookRoundMeanwhile()
        {
            yield return Playing();
            Assert.IsFalse(fingers.Plan.Any(b => b.Key == FingerKey.Play), "there is nothing to play");
            Vector2 at = Of(FingerKey.Record);
            float yaw = Yaw;
            Down(2, at);
            yield return Wait(0.5f);
            Assert.AreEqual(TapeRecorder.State.Recording, recorder.Mode);
            for (int i = 1; i <= 8; i++)
            {
                Drag(2, at + Vector2.left * (25f * i * fingers.Scale));
                yield return null;
            }
            yield return Wait(0.6f);
            Assert.AreEqual(TapeRecorder.State.Recording, recorder.Mode, "it stops when the thumb slips");
            Assert.Less(Mathf.DeltaAngle(yaw, Yaw), -15f, "and she cannot turn to what she records");
            Up(2);
            yield return Wait(0.2f);
            Assert.AreEqual(TapeRecorder.State.Stopped, recorder.Mode);
            yield return Touch(FingerKey.Play);
            yield return Wait(0.1f);
            Assert.AreEqual(TapeRecorder.State.Playing, recorder.Mode);
            Assert.AreEqual(FingerSign.StopTape, fingers.Plan.Single(b => b.Key == FingerKey.Play).Sign);
            int tape = recorder.Selected;
            yield return Touch(Middle("Tape"));
            Assert.AreNotEqual(tape, recorder.Selected, "the cassette can be touched for the next one");
        }

        [UnityTest]
        public IEnumerator ATapPutsTheRecorderDownAndHoldingThrowsIt()
        {
            yield return Playing();
            var carrier = wren.GetComponent<RecorderCarrier>();
            FingerSign Shows() => fingers.Plan.Single(b => b.Key == FingerKey.PutDown).Sign;
            Vector2 at = Of(FingerKey.PutDown);
            yield return Touch(at);
            yield return Wait(0.3f);
            Assert.IsFalse(carrier.Holding || carrier.InFlight, "she still has it");
            Assert.Less(Vector3.Distance(carrier.Recorder.transform.position, wren.transform.position), 1.5f);
            Assert.AreEqual(FingerSign.PickUp, Shows());
            yield return Touch(at);
            yield return Wait(0.2f);
            Assert.IsTrue(carrier.Holding, "she does not pick it up");
            Down(2, at);
            yield return Wait(0.6f);
            Assert.IsTrue(carrier.Holding, "it is let go when the thumb lets go");
            Assert.AreEqual(FingerSign.Throw, Shows(), "nobody can see what will happen");
            Up(2);
            yield return Wait(0.5f);
            Assert.IsTrue(carrier.InFlight, "she does not throw it");
            yield return Until(() => !carrier.InFlight, 5f, "it never lands");
            Assert.Greater(Vector3.Distance(carrier.Recorder.transform.position, wren.transform.position), 2.5f, "it fell at her feet");
        }

        /// <summary>A broad thumb can be two touches, a finger's width apart.</summary>
        [UnityTest]
        public IEnumerator ABroadThumbStillDoesOneThing()
        {
            yield return Playing();
            IEnumerator Broad(FingerKey key)
            {
                Vector2 at = Of(key), beside = at + new Vector2(24f, 6f) * fingers.Scale;
                Down(2, at);
                yield return null;
                Down(3, beside);
                yield return null;
                yield return null;
                Up(2);
                yield return null;
                yield return null;
                Up(3);
                yield return null;
                yield return null;
            }
            var carrier = wren.GetComponent<RecorderCarrier>();
            yield return Broad(FingerKey.PutDown);
            yield return Wait(0.3f);
            Assert.IsFalse(carrier.Holding || carrier.InFlight, "put down and picked up again");
            yield return Broad(FingerKey.PutDown);
            yield return Wait(0.3f);
            Assert.IsTrue(carrier.Holding, "picked up and put down again");

            var told = new List<string>();
            string[] both = { "strike", "kick" };
            for (int i = 0; i < 3; i++)
            {
                var before = both.Select(Pressed).ToArray();
                IEnumerator broad = Broad(FingerKey.Strike);
                while (broad.MoveNext())
                {
                    yield return broad.Current;
                    for (int k = 0; k < both.Length; k++)
                    {
                        bool now = Pressed(both[k]);
                        if (now && !before[k]) told.Add(both[k]);
                        before[k] = now;
                    }
                }
                yield return Wait(0.7f);
            }
            CollectionAssert.AreEqual(new[] { "strike", "strike", "kick" }, told);
        }

        static Vector2 Middle(string name)
        {
            var box = (RectTransform)GameObject.Find(name).transform;
            return box.TransformPoint(box.rect.center);
        }

        // ---- several at once ----

        /// <summary>How often each button has gone down, whoever or whatever pressed it, and how often a list was told of a touch.</summary>
        class Presses : MonoBehaviour
        {
            readonly Dictionary<FingerKey, int> many = new Dictionary<FingerKey, int>();
            public int Taps { get; private set; }
            public int this[FingerKey key] => many.TryGetValue(key, out int n) ? n : 0;
            public override string ToString() => string.Join(", ", many.Select(m => m.Key + " " + m.Value));

            void LateUpdate()
            {
                if (Fingers.Tapped) Taps++;
                foreach (ButtonControl one in InputSystem.GetDevice<FingerPad>().allControls.OfType<ButtonControl>())
                    if (System.Enum.TryParse(one.name, true, out FingerKey key) && one.wasPressedThisFrame) many[key] = this[key] + 1;
            }
        }

        static Presses Counted() => new GameObject("Counts").AddComponent<Presses>();

        IEnumerator Walk(int thumb)
        {
            Down(thumb, Stick());
            yield return null;
            Drag(thumb, Stick(0f, 0.8f));
            yield return Wait(0.3f);
        }

        /// <summary>The first real hands found everything pressing itself: a touch that has ended stays in its place until another one needs it, and only the last of them was remembered.</summary>
        [UnityTest]
        public IEnumerator WhatIsTouchedOnceHappensOnceAlsoWithBothThumbs()
        {
            yield return Playing();
            Presses presses = Counted();
            yield return Walk(1);
            Down(2, Of(FingerKey.Jump));
            yield return Wait(0.1f);
            Up(2);
            yield return Wait(0.2f);
            Up(1);
            yield return Wait(2f);
            Assert.AreEqual(1, presses[FingerKey.Jump], "she goes on jumping by herself: " + presses);
            Assert.AreEqual(2, presses.Taps, "one for each thumb");
            Assert.IsEmpty(Fingers.Now, "nobody touches it any more");
        }

        [UnityTest]
        public IEnumerator FiveFingersAtOnceAndEachButtonGoesDownOnce()
        {
            yield return Playing();
            Presses presses = Counted();
            FingerKey[] keys = { FingerKey.Jump, FingerKey.Record, FingerKey.Sneak, FingerKey.Torch, FingerKey.Draw };
            Vector2[] at = keys.Select(Of).ToArray();
            for (int i = 0; i < keys.Length; i++)
            {
                Down(i + 1, at[i]);
                yield return null;
            }
            yield return Wait(0.2f);
            foreach (int i in new[] { 2, 0, 4, 1, 3 })
            {
                Up(i + 1);
                yield return null;
            }
            yield return Wait(2f);
            foreach (FingerKey key in keys) Assert.AreEqual(1, presses[key], key + ", of all: " + presses);
            Assert.IsEmpty(Fingers.Now, "nobody touches it any more");
            yield return Touch(FingerKey.Jump);
            yield return Wait(1f);
            Assert.AreEqual(2, presses[FingerKey.Jump], "the next touch wakes the old ones: " + presses);
            foreach (FingerKey key in keys.Skip(1)) Assert.AreEqual(1, presses[key], key + " was woken by the next touch, of all: " + presses);
        }

        /// <summary>A phone gives the number of a finger that has gone to the next one, and a tap can be over before the next picture.</summary>
        [UnityTest]
        public IEnumerator NoTapIsTooQuick()
        {
            yield return Playing();
            Presses presses = Counted();
            Vector2 at = Of(FingerKey.Torch);
            for (int i = 0; i < 4; i++)
            {
                Down(1, at);
                Up(1);
                yield return Wait(0.15f);
            }
            Assert.AreEqual(4, presses[FingerKey.Torch], "taps that were over at once");
            Down(1, at);
            yield return Wait(0.1f);
            Up(1);
            Down(1, at);
            yield return Wait(0.1f);
            Up(1);
            yield return Wait(0.3f);
            Assert.AreEqual(6, presses[FingerKey.Torch], "down again in the same picture");
            Down(1, at);
            yield return Wait(0.1f);
            Up(1);
            Down(1, at);
            Up(1);
            yield return Wait(0.3f);
            Assert.AreEqual(8, presses[FingerKey.Torch], "down and up again in the same picture");
        }

        /// <summary>Five fingers come and go wherever they like, also on buttons that others hold, also on the stick and on nothing.</summary>
        [UnityTest]
        public IEnumerator HoweverWildlySomebodyPlaysNothingIsPressedThatNobodyTouched()
        {
            yield return Playing();
            Presses presses = Counted();
            FingerKey[] keys = { FingerKey.Jump, FingerKey.Record, FingerKey.Sneak, FingerKey.Torch };
            Vector2[] places = keys.Select(Of).Concat(new[] { Stick(0.2f, 0.4f), Whole * new Vector2(0.6f, 0.65f) }).ToArray();
            var dice = new System.Random(1987);
            var on = new Dictionary<int, int>();
            var wanted = new int[places.Length];
            var inThisPicture = new HashSet<int>();
            int touches = 0;
            for (int i = 0; i < 400; i++)
            {
                int finger = dice.Next(1, 6);
                bool goes = on.TryGetValue(finger, out int place);
                if (!goes) place = dice.Next(places.Length);
                if (!inThisPicture.Add(place) || dice.Next(3) == 0) // two things at once, but not on the same button: nobody could say which was first
                {
                    yield return null;
                    inThisPicture.Clear();
                    inThisPicture.Add(place);
                }
                if (goes)
                {
                    on.Remove(finger);
                    Up(finger);
                    continue;
                }
                if (!on.ContainsValue(place)) wanted[place]++;
                on[finger] = place;
                Down(finger, places[place]);
                touches++;
            }
            yield return null;
            foreach (int finger in on.Keys.ToArray()) Up(finger);
            yield return Wait(1f);
            for (int i = 0; i < keys.Length; i++) Assert.AreEqual(wanted[i], presses[keys[i]], keys[i] + " after " + touches + " touches, of all: " + presses);
            Assert.IsEmpty(Fingers.Now, "nobody touches it any more");
        }

        /// <summary>When a picture takes long, more than one tap can fall into it.</summary>
        [UnityTest]
        public IEnumerator TapsWhileThePictureStandsStillAreNotLost()
        {
            yield return Playing();
            Presses presses = Counted();
            FingerKey[] keys = { FingerKey.Torch, FingerKey.Sneak, FingerKey.Record };
            Vector2[] at = keys.Select(Of).ToArray();
            for (int i = 0; i < keys.Length; i++)
            {
                Down(1, at[i]);
                Up(1);
            }
            yield return Wait(1f);
            foreach (FingerKey key in keys) Assert.AreEqual(1, presses[key], key + ", of all: " + presses);
        }

        /// <summary>A broad thumb can be two touches for the glass.</summary>
        [UnityTest]
        public IEnumerator TwoFingersOnOneButtonAreOnePressUntilBothHaveGone()
        {
            yield return Playing();
            Presses presses = Counted();
            Vector2 at = Of(FingerKey.Jump);
            Down(1, at);
            yield return Wait(0.1f);
            Down(2, at + Vector2.one * (12f * fingers.Scale));
            yield return Wait(0.2f);
            Up(1);
            yield return Wait(0.2f);
            Assert.AreEqual(1, presses[FingerKey.Jump], "one of them still lies there");
            Up(2);
            yield return Wait(1f);
            Assert.AreEqual(1, presses[FingerKey.Jump], "both have gone");
            yield return Touch(at);
            yield return Wait(0.3f);
            Assert.AreEqual(2, presses[FingerKey.Jump], "and here is the next one");
        }

        [UnityTest]
        public IEnumerator WhoeverFightsWithBothThumbsIsHeardEachTime()
        {
            yield return Playing();
            Presses presses = Counted();
            var struggle = wren.GetComponent<Struggle>();
            Assert.IsTrue(struggle.Seize(new Hand()));
            yield return Wait(0.1f);
            Vector2 left = Whole * new Vector2(0.2f, 0.4f), right = Whole * new Vector2(0.7f, 0.5f);
            Down(1, left);
            yield return Wait(0.1f);
            Down(2, right);
            yield return Wait(0.1f);
            Up(1);
            yield return Wait(0.1f);
            Down(1, left);
            yield return Wait(0.1f);
            Up(2);
            yield return Wait(0.1f);
            Down(2, right);
            yield return Wait(0.1f);
            Assert.AreEqual(4, presses[FingerKey.Strike], "the one comes down before the other has gone");
            Assert.Greater(struggle.Share, 0.5f);
            Up(1);
            Up(2);
            yield return Wait(0.3f);
            Assert.AreEqual(4, presses[FingerKey.Strike], "nobody fights any more");
            struggle.Over();
        }

        [UnityTest]
        public IEnumerator AListIsNotTouchedByFingersThatHaveGone()
        {
            yield return Playing();
            Vector2 pause = Of(FingerKey.Stop), jump = Of(FingerKey.Jump);
            yield return Touch(pause);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsTrue(chapter.Paused);
            Vector2 on = Written("GO ON");
            yield return Touch(on);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsFalse(chapter.Paused);
            yield return Wait(0.5f);
            Presses presses = Counted();
            Down(1, on);
            Down(2, jump);
            yield return null;
            Down(3, pause);
            yield return null;
            yield return null;
            for (int i = 1; i <= 3; i++)
            {
                Up(i);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsTrue(chapter.Paused, "it goes on by itself");
            Assert.LessOrEqual(presses.Taps, 3);
            yield return Touch(on);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsFalse(chapter.Paused, "and nobody can go on");
        }

        [UnityTest]
        public IEnumerator SheDrawsWhileSheWalksAndEveryTouchIsAShot()
        {
            yield return Playing();
            var armed = wren.GetComponent<Armed>();
            yield return Walk(1);
            Down(2, Of(FingerKey.Draw));
            yield return Wait(0.1f);
            Up(2);
            yield return Wait(0.6f);
            Up(1);
            yield return Wait(1f);
            Assert.IsNotNull(armed.InHand, "she has put it away again");
            int loaded = armed.InHand.Loaded;
            for (int i = 1; i <= 3; i++)
            {
                yield return Touch(FingerKey.Strike);
                yield return Wait(0.6f);
                Assert.AreEqual(loaded - i, armed.InHand != null ? armed.InHand.Loaded : -1, "after touch " + i);
            }
            yield return Wait(1f);
            Assert.AreEqual(loaded - 3, armed.InHand.Loaded, "it goes on shooting by itself");
        }

        /// <summary>What she gets for the seventh goes on for as long as the thumb lies there, and not one round longer.</summary>
        [UnityTest]
        public IEnumerator AnAutomaticFiresWhileTheThumbLiesThereAndStopsWithIt()
        {
            yield return Playing();
            var armed = wren.GetComponent<Armed>();
            Assert.IsTrue(armed.Earn(Weapon.Make.DrumGun));
            yield return Wait(0.8f);
            if (armed.InHand == null) yield return Touch(FingerKey.Draw);
            yield return Wait(0.8f);
            Assert.AreEqual(Weapon.Make.DrumGun, armed.InHand.Made);
            int loaded = armed.InHand.Loaded;
            yield return Walk(1);
            Down(2, Of(FingerKey.Strike));
            yield return Wait(1f);
            Assert.Less(armed.InHand.Loaded, loaded - 4, "it fires once and waits");
            Up(2);
            yield return Wait(0.15f);
            int left = armed.InHand.Loaded;
            yield return Wait(1.5f);
            Assert.AreEqual(left, armed.InHand.Loaded, "it goes on by itself while the other thumb walks");
            Up(1);
            yield return Touch(FingerKey.Strike);
            yield return Wait(0.6f);
            Assert.That(left - armed.InHand.Loaded, Is.InRange(1, 2), "a short touch is a short burst");
        }

        /// <summary>With something coming at her nobody looks for a second button first.</summary>
        [UnityTest]
        public IEnumerator OneTouchOnTheBigButtonShoots()
        {
            yield return Playing();
            var armed = wren.GetComponent<Armed>();
            var cross = Object.FindFirstObjectByType<AimMark>().GetComponentInParent<CanvasGroup>();
            float Away() => Vector3.Distance(Camera.main.transform.position, wren.transform.position + Vector3.up * 1.4f);
            yield return Touch(FingerKey.Draw);
            yield return Wait(1.2f);
            float before = Away();
            int loaded = armed.InHand.Loaded;
            yield return Touch(FingerKey.Strike);
            yield return Wait(0.5f);
            Assert.AreEqual(loaded - 1, armed.InHand.Loaded, "nothing happens");
            Assert.Greater(cross.alpha, 0.9f, "she cannot see where the next one goes");
            Assert.AreEqual(before, Away(), 0.3f, "the picture jumps with every shot"); // she stands beside the sight anyway
            yield return Touch(FingerKey.Strike);
            yield return Wait(0.1f);
            Assert.AreEqual(loaded - 2, armed.InHand.Loaded);
            yield return Wait(4f);
            Assert.That(cross.alpha, Is.InRange(0.5f, 0.85f), "she never lets it down, or there is nothing to aim with");
            Assert.AreEqual(before, Away(), 0.3f);
        }

        /// <summary>The button that shoots is also the one that chooses in a list, and one press is a shot now.</summary>
        [UnityTest]
        public IEnumerator TheClickThatClosesAListIsNoShot()
        {
            yield return Begin();
            yield return Wait(1.6f);
            yield return Press(Key.X);
            yield return Wait(1f);
            var armed = wren.GetComponent<Armed>();
            int loaded = armed.InHand.Loaded;
            yield return Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsTrue(chapter.Paused);
            mouse = InputSystem.AddDevice<Mouse>("Test mouse");
            Vector2 at = Written("GO ON");
            IEnumerator Click()
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left));
                for (int i = 0; i < 4; i++) yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
                yield return null;
            }
            yield return Click();
            Assert.IsFalse(chapter.Paused, "the click did not reach the list");
            yield return Wait(1.2f);
            Assert.AreEqual(loaded, armed.InHand.Loaded, "going on cost a round");
            yield return Click();
            yield return Wait(0.5f);
            Assert.AreEqual(loaded - 1, armed.InHand.Loaded, "and the next click does nothing");
        }

        [UnityTest]
        public IEnumerator SheDrawsAimsAndShootsWithThumbs()
        {
            yield return Playing();
            var armed = wren.GetComponent<Armed>();
            yield return Touch(FingerKey.Draw);
            yield return Wait(0.8f);
            Assert.IsNotNull(armed.InHand);
            yield return Wait(0.2f);
            Assert.AreEqual(FingerSign.Shoot, fingers.Plan.Single(b => b.Key == FingerKey.Strike).Sign);
            yield return Touch(FingerKey.Aim);
            yield return Wait(0.6f);
            Assert.IsTrue(armed.Aiming, "one touch, and she goes on aiming");
            int loaded = armed.InHand.Loaded;
            yield return Touch(FingerKey.Strike);
            yield return Wait(0.4f);
            Assert.AreEqual(loaded - 1, armed.InHand.Loaded);
            yield return Touch(FingerKey.Aim);
            yield return Wait(0.6f);
            Assert.IsFalse(armed.Aiming);
            Assert.IsFalse(fingers.Plan.Any(b => b.Key == FingerKey.Record), "nobody has to load after one shot");
            while (armed.InHand.Loaded > armed.InHand.Can.Holds / 2)
            {
                yield return Touch(FingerKey.Strike);
                yield return Wait(0.5f);
            }
            yield return Touch(FingerKey.Record);
            Assert.IsTrue(armed.Loading, "nobody can load");
            Assert.AreEqual(TapeRecorder.State.Stopped, recorder.Mode);
        }

        // ---- a thumb aims ----

        class Quarry : MonoBehaviour, ITakesAHit
        {
            public int Hits;
            public void Struck(Blow blow) => Hits++;
        }

        /// <summary>She turns to where nothing stands for so many metres, and the picture with her.</summary>
        IEnumerator LooksWhereItIsFree(float away)
        {
            Vector3 from = wren.transform.position + Vector3.up * 1.2f;
            float yaw = Enumerable.Range(0, 36).Select(i => i * 10f).First(y => !Physics.SphereCast(from, 0.9f, Quaternion.Euler(0f, y, 0f) * Vector3.forward, out _, away));
            Put(wren.transform.position, yaw);
            wren.GetComponent<PlayerInputReader>().LookAlong(yaw);
            yield return Wait(1f);
        }

        /// <summary>It stands so many degrees to the right of the middle of the picture, and so far from her.</summary>
        void Stand(Quarry it, float right, float away)
        {
            Transform eye = Camera.main.transform;
            Vector3 way = Quaternion.Euler(0f, eye.eulerAngles.y + right, 0f) * Vector3.forward;
            it.transform.position = new Vector3(eye.position.x, wren.transform.position.y + 0.8f, eye.position.z) + way * (away + 1.5f);
            Physics.SyncTransforms();
        }

        Quarry Tall()
        {
            var it = new GameObject("Quarry") { layer = Townsperson.Layer };
            var body = it.AddComponent<CapsuleCollider>();
            body.radius = 0.35f;
            body.height = 3.6f; // whether the picture looks up or down a little is not what this is about
            body.isTrigger = true;
            return it.AddComponent<Quarry>();
        }

        [UnityTest]
        public IEnumerator AThumbThatIsNearlyRightHitsAndTheSightGoesThere()
        {
            yield return Playing();
            var armed = wren.GetComponent<Armed>();
            yield return LooksWhereItIsFree(14f);
            yield return Touch(FingerKey.Draw);
            yield return Wait(1f);
            Quarry it = Tall();
            Stand(it, -3.5f, 9f); // to the left: when it goes up the picture comes over her right shoulder
            yield return Touch(FingerKey.Strike);
            yield return Wait(0.5f);
            Assert.AreEqual(1, it.Hits, "a thumb is not as exact as that");
            Assert.IsTrue(armed.OnTarget, "she looks past it");
            for (int i = 0; i < 3; i++)
            {
                Stand(it, i % 2 == 0 ? -5f : 5f, 9f);
                yield return Touch(FingerKey.Strike);
                yield return Wait(0.35f);
                Assert.AreEqual(i + 2, it.Hits, "it is up already, and this one goes past");
            }
            Object.Destroy(it.gameObject);
        }

        [UnityTest]
        public IEnumerator WhoeverPlaysWithKeysAimsAlone()
        {
            yield return Begin();
            yield return Wait(1.6f);
            var armed = wren.GetComponent<Armed>();
            yield return LooksWhereItIsFree(14f);
            yield return Press(Key.X);
            yield return Wait(1f);
            int loaded = armed.InHand.Loaded;
            Quarry it = Tall();
            Stand(it, -3.5f, 9f); // to the left: when it goes up the picture comes over her right shoulder
            mouse = InputSystem.AddDevice<Mouse>("Test mouse");
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Wait(0.6f);
            Assert.AreEqual(loaded - 1, armed.InHand.Loaded, "the test needs a shot");
            Assert.AreEqual(0, it.Hits, "somebody aims for her");
            Object.Destroy(it.gameObject);
        }

        /// <summary>What somebody says must not stand before what she aims at.</summary>
        [UnityTest]
        public IEnumerator WhatIsSaidLeavesRoomRoundTheSight()
        {
            yield return OnTheRoad();
            foreach (string name in new[] { "What people say", "Over the air" })
            {
                var words = (RectTransform)Object.FindObjectsByType<Placed>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(p => p.name == name).transform;
                const float whole = 900f; // a phone lying on its side has no more
                float from = -words.anchoredPosition.y + 45f * words.localScale.y;
                Assert.AreEqual(1f, words.anchorMin.y);
                Assert.Less(from, whole * 0.5f - 80f, name + " stands before the deer");
            }
        }

        /// <summary>Whoever has to shoot first to find out where she aims has missed already.</summary>
        [UnityTest]
        public IEnumerator WithAGunInHerHandTheSightIsThereAndSheStandsBesideIt()
        {
            yield return OnTheRoad();
            var sight = Object.FindFirstObjectByType<AimMark>();
            float Clear() => sight.GetComponentInParent<CanvasGroup>().alpha;
            Assert.AreEqual(0f, Clear(), "she has nothing to aim with");
            yield return Touch(FingerKey.Draw);
            yield return Wait(1.5f);
            Assert.IsFalse(wren.GetComponent<Armed>().Levelled);
            Assert.Greater(Clear(), 0.4f, "nobody knows where it would go");
            var body = wren.GetComponentInChildren<Animator>();
            foreach (var bone in new[] { HumanBodyBones.Head, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm })
                Assert.Less(Camera.main.WorldToViewportPoint(body.GetBoneTransform(bone).position).x, 0.485f, "her own " + bone + " is in the way");
            int loaded = wren.GetComponent<Armed>().InHand.Loaded;
            Quarry it = Tall();
            Stand(it, 0f, 9f);
            yield return Wait(0.6f);
            Assert.Greater(sight.color.r - sight.color.g, 0.35f, "it does not tell that a shot would hit");
            Assert.AreEqual(loaded, wren.GetComponent<Armed>().InHand.Loaded, "it shoots by itself");
            Object.Destroy(it.gameObject);
        }

        [UnityTest]
        public IEnumerator AShotFromTheHipDoesNotThrowThePictureAbout()
        {
            yield return OnTheRoad();
            yield return Touch(FingerKey.Draw);
            yield return Wait(1.5f);
            Vector3 stood = Camera.main.transform.position;
            float wide = Camera.main.fieldOfView;
            yield return Touch(FingerKey.Strike);
            yield return Wait(0.8f);
            Assert.IsTrue(wren.GetComponent<Armed>().Levelled);
            Assert.Less(Vector3.Distance(stood, Camera.main.transform.position), 0.45f, "it jumps forward with every shot");
            Assert.AreEqual(wide, Camera.main.fieldOfView, 4f);
            yield return Touch(FingerKey.Aim);
            yield return Wait(0.8f);
            Assert.Less(Camera.main.fieldOfView, wide - 5f, "whoever takes aim sees no better");
        }

        /// <summary>As in Special Forces Group 2, for whoever wants it. Until then no button ever presses itself.</summary>
        [UnityTest]
        public IEnumerator WhoeverWantsItOnlyHasToAimAndItShootsByItself()
        {
            yield return OnTheRoad();
            var armed = wren.GetComponent<Armed>();
            int shots = 0;
            armed.Fired += (_, _) => shots++;
            yield return Touch(FingerKey.Draw);
            yield return Wait(1f);
            Quarry it = Tall();
            Stand(it, 0f, 9f);
            yield return Wait(1.2f);
            Assert.AreEqual(0, shots, "nobody has asked for it");
            Choices.ShootsAlone = true;
            yield return Wait(1.6f);
            Assert.GreaterOrEqual(shots, 2);
            Assert.GreaterOrEqual(it.Hits, 2);
            Stand(it, 40f, 9f);
            yield return Wait(0.5f);
            int before = shots;
            yield return Wait(1.2f);
            Assert.AreEqual(before, shots, "it shoots at nothing");
            Object.Destroy(it.gameObject);
        }

        [UnityTest]
        public IEnumerator ButNeverAtSomebodyWhoHasDoneNothing()
        {
            yield return OnTheRoad();
            Choices.ShootsAlone = true;
            var armed = wren.GetComponent<Armed>();
            int shots = 0;
            armed.Fired += (_, _) => shots++;
            yield return Touch(FingerKey.Draw);
            yield return Wait(1f);
            Quarry it = Tall();
            Stand(it, 0f, 9f);
            var neighbour = new GameObject("Neighbour") { layer = Townsperson.Layer };
            var body = neighbour.AddComponent<CapsuleCollider>();
            body.radius = 0.35f;
            body.height = 3.6f;
            neighbour.AddComponent<Harmless>();
            neighbour.transform.position = Vector3.Lerp(wren.transform.position + Vector3.up * 0.8f, it.transform.position, 0.5f);
            Physics.SyncTransforms();
            yield return Wait(1.5f);
            Assert.AreEqual(0, shots);
            Object.Destroy(neighbour);
            Object.Destroy(it.gameObject);
        }

        class Harmless : MonoBehaviour, ISpared { }

        /// <summary>On a small screen one cannot see whether the four strokes are on it or beside it.</summary>
        [UnityTest]
        public IEnumerator TheSightTurnsRedWhenAShotWouldHit()
        {
            yield return Playing();
            var armed = wren.GetComponent<Armed>();
            var sight = Object.FindFirstObjectByType<AimMark>();
            Color usual = sight.color;
            yield return LooksWhereItIsFree(14f);
            yield return Touch(FingerKey.Draw);
            yield return Wait(1f);
            yield return Touch(FingerKey.Aim);
            yield return Wait(0.8f);
            Assert.AreEqual(usual, sight.color, "there is nothing");
            Quarry it = Tall();
            Stand(it, 0f, 9f);
            yield return Wait(0.8f);
            Assert.IsTrue(armed.OnTarget);
            Assert.Greater(sight.color.r - sight.color.g, 0.35f, "it does not tell");
            Stand(it, 40f, 9f);
            yield return Wait(0.8f);
            Assert.AreEqual(usual.g, sight.color.g, 0.02f, "and it never stops");
            Object.Destroy(it.gameObject);
        }

        T Lies<T>(float right, float ahead) where T : Component
        {
            var it = new GameObject(typeof(T).Name).AddComponent<T>();
            it.transform.position = wren.transform.TransformPoint(new Vector3(right, 0.1f, ahead));
            return it;
        }

        /// <summary>A button less to look for: what is small she takes in passing. A weapon she has to want.</summary>
        [UnityTest]
        public IEnumerator RoundsAndBandagesAreTakenInPassingAndWeaponsAreNot()
        {
            yield return Playing();
            var armed = wren.GetComponent<Armed>();
            var wounds = wren.GetComponent<Wounds>();
            yield return LooksWhereItIsFree(8f);
            wounds.Restore(0, 0);
            Weapon pistol = armed.Rack.First(w => w.Is == Weapon.Kind.Pistol), rifle = armed.Rack.First(w => w.Is == Weapon.Kind.Rifle);
            int spare = pistol.Spare;
            bool asked = false;
            IEnumerator Passes()
            {
                for (int i = 0; i < 12; i++)
                {
                    yield return null;
                    asked |= fingers.Plan.Any(b => b.Key == FingerKey.Use);
                }
            }
            var box = Lies<Found>(0.5f, 0.9f);
            box.Configure(Weapon.Kind.Pistol, 6, true);
            yield return Passes();
            Assert.AreEqual(spare + 6, pistol.Spare, "it still lies there");
            Lies<Bandage>(-0.4f, 0.9f).Configure(wounds);
            yield return Passes();
            Assert.AreEqual(1, wounds.Bandages);
            // On a shelf as high as her shoulder it is no further away than on the floor.
            Bandage high = Lies<Bandage>(-0.4f, 0.9f);
            high.transform.position += Vector3.up * 1.2f;
            high.Configure(wounds);
            yield return Passes();
            Assert.AreEqual(2, wounds.Bandages, "it is still on its shelf");
            Assert.IsFalse(asked, "there was a button for it, for a moment");
            var gun = Lies<Found>(0f, 0.9f);
            gun.Configure(Weapon.Kind.Rifle, 5);
            yield return Passes();
            Assert.IsFalse(rifle.Hers, "nobody asked for a rifle");
            Assert.IsTrue(asked, "and now there is no button for it");
            yield return Touch(FingerKey.Use);
            Assert.IsTrue(rifle.Hers);
        }

        /// <summary>It does not matter what else there is to do here, and that has its button all the same.</summary>
        [UnityTest]
        public IEnumerator RoundsAreTakenNextToSomethingElseToDo()
        {
            yield return Playing();
            Weapon pistol = wren.GetComponent<Armed>().Rack.First(w => w.Is == Weapon.Kind.Pistol);
            yield return LooksWhereItIsFree(8f);
            int spare = pistol.Spare, done = 0;
            var other = Lies<Usable>(0.3f, 0.8f);
            other.Words = "LOOK AT IT";
            other.Used += () => done++;
            yield return Wait(0.2f);
            Lies<Found>(-0.4f, 0.8f).Configure(Weapon.Kind.Pistol, 6, true);
            yield return Wait(0.3f);
            Assert.AreEqual(spare + 6, pistol.Spare, "it still lies there");
            Assert.AreEqual(0, done, "nobody has asked for that");
            yield return Touch(FingerKey.Use);
            Assert.AreEqual(1, done);
        }

        [UnityTest]
        public IEnumerator NothingIsTakenThroughAWallOrFromFarAway()
        {
            yield return Playing();
            var wounds = wren.GetComponent<Wounds>();
            yield return LooksWhereItIsFree(8f);
            wounds.Restore(0, 0);
            Lies<Bandage>(0f, 1.9f).Configure(wounds);
            yield return Wait(0.4f);
            Assert.AreEqual(0, wounds.Bandages, "she has long arms");
            Assert.IsTrue(fingers.Plan.Any(b => b.Key == FingerKey.Use), "but whoever wants it can have it");
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetPositionAndRotation(wren.transform.TransformPoint(new Vector3(-0.75f, 1f, 0f)), wren.transform.rotation);
            wall.transform.localScale = new Vector3(0.1f, 3f, 3f);
            Lies<Bandage>(-1.2f, 0f).Configure(wounds);
            yield return Wait(0.4f);
            Assert.AreEqual(0, wounds.Bandages, "she reaches through a wall");
            Object.Destroy(wall);
        }

        [UnityTest]
        public IEnumerator WithKeysSheTakesNothingWithoutBeingTold()
        {
            yield return Begin();
            yield return Wait(1.6f);
            Weapon pistol = wren.GetComponent<Armed>().Rack.First(w => w.Is == Weapon.Kind.Pistol);
            int spare = pistol.Spare;
            yield return LooksWhereItIsFree(8f);
            Lies<Found>(0.5f, 0.9f).Configure(Weapon.Kind.Pistol, 6, true);
            yield return Wait(0.5f);
            Assert.AreEqual(spare, pistol.Spare);
            yield return Press(Key.E);
            Assert.AreEqual(spare + 6, pistol.Spare);
        }

        [UnityTest]
        public IEnumerator AnEmptyGunLoadsItself()
        {
            yield return Playing();
            var armed = wren.GetComponent<Armed>();
            yield return Touch(FingerKey.Draw);
            yield return Wait(0.8f);
            armed.InHand.Find(0, 20);
            int spare = armed.InHand.Spare;
            while (armed.InHand.Loaded > 0) armed.InHand.Spend();
            yield return Wait(0.6f);
            Assert.IsTrue(armed.Loading, "she stands there with an empty gun");
            yield return Until(() => !armed.Loading, 6f, "it never ends");
            Assert.AreEqual(armed.InHand.Can.Holds, armed.InHand.Loaded);
            Assert.AreEqual(spare - armed.InHand.Loaded, armed.InHand.Spare);
            yield return Wait(1f);
            Assert.IsFalse(armed.Loading, "it goes on loading");
        }

        [UnityTest]
        public IEnumerator WithKeysNoGunLoadsItself()
        {
            yield return Begin();
            yield return Wait(1f);
            yield return Press(Key.X);
            yield return Wait(0.8f);
            var armed = wren.GetComponent<Armed>();
            armed.InHand.Find(0, 20);
            while (armed.InHand.Loaded > 0) armed.InHand.Spend();
            yield return Wait(1f);
            Assert.IsFalse(armed.Loading, "that is for R to do");
        }

        [UnityTest]
        public IEnumerator TheWeaponInTheCornerIsTouchedForTheNextOne()
        {
            yield return Playing();
            var armed = wren.GetComponent<Armed>();
            yield return Touch(FingerKey.Draw);
            yield return Wait(0.8f);
            Weapon first = armed.InHand;
            Assert.Greater(armed.Rack.Count(w => w.Hers), 1);
            Assert.IsNotNull(GameObject.Find("The next one"), "nobody can see that it can be touched");
            yield return Touch(Middle("In her hand"));
            yield return Wait(0.6f);
            Assert.IsNotNull(armed.InHand);
            Assert.AreNotEqual(first, armed.InHand);
            yield return Touch(FingerKey.Draw);
            yield return Wait(0.5f);
            Assert.IsNull(armed.InHand, "one touch puts it away");
            Assert.IsNull(GameObject.Find("The next one"));
        }

        class Hand : IHoldsOn
        {
            public int Shaken;
            public Vector3 At => Vector3.zero;
            public void ShakenOff() => Shaken++;
        }

        [UnityTest]
        public IEnumerator WhatHoldsHerCanBeShakenOffAnywhereOnTheGlass()
        {
            yield return Playing();
            var it = new Hand();
            var struggle = wren.GetComponent<Struggle>();
            Assert.IsTrue(struggle.Seize(it));
            yield return Wait(0.1f);
            Assert.AreEqual(1, fingers.Plan.Count);
            for (int i = 0; i < 12 && struggle.Held; i++) yield return Touch(Whole * new Vector2(i % 2 == 0 ? 0.2f : 0.7f, 0.4f));
            Assert.AreEqual(1, it.Shaken);
        }

        IEnumerator GetInto(Vehicle one, FingerSign how, string words)
        {
            Put(one.Doors[0].position, 0f);
            yield return Wait(0.4f);
            Assert.AreEqual(how, fingers.Plan.Single(b => b.Key == FingerKey.Use).Sign);
            Assert.AreEqual(words, Prompt());
            yield return Touch(FingerKey.Use);
            yield return Wait(0.5f);
            Assert.AreEqual(one, wren.GetComponent<Rider>().Riding);
        }

        IEnumerator GetsIntoACarThatFacesHer(Action<Car> found)
        {
            yield return Playing();
            var car = Nearest<Car>();
            Put(car.Doors[0].position, 0f);
            wren.GetComponent<PlayerInputReader>().LookAlong(car.transform.eulerAngles.y + 170f);
            yield return Wait(0.4f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(Yaw, car.transform.eulerAngles.y)), 120f, "for this it has to stand the other way round");
            yield return Touch(FingerKey.Use);
            Assert.AreEqual(car, wren.GetComponent<Rider>().Riding);
            found(car);
        }

        [UnityTest]
        public IEnumerator TheCameraComesBehindACarBeforeItSetsOff()
        {
            Car car = null;
            yield return GetsIntoACarThatFacesHer(c => car = c);
            yield return Wait(1.1f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(Yaw, car.transform.eulerAngles.y), 12f, "seen from the front, the arrow to the right turns it to the left");
        }

        [UnityTest]
        public IEnumerator WhoeverLooksRoundInACarLooksWhereTheyLike()
        {
            Car car = null;
            yield return GetsIntoACarThatFacesHer(c => car = c);
            Down(1, Whole * new Vector2(0.5f, 0.6f));
            yield return null;
            Drag(1, Whole * new Vector2(0.56f, 0.6f));
            yield return Wait(0.2f);
            float looks = Yaw;
            yield return Wait(1f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(looks, Yaw), 12f, "it is pulled out of their hand");
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(Yaw, car.transform.eulerAngles.y)), 90f, "it went behind the car all the same");
            Up(1);
        }

        T Nearest<T>() where T : Vehicle => Object.FindObjectsByType<T>(FindObjectsSortMode.None).OrderBy(c => Vector3.Distance(c.transform.position, wren.transform.position)).First();

        [UnityTest]
        public IEnumerator InACarTheRightThumbGoesAndStopsAndTheLeftOneSteers()
        {
            yield return Playing();
            var car = Nearest<Car>();
            yield return GetInto(car, FingerSign.GetIn, "GET IN");
            Assert.IsNull(GameObject.Find("Ring of the stick"), "a stick and arrows");
            Assert.Greater(Of(FingerKey.Gas).x, Whole.x * 0.6f, "forwards is for the right thumb");
            Assert.Less(Of(FingerKey.Right).x, Whole.x * 0.4f, "the wheel is for the left one");
            Down(1, Of(FingerKey.Gas));
            yield return Wait(1.2f);
            Assert.Greater(car.Speed, 1.5f, "the pedal does nothing");
            float yaw = car.transform.eulerAngles.y;
            Down(2, Of(FingerKey.Right));
            yield return Wait(0.7f);
            Assert.Greater(Mathf.DeltaAngle(yaw, car.transform.eulerAngles.y), 3f, "it does not turn to the right");
            yaw = car.transform.eulerAngles.y;
            Drag(2, Of(FingerKey.Left));
            yield return Wait(1.2f);
            Assert.Less(Mathf.DeltaAngle(yaw, car.transform.eulerAngles.y), 0f, "a thumb that slides to the other arrow has to be lifted first");
            Up(2);
            Drag(1, Of(FingerKey.Brake));
            yield return Until(() => car.Speed < 0.6f, 4f, "it does not brake");
            Up(1);
            yield return Wait(0.8f);
            yield return Touch(FingerKey.Use);
            yield return Wait(0.5f);
            Assert.IsNull(wren.GetComponent<Rider>().Riding, "she cannot get out");
            Assert.IsNotNull(GameObject.Find("Ring of the stick"), "and now she cannot walk");
        }

        [UnityTest]
        public IEnumerator AShortTouchTurnsTheWheelLessThanALongOne()
        {
            yield return Playing();
            yield return GetInto(Nearest<Car>(), FingerSign.GetIn, "GET IN");
            float Wheel() => Told().x;
            Down(2, Of(FingerKey.Right));
            yield return null;
            yield return null;
            Assert.That(Wheel(), Is.InRange(0.05f, 0.7f));
            yield return Wait(0.4f);
            Assert.AreEqual(1f, Wheel(), 0.01f);
            Up(2);
            yield return Wait(0.3f);
            Assert.AreEqual(0f, Wheel(), 0.01f);
        }

        [UnityTest]
        public IEnumerator WhoWantsToGetOutWhileItRollsIsSlowedDownFirst()
        {
            yield return Playing();
            var car = Nearest<Car>();
            var rider = wren.GetComponent<Rider>();
            yield return GetInto(car, FingerSign.GetIn, "GET IN");
            Down(1, Of(FingerKey.Gas));
            yield return Until(() => car.Speed > 5f, 6f, "it does not go");
            Up(1);
            yield return Touch(FingerKey.Use);
            Assert.AreEqual(car, rider.Riding, "she jumps out of it");
            yield return Until(() => rider.Riding == null, 5f, "nothing happens");
            Assert.Less(Mathf.Abs(car.Speed), car.SafeToLeave + 0.1f);

            yield return Wait(0.5f);
            yield return Touch(FingerKey.Use);
            yield return Wait(0.4f);
            Assert.AreEqual(car, rider.Riding);
            Down(1, Of(FingerKey.Gas));
            yield return Until(() => car.Speed > 5f, 6f, "it does not go");
            Up(1);
            yield return Touch(FingerKey.Use);
            Down(1, Of(FingerKey.Gas));
            yield return Wait(1.5f);
            Up(1);
            Assert.AreEqual(car, rider.Riding, "she has thought better of it");
            Assert.Greater(car.Speed, 4f);
        }

        /// <summary>The less there is to see, the better she sees the road.</summary>
        [UnityTest]
        public IEnumerator WhileSheDrivesTheCassetteIsOnlyThereWhenItRuns()
        {
            yield return GetsIntoACarThatFacesHer(_ => { });
            yield return Wait(0.8f);
            CanvasGroup card = Object.FindFirstObjectByType<TapeHud>().transform.Find("Tape").GetComponent<CanvasGroup>();
            Assert.Less(card.alpha, 0.05f, "a cassette that nobody can use");
            var recorder = Object.FindFirstObjectByType<TapeRecorder>();
            recorder.Current.Advance(7f);
            recorder.TogglePlay();
            yield return Wait(0.5f);
            Assert.AreEqual(TapeRecorder.State.Playing, recorder.Mode);
            Assert.Greater(card.alpha, 0.95f, "it plays, and one does not see what");
            yield return Touch(FingerKey.Play);
            yield return Wait(0.5f);
            Assert.AreEqual(TapeRecorder.State.Stopped, recorder.Mode);
            Assert.Less(card.alpha, 0.05f);
            yield return Touch(FingerKey.Use);
            yield return Wait(1.2f);
            Assert.Greater(card.alpha, 0.95f, "and on foot it does not come back");
        }

        [UnityTest]
        public IEnumerator OnABicyclePushingFurtherIsPedallingHard()
        {
            yield return Playing();
            yield return GetInto(Nearest<Bicycle>(), FingerSign.GetIn, "GET ON");
            Vector2 at = Of(FingerKey.Gas);
            Down(1, at);
            yield return Wait(0.2f);
            Assert.AreEqual(1f, Told().y, 0.01f);
            Assert.IsFalse(Pressed("run"), "she does not have to be asked for all her strength");
            Drag(1, at + Vector2.up * (150f * fingers.Scale));
            yield return Wait(0.1f);
            Assert.AreEqual(1f, Told().y, 0.01f, "the thumb has slid off");
            Assert.IsTrue(Pressed("run"));
            Assert.Less(Vector2.Distance(at, GameObject.Find("Runs on").GetComponent<RectTransform>().position), 200f * fingers.Scale, "the running figure is not over that arrow");
            Up(1);
            yield return null;
            yield return null;
            Assert.IsFalse(Pressed("run"));
        }

        /// <summary>A thumb that lay on an arrow means nothing any more once she stands beside the car.</summary>
        [UnityTest]
        public IEnumerator AThumbOnAnArrowDoesNotWalkWhenSheIsOut()
        {
            yield return Playing();
            var car = Nearest<Car>();
            var rider = wren.GetComponent<Rider>();
            yield return GetInto(car, FingerSign.GetIn, "GET IN");
            Down(1, Of(FingerKey.Gas));
            yield return null;
            yield return null;
            rider.Fall();
            yield return Wait(0.2f);
            Vector3 stood = wren.transform.position;
            yield return Wait(0.8f);
            Assert.Less(Vector3.Distance(stood, wren.transform.position), 0.2f);
            Up(1);
        }

        // ---- buttons where the player wants them ----

        static ButtonsPage Page => Object.FindFirstObjectByType<ButtonsPage>(FindObjectsInactive.Include);

        IEnumerator OpensThePage()
        {
            yield return Playing();
            yield return Touch(FingerKey.Stop);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Touch(Written("SETTINGS"));
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Touch(Written("MOVE THE BUTTONS"));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(Page.IsOpen, "nothing opens");
            foreach (var list in Object.FindObjectsByType<Menu>(FindObjectsSortMode.None)) Assert.Less(list.GetComponent<CanvasGroup>().alpha, 0.02f, list.name + " still shines through");
        }

        /// <summary>With fingers there is so much to choose that the list needs the whole page.</summary>
        [UnityTest]
        public IEnumerator TheSignsMakeRoomForTheSettings()
        {
            yield return Playing();
            yield return Touch(FingerKey.Stop);
            yield return new WaitForSecondsRealtime(0.5f);
            Written("PRESS LONG, THROW");
            yield return Touch(Written("SETTINGS"));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsNull(GameObject.Find("What the signs mean"), "one lies on the other");
            yield return Touch(Written("MOVE THE BUTTONS"));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsNull(GameObject.Find("What the signs mean"));
            yield return Touch(Written("DONE"));
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Touch(Written("GO BACK"));
            yield return new WaitForSecondsRealtime(0.4f);
            Written("PRESS LONG, THROW");
        }

        IEnumerator PlaysOn()
        {
            yield return new WaitForSecondsRealtime(0.3f); // the panel comes back after something was pulled
            yield return Touch(Written("DONE"));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(Page.IsOpen);
            yield return Touch(Written("GO BACK"));
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Touch(Written("GO ON"));
            yield return Wait(0.6f);
            Assert.IsTrue(fingers.Shown, "and now there are none");
        }

        IEnumerator Pull(Vector2 from, Vector2 to)
        {
            Down(1, from);
            yield return null;
            for (int i = 1; i <= 6; i++)
            {
                Drag(1, Vector2.Lerp(from, to, i / 6f));
                yield return null;
            }
            Up(1);
            yield return null;
            yield return null;
            for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup < t + 0.4f;) yield return null; // what is written there comes back slowly
        }

        [UnityTest]
        public IEnumerator AButtonThatIsPulledSomewhereElseWorksThereAndNotWhereItWas()
        {
            yield return OpensThePage();
            Vector2 was = Page.At(FingerKey.Jump), wanted = Whole * new Vector2(0.55f, 0.3f);
            yield return Pull(was + Vector2.one * 4f, wanted + Vector2.one * 4f);
            Assert.Less(Vector2.Distance(wanted, Page.At(FingerKey.Jump)), 2f, "it does not come along with the thumb");
            yield return PlaysOn();
            Assert.Less(Vector2.Distance(wanted, Of(FingerKey.Jump)), 2f, "it has gone back");
            Down(1, was);
            yield return null;
            yield return null;
            Assert.IsFalse(Pressed("jump"), "it is still where it was");
            Up(1);
            yield return null;
            yield return null;
            Down(1, wanted);
            yield return null;
            yield return null;
            Assert.IsTrue(Pressed("jump"));
            Up(1);
            yield return null;
            Choices.Read(); // as if the game had been started again
            yield return null;
            Assert.Less(Vector2.Distance(wanted, Of(FingerKey.Jump)), 2f, "the next evening it is forgotten");
        }

        [UnityTest]
        public IEnumerator TheChosenButtonGrowsAndFades()
        {
            yield return OpensThePage();
            float wide = FingerPlan.Everything(false).Single(b => b.Key == FingerKey.Sneak).Wide;
            yield return Touch(Page.At(FingerKey.Sneak));
            for (int i = 0; i < 3; i++) yield return Touch(Page.Larger);
            for (int i = 0; i < 2; i++) yield return Touch(Page.Smaller);
            for (int i = 0; i < 4; i++) yield return Touch(Page.Fainter);
            yield return Touch(Page.Clearer);
            yield return PlaysOn();
            Assert.AreEqual(wide * 1.1f, fingers.Plan.Single(b => b.Key == FingerKey.Sneak).Wide, 0.5f);
            var drawn = Object.FindObjectsByType<SignDrawn>(FindObjectsSortMode.None).Single(d => d.name == "Sneak" && d.GetComponentInParent<FingerScreen>() != null);
            Assert.AreEqual(0.7f, drawn.canvasRenderer.GetAlpha(), 0.01f);
            Assert.AreEqual(wide * 1.1f, drawn.rectTransform.rect.width, 0.5f);
        }

        [UnityTest]
        public IEnumerator StartAgainPutsThisPageBackAndLeavesTheOther()
        {
            yield return OpensThePage();
            Vector2 was = Page.At(FingerKey.Jump);
            yield return Pull(was, Whole * new Vector2(0.55f, 0.3f));
            yield return Touch(Written("DRIVING"));
            Assert.IsTrue(Page.Rides);
            Vector2 gas = Page.At(FingerKey.Gas), there = Whole * new Vector2(0.5f, 0.15f);
            yield return Pull(gas, there);
            yield return Touch(Written("ON FOOT"));
            yield return Touch(Written("START AGAIN"));
            Assert.Less(Vector2.Distance(was, Page.At(FingerKey.Jump)), 1f);
            yield return Touch(Written("DRIVING"));
            Assert.Less(Vector2.Distance(there, Page.At(FingerKey.Gas)), 2f, "that was the other page");
        }

        [UnityTest]
        public IEnumerator TheArrowsForDrivingCanBeMovedAndTheyDrive()
        {
            yield return OpensThePage();
            yield return Touch(Written("DRIVING"));
            Vector2 there = Whole * new Vector2(0.62f, 0.5f);
            yield return Pull(Page.At(FingerKey.Gas), there);
            yield return PlaysOn();
            var car = Nearest<Car>();
            yield return GetInto(car, FingerSign.GetIn, "GET IN");
            Assert.Less(Vector2.Distance(there, Of(FingerKey.Gas)), 2f);
            Down(1, there);
            yield return Wait(1.2f);
            Assert.Greater(car.Speed, 1.5f, "the pedal does nothing");
            Up(1);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheStickCanBeMovedAndSheWalksWithItThere()
        {
            yield return OpensThePage();
            Vector2 there = Whole * new Vector2(0.3f, 0.45f);
            yield return Pull(Page.StickAt, there);
            yield return Touch(Page.Larger);
            yield return Touch(Page.Larger);
            yield return PlaysOn();
            Assert.Less(Vector2.Distance(there, fingers.Stick.Middle * fingers.Scale), 2f);
            Assert.AreEqual(ThumbStick.Reach * 1.2f, fingers.Stick.Far, 0.5f);
            Assert.AreEqual(fingers.Stick.Far * 2f, GameObject.Find("Ring of the stick").GetComponent<RectTransform>().rect.width, 0.5f, "the ring on the glass is not the one she walks with");
            Vector3 stood = wren.transform.position;
            Down(1, there);
            yield return null;
            Drag(1, there + Vector2.up * (fingers.Stick.Far * fingers.Scale));
            yield return Wait(1f);
            Up(1);
            Assert.Greater(Vector3.Distance(stood, wren.transform.position), 0.6f);
        }

        [UnityTest]
        public IEnumerator TheWayBackLeavesOnlyThisPage()
        {
            yield return OpensThePage();
            chapter.Settings.Close();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(Page.IsOpen);
            Assert.IsTrue(chapter.Settings.IsOpen, "all of it closes at once");
            Assert.IsTrue(chapter.Paused);
            Written("MOVE THE BUTTONS");
        }

        /// <summary>What the page itself says must not lie on what one wants to touch there.</summary>
        [UnityTest]
        public IEnumerator OnThePageNothingLiesOnAButton()
        {
            yield return OpensThePage();
            foreach (bool rides in new[] { false, true })
                foreach (Vector2 screen in Screens)
                    foreach (var one in FingerPlan.Everything(rides))
                    {
                        Vector2 at = one.On(screen);
                        Rect box = Page.Panel(screen);
                        var close = new Vector2(Mathf.Clamp(at.x, box.xMin, box.xMax), Mathf.Clamp(at.y, box.yMin, box.yMax));
                        Assert.Greater(Vector2.Distance(at, close), one.Wide * 0.5f + 4f, $"{one.Key} on {screen}");
                        Assert.Greater(box.xMin, 225f + ThumbStick.Reach + 4f);
                        Assert.IsTrue(box.xMin > 0f && box.yMin > 0f && box.xMax < screen.x && box.yMax < screen.y, "it leaves " + screen);
                    }
            foreach (string words in new[] { "ON FOOT", "DRIVING", "SIZE", "HOW CLEAR", "START AGAIN", "DONE" }) Written(words);
        }

        [UnityTest]
        public IEnumerator AtAMachineTheWordsStandBesideTheirButton()
        {
            yield return Playing();
            Transform machine = Object.FindObjectsByType<Machine>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(m => (m.transform.position - wren.transform.position).sqrMagnitude).First().transform;
            Put(machine.position + machine.forward * 1.1f, machine.eulerAngles.y + 180f);
            yield return Until(() => Prompt() == "BUY SOMETHING", 3f, "she cannot buy anything");
            yield return null;
            Vector2 button = Of(FingerKey.Use);
            var words = GameObject.Find("What she could take").transform.Find("Words").GetComponent<HandLettering>();
            Vector2 middle = words.rectTransform.TransformPoint(words.rectTransform.rect.center);
            float ends = middle.x + words.Width * 0.5f * words.rectTransform.lossyScale.x;
            Assert.AreEqual(button.y, middle.y, 12f * fingers.Scale);
            Assert.That((button.x - ends) / fingers.Scale, Is.InRange(20f, 110f), $"the words end at {ends} and the button is at {button}");
        }

        [UnityTest]
        public IEnumerator WhatSheCouldTakeIsWrittenBesideItsButtonWhereverThatIs()
        {
            yield return Playing();
            Choices.UseDrawer("test ");
            Vector2 size = Whole / fingers.Scale;
            foreach (Vector2 at in new[] { new Vector2(size.x * 0.6f, size.y * 0.5f), new Vector2(120f, size.y * 0.7f) })
            {
                OwnButtons.Put(false, FingerKey.Use, at, size);
                Put(Nearest<Car>().Doors[0].position, 0f);
                yield return Wait(0.5f);
                Assert.AreEqual("GET IN", Prompt());
                Vector2 button = Of(FingerKey.Use);
                var words = GameObject.Find("What she could take").transform.Find("Words").GetComponent<HandLettering>();
                Vector2 middle = words.rectTransform.TransformPoint(words.rectTransform.rect.center), half = new Vector2(words.Width * 0.5f, 12f) * (1.5f * fingers.Scale);
                Vector2 low = middle - half, high = middle + half;
                float beside = Vector2.Distance(button, new Vector2(Mathf.Clamp(button.x, low.x, high.x), Mathf.Clamp(button.y, low.y, high.y))) / fingers.Scale;
                Assert.Less(beside, 110f, "they are somewhere else, for " + at);
                Assert.IsTrue(low.x >= 0f && high.x <= Whole.x, $"they leave the screen: {low} {high}");
            }
        }

        // ---- lists, answers, the map ----

        [UnityTest]
        public IEnumerator EveryRowOfAListCanBeTouched()
        {
            yield return Playing();
            yield return Touch(FingerKey.Stop);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Touch(Written("SETTINGS"));
            yield return new WaitForSecondsRealtime(0.3f);
            int bright = Choices.Brightness;
            Vector2 row = Written("BRIGHTNESS"); // there are two columns, and SOUND is just as far up
            Vector2 Sign(string words) => Object.FindObjectsByType<HandLettering>(FindObjectsSortMode.None).Where(l => l.Words == words && l.GetComponentInParent<CanvasGroup>().alpha > 0.9f).Select(l => (Vector2)l.rectTransform.TransformPoint(l.rectTransform.rect.center)).OrderBy(p => (p - row).sqrMagnitude).First();
            yield return Touch(Sign("-"));
            Assert.AreEqual(bright - 1, Choices.Brightness, "less");
            yield return Touch(Sign("+"));
            yield return Touch(Sign("+"));
            Assert.AreEqual(bright + 1, Choices.Brightness, "more");
            yield return Touch(Written("GO BACK"));
            yield return Touch(Written("GO ON"));
            yield return Wait(0.3f);
            Assert.IsFalse(chapter.Paused);
        }

        [UnityTest]
        public IEnumerator AnAnswerIsGivenByTouchingIt()
        {
            yield return Playing();
            Put(Person("Odell").transform.position + new Vector3(-1.6f, 0.1f, 0.2f), 90f);
            yield return Until(() => Prompt() == "TALK TO ODELL", 3f, "nobody is there");
            yield return Wait(0.2f);
            yield return Touch(FingerKey.Use);
            Assert.AreEqual(1, said.Count(s => s.Contains("YOU CAME")), "one touch should open the talk and nothing more");
            for (int i = 0; i < 1500 && !chapter.Face.Choosing; i++)
            {
                if (i % 9 == 0) chapter.Face.Next();
                yield return null;
            }
            yield return Wait(0.6f);
            Assert.IsTrue(chapter.Face.Choosing, "nobody asks her anything");
            string second = chapter.Face.Choices[1];
            yield return Touch(Whole * new Vector2(0.95f, 0.95f));
            Assert.IsTrue(chapter.Face.Choosing, "a finger beside the answers is no answer");
            yield return Touch(Written(second));
            yield return Wait(0.2f);
            Assert.IsFalse(chapter.Face.Choosing);
            Assert.AreEqual(1, chapter.Face.Selected);
        }

        [UnityTest]
        public IEnumerator TheMapOpensWithATouchGoesWhereItIsDraggedAndShutsAgain()
        {
            yield return Playing();
            var map = Object.FindFirstObjectByType<PaperMap>();
            yield return Touch(Middle("Map in the corner"));
            Assert.IsTrue(map.IsOpen, "the small one is there to be touched");
            Assert.IsFalse(map.Closer, "the finger that opened it looks closer at once");
            Vector2 page = Middle("Page");
            yield return Touch(page + new Vector2(0f, 60f));
            Assert.IsTrue(map.Closer);
            yield return new WaitForSecondsRealtime(0.4f);
            Vector2 before = map.Middle;
            Down(4, page);
            yield return null;
            for (int i = 1; i <= 6; i++)
            {
                Drag(4, page + new Vector2(-20f * i, 0f));
                yield return null;
            }
            Up(4);
            yield return null;
            yield return null;
            Assert.Greater(map.Middle.x, before.x + 10f, "pulled to the left one sees what lies in the east");
            Assert.IsTrue(map.Closer, "a drag is no touch");
            yield return Touch(Middle("Put it away"));
            Assert.IsFalse(map.IsOpen);
            yield return Wait(0.5f);
            Assert.IsTrue(fingers.Shown);
            yield return Touch(Middle("Map in the corner"));
            Assert.IsTrue(map.IsOpen, "and again");
        }

        [UnityTest]
        public IEnumerator TheMapNamesNoKeysToAFinger()
        {
            yield return Playing();
            string[] keys = KeyList.Lines.Select(l => l.Key).ToArray();
            bool Seen(HandLettering line) => line.isActiveAndEnabled && line.GetComponentsInParent<CanvasGroup>().All(g => g.alpha > 0.1f);
            string[] Named() => Object.FindObjectsByType<HandLettering>(FindObjectsSortMode.None).Where(Seen).Select(l => l.Words).Where(keys.Contains).ToArray();
            yield return Touch(Middle("Map in the corner"));
            Assert.IsEmpty(Named(), "all of it");
            yield return Touch(Middle("Page") + new Vector2(0f, 60f));
            Assert.IsTrue(Object.FindFirstObjectByType<PaperMap>().Closer);
            Assert.IsEmpty(Named(), "from close");
        }

        [UnityTest]
        public IEnumerator TheNumberOfAFriendsNightCanBeTouched()
        {
            yield return Wait(2f);
            yield return Touch(Written("NIGHT SHIFT"));
            var heard = new List<string>();
            Assert.AreEqual("START", chapter.Menu.WordsOf(0), "the first touch brings the large rows, and nobody knows yet where they will be");
            yield return Touch(Written("NIGHT SHIFT"));
            yield return Wait(0.5f);
            foreach (string digit in new[] { "4", "1", "7", "RUB", "2" })
            {
                var key = GameObject.Find("Ten digits").GetComponentsInChildren<HandLettering>().Single(l => l.Words == digit);
                yield return Touch(key.rectTransform.TransformPoint(key.rectTransform.rect.center));
                heard.Add(digit + " " + chapter.Menu.WordsOf(2));
            }
            Assert.AreEqual("A FRIEND'S NIGHT, NUMBER 412", chapter.Menu.WordsOf(2), string.Join(", ", heard));
            yield return Touch(Written("A FRIEND'S NIGHT, NUMBER 412"));
            yield return Wait(0.3f);
            Assert.IsTrue(chapter.OnShift);
            Assert.AreEqual(412, Object.FindFirstObjectByType<NightShift>().Plan.Number);
        }

        [UnityTest]
        public IEnumerator AtTheRangeTheGhostCallsTheList()
        {
            chapter.Practise();
            yield return Wait(1.6f);
            yield return Touch(Whole * new Vector2(0.6f, 0.6f));
            yield return Wait(0.5f);
            yield return Touch(FingerKey.Call);
            Assert.IsTrue(Object.FindFirstObjectByType<GunClub>().Choosing);
            yield return new WaitForSecondsRealtime(0.4f);
            var signs = Object.FindFirstObjectByType<SignList>();
            Assert.AreEqual(0, signs.GetComponentsInChildren<SignDrawn>().Length + signs.GetComponentsInChildren<KeyList>().Length, "two lists over each other");
        }

        // ---- larger writing ----

        [UnityTest]
        public IEnumerator WhatIsSaidIsLargerInUpToThreeRows()
        {
            yield return Begin();
            const string words = "THERE'S A STATION ON MY FREQUENCY. IT WENT OFF THE AIR IN 1954, AND NOW IT IS BACK.";
            Object.FindFirstObjectByType<SpeechHud>().Show(Person("Odell"), words);
            float Tall() => Rows().Max(r => r.rectTransform.rect.height);
            HandLettering[] Rows() => GameObject.Find("What people say").GetComponentsInChildren<HandLettering>().Where(l => l.name.StartsWith("Row") && l.Words != "").ToArray();
            float small = Tall();
            Assert.AreEqual(2, Rows().Length);
            Choices.Large = true;
            Object.FindFirstObjectByType<SpeechHud>().Show(Person("Odell"), words);
            Assert.Greater(Tall(), small * 1.3f);
            Assert.AreEqual(3, Rows().Length);
            Assert.AreEqual(words, string.Join(" ", Rows().OrderByDescending(r => r.rectTransform.anchoredPosition.y).Select(r => r.Words)));
            Assert.AreEqual(3, Rows().Select(r => r.rectTransform.anchoredPosition.y).Distinct().Count(), "one over the other");
            Assert.IsFalse(Fingers.On, "large letters are for keys too");
        }

        [UnityTest]
        public IEnumerator NothingOnTheScreenLiesOnAnythingElse()
        {
            yield return Playing();
            var all = Object.FindObjectsByType<Placed>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(p => !OnPagesOfTheirOwn.Contains(p.name)).ToArray();
            foreach (string wanted in new[] { "Coins she has", "Her next hunt", "How it stands", "It has fallen", "Tape", "Map in the corner" }) Assert.AreEqual(1, all.Count(p => p.name == wanted), wanted + " has no place of its own for thumbs");
            // These are never there at the same time, or belong together.
            var apart = new[] { ("Tape", "In her hand"), ("Meter", "In her hand"), ("What people say", "Over the air"),
                ("Her next hunt", "Her clock"), ("Her next hunt", "It has fallen"), ("How it stands", "It has fallen") };
            var next = all.Single(p => p.name == "Her next hunt").transform;
            var which = next.Find("Which one").GetComponent<HandLettering>();
            float nextStarts = which.rectTransform.anchoredPosition.x - which.rectTransform.rect.width * 0.5f, nextWide = HuntLadder.All.Max(rung =>
            {
                float wide = 0f;
                foreach (string row in HuntHud.Rows(10, rung, false, 1235))
                {
                    which.Words = row;
                    wide = Mathf.Max(wide, which.Width);
                }
                return wide;
            });
            var hint = GameObject.Find("How to fight it").GetComponent<HandLettering>();
            float longest = HuntLadder.All.Max(rung =>
            {
                hint.Words = rung.How;
                return hint.Width;
            });
            var onFoot = new FingerPlan.Situation { HasRecorder = true, RecorderNear = true, SomethingOnTape = true, HasWeapon = true, HasTorch = true };
            var armed = new FingerPlan.Situation { HasWeapon = true, HasTorch = true, InHand = Weapon.Kind.Pistol, NeedsRounds = true };
            var drives = new FingerPlan.Situation { RecorderNear = true, Stowed = true, SomethingOnTape = true, Plays = true, Riding = true, CanUse = true, HasTorch = true };
            var faults = new List<string>();
            foreach (Vector2 screen in Screens)
            {
                Rect Of(Placed one)
                {
                    Vector2 wide = ((RectTransform)one.transform).rect.size * one.ForFingers.scale, at = Vector2.Scale(one.ForFingers.anchor, screen) + one.ForFingers.at;
                    if (one.name == "What she could take") return new Rect(at.x - 420f, at.y - 20f, 420f, 40f); // written up to its button
                    if (one.name == "What she wants to do") return new Rect(at.x - wide.x * 0.5f, at.y - 88f, 740f, 114f); // two rows of large letters, and below them how far it is
                    if (one.name == "What people say" || one.name == "Over the air") return Said(one, screen);
                    if (one.name == "Her next hunt") return Rect.MinMaxRect(at.x - wide.x * 0.5f, at.y - wide.y * 0.5f, at.x + (nextStarts + nextWide) * one.ForFingers.scale, at.y + wide.y * 0.5f);
                    if (one.name == "How it stands") return new Rect(at.x - wide.x * 0.5f, at.y - 8f * one.ForFingers.scale, wide.x, 44f * one.ForFingers.scale); // its name and the bar; how to fight it is a long line below them
                    return new Rect(at - wide * 0.5f, wide);
                }
                Placed fight = all.Single(p => p.name == "How it stands");
                Rect told = new Rect(Of(fight).center.x - longest * 0.5f * fight.ForFingers.scale, Of(fight).yMin - 28f * fight.ForFingers.scale, longest * fight.ForFingers.scale, 20f * fight.ForFingers.scale);
                if (told.xMin < 0f || told.xMax > screen.x) faults.Add($"how to fight it leaves a screen of {screen}: {told}");
                foreach (var one in all) if (one != fight && one.name != "It has fallen" && told.Overlaps(Of(one))) faults.Add($"how to fight it lies on {one.name} on {screen}: {told} {Of(one)}");
                foreach (var one in all)
                {
                    Rect box = Of(one);
                    if (one.name != "What she wants to do" && (box.xMin < 0f || box.yMin < 0f || box.xMax > screen.x || box.yMax > screen.y)) faults.Add($"{one.name} leaves a screen of {screen}: {box}");
                    foreach (var other in all)
                        if (one != other && !apart.Contains((one.name, other.name)) && !apart.Contains((other.name, one.name)))
                            if (string.CompareOrdinal(one.name, other.name) < 0 && box.Overlaps(Of(other))) faults.Add($"{one.name} and {other.name} on {screen}: {box} {Of(other)}");
                    if (one.name != "How to drive")
                    {
                        Vector2 stick = fingers.Stick.Middle, close = new Vector2(Mathf.Clamp(stick.x, box.xMin, box.xMax), Mathf.Clamp(stick.y, box.yMin, box.yMax)), sign = fingers.Stick.Sign;
                        if (Vector2.Distance(stick, close) <= ThumbStick.Reach) faults.Add($"{one.name} on the stick on {screen}");
                        if (new Rect(sign - Vector2.one * 46f, Vector2.one * 92f).Overlaps(box)) faults.Add($"{one.name} on the running figure on {screen}");
                    }
                    foreach (var button in (one.name == "In her hand" ? FingerPlan.For(armed) : FingerPlan.For(onFoot).Concat(FingerPlan.For(armed)).Concat(one.name == "What she could take" ? new FingerPlan.Button[0] : FingerPlan.For(drives))))
                    {
                        Vector2 at = button.On(screen), nearest = new Vector2(Mathf.Clamp(at.x, box.xMin, box.xMax), Mathf.Clamp(at.y, box.yMin, box.yMax));
                        if (Vector2.Distance(at, nearest) <= button.Wide * 0.5f) faults.Add($"{one.name} under {button.Key} on {screen}");
                    }
                }
            }
            Assert.IsEmpty(faults, string.Join("\n", faults));
        }

        static readonly string[] NotAtOnce = { "Tape", "In her hand", "What people say", "Over the air", "Meter" };

        /// <summary>Of the letters themselves, on a screen of 1600 by 900 with its middle at nothing.</summary>
        static Rect Box(Component what)
        {
            var box = (RectTransform)what.transform;
            float scale = what.GetComponentInParent<Canvas>().rootCanvas.scaleFactor;
            var corners = new Vector3[4];
            box.GetWorldCorners(corners);
            float wide = what is HandLettering words ? words.Width * box.lossyScale.x : corners[2].x - corners[0].x;
            return new Rect(corners[0].x / scale, corners[0].y / scale, wide / scale, (corners[2].y - corners[0].y) / scale);
        }

        /// <summary>Three rows of forty letters, and who says them.</summary>
        static Rect Said(Placed one, Vector2 screen)
        {
            Vector2 at = Vector2.Scale(one.ForFingers.anchor, screen) + one.ForFingers.at, wide = new Vector2(840f, 160f) * one.ForFingers.scale;
            return new Rect(at.x - wide.x * 0.5f, at.y - 45f * one.ForFingers.scale, wide.x, wide.y);
        }

        static HandLettering[] LettersOf(string name) => GameObject.Find(name).GetComponentsInChildren<HandLettering>().Where(l => l.Words != "").ToArray();

        [UnityTest]
        public IEnumerator WhatTheThumbsAreForDoesNotLieOnWhatOdellSays()
        {
            yield return Playing();
            var says = Object.FindObjectsByType<Placed>(FindObjectsSortMode.None).First(p => p.name == "What people say");
            foreach (Vector2 screen in Screens)
                foreach (var hint in GameObject.Find("What the thumbs are for").GetComponentsInChildren<MaskableGraphic>())
                {
                    RectTransform box = hint.rectTransform;
                    Vector2 at = box.anchoredPosition + (box.parent.name == "Over the stick" ? ((RectTransform)box.parent).anchoredPosition : Vector2.Scale(box.anchorMin, screen));
                    Assert.IsFalse(Said(says, screen).Overlaps(new Rect(at - box.rect.size * 0.5f, box.rect.size)), $"{hint.name} on {screen}");
                    foreach (var button in fingers.Plan) Assert.Greater(Vector2.Distance(at, button.On(screen)), button.Wide * 0.5f + box.rect.height * 0.5f, $"{hint.name} under {button.Key} on {screen}");
                }
        }

        /// <summary>How strongly this is written, with everything it lies in.</summary>
        static float Strength(string words) => LettersOf("What the thumbs are for").Single(l => l.Words == words).GetComponentsInParent<CanvasGroup>().Aggregate(1f, (all, one) => all * one.alpha);

        [UnityTest]
        public IEnumerator EachHintGoesAsSoonAsItHasBeenDone()
        {
            yield return Playing();
            Assert.Greater(Strength("WALK"), 0.95f);
            Assert.Greater(Strength("LOOK ROUND"), 0.95f);
            Down(1, Stick());
            yield return null;
            Drag(1, Stick(0f, 0.8f));
            yield return Wait(3.4f);
            Up(1);
            yield return Wait(0.3f);
            Assert.AreEqual(0f, Strength("WALK"), "she has walked, and is still told how");
            Assert.Greater(Strength("LOOK ROUND"), 0.95f, "she has not looked round yet");
            Vector2 at = Whole * new Vector2(0.75f, 0.62f);
            for (int i = 0; i < 6 && Strength("LOOK ROUND") > 0.95f; i++)
            {
                Down(2, at);
                yield return null;
                for (int k = 1; k <= 8; k++)
                {
                    Drag(2, at - new Vector2(k * 0.03f * Whole.x, 0f));
                    yield return null;
                }
                Up(2);
                yield return Wait(0.2f);
            }
            yield return Wait(0.7f);
            Assert.AreEqual(0f, Strength("LOOK ROUND"), "she has looked round, and is still told how");
        }

        [UnityTest]
        public IEnumerator WhatTheStickIsForIsWrittenOverIt()
        {
            yield return Playing();
            var ring = (RectTransform)GameObject.Find("Ring of the stick").transform;
            var words = GameObject.Find("What the thumbs are for").GetComponentsInChildren<HandLettering>().Where(l => l.Words == "WALK" || l.Words.StartsWith("PUSH")).ToArray();
            Assert.AreEqual(2, words.Length);
            foreach (var line in words)
            {
                Assert.AreEqual(Box(ring).center.x, Box(line.rectTransform).center.x, 10f, line.Words);
                Assert.That(Box(line.rectTransform).yMin - Box(ring).yMax, Is.InRange(4f, 80f), line.Words);
            }
        }

        /// <summary>As if the glass were cut away so far from the left, from below, from the right and from above.</summary>
        /// <summary>The place is often straight ahead at the end of a road, and just under that stands what people say.</summary>
        [UnityTest]
        public IEnumerator HowFarItIsStandsUnderHerGoalAndNotInThePicture()
        {
            yield return Playing();
            var goal = Object.FindFirstObjectByType<GoalHud>();
            HandLettering[] Far(string where) => LettersOf(where).Where(l => l.Words.EndsWith(" M")).ToArray();
            Assert.IsEmpty(Far("Where that is"), "a number across what people say");
            var far = Far("What she wants to do").Single();
            Assert.AreEqual(Vector3.Distance(wren.transform.position, goal.Place.position), int.Parse(far.Words.Replace(" M", "")), 1f);
            foreach (bool large in new[] { true, false })
            {
                Choices.Large = large;
                goal.enabled = false;
                goal.enabled = true;
                yield return null;
                var rows = LettersOf("What she wants to do").Where(l => l != far && l.enabled).ToArray();
                Assert.AreEqual(large ? 2 : 1, rows.Length);
                Assert.AreEqual(Box(rows[0]).xMin, Box(far).xMin, 1f);
                Assert.That(rows.Min(r => Box(r).yMin) - Box(far).yMax, Is.InRange(4f, 24f), "large " + large);
            }
            yield return Press(Key.LeftArrow);
            yield return null;
            Assert.AreEqual(1, Far("Where that is").Length, "whoever plays with keys sees it at the ring");
            Assert.IsEmpty(Far("What she wants to do"));
        }

        /// <summary>White letters are lost over a lit wall or a bright sky, and with thumbs they stand just there.</summary>
        [UnityTest]
        public IEnumerator WhatIsSaidHasSomethingDarkBehindIt([Values("What people say", "Over the air")] string panel, [Values(false, true)] bool large)
        {
            yield return Playing();
            Choices.Large = large;
            Transform all = Object.FindObjectsByType<Placed>(FindObjectsSortMode.None).First(p => p.name == panel).transform;
            HandLettering[] Said() => all.GetComponentsInChildren<HandLettering>().Where(l => l.Words != "").ToArray();
            for (int times = 0; times < 3; times++)
            {
                string before = string.Join(" ", Said().Select(l => l.Words));
                if (panel == "What people say") Object.FindFirstObjectByType<SpeechHud>().Show(Person("Odell"), times == 1 ? "THERE'S A STATION ON MY FREQUENCY. IT WENT OFF THE AIR IN 1954, AND NOW IT IS BACK." : "IT'S LATE.");
                yield return Until(() => Said().Length > 1 && string.Join(" ", Said().Select(l => l.Words)) != before, 12f, "nobody says anything");
                yield return null;
                var shade = all.GetComponentInChildren<WordShade>();
                Assert.IsNotNull(shade, "nothing dark behind it");
                Rect dark = Box(shade);
                foreach (var line in Said())
                {
                    Assert.Less(shade.transform.GetSiblingIndex(), line.transform.GetSiblingIndex(), "it lies in front of the words");
                    Rect row = Box(line);
                    float middle = Box(line.rectTransform).center.x;
                    Assert.IsTrue(dark.xMin < middle - row.width * 0.5f - 20f && dark.xMax > middle + row.width * 0.5f + 20f && dark.yMin < row.yMin - 10f && dark.yMax > row.yMax + 10f, $"{line.Words} {row}, and dark is {dark}");
                }
            }
        }

        /// <summary>They stand beside his face, and behind that may be a wall in the sun.</summary>
        [UnityTest]
        public IEnumerator AnswersHaveSomethingDarkBehindThemForAsLongAsTheyAreThere()
        {
            yield return UntilSheIsAsked();
            var talk = chapter.Face;
            var shades = talk.GetComponentsInChildren<WordShade>();
            string[] answers = talk.Choices;
            Assert.AreEqual(3, answers.Length);
            foreach (var line in talk.GetComponentsInChildren<HandLettering>().Where(l => answers.Contains(l.Words) || l.name.StartsWith("Row") && l.Words != ""))
            {
                Rect row = Box(line);
                if (line.name.StartsWith("Row")) row.x = Box(line.rectTransform).center.x - row.width * 0.5f; // these stand in the middle
                Assert.IsTrue(shades.Any(s => Box(s).Contains(row.min - Vector2.one * 10f) && Box(s).Contains(row.max + Vector2.one * 10f) && s.transform.GetSiblingIndex() < line.transform.GetSiblingIndex()), line.Words + " at " + row);
            }
            int before = shades.Count(s => Box(s).width > 1f);
            yield return Touch(Written(answers[1]));
            yield return Wait(0.2f);
            Assert.IsFalse(talk.Choosing);
            Assert.AreEqual(before - 1, shades.Count(s => Box(s).width > 1f), "it is still dark where the answers were");
        }

        static void CutAway(Vector4 corners)
        {
            typeof(FingerScreen).GetField("inset", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, corners);
            Fingers.Tell();
        }

        [UnityTest]
        public IEnumerator NothingToTouchLiesWhereAPhoneIsRound()
        {
            yield return Wait(1.5f);
            yield return Touch(Whole * new Vector2(0.6f, 0.9f));
            CutAway(new Vector4(135f, 48f, 135f, 0f));
            try
            {
                yield return null;
                float Left(string words) => Box(Object.FindObjectsByType<HandLettering>(FindObjectsSortMode.None).First(l => l.Words == words)).xMin;
                Assert.Greater(Left("START"), 180f);
                Assert.AreEqual(Left("START"), Left("PELL LAKE, OCTOBER 1987"), 25f, "the name of the game stays behind");
                yield return Touch(Written("SHOOTING RANGE"));
                yield return Wait(2f);
                Rect ring = Box(GameObject.Find("Ring of the stick").transform);
                Assert.Greater(ring.xMin, 135f + 60f, "the stick lies where the glass is round");
                Assert.Greater(ring.yMin, 48f + 60f);
                float before = Object.FindFirstObjectByType<Armed>().transform.position.z, x = Object.FindFirstObjectByType<Armed>().transform.position.x;
                Down(1, Stick(0f, 0.8f));
                yield return Wait(0.6f);
                Up(1);
                Vector3 now = Object.FindFirstObjectByType<Armed>().transform.position;
                Assert.Greater(new Vector2(now.x - x, now.z - before).magnitude, 0.3f, "it is drawn in one place and felt in another");
                yield return Touch(FingerKey.Call);
                yield return new WaitForSecondsRealtime(0.4f);
                Assert.Greater(Left("THE DROWNED"), 180f);
                Assert.Greater(Left("WHO SHALL COME?"), 180f);
                yield return Touch(Written("GO ON"));
                yield return Wait(0.4f);
                yield return Touch(Middle("Map in the corner"));
                Assert.IsTrue(Object.FindFirstObjectByType<PaperMap>().IsOpen);
                Assert.Less(Box(GameObject.Find("Put it away").transform).xMax, 1600f - 135f);
            }
            finally
            {
                CutAway(Vector4.zero);
            }
        }

        [UnityTest]
        public IEnumerator WhatTheSignsMeanFitsBetweenThem()
        {
            yield return Playing();
            yield return Touch(FingerKey.Stop);
            yield return new WaitForSecondsRealtime(0.4f);
            var list = Object.FindFirstObjectByType<SignList>();
            foreach (var words in list.GetComponentsInChildren<HandLettering>())
                foreach (var sign in list.GetComponentsInChildren<SignDrawn>())
                {
                    Rect a = Box(words), b = Box(sign);
                    Assert.IsFalse(new Rect(a.x - 4f, a.y, a.width + 16f, a.height).Overlaps(b), words.Words);
                    Assert.Less(a.xMax, 1590f, words.Words);
                }
        }

        [UnityTest]
        public IEnumerator NobodyIsToldAboutAKeyThatHasAButton()
        {
            yield return Begin();
            yield return Until(() => Prompt() == "DRAW YOUR PISTOL", 6f, "with keys she is told");
            yield return Touch(Whole * new Vector2(0.6f, 0.6f));
            yield return Wait(0.3f);
            Assert.AreEqual("", Prompt());
        }

        [UnityTest]
        public IEnumerator TheNameOfTheGameStandsClearOfTheLargeRows()
        {
            Choices.Large = true;
            yield return Wait(1.5f);
            foreach (string page in new[] { "", "NIGHT SHIFT", "SETTINGS" })
            {
                if (page != "")
                {
                    yield return Press(Key.Escape);
                    chapter.Menu.Select(page);
                    yield return Press(Key.Enter);
                }
                yield return Wait(0.3f);
                var when = Object.FindObjectsByType<HandLettering>(FindObjectsSortMode.None).First(l => l.Words == "PELL LAKE, OCTOBER 1987" && l.name == "When");
                var first = Object.FindObjectsByType<HandLettering>(FindObjectsSortMode.None).First(l => l.Words == chapter.Menu.WordsOf(0));
                Assert.Greater(Box(when).yMin - Box(first).yMax, 20f, page);
                Assert.Less(Box(when.transform.parent.Find("Name").GetComponent<HandLettering>()).yMax, 892f, page);
            }
        }

        /// <summary>Odell tells her what he has heard, up to where she has to say something herself.</summary>
        IEnumerator UntilSheIsAsked()
        {
            yield return Playing();
            var talk = chapter.Face;
            Put(Person("Odell").transform.position + new Vector3(-1.6f, 0.1f, 0.2f), 90f);
            yield return Until(() => Prompt() == "TALK TO ODELL", 3f, "nobody is there");
            yield return Wait(0.2f);
            yield return Touch(FingerKey.Use);
            for (int i = 0; i < 1500 && !talk.Choosing; i++)
            {
                if (i % 9 == 0) talk.Next();
                yield return null;
            }
            yield return Wait(0.6f);
            Assert.IsTrue(talk.Choosing, "nobody asks her anything");
        }

        [UnityTest]
        public IEnumerator LargeAnswersLeaveTheFaceFree()
        {
            yield return UntilSheIsAsked();
            var talk = chapter.Face;
            var head = Person("Odell").GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
            Vector3 face = Camera.main.WorldToScreenPoint(head.position + Vector3.up * 0.08f);
            foreach (string answer in talk.Choices)
            {
                var row = Object.FindObjectsByType<HandLettering>(FindObjectsSortMode.None).First(l => l.Words == answer);
                Rect box = Box(row);
                Vector2 at = (Vector2)face / row.canvas.rootCanvas.scaleFactor;
                Assert.Greater(box.xMin, at.x + 60f, answer);
                Assert.Less(Box(row).xMin + row.rectTransform.rect.width, 1600f, answer + " leaves the screen");
            }
        }

        /// <summary>When the way leads behind her the ring waits at the edge, and there is where the next one she hunts is written.</summary>
        [UnityTest]
        public IEnumerator TheRingRoundHerGoalNeverLiesOnWhatSheHunts()
        {
            yield return Begin();
            Placed sign = Object.FindObjectsByType<Placed>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(p => p.name == "Her next hunt");
            Vector2 wide = ((RectTransform)sign.transform).rect.size;
            foreach (Vector2 screen in Screens)
                foreach (var (spot, thumbs, large) in new[] { (sign.ForFingers, true, true), (sign.ForLarge, false, true), (sign.ForKeys, false, false) })
                {
                    var box = new Rect(Vector2.Scale(spot.anchor, screen) + spot.at - wide * spot.scale * 0.5f, wide * spot.scale);
                    for (float x = -1f; x <= 1f; x += 0.05f)
                        for (float y = -1f; y <= 1f; y += 0.05f)
                        {
                            Vector2 at = GoalHud.Within(new Vector2(x, y), screen, thumbs, large) + screen * 0.5f;
                            float down = thumbs ? 27f : 51f; // how far it is stands under it then
                            Assert.IsFalse(new Rect(at.x - 29f, at.y - down, 58f, 27f + down).Overlaps(box), $"{at} on {box}, {screen}, thumbs {thumbs}, large {large}");
                        }
                }
        }

        [UnityTest]
        public IEnumerator LargerThingsForKeysDoNotLieOnEachOtherEither()
        {
            yield return Begin();
            Choices.Large = true;
            yield return Until(() => Prompt() == "DRAW YOUR PISTOL", 6f, "nobody tells her");
            Rect prompt = Box(GameObject.Find("What she could take").GetComponentsInChildren<HandLettering>().First(l => l.Words == "DRAW YOUR PISTOL"));
            foreach (var row in LettersOf("Tape")) Assert.IsFalse(new Rect(prompt.x - 20f, prompt.y - 6f, prompt.width + 100f, prompt.height + 12f).Overlaps(Box(row)), row.Words);
            var all = Object.FindObjectsByType<Placed>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(p => p.ForLarge.anchor != p.ForFingers.anchor || p.name == "Her clock").Where(p => !NotAtOnce.Contains(p.name) || p.name == "Tape").ToArray();
            Rect Of(Placed one) => new Rect(Vector2.Scale(one.ForLarge.anchor, Screens[0]) + one.ForLarge.at - ((RectTransform)one.transform).rect.size * one.ForLarge.scale * 0.5f, ((RectTransform)one.transform).rect.size * one.ForLarge.scale);
            foreach (var one in all)
                foreach (var other in all)
                    if (one != other && one.name != "What she could take" && other.name != "What she could take") Assert.IsFalse(Of(one).Overlaps(Of(other)), one.name + " and " + other.name);
        }

        // ---- a call comes in ----

        [UnityTest]
        public IEnumerator WhenSomebodyCallsTheEveningIsKeptAndWaits()
        {
            yield return Continue(Fact.MetOdell | Fact.HasTheBell);
            yield return Wait(1f);
            string file = Directory.GetFiles(folder).SingleOrDefault();
            if (file != null) File.Delete(file);
            chapter.SendMessage("OnApplicationPause", true);
            Assert.IsTrue(chapter.Paused, "it goes on without her");
            Assert.AreEqual(1, Directory.GetFiles(folder).Length, "nothing is kept");
            Assert.IsTrue(SavedGame.Load().happened.HasFlag(Fact.HasTheBell));
            chapter.SendMessage("OnApplicationPause", false);
            Assert.IsTrue(chapter.Paused, "it goes on before anybody is ready");
        }

        [UnityTest]
        public IEnumerator ACallOnTheTitleOrWhileSheReadsTheMapStopsNothing()
        {
            chapter.SendMessage("OnApplicationPause", true);
            Assert.IsFalse(chapter.Paused);
            Assert.AreEqual(0, Directory.GetFiles(folder).Length);
            yield return Begin();
            yield return Wait(1.5f);
            var map = Object.FindFirstObjectByType<PaperMap>();
            map.Open();
            chapter.SendMessage("OnApplicationPause", true);
            Assert.IsFalse(chapter.Paused, "two pages over each other");
            Assert.IsTrue(map.IsOpen);
        }

        // ---- without a phone ----

        [UnityTest]
        public IEnumerator OnAComputerTheMouseCanBeTheFinger()
        {
            mouse = InputSystem.AddDevice<Mouse>("Test mouse");
            yield return Begin();
            yield return Wait(1.6f);
            Choices.WithFingers = true;
            yield return Wait(0.6f);
            Assert.IsTrue(fingers.Shown);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            var thrown = new List<Fists.Move>();
            wren.GetComponent<Fists>().Threw += thrown.Add;
            Vector2 at = Whole * new Vector2(0.15f, 0.3f);
            void Say(Vector2 to, bool pressed) => InputSystem.QueueStateEvent(mouse, new MouseState { position = to }.WithButton(MouseButton.Left, pressed));
            Say(at, true);
            yield return null;
            yield return null;
            Say(at + Vector2.up * (ThumbStick.Reach * fingers.Scale), true);
            yield return Wait(1f);
            Assert.Greater(wren.Speed, 0.8f, "she does not walk");
            Say(at, false);
            yield return Wait(0.6f);
            Assert.AreEqual(0, thrown.Count, "whoever drags the stick strikes");
            Assert.Less(wren.Speed, 0.1f);
            Hold(Key.W);
            yield return Wait(0.8f);
            Assert.Greater(wren.Speed, 0.8f, "keys go on working");
            LetGo();
            Assert.IsTrue(fingers.Shown, "and do not take the buttons away");
            Choices.WithFingers = false;
        }
    }
}
