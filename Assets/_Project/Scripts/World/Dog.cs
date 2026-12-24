using UnityEngine;

namespace Drawdown
{
    /// <summary>Bosun, the Farrows' dog. Barks at the road, and stops to listen when he hears himself on tape.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class Dog : MonoBehaviour, ISpared
    {
        const float ListenSeconds = 2.4f;
        static readonly int BarkTrigger = Animator.StringToHash("Bark");
        static readonly int ListeningFlag = Animator.StringToHash("Listening");

        [SerializeField] SoundCue bark;

        Animator body;
        AudioSource voice;
        float untilNextBark = 1.5f;
        float listenLeft;
        int barksLeft;

        public bool IsListening => listenLeft > 0f;

        public void Configure(SoundCue barkCue) => bark = barkCue;

        void Awake()
        {
            voice = GetComponent<AudioSource>();
            body = GetComponentInChildren<Animator>();
            WorldSound.Made += Hear;
        }

        void OnDestroy() => WorldSound.Made -= Hear;

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (IsListening)
            {
                listenLeft -= deltaTime;
                if (IsListening) return;
                if (body != null) body.SetBool(ListeningFlag, false);
                barksLeft = 2;
                untilNextBark = 0f;
            }

            untilNextBark -= deltaTime;
            if (untilNextBark > 0f) return;

            if (barksLeft == 0) barksLeft = Random.Range(2, 4);
            Bark();
            barksLeft--;
            untilNextBark = barksLeft > 0 ? Random.Range(0.42f, 0.6f) : Random.Range(3f, 5.5f);
        }

        void Bark()
        {
            int take = Random.Range(0, Mathf.Max(1, bark.clips.Length));
            if (take < bark.clips.Length) voice.PlayOneShot(bark.clips[take]);
            if (body != null) body.SetTrigger(BarkTrigger);
            WorldSound.Make(new WorldSound(bark, take, transform.position, bark.carry));
        }

        void Hear(WorldSound sound)
        {
            if (!sound.FromTape || sound.Cue != bark || sound.LoudnessAt(transform.position) <= 0f) return;
            listenLeft = ListenSeconds;
            if (body != null) body.SetBool(ListeningFlag, true);
        }
    }
}
