using UnityEngine;

namespace Drawdown
{
    /// <summary>What doors and windows sound like. A few speakers go to wherever something creaks or breaks.</summary>
    public class Racket : MonoBehaviour
    {
        public enum Kind { Creak, Shut, Slam, Rattle, Thump, Gives, Tap, Glass }

        static Racket here;

        [Tooltip("In the order of the kinds.")]
        [SerializeField] SoundCue[] cues = new SoundCue[0];
        [SerializeField] AudioSource[] speakers = new AudioSource[0];

        int next;

        void OnEnable() => here = this;

        void OnDisable()
        {
            if (here == this) here = null;
        }

        /// <param name="carry">How far it is heard, in metres. 0 if whatever hunts her makes it: that is no news to them.</param>
        public static void Make(Kind kind, Vector3 at, float carry, float volume = 1f)
        {
            SoundCue cue = here != null && (int)kind < here.cues.Length ? here.cues[(int)kind] : null;
            int take = cue != null && cue.clips.Length > 0 ? Random.Range(0, cue.clips.Length) : 0;
            if (cue != null && cue.clips.Length > 0) here.Play(cue.clips[take], at, volume);
            if (carry > 0f) WorldSound.Make(new WorldSound(cue, take, at, carry));
        }

        void Play(AudioClip clip, Vector3 at, float volume)
        {
            if (speakers.Length == 0) return;
            AudioSource speaker = speakers[next = (next + 1) % speakers.Length];
            speaker.transform.position = at;
            speaker.pitch = Random.Range(0.94f, 1.06f);
            speaker.PlayOneShot(clip, volume);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => here = null;
    }
}
