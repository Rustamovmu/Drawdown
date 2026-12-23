using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    public class RecorderTests
    {
        const float Step = 1f / 60f;
        readonly List<WorldSound> heard = new List<WorldSound>();
        TapeRecorder recorder;
        SoundCue bark, bell;

        [SetUp]
        public void SetUp()
        {
            recorder = new GameObject("Recorder").AddComponent<TapeRecorder>();
            recorder.enabled = false; // the tests move time along themselves
            bark = Cue("DOG BARK");
            bell = Cue("BELL");
            heard.Clear();
            WorldSound.Made += heard.Add;
        }

        [TearDown]
        public void TearDown()
        {
            WorldSound.Made -= heard.Add;
            Object.DestroyImmediate(recorder.gameObject);
            Object.DestroyImmediate(bark);
            Object.DestroyImmediate(bell);
        }

        [Test]
        public void KeepsASoundMadeNearby()
        {
            Record(bark, metresAway: 5f);
            Assert.AreSame(bark, recorder.Current.Loudest);
        }

        [Test]
        public void DoesNotHearASoundThatIsTooFarAway()
        {
            Record(bark, metresAway: 31f);
            Assert.Greater(recorder.Current.Length, 0f, "should still have recorded the silence");
            Assert.IsNull(recorder.Current.Loudest);
        }

        [Test]
        public void DoesNotHearASoundMadeBeforeTheButtonWasPressed()
        {
            Make(bark, 5f);
            recorder.StartRecording();
            Run(1f);
            recorder.StopRecording();
            Assert.Greater(recorder.Current.Length, 0f);
            Assert.IsNull(recorder.Current.Loudest);
        }

        [Test]
        public void PlaysTheSoundBackWhereverTheRecorderIsNow()
        {
            Record(bark, metresAway: 5f);
            var elsewhere = new Vector3(100f, -10f, 40f);
            recorder.transform.position = elsewhere;

            PlayToTheEnd();

            Assert.AreEqual(1, heard.Count);
            Assert.AreSame(bark, heard[0].Cue);
            Assert.AreEqual(elsewhere, heard[0].Position);
            Assert.IsTrue(heard[0].FromTape);
        }

        [Test]
        public void KeepsTheSilenceBeforeTheSound()
        {
            Record(bark, metresAway: 5f, silenceFirst: 2f);
            heard.Clear();
            recorder.TogglePlay();
            Run(1.9f);
            Assert.IsEmpty(heard);
            Run(0.2f);
            Assert.AreEqual(1, heard.Count);
        }

        [Test]
        public void ACloserRecordingCarriesFurther()
        {
            Record(bark, metresAway: 2f);
            PlayToTheEnd();
            float close = heard[0].Carry;
            Record(bark, metresAway: 20f);
            PlayToTheEnd();
            Assert.Greater(close, heard[0].Carry * 1.5f);
        }

        [Test]
        public void TheSmallSpeakerNeverCarriesAsFarAsTheRealSound()
        {
            Record(bark, metresAway: 0f);
            PlayToTheEnd();
            Assert.Less(heard[0].Carry, bark.carry);
            Assert.Greater(heard[0].Carry, bark.carry * 0.4f);
        }

        [Test]
        public void AnAccidentalTapKeepsTheOldRecording()
        {
            Record(bark, metresAway: 5f);
            recorder.StartRecording();
            Run(0.2f);
            recorder.StopRecording();
            Assert.AreSame(bark, recorder.Current.Loudest);
        }

        [Test]
        public void RecordingAgainReplacesWhatWasOnTheTape()
        {
            Record(bark, metresAway: 5f);
            Record(bell, metresAway: 5f);
            PlayToTheEnd();
            Assert.AreEqual(1, heard.Count);
            Assert.AreSame(bell, heard[0].Cue);
        }

        [Test]
        public void StopsRecordingWhenTheTapeRunsOut()
        {
            recorder.StartRecording();
            Assert.AreEqual(TapeRecorder.State.Recording, recorder.Mode);
            Run(Tape.Capacity + 1f);
            Assert.AreEqual(TapeRecorder.State.Stopped, recorder.Mode);
            Assert.AreEqual(Tape.Capacity, recorder.Current.Length, 0.05f);
        }

        [Test]
        public void StopsPlayingAtTheEndOfTheRecording()
        {
            Record(bark, metresAway: 5f);
            recorder.TogglePlay();
            Assert.AreEqual(TapeRecorder.State.Playing, recorder.Mode);
            Run(recorder.Current.Length + 0.1f);
            Assert.AreEqual(TapeRecorder.State.Stopped, recorder.Mode);
        }

        [Test]
        public void PressingPlayAgainStopsTheTape()
        {
            Record(bark, metresAway: 5f, silenceFirst: 2f);
            heard.Clear();
            recorder.TogglePlay();
            Run(1f);
            recorder.TogglePlay();
            Run(3f);
            Assert.AreEqual(TapeRecorder.State.Stopped, recorder.Mode);
            Assert.IsEmpty(heard);
            PlayToTheEnd();
            Assert.AreEqual(1, heard.Count, "should start again from the beginning");
        }

        [Test]
        public void ABlankTapeDoesNotPlay()
        {
            Record(bark, metresAway: 5f);
            recorder.ChangeTape(1);
            recorder.TogglePlay();
            Assert.AreEqual(TapeRecorder.State.Stopped, recorder.Mode);
        }

        [Test]
        public void KeepsFourTapesApart()
        {
            Record(bark, metresAway: 5f);
            recorder.ChangeTape(1);
            Assert.AreEqual(0f, recorder.Current.Length);
            Record(bell, metresAway: 5f);
            recorder.ChangeTape(TapeRecorder.TapeCount - 1);
            Assert.AreSame(bark, recorder.Current.Loudest, "four steps on should be the first tape again");
            recorder.ChangeTape(1);
            Assert.AreSame(bell, recorder.Current.Loudest);
            recorder.ChangeTape(-1);
            Assert.AreSame(bark, recorder.Current.Loudest);
        }

        [Test]
        public void ChangingTheTapeStopsTheMusic()
        {
            Record(bark, metresAway: 5f, silenceFirst: 1f);
            heard.Clear();
            recorder.TogglePlay();
            Run(0.5f);
            recorder.ChangeTape(1);
            Run(3f);
            Assert.AreEqual(TapeRecorder.State.Stopped, recorder.Mode);
            Assert.IsEmpty(heard);
        }

        // ---- helpers ----

        static SoundCue Cue(string label)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.label = label;
            cue.carry = 30f;
            return cue;
        }

        void Record(SoundCue cue, float metresAway, float silenceFirst = 0.5f)
        {
            recorder.StartRecording();
            Run(silenceFirst);
            Make(cue, metresAway);
            Run(0.5f);
            recorder.StopRecording();
        }

        void PlayToTheEnd()
        {
            heard.Clear();
            recorder.TogglePlay();
            Run(Tape.Capacity + 0.5f);
        }

        void Make(SoundCue cue, float metresAway) =>
            WorldSound.Make(new WorldSound(cue, 0, recorder.transform.position + Vector3.right * metresAway, cue.carry));

        void Run(float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / Step);
            for (int i = 0; i < steps; i++) recorder.Tick(Step);
        }
    }
}
