using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// When one of them is ended it says something, twice, as if from under water. Only a tape can make out the words.
    /// The voice stays where it fell and murmurs whenever Wren comes back, until she has heard who it was.
    /// </summary>
    public class LastWords : MonoBehaviour
    {
        const float Begins = 1.2f, Pause = 1.1f, Fainter = 0.75f;
        const int AtOnce = 2;
        const float Within = 14f, Again = 11f; // metres, seconds after the last time

        [SerializeField] MonoBehaviour mortal;
        [SerializeField] SoundCue words;
        [SerializeField] Transform wren;
        [SerializeField] Roll roll;
        [SerializeField] AudioSource murmur;

        float since = -1f, next;
        int said;

        public SoundCue Cue => words;
        public MonoBehaviour Mortal => mortal;

        public void Configure(MonoBehaviour theMortal, SoundCue theWords, Transform theWren, Roll theRoll, AudioSource source = null)
        {
            mortal = theMortal;
            words = theWords;
            wren = theWren;
            roll = theRoll;
            murmur = source;
        }

        void Awake() => Mortals.Died += Ended;
        void OnDestroy() => Mortals.Died -= Ended;

        void Ended(IMortal one)
        {
            if (ReferenceEquals(one, mortal)) Begin(Begins);
        }

        void Begin(float after)
        {
            since = 0f;
            next = after;
            transform.position = mortal.transform.position + Vector3.up * 0.5f;
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (since < 0f)
            {
                if (!((IMortal)mortal).Dead) return;
                said = AtOnce; // on another evening
                Begin(Again);
            }
            since += deltaTime;
            if (since < next) return;
            bool known = roll.Knows(mortal.name);
            if (said >= AtOnce && (known || Vector3.Distance(wren.position, transform.position) > Within)) return;
            float share = said == 0 ? 1f : Fainter;
            said++;
            next = since + words.clips[0].length / (murmur != null ? murmur.pitch : 1f) + (said < AtOnce ? Pause : Again);
            if (murmur != null) murmur.PlayOneShot(words.clips[0], share);
            // The others know these voices. They do not turn round for them any more.
            WorldSound.Make(new WorldSound(words, 0, transform.position, words.carry * share, echo: true));
        }
    }
}
