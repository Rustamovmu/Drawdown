using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// What one sees and hears of a deer or a fox. Its steps come from the recordings. What no recording can know is added here:
    /// how steep the ground is, what it listens to, a bend it runs round, and a bullet.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class AnimalBody : MonoBehaviour
    {
        const float InTheDark = 0.05f, InTheLight = 5f;
        const float GallopsFrom = 3f;
        const float LooksRound = 82f, LooksUp = 32f, HeadComes = 6.5f, EyesOfWhoever = 1.2f;  // degrees, shares a second, metres
        const float LeansBy = 0.0075f, LeansAtMost = 15f, LeadsBy = 0.09f, LeadsAtMost = 24f; // into a bend, and its head goes first
        const float ThrownBack = 9f, BendsBy = 34f;
        const float Hobbles = 0.055f, Nods = 7f;                                              // wounded: metres, and degrees
        const float SeenFrom = 90f;                                                           // further away nobody can tell
        const float FlicksFor = 0.16f, FlicksBy = 34f;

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
        [SerializeField] Transform head;
        [Tooltip("From its shoulders up, without its head.")]
        [SerializeField] Transform[] neck = new Transform[0];
        [SerializeField] Transform[] ears = new Transform[0];
        [Tooltip("From its middle to its front legs, and to its left ones, in metres.")]
        [SerializeField] float half = 0.45f, side = 0.15f;

        /// <summary>Where it looks.</summary>
        public Vector3 Nose => head.rotation * nose;

        Animator moves;
        Collider[] parts;
        MaterialPropertyBlock paint;
        Animal.Mood last;
        float untilCall, shine;

        readonly Recoil recoil = new Recoil();
        Slope slope;
        Vector3 nose, rests;      // which way that is for the bone of its head
        Vector2 looks;            // to its right and up, in degrees
        float lean, leads, yaw, flick;
        int hits, flicks;

        void Awake()
        {
            moves = GetComponent<Animator>();
            parts = mind.GetComponentsInChildren<Collider>(true);
            paint = new MaterialPropertyBlock();
            slope = new Slope(half, side);
            rests = transform.localPosition;
            if (head != null) nose = Quaternion.Inverse(head.rotation) * mind.transform.forward;
        }

        void OnEnable()
        {
            last = Animal.Mood.Feeding;
            untilCall = Random.Range(8f, callsEvery.y);
            shine = InTheDark;
            foreach (var part in parts) part.enabled = true;
            if (hooves != null) hooves.volume = 0f;
            slope.Forget();
            looks = Vector2.zero;
            lean = leads = 0f;
            yaw = mind.transform.eulerAngles.y;
            hits = mind.Hits;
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

        /// <summary>After its animator, which knows nothing of all this.</summary>
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Transform it = mind.transform;
            float turned = Mathf.DeltaAngle(yaw, it.eulerAngles.y) / dt;
            yaw = it.eulerAngles.y;
            if (hits != mind.Hits)
            {
                hits = mind.Hits;
                recoil.Kick(ThrownBack);
            }
            Transform eye = Camera.main != null ? Camera.main.transform : null;
            if (eye != null && (eye.position - it.position).sqrMagnitude > SeenFrom * SeenFrom) return;

            float soft = 1f - Mathf.Exp(-HeadComes * dt);
            bool runs = mind.State == Animal.Mood.Fleeing;
            lean = Mathf.Lerp(lean, runs ? Mathf.Clamp(-turned * mind.Speed * LeansBy, -LeansAtMost, LeansAtMost) : 0f, soft);
            leads = Mathf.Lerp(leads, mind.Dead ? 0f : Mathf.Clamp(turned * LeadsBy, -LeadsAtMost, LeadsAtMost), soft);
            float limps = mind.Wounded && mind.Speed > 0.3f ? Mathf.Max(0f, Mathf.Sin(mind.Stride * Mathf.PI * 2f)) : 0f;
            transform.localRotation = slope.Under(it, mind.Ground, dt) * Quaternion.Euler(limps * Nods * 0.5f, 0f, lean);
            transform.localPosition = rests + Vector3.down * (limps * Hobbles * mind.Size);
            if (head == null || neck.Length == 0) return;

            // It has heard something: its head comes round long before its feet do.
            Vector2 wanted = Vector2.zero;
            float listens = mind.State == Animal.Mood.Listening ? 1f : 0f;
            if (listens > 0f)
            {
                Vector3 there = it.InverseTransformDirection(mind.Attention + Vector3.up * EyesOfWhoever - head.position);
                wanted = new Vector2(Mathf.Clamp(Mathf.Atan2(there.x, there.z) * Mathf.Rad2Deg, -LooksRound, LooksRound),
                    Mathf.Clamp(Mathf.Atan2(there.y, new Vector2(there.x, there.z).magnitude) * Mathf.Rad2Deg, -LooksUp, LooksUp));
            }
            attention = Mathf.MoveTowards(attention, listens, 3.2f * dt);
            looks = Vector2.Lerp(looks, wanted, soft);
            if (attention > 0f) Watch(it.rotation * Quaternion.Euler(-looks.y, looks.x, 0f) * Vector3.forward, Mathf.SmoothStep(0f, 1f, attention));
            if (Mathf.Abs(leads) > 0.2f)
            {
                Quaternion turn = Quaternion.AngleAxis(leads / neck.Length, Vector3.up);
                foreach (Transform bone in neck) bone.rotation = turn * bone.rotation;
            }
            if (limps > 0f) head.rotation = Quaternion.AngleAxis(limps * Nods, it.right) * head.rotation;
            recoil.Tick(dt, 0f);
            recoil.Bend(neck, mind.Pushed, BendsBy);
            Flick(dt);
        }

        float attention;

        /// <summary>Its neck does most of it, and its head the rest.</summary>
        void Watch(Vector3 way, float share)
        {
            for (int i = 0; i < neck.Length; i++)
                neck[i].rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(head.rotation * nose, way), share / (neck.Length - i + 1f)) * neck[i].rotation;
            head.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(head.rotation * nose, way), share) * head.rotation;
        }

        /// <summary>Ears are never still for long.</summary>
        void Flick(float dt)
        {
            if (ears.Length == 0 || mind.Dead) return;
            if ((flick -= dt) < -FlicksFor)
            {
                flick = Random.Range(0.4f, mind.State == Animal.Mood.Listening ? 1.2f : 4f);
                flicks = Random.Range(0, ears.Length);
            }
            if (flick < 0f) ears[flicks].rotation = Quaternion.AngleAxis(Mathf.Sin(-flick / FlicksFor * Mathf.PI) * FlicksBy, mind.transform.up) * ears[flicks].rotation;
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
