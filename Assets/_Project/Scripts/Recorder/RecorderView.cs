using UnityEngine;

namespace Drawdown
{
    /// <summary>What the recorder looks and sounds like: turning reels, the lamp, the keys, and a small tired speaker.</summary>
    [RequireComponent(typeof(TapeRecorder))]
    public class RecorderView : MonoBehaviour
    {
        const float ReelDegreesPerSecond = 170f;
        const float HissFadePerSecond = 0.6f;

        [SerializeField] AudioSource speaker, hiss, keys;
        [SerializeField] AudioClip keyDown, keyUp;
        [SerializeField] Transform[] reels = new Transform[2];
        [SerializeField] GameObject lamp;
        [SerializeField] float hissVolume = 0.12f;

        TapeRecorder recorder;
        TapeRecorder.State shown = TapeRecorder.State.Stopped;

        void Awake()
        {
            recorder = GetComponent<TapeRecorder>();
            recorder.Played += PlayMark;
            lamp.SetActive(false);
        }

        void OnDestroy() => recorder.Played -= PlayMark;

        void LateUpdate()
        {
            if (recorder.Mode != shown) Change(recorder.Mode);

            bool running = shown != TapeRecorder.State.Stopped;
            if (running)
                foreach (Transform reel in reels) reel.Rotate(0f, ReelDegreesPerSecond * Time.deltaTime, 0f, Space.Self);

            float wanted = shown == TapeRecorder.State.Playing ? hissVolume : running ? hissVolume * 0.25f : 0f;
            hiss.volume = Mathf.MoveTowards(hiss.volume, wanted, HissFadePerSecond * Time.deltaTime);
            if (hiss.volume > 0f && !hiss.isPlaying) hiss.Play();
            else if (hiss.volume <= 0f && hiss.isPlaying) hiss.Stop();

            // An old motor never holds quite the same speed.
            speaker.pitch = 1f + 0.012f * Mathf.Sin(Time.time * 4.4f) + 0.005f * Mathf.Sin(Time.time * 27f);
        }

        void Change(TapeRecorder.State mode)
        {
            keys.PlayOneShot(mode == TapeRecorder.State.Stopped ? keyUp : keyDown);
            if (shown == TapeRecorder.State.Playing) speaker.Stop();
            lamp.SetActive(mode == TapeRecorder.State.Recording);
            shown = mode;
        }

        void PlayMark(Tape.Mark mark)
        {
            if (mark.Take < mark.Cue.clips.Length && mark.Cue.clips[mark.Take] != null)
                speaker.PlayOneShot(mark.Cue.clips[mark.Take], Mathf.Lerp(0.25f, 1f, mark.Loudness));
        }
    }
}
