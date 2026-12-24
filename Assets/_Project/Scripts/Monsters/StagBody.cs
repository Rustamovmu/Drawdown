using UnityEngine;

namespace Drawdown
{
    /// <summary>What one sees and hears of the stag.</summary>
    [RequireComponent(typeof(Animator))]
    public class StagBody : MonoBehaviour
    {
        const float TurnsHead = 62f, EyesAtRest = 1f, EyesInTheLight = 4.5f;
        const float CallsFrom = 45f, CallsUntil = 130f;

        static readonly int StrideValue = Animator.StringToHash("Stride");
        static readonly int MoodNumber = Animator.StringToHash("Mood");
        static readonly int Glow = Shader.PropertyToID("_Glow");

        [SerializeField] Stag mind;
        [SerializeField] SkinnedMeshRenderer body;
        [SerializeField] AudioSource voice, hooves;
        [SerializeField] AudioClip call, hit;
        [SerializeField] AudioClip[] snorts = new AudioClip[0];
        [SerializeField] ParticleSystem breath;
        [SerializeField] Transform head;
        [Tooltip("From its shoulders up to its head.")]
        [SerializeField] Transform[] neck = new Transform[0];
        [Tooltip("How high its head is when it stands, and when it threatens.")]
        [SerializeField] float high = 1.7f, low = 0.7f;
        [SerializeField] int eyes;

        Animator moves;
        Collider[] parts;
        MaterialPropertyBlock paint;
        Stag.Mood last;
        float looks, untilCall, untilBreath = 2f, shine = EyesAtRest;

        public void Measure(float standing, float threatening, int eyeMaterial)
        {
            high = standing;
            low = threatening;
            eyes = eyeMaterial;
        }

        void Awake()
        {
            moves = GetComponent<Animator>();
            parts = mind.GetComponentsInChildren<Collider>();
            paint = new MaterialPropertyBlock();
            untilCall = Random.Range(12f, 50f);
            mind.Crashed += Crash;
        }

        void OnDestroy()
        {
            if (mind != null) mind.Crashed -= Crash;
        }

        void Crash(Vector3 at)
        {
            voice.PlayOneShot(hit);
            Tremor.Shake(at, 1f, 26f);
        }

        void Update()
        {
            Stag.Mood mood = mind.State;
            moves.SetInteger(MoodNumber, (int)mood);
            moves.SetFloat(StrideValue, mind.Stride);
            if (mood != last)
            {
                if (mood == Stag.Mood.Warning) Snort(1f);
                bool there = mood != Stag.Mood.Away;
                body.enabled = there;
                foreach (var part in parts) part.enabled = there;
                last = mood;
            }

            bool runs = mood == Stag.Mood.Charging || mood == Stag.Mood.Leaving;
            hooves.volume = Mathf.MoveTowards(hooves.volume, runs ? Mathf.Clamp01(mind.Speed / 9f) : 0f, 3f * Time.deltaTime);
            hooves.pitch = Mathf.Lerp(0.8f, 1.12f, mind.Speed / 13f);

            // Now and then it can be heard over the whole forest.
            untilCall -= Time.deltaTime;
            if (untilCall <= 0f && mood == Stag.Mood.Standing)
            {
                untilCall = Random.Range(CallsFrom, CallsUntil);
                voice.PlayOneShot(call, 0.9f);
            }
            untilBreath -= Time.deltaTime;
            if (untilBreath <= 0f && mood < Stag.Mood.Away)
            {
                untilBreath = mood == Stag.Mood.Warning ? 0.45f : runs ? 0.4f : Random.Range(2.6f, 4.2f);
                Breathe(mood == Stag.Mood.Warning ? 6 : 3);
            }
        }

        void Snort(float loud)
        {
            voice.pitch = Random.Range(0.9f, 1.02f);
            voice.PlayOneShot(snorts[Random.Range(0, snorts.Length)], loud);
            Breathe(9);
        }

        void Breathe(int puffs)
        {
            Vector3 way = (head.position - neck[0].position).normalized, nose = head.position + mind.transform.forward * 0.34f + Vector3.down * 0.1f;
            for (int i = 0; i < puffs; i++)
                breath.Emit(new ParticleSystem.EmitParams
                {
                    position = nose, velocity = (mind.transform.forward * 0.8f + way * 0.2f) * Random.Range(0.4f, 1.7f) + Random.insideUnitSphere * 0.2f,
                    startSize = Random.Range(0.08f, 0.2f), startLifetime = Random.Range(0.8f, 1.7f), rotation = Random.Range(0f, 360f)
                }, 1);
        }

        void LateUpdate()
        {
            // It follows her with its eyes, and nothing else of it moves.
            float wants = 0f;
            if (mind.State == Stag.Mood.Watching && mind.Prey != null)
            {
                Vector3 there = Footpath.Flat(mind.Prey.position - transform.position);
                wants = Mathf.Clamp(Vector3.SignedAngle(mind.transform.forward, there, Vector3.up), -TurnsHead, TurnsHead);
            }
            looks = Mathf.Lerp(looks, wants, 1f - Mathf.Exp(-1.8f * Time.deltaTime));
            if (Mathf.Abs(looks) > 0.1f)
            {
                var turn = Quaternion.AngleAxis(looks / neck.Length, Vector3.up);
                foreach (var bone in neck) bone.rotation = turn * bone.rotation;
            }
            body.SetBlendShapeWeight(0, 100f * Mathf.InverseLerp(high, low, mind.transform.InverseTransformPoint(head.position).y));

            shine = Mathf.Lerp(shine, mind.State == Stag.Mood.Warning || mind.State == Stag.Mood.Charging ? EyesInTheLight : EyesAtRest, 1f - Mathf.Exp(-7f * Time.deltaTime));
            paint.SetFloat(Glow, shine);
            body.SetPropertyBlock(paint, eyes);
        }
    }
}
