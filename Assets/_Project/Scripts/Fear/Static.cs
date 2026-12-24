using UnityEngine;

namespace Drawdown
{
    /// <summary>Wren's walkie-talkie. It hisses when one of them is near, and closer still there are words in it that nobody can understand.</summary>
    public class Static : MonoBehaviour
    {
        const float From = 26f, Close = 7f;                 // metres
        const float Rises = 0.5f, Falls = 0.3f;             // a second
        const float FromFear = 0.8f, Loud = 0.2f, Voices = 0.12f, VoicesFrom = 0.65f;

        [SerializeField] Transform wren;
        [SerializeField] AudioSource hiss, whispers;

        /// <summary>0 to 1.</summary>
        public float Level { get; private set; }
        /// <summary>Somebody is talking through it.</summary>
        public bool Quiet { get; set; }

        public void Configure(Transform prey, AudioSource theHiss, AudioSource theWhispers)
        {
            wren = prey;
            hiss = theHiss;
            whispers = theWhispers;
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            float wanted = Quiet ? 0f : Mathf.Max(Dread.Level * FromFear, Mathf.InverseLerp(From, Close, Hunters.Nearest(wren.position)));
            Level = Mathf.MoveTowards(Level, wanted, (wanted > Level ? Rises : Falls) * deltaTime);
            Play(hiss, Level * Level * Loud);
            Play(whispers, Mathf.InverseLerp(VoicesFrom, 1f, Level) * Voices);
        }

        static void Play(AudioSource source, float volume)
        {
            if (source == null) return;
            source.volume = volume;
            if (volume > 0f && !source.isPlaying) source.Play();
            else if (volume <= 0f && source.isPlaying) source.Stop();
        }
    }
}
