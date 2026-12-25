using UnityEngine;

namespace Drawdown
{
    /// <summary>What one sees and hears of a deer or a fox.</summary>
    [RequireComponent(typeof(Animator))]
    public class AnimalBody : MonoBehaviour
    {
        const float InTheDark = 0.05f, InTheLight = 5f;
        const float GallopsFrom = 3f;

        static readonly int MoodNumber = Animator.StringToHash("Mood"), StrideValue = Animator.StringToHash("Stride"), Glow = Shader.PropertyToID("_Glow");

        [SerializeField] Animal mind;
        [SerializeField] SkinnedMeshRenderer skin;
        [SerializeField] AudioSource voice, hooves;
        [Tooltip("When it has noticed something, and when it runs.")]
        [SerializeField] SoundCue alarm;
        [Tooltip("Now and then, when nobody disturbs it.")]
        [SerializeField] SoundCue call;
        [SerializeField] AudioClip falls;
        [SerializeField] float pitch = 1f;
        [SerializeField] int eyes;
        [SerializeField] Vector2 callsEvery = new Vector2(40f, 110f);

        Animator moves;
        Collider[] parts;
        MaterialPropertyBlock paint;
        Animal.Mood last;
        float untilCall, shine;

        void Awake()
        {
            moves = GetComponent<Animator>();
            parts = mind.GetComponentsInChildren<Collider>(true);
            paint = new MaterialPropertyBlock();
        }

        void OnEnable()
        {
            last = Animal.Mood.Feeding;
            untilCall = Random.Range(8f, callsEvery.y);
            shine = InTheDark;
            foreach (var part in parts) part.enabled = true;
            if (hooves != null) hooves.volume = 0f;
        }

        void Update()
        {
            Animal.Mood mood = mind.State;
            moves.SetInteger(MoodNumber, (int)mood);
            moves.SetFloat(StrideValue, mind.Stride);
            if (mood != last)
            {
                if (mood == Animal.Mood.Fleeing) Say(alarm, 1f);
                else if (mood == Animal.Mood.Dead)
                {
                    voice.pitch = pitch;
                    if (falls != null) voice.PlayOneShot(falls);
                }
                last = mood;
            }
            if (hooves != null)
            {
                hooves.volume = Mathf.MoveTowards(hooves.volume, mood == Animal.Mood.Fleeing && mind.Speed > GallopsFrom ? 0.6f : 0f, 2.5f * Time.deltaTime);
                hooves.pitch = Mathf.Lerp(1.1f, 1.5f, mind.Speed / 12f);
            }
            if (call != null && (mood == Animal.Mood.Feeding || mood == Animal.Mood.Strolling) && (untilCall -= Time.deltaTime) <= 0f)
            {
                untilCall = Random.Range(callsEvery.x, callsEvery.y);
                Say(call, 1f);
            }

            // Their eyes give back whatever light she shines at them. Nothing else about them glows.
            bool lit = !mind.Dead && Torch.Hers != null && Torch.Hers.Shines && Torch.Hers.Falls(transform.position + Vector3.up * 0.8f);
            shine = Mathf.Lerp(shine, lit ? InTheLight : InTheDark, 1f - Mathf.Exp(-9f * Time.deltaTime));
            paint.SetFloat(Glow, shine);
            skin.SetPropertyBlock(paint, eyes);
        }

        /// <summary>What hunts does not come for a fox. A tape can have it all the same.</summary>
        void Say(SoundCue what, float volume)
        {
            if (what == null || what.clips.Length == 0) return;
            int take = Random.Range(0, what.clips.Length);
            voice.pitch = pitch * Random.Range(0.95f, 1.05f);
            voice.PlayOneShot(what.clips[take], volume);
            WorldSound.Make(new WorldSound(what, take, transform.position, what.carry, echo: true));
        }
    }
}
