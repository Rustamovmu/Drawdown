using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>A microphone that only hears what a test says into it. No test ever opens a real one.</summary>
    public class PretendEar : IEar
    {
        readonly Queue<float> waiting = new Queue<float>();
        readonly System.Random dice = new System.Random(5);

        public bool Agrees = true;
        public int Opens;
        /// <summary>The computer has not allowed it yet: it hands out nothing at all.</summary>
        public bool Mute;
        public bool IsOpen;
        public bool There { get; set; } = true;

        public int Rate => 16000;
        /// <summary>On a phone the answer comes when somebody has tapped on it.</summary>
        public bool AnswersLater;
        public Action<bool> Answer { get; private set; }

        public void Ask(Action<bool> answer)
        {
            Answer = answer;
            if (!AnswersLater) answer(Agrees);
        }

        public bool Open()
        {
            Opens++;
            return IsOpen = true;
        }

        public void Close()
        {
            IsOpen = false;
            waiting.Clear();
        }

        public int Read(float[] into)
        {
            int n = Mathf.Min(into.Length, waiting.Count);
            for (int i = 0; i < n; i++) into[i] = waiting.Dequeue();
            return n;
        }

        /// <summary>So loud, in decibels below the loudest there is.</summary>
        public void Hears(float decibels, float seconds)
        {
            if (!IsOpen) return;
            float loud = Mathf.Pow(10f, decibels / 20f) * Mathf.Sqrt(3f);
            for (int i = 0; i < seconds * Rate; i++) waiting.Enqueue(Mute ? 0f : Mathf.Clamp((float)(dice.NextDouble() * 2 - 1) * loud, -1f, 1f));
        }
    }

    /// <summary>What the player says out loud. Off until they say yes, and gone when the game closes.</summary>
    public class VoiceTests
    {
        const float Step = 1f / 50f, Room = -62f, Whisper = -44f, Talk = -27f, Scream = -4f;

        readonly List<Object> spawned = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        PretendEar ear;
        Voice voice;
        TapeRecorder recorder;

        [SetUp]
        public void SetUp()
        {
            ear = new PretendEar();
            voice = Spawn("Wren").AddComponent<Voice>();
            voice.enabled = false;
            voice.transform.position = new Vector3(40f, 0f, 7f);
            voice.Listen(ear);
            recorder = Spawn("Recorder").AddComponent<TapeRecorder>();
            recorder.enabled = false;
            recorder.transform.position = voice.transform.position;
            heard.Clear();
            WorldSound.Made += heard.Add;
        }

        [TearDown]
        public void TearDown()
        {
            WorldSound.Made -= heard.Add;
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
            Voice.Agreed = false;
        }

        // ---- yes and no ----

        [Test]
        public void NobodyListensUntilThePlayerSaysYes()
        {
            Go(3f, Talk);
            Assert.IsFalse(voice.On);
            Assert.AreEqual(0, ear.Opens, "the microphone was opened and nobody had been asked");
            Assert.IsEmpty(heard);
        }

        [Test]
        public void IfTheComputerSaysNoItStaysOff()
        {
            ear.Agrees = false;
            voice.TurnOn();
            Assert.IsFalse(voice.On);
            Assert.IsTrue(voice.Refused);
            Assert.IsFalse(voice.Missing, "there is a microphone, it only may not be used");
            Assert.AreEqual(0, ear.Opens);
        }

        [Test]
        public void AComputerWithoutAMicrophoneIsNotOneThatSaysNo()
        {
            ear.Agrees = ear.There = false;
            voice.TurnOn();
            Assert.IsTrue(voice.Refused && voice.Missing);
            ear.Agrees = ear.There = true; // somebody has plugged one in
            voice.TurnOn();
            Assert.IsTrue(voice.On);
            Assert.IsFalse(voice.Missing);
        }

        [Test]
        public void ThePlayerCanTakeItBack()
        {
            Yes();
            voice.TurnOff();
            Assert.IsFalse(voice.On);
            Assert.IsFalse(ear.IsOpen, "it still listens");
            Assert.IsFalse(Voice.Agreed);
        }

        [Test]
        public void WhileThePlayerIsInAnotherProgramNobodyListens()
        {
            Yes();
            voice.PlayerIsHere(false);
            Assert.IsFalse(ear.IsOpen, "it listens to what is said to somebody else");
            voice.PlayerIsHere(true);
            Assert.IsTrue(ear.IsOpen);
            Assert.IsTrue(voice.On);
        }

        [Test]
        public void WhileTheComputerIsStillAskingItSaysSoAndTriesAgain()
        {
            ear.Mute = true;
            voice.TurnOn();
            Go(4f, Talk);
            Assert.IsTrue(voice.Refused, "it does not notice that it hears nothing at all");
            Assert.Greater(ear.Opens, 1, "it never tries again");
            ear.Mute = false;
            Go(1f, Room);
            Assert.IsFalse(voice.Refused);
            Go(1f, Talk);
            Assert.IsNotEmpty(heard);
        }

        // ---- what counts ----

        [Test]
        public void WhatIsSaidOutLoudIsHeardWhereSheStands()
        {
            Yes();
            Go(1.2f, Talk);
            Assert.IsNotEmpty(heard, "nobody has heard it");
            Assert.IsTrue(heard.All(s => !s.FromTape && !s.Echo));
            Assert.Less(Vector3.Distance(heard[0].Position, voice.transform.position), 2f);
            Assert.That(heard.Max(s => s.Carry), Is.InRange(8f, 20f), "talking");
            Assert.IsTrue(heard[0].Cue.label.All(HandAlphabet.CanWrite), heard[0].Cue.label);
        }

        [Test]
        public void AScreamCarriesFurtherThanAWhisper()
        {
            Yes();
            Go(1f, Whisper);
            float whispered = heard.Count == 0 ? 0f : heard.Max(s => s.Carry);
            Assert.Greater(whispered, 1f, "nobody hears a whisper");
            Assert.Less(whispered, 5f);
            Go(1f, Room);
            heard.Clear();
            Go(1f, Scream);
            Assert.Greater(heard.Max(s => s.Carry), 60f);
        }

        [Test]
        public void SheIsHeardForAsLongAsSheSpeaks()
        {
            Yes();
            Go(3f, Talk);
            int during = heard.Count;
            Assert.Greater(during, 8, "one noise at the beginning, and then nothing");
            Go(1f, Room);
            int after = heard.Count;
            Go(3f, Room);
            Assert.AreEqual(after, heard.Count, "she is silent and still heard");
        }

        [Test]
        public void KeysThatClickAreNotAVoice()
        {
            Yes();
            for (int i = 0; i < 25; i++)
            {
                ear.Hears(-14f, 0.03f);
                ear.Hears(Room, 0.17f);
                Tick(0.2f);
            }
            Assert.IsEmpty(heard, "it hears the player's own keyboard");
        }

        [Test]
        public void AFanIsNotAVoiceForLong()
        {
            Yes();
            Go(10f, -40f);
            heard.Clear();
            Go(15f, -40f);
            Assert.IsEmpty(heard, "it takes a fan for somebody");
            Go(1f, -18f);
            Assert.IsNotEmpty(heard, "she cannot be heard over it");
        }

        [Test]
        public void ItDoesNotHearTheGameItself()
        {
            Yes();
            // Loudspeakers: whatever the game plays comes back through the microphone, a little later and softer.
            for (int i = 0; i < 60; i++) Playing(i % 3 == 0 ? -16f : -30f, 14f);
            heard.Clear();
            for (int i = 0; i < 60; i++) Playing(i % 3 == 0 ? -16f : -30f, 14f);
            Assert.IsEmpty(heard, "the game frightens itself");
            voice.GameLevel = -30f;
            Go(1f, -12f);
            Assert.IsNotEmpty(heard, "she cannot shout over the music");
        }

        [Test]
        public void WithHeadphonesAWhisperCountsWhileTheMusicPlays()
        {
            Yes();
            voice.GameLevel = -16f;
            Go(6f, Room);
            Go(1f, Whisper);
            Assert.IsNotEmpty(heard);
        }

        [Test]
        public void WhileSheTalksToSomebodyItDoesNotCount()
        {
            Yes();
            voice.Quiet = true;
            Go(2f, Talk);
            Assert.IsEmpty(heard);
            Assert.Greater(voice.Level, 0f, "the player cannot see that it is still listening");
        }

        [Test]
        public void HoweverLongSheScreamsItIsOneScream()
        {
            Yes();
            Go(2.5f, Scream);
            Assert.AreEqual(1, heard.Count(s => !s.GoesOn));
            Assert.Greater(heard.Count(s => s.GoesOn), 6);
            Assert.AreEqual(1, heard.Select(s => s.Cue).Distinct().Count());
        }

        // ---- on a tape ----

        [Test]
        public void SheCanTapeHerselfAndBeHeardSomewhereElse()
        {
            Yes();
            TapeHerself(2f);
            Assert.AreEqual(1, recorder.Current.Marks.Count, "one sentence is one thing on the tape");
            SoundCue cue = recorder.Current.Marks[0].Cue;
            AudioClip clip = cue.clips[recorder.Current.Marks[0].Take];
            Assert.That(clip.length, Is.InRange(1.8f, 2.8f));
            var samples = new float[clip.samples];
            clip.GetData(samples, 0);
            Assert.Greater(samples.Max(), 0.05f, "there is nothing on it");

            recorder.transform.position += Vector3.right * 50f;
            heard.Clear();
            recorder.TogglePlay();
            float first = -1f, last = -1f;
            for (float t = 0f; t < 6f; t += Step)
            {
                int before = heard.Count;
                recorder.Tick(Step);
                if (heard.Count == before) continue;
                if (first < 0f) first = t;
                last = t;
            }
            Assert.IsTrue(heard.All(s => s.FromTape && s.Cue == cue && (s.Position - recorder.transform.position).sqrMagnitude < 1f));
            Assert.Greater(last - first, 1.4f, "it only makes a noise when it begins");
        }

        [Test]
        public void WhoBeginsToRecordInTheMiddleOfASentenceHasItToo()
        {
            Yes();
            Go(0.8f, Talk);
            recorder.StartRecording();
            Go(1f, Talk);
            recorder.StopRecording();
            Assert.AreEqual(1, recorder.Current.Marks.Count);
        }

        [Test]
        public void AfterwardsItIsRememberedWhatSheSaid()
        {
            Yes();
            Go(1.5f, Talk);
            Go(1f, Room);
            Go(0.25f, Talk);
            Go(1f, Room);
            Assert.AreEqual(1, voice.Said.Count, "a cough is not a sentence");
            Assert.That(voice.Said[0].clips[0].length, Is.InRange(1.3f, 2.3f));
        }

        [Test]
        public void OnlyTheLastFewThingsAreKeptAndWhatIsOnATape()
        {
            Yes();
            TapeHerself(1f);
            SoundCue taped = recorder.Current.Marks[0].Cue;
            for (int i = 0; i < 12; i++)
            {
                Go(1f, Talk);
                Go(0.8f, Room);
            }
            Assert.LessOrEqual(voice.Said.Count, 6);
            Assert.IsTrue(taped != null && taped.clips[0] != null, "it was taken off her tape");
        }

        [Test]
        public void HerVoiceIsNeverWrittenDown()
        {
            Yes();
            TapeHerself(1.5f);
            SoundCue cue = recorder.Current.Marks[0].Cue;
            var game = new SavedGame { tapes = new[] { SavedGame.Pack(recorder.Current) } };
            Assert.IsEmpty(game.tapes[0].marks);
            StringAssert.DoesNotContain(cue.name, game.Written());
        }

        [Test]
        public void WhenTheGameClosesItIsGone()
        {
            Yes();
            TapeHerself(1.5f);
            SoundCue cue = recorder.Current.Marks[0].Cue;
            AudioClip clip = cue.clips[0];
            Object.DestroyImmediate(voice.gameObject);
            Assert.IsFalse(ear.IsOpen, "it still listens");
            Assert.IsTrue(clip == null, "what she said is still there");
        }

        // ---- helpers ----

        void Yes()
        {
            voice.TurnOn();
            Assert.IsTrue(voice.On && ear.IsOpen);
            Go(2f, Room);
            heard.Clear();
        }

        void TapeHerself(float seconds)
        {
            recorder.StartRecording();
            Go(0.5f, Room);
            Go(seconds, Talk);
            Go(0.8f, Room);
            recorder.StopRecording();
        }

        /// <summary>A fifth of a second of music, and what the microphone hears of it a moment later.</summary>
        void Playing(float level, float softer)
        {
            voice.GameLevel = level;
            Go(0.1f, last);
            last = Mathf.Max(Room, level - softer);
            Go(0.1f, last);
        }

        float last = Room;

        void Go(float seconds, float decibels)
        {
            for (float t = 0f; t < seconds - 0.001f; t += Step)
            {
                ear.Hears(decibels, Step);
                Tick(Step);
            }
        }

        void Tick(float seconds)
        {
            voice.Tick(seconds);
            recorder.Tick(seconds);
        }

        GameObject Spawn(string name)
        {
            var thing = new GameObject(name);
            spawned.Add(thing);
            return thing;
        }
    }
}
