using UnityEngine;

namespace Drawdown
{
    /// <summary>What the player sees and hears of the Lamplighter. The nearer it is to her, the brighter it burns.</summary>
    [RequireComponent(typeof(Animator))]
    public class LamplighterBody : MonoBehaviour
    {
        // Measured in Blender: how far one round of each recorded gait carries it, and how long that takes.
        const float WalkStride = 3.62f, WalkSeconds = 76f / 30f;
        const float HuntStride = 4.60f, HuntSeconds = 20f / 30f;
        const float WalksAt = 0.9f, WalksUntil = 1.7f, HuntsAt = 3.3f;     // metres a second
        const float Dimmest = 5f, Brightest = 44f, Shortest = 7f, Furthest = 17f;
        const float QuietestHum = 0.10f, LoudestHum = 0.7f;
        const float StepCarry = 22f;
        const float ThrownBack = 7.5f, HangsBack = 0.45f, BendsBy = 46f; // when something hits it
        const float Guttering = -0.09f, FlaresUp = 1.5f, GoesOut = 9f, CatchesFire = 2.5f;

        static readonly int GaitValue = Animator.StringToHash("Gait");
        static readonly int PaceValue = Animator.StringToHash("Pace");
        static readonly int MoodNumber = Animator.StringToHash("Mood");
        static readonly int Walking = Animator.StringToHash("Walking");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Lamplighter mind;
        [SerializeField] SkinnedMeshRenderer body;
        [SerializeField] Light flame;
        [SerializeField] SoundCue step;
        [Tooltip("What its lamp burned like when it was still a man.")]
        [SerializeField] Color warm = new Color(1f, 0.62f, 0.27f);
        [SerializeField] AudioSource hum, feet, voice;
        [SerializeField] AudioClip notice, hunt, take, breaks;
        [SerializeField] ParticleSystem embers;
        [SerializeField] AudioClip[] creaks = new AudioClip[0];
        [Tooltip("From its waist up to its head.")]
        [SerializeField] Transform[] back = new Transform[0];

        Animator moves;
        MaterialPropertyBlock paint;
        Color[] glow;
        Color cold;
        float phase, seed, untilCreak = 4f, untilHuntCry, burning, lit = 1f;
        readonly Recoil recoil = new Recoil();
        int blows;
        bool reeled;
        Lamplighter.Mood last;

        void Awake()
        {
            moves = GetComponent<Animator>();
            paint = new MaterialPropertyBlock();
            seed = Random.value * 50f;
            Material[] materials = body.sharedMaterials;
            glow = new Color[materials.Length];
            for (int i = 0; i < materials.Length; i++)
                glow[i] = materials[i].IsKeywordEnabled("_EMISSION") ? materials[i].GetColor(Emission) : Color.black;
            cold = flame.color;
            burning = mind.Nearness;
            blows = mind.Blows;
        }

        /// <summary>How far a blow has bent it back: 0 when it stands as it always does.</summary>
        public float Bent => recoil.Bent;
        /// <summary>How bright its lamp is now, from 0 to about 1.</summary>
        public float Burning => burning;
        /// <summary>0 while it burns green, 1 when it burns as it did in 1954.</summary>
        public float Warmth { get; set; }

        void Update()
        {
            Walk();
            Speak();
        }

        void LateUpdate()
        {
            Reel(Time.deltaTime);
            Burn();
            Tread();
        }

        /// <summary>A blow throws its shoulders back, and they swing before they come up again.</summary>
        void Reel(float deltaTime)
        {
            if (blows != mind.Blows)
            {
                blows = mind.Blows;
                recoil.Kick(ThrownBack);
                burning = Guttering;
                if (creaks.Length > 0) voice.PlayOneShot(creaks[Random.Range(0, creaks.Length)]);
            }
            if (mind.Fallen) return;
            recoil.Tick(deltaTime, mind.State == Lamplighter.Mood.Reeling ? HangsBack : 0f);
            recoil.Bend(back, mind.Pushed == Vector3.zero ? -mind.transform.forward : mind.Pushed, BendsBy);
        }

        void Walk()
        {
            float speed = mind.Speed;
            float gait = speed < WalksUntil ? Mathf.Clamp01(speed / WalksAt) : 1f + Mathf.InverseLerp(WalksUntil, HuntsAt, speed);
            moves.SetFloat(GaitValue, gait, 0.12f, Time.deltaTime);
            gait = moves.GetFloat(GaitValue);

            // Played faster or slower, so that the feet push the ground back exactly as fast as it moves.
            float share = Mathf.Max(0f, gait - 1f);
            float natural = Mathf.Lerp(WalkStride, HuntStride, share) / Mathf.Lerp(WalkSeconds, HuntSeconds, share);
            moves.SetFloat(PaceValue, gait < 0.95f ? 0.75f : Mathf.Clamp(speed / natural, 0.3f, 1.6f));
            // Without its lamp it feels about as it does when it has lost her.
            moves.SetInteger(MoodNumber, (int)(mind.State == Lamplighter.Mood.Dark ? Lamplighter.Mood.Searching : mind.State));
        }

        /// <summary>Each gait starts as the left foot comes down, and the right one follows half way round.</summary>
        void Tread()
        {
            AnimatorStateInfo now = moves.GetCurrentAnimatorStateInfo(0);
            float before = phase;
            phase = now.normalizedTime * 2f;
            if (now.shortNameHash != Walking || mind.Speed < 0.3f || Mathf.Floor(phase) <= Mathf.Floor(before)) return;
            int which = Random.Range(0, step.clips.Length);
            feet.pitch = Random.Range(0.92f, 1.06f);
            feet.PlayOneShot(step.clips[which]);
            WorldSound.Make(new WorldSound(step, which, mind.transform.position, StepCarry));
        }

        void Burn()
        {
            bool dark = mind.State == Lamplighter.Mood.Dark || mind.Fallen;
            if (!dark && lit == 0f) burning = FlaresUp;
            lit = Mathf.MoveTowards(lit, dark ? 0f : 1f, (dark ? GoesOut : CatchesFire) * Time.deltaTime);
            float near = mind.Nearness;
            if (mind.State == Lamplighter.Mood.Taking) near = 1.35f;
            bool reeling = mind.State == Lamplighter.Mood.Reeling;
            if (reeling) near = Guttering;
            else if (reeled) burning = FlaresUp; // it has caught itself
            reeled = reeling;
            burning = Mathf.Lerp(burning, near, 1f - Mathf.Exp(-4f * Time.deltaTime));

            float t = Time.time;
            float flicker = 0.86f + 0.28f * Mathf.PerlinNoise(t * 5.1f, seed) - 0.12f * Mathf.PerlinNoise(seed, t * 17f);
            if (reeling) flicker *= Mathf.PerlinNoise(t * 14f, seed) > 0.42f ? 1f : 0.25f;
            float level = Mathf.Max(0f, Mathf.LerpUnclamped(Dimmest, Brightest, burning)) * flicker * lit;
            flame.intensity = level;
            flame.color = Color.Lerp(cold, warm, Warmth);
            flame.range = Mathf.LerpUnclamped(Shortest, Furthest, burning);
            hum.volume = Mathf.Lerp(QuietestHum, LoudestHum, burning) * lit;
            hum.pitch = 0.94f + 0.12f * burning;

            float shine = Mathf.LerpUnclamped(1.1f, 2.8f, burning) * flicker * lit;
            for (int i = 0; i < glow.Length; i++)
            {
                if (glow[i].maxColorComponent <= 0f) continue;
                paint.SetColor(Emission, Color.Lerp(glow[i], warm * glow[i].maxColorComponent, Warmth) * shine);
                body.SetPropertyBlock(paint, i);
            }
        }

        void Break()
        {
            voice.PlayOneShot(breaks);
            for (int i = 0; i < 26; i++)
                embers.Emit(new ParticleSystem.EmitParams
                {
                    position = flame.transform.position + Random.insideUnitSphere * 0.08f, velocity = Random.insideUnitSphere * 2.2f + Vector3.up * 0.8f,
                    startSize = Random.Range(0.02f, 0.06f), startLifetime = Random.Range(0.4f, 1.3f), rotation = Random.Range(0f, 360f)
                }, 1);
        }

        void Speak()
        {
            untilHuntCry -= Time.deltaTime;
            untilCreak -= Time.deltaTime;
            Lamplighter.Mood mood = mind.State;
            if (mood != last)
            {
                if (mood == Lamplighter.Mood.Dark) Break();
                else if (last == Lamplighter.Mood.Dark) voice.PlayOneShot(notice);
                else if (mood == Lamplighter.Mood.Taking) voice.PlayOneShot(take);
                else if (mood == Lamplighter.Mood.Reeling) voice.PlayOneShot(notice);
                else if (mood == Lamplighter.Mood.Hunting && untilHuntCry <= 0f)
                {
                    voice.PlayOneShot(hunt);
                    untilHuntCry = 9f;
                }
                else if (mood == Lamplighter.Mood.Listening) voice.PlayOneShot(notice);
                last = mood;
            }
            if (untilCreak > 0f || creaks.Length == 0) return;
            untilCreak = Random.Range(5f, 10f);
            voice.PlayOneShot(creaks[Random.Range(0, creaks.Length)], 0.6f);
        }
    }
}
