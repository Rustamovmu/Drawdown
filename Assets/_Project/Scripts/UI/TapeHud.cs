using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>The cassette in the corner of the screen: what is on it, how far it has run, and which keys do what.</summary>
    public class TapeHud : MonoBehaviour
    {
        const float FullPack = 1f, EmptyPack = 0.36f;
        const float ReelDegreesPerSecond = 170f;
        const float NeedleRest = 46f, NeedleFull = -46f;
        const float FadePerSecond = 5f;

        [SerializeField] RecorderCarrier carrier;
        [SerializeField] Roll roll;
        [SerializeField] CanvasGroup tape, meter;
        [SerializeField] HandLettering label;
        [SerializeField] RectTransform[] reels = new RectTransform[2];
        [SerializeField] RectTransform[] packs = new RectTransform[2];
        [SerializeField] RectTransform needle;
        [SerializeField] Image lamp;
        [SerializeField] HandLettering[] keys = new HandLettering[4];
        [SerializeField] HandLettering[] hints = new HandLettering[4];
        [SerializeField] Color lampOn = Color.white, lampOff = Color.black;

        void LateUpdate()
        {
            TapeRecorder recorder = carrier.Recorder;
            bool running = recorder.Mode != TapeRecorder.State.Stopped;
            Fade(tape, carrier.WithinReach && (running || !Fingers.On || !carrier.Stowed)); // beside her in a car fingers can only stop it
            Fade(meter, running && carrier.WithinReach);

            label.Words = Label(recorder);
            float played = recorder.Position / Tape.Capacity;
            packs[0].localScale = Vector3.one * PackSize(1f - played);
            packs[1].localScale = Vector3.one * PackSize(played);
            if (running)
                foreach (RectTransform reel in reels) reel.Rotate(0f, 0f, ReelDegreesPerSecond * Time.deltaTime);

            needle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(NeedleRest, NeedleFull, recorder.Needle));
            lamp.color = recorder.Mode == TapeRecorder.State.Recording ? lampOn : lampOff;
            ShowKeys(recorder);
        }

        // The area of tape on a reel is what shrinks evenly, not its width.
        static float PackSize(float share) =>
            Mathf.Sqrt(Mathf.Lerp(EmptyPack * EmptyPack, FullPack * FullPack, share));

        static void Fade(CanvasGroup group, bool visible) =>
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, FadePerSecond * Time.deltaTime);

        string Label(TapeRecorder recorder)
        {
            string number = (recorder.Selected + 1) + " ";
            if (recorder.Mode == TapeRecorder.State.Recording) return number + "...";
            if (recorder.Current.IsBlank) return number + "-";
            SoundCue sound = recorder.Current.Loudest;
            if (sound == null) return number + "JUST HISS";
            Lost one = Lost.On(sound);
            return number + (one != null && roll != null && roll.Knows(one.Key) ? one.Name : sound.label);
        }

        void ShowKeys(TapeRecorder recorder)
        {
            string place = carrier.Holding ? "PUT DOWN" : "PICK UP";
            switch (recorder.Mode)
            {
                case TapeRecorder.State.Recording:
                    Show(0, "R", "LET GO TO STOP");
                    Show(1, "", "");
                    break;
                case TapeRecorder.State.Playing:
                    Show(0, "", "");
                    Show(1, "F", "STOP");
                    break;
                default:
                    Show(0, "R", recorder.Current.IsBlank ? "HOLD TO RECORD" : "HOLD TO RECORD AGAIN");
                    Show(1, recorder.Current.IsBlank ? "" : "F", recorder.Current.IsBlank ? "" : "PLAY");
                    break;
            }
            Show(2, carrier.Stowed ? "" : "G", carrier.Stowed ? "" : place);
            Show(3, carrier.Holding ? "Q" : "", carrier.Holding ? "THROW" : "");
        }

        /// <summary>For fingers the buttons themselves say it.</summary>
        void Show(int row, string key, string hint)
        {
            if (Fingers.On) key = hint = "";
            keys[row].Words = key;
            hints[row].Words = hint;
        }
    }
}
