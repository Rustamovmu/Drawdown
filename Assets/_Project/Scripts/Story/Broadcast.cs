using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>The valley station, thirty-three years after it closed: one man, one poem, and always the same place where he stops.</summary>
    public class Broadcast : MonoBehaviour
    {
        const float Pause = 0.55f, Silence = 6.5f;
        const float Understood = 13f;       // metres from which she can make out the words
        const float Carries = 34f;

        /// <summary>Alfred Tennyson, Crossing the Bar. A row for each clip of the cue.</summary>
        public static readonly string[] Poem =
        {
            "SUNSET AND EVENING STAR, AND ONE CLEAR CALL FOR ME...",
            "AND MAY THERE BE NO MOANING OF THE BAR WHEN I PUT OUT TO SEA,",
            "BUT SUCH A TIDE AS MOVING SEEMS ASLEEP, TOO FULL FOR SOUND AND FOAM,",
            "WHEN THAT WHICH DREW FROM OUT THE BOUNDLESS DEEP TURNS AGAIN HOME.",
            "TWILIGHT AND EVENING BELL, AND AFTER THAT THE DARK"
        };

        public static readonly string[] LastVerse =
        {
            "FOR THOUGH FROM OUT OUR BOURNE OF TIME AND PLACE THE FLOOD MAY BEAR ME FAR,",
            "I HOPE TO SEE MY PILOT FACE TO FACE WHEN I HAVE CROSSED THE BAR."
        };

        /// <summary>A line of it can be understood where Wren is, for so many seconds.</summary>
        public static event Action<string, float> Understand;

        [SerializeField] SoundCue poem;
        [SerializeField] AudioSource voice, ether;
        [SerializeField] AudioClip searching;
        [SerializeField] Transform wren;

        int next;
        float left = 1f, full, etherFull;
        bool onAir;

        public bool OnAir
        {
            get => onAir;
            set
            {
                if (onAir == value) return;
                onAir = value;
                next = 0;
                left = 1f;
                if (value)
                {
                    ether.Play();
                    return;
                }
                voice.Stop();
                ether.Stop();
            }
        }

        /// <summary>1 as loud as it is, less while somebody talks beside it.</summary>
        public float Share { get; set; } = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetListeners() => Understand = null;

        void Awake()
        {
            full = voice.volume;
            etherFull = ether.volume;
        }

        void Update()
        {
            voice.volume = Mathf.MoveTowards(voice.volume, full * Share, Time.deltaTime * 0.8f);
            ether.volume = Mathf.MoveTowards(ether.volume, etherFull * Share, Time.deltaTime * 0.5f);
            if (!onAir) return;
            left -= Time.deltaTime;
            if (left <= 0f) Say();
        }

        /// <summary>He comes to this line now. Returns how long he takes over it.</summary>
        public float SkipTo(int line)
        {
            next = line;
            return Say();
        }

        float Say()
        {
            int line = next;
            AudioClip clip = poem.clips[line];
            next = (line + 1) % Poem.Length;
            left = clip.length + (next == 0 ? Silence : Pause);
            if (line == 0 && searching != null) voice.PlayOneShot(searching, 0.25f);
            voice.clip = clip;
            voice.Play();
            // Whoever listens for footsteps takes no notice of him: he has been reading for thirty-three years.
            WorldSound.Make(new WorldSound(poem, line, transform.position, Carries, echo: true));
            if (wren != null && Vector3.Distance(wren.position, transform.position) < Understood) Understand?.Invoke(Poem[line], clip.length + 0.4f);
            return clip.length;
        }
    }
}
