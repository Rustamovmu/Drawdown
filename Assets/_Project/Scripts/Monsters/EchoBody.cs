using UnityEngine;

namespace Drawdown
{
    /// <summary>One of the two casts it wears. It walks backwards, and when she is near enough only its head turns round.</summary>
    [RequireComponent(typeof(Animator))]
    public class EchoBody : MonoBehaviour
    {
        const float TurnsFrom = 6f, TurnsIn = 0.55f, Slack = 0.22f, RoundAtMost = 230f;
        const float Loud = 7f, Opens = 9f, Closes = 4f;
        const float ThrownBack = 8f, HangsBack = 0.5f, BendsBy = 46f, Grips = 0.94f, FacesHer = 60f;

        static readonly int StrideValue = Animator.StringToHash("Stride"), GaitValue = Animator.StringToHash("Gait");
        static readonly float[] Shares = { 0.12f, 0.33f, 0.55f }; // of the turn: shoulders, neck, head

        [SerializeField] Echo mind;
        [SerializeField] AudioSource voice;
        [SerializeField] SkinnedMeshRenderer skin;
        [Tooltip("Shoulders, neck and head.")]
        [SerializeField] Transform[] turning = new Transform[3];
        [Tooltip("From its waist up to its head.")]
        [SerializeField] Transform[] back = new Transform[0];
        [SerializeField] int mouth;

        readonly Recoil recoil = new Recoil();
        readonly float[] heard = new float[256];
        Animator moves;
        float stands = 1f, turned, looks, open, reach;
        int blows;

        public SkinnedMeshRenderer Skin => skin;
        /// <summary>0 while its face is behind it, 1 when it looks at her over its own back.</summary>
        public float Turned => turned;

        void Awake() => moves = GetComponent<Animator>();

        void OnEnable()
        {
            stands = 1f;
            turned = open = reach = 0f;
            blows = mind.Blows;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            // When it hears itself it stops in the middle of a step. Otherwise it puts its feet together, like anybody who calls and waits.
            bool freezes = mind.Now == Echo.Mood.Still || mind.Now == Echo.Mood.Leaving;
            if (mind.Moving) stands = Mathf.MoveTowards(stands, 0f, 3f * dt);
            else if (!freezes) stands = Mathf.MoveTowards(stands, 1f, 1.6f * dt);
            moves.SetFloat(StrideValue, mind.Stride);
            moves.SetFloat(GaitValue, mind.Haste * (1f - stands) - stands);

            bool has = mind.Now == Echo.Mood.Taking && Vector3.Angle(transform.forward, Footpath.Flat(mind.Prey.position - transform.position)) < FacesHer;
            reach = Mathf.MoveTowards(reach, has ? 1f : 0f, 3.5f * dt);

            float wanted = mind.Now == Echo.Mood.Taking ? 1f : Slack * turned;
            if (voice != null && voice.isPlaying) wanted = Mathf.Max(wanted, Mathf.Clamp01(Loudness() * Loud));
            open = Mathf.Lerp(open, wanted, 1f - Mathf.Exp(-(wanted > open ? Opens : Closes) * dt));
            skin.SetBlendShapeWeight(mouth, 100f * open);
        }

        float Loudness()
        {
            voice.GetOutputData(heard, 0);
            float sum = 0f;
            foreach (float one in heard) sum += one * one;
            return Mathf.Sqrt(sum / heard.Length);
        }

        void OnAnimatorIK(int layer)
        {
            if (reach <= 0f) return;
            Vector3 shoulders = mind.Prey.position + Vector3.up * 1.36f, aside = Vector3.Cross(Vector3.up, transform.forward) * 0.17f;
            Reach(AvatarIKGoal.LeftHand, shoulders - aside);
            Reach(AvatarIKGoal.RightHand, shoulders + aside);
        }

        void Reach(AvatarIKGoal hand, Vector3 to)
        {
            moves.SetIKPositionWeight(hand, reach * Grips);
            moves.SetIKPosition(hand, to);
        }

        void LateUpdate()
        {
            if (blows != mind.Blows)
            {
                blows = mind.Blows;
                recoil.Kick(ThrownBack);
            }
            bool down = mind.Now == Echo.Mood.Down;
            if (down || Mathf.Abs(recoil.Bent) > 0.01f)
            {
                recoil.Tick(Time.deltaTime, down ? HangsBack : 0f);
                recoil.Bend(back, mind.Pushed, BendsBy);
            }
            Turn();
        }

        /// <summary>Towards her, or towards the machine that speaks with its voice.</summary>
        void Turn()
        {
            bool listens = mind.Now == Echo.Mood.Still;
            Vector3 to = Footpath.Flat((listens ? mind.Goal : mind.Prey.position) - transform.position);
            bool wants = listens || mind.Now == Echo.Mood.Taking || mind.Now != Echo.Mood.Leaving && to.magnitude < TurnsFrom;
            turned = Mathf.MoveTowards(turned, wants ? 1f : 0f, Time.deltaTime / TurnsIn);
            if (turned <= 0f) looks = 0f;
            if (turned <= 0f || to.sqrMagnitude < 0.01f) return;
            float yaw = Vector3.SignedAngle(Footpath.Flat(transform.forward), to, Vector3.up);
            looks = Mathf.MoveTowards(looks, OverTheShoulder(looks, yaw), 420f * Time.deltaTime);
            float now = looks * Mathf.SmoothStep(0f, 1f, turned);
            for (int i = 0; i < turning.Length; i++) turning[i].rotation = Quaternion.AngleAxis(now * Shares[i], Vector3.up) * turning[i].rotation;
        }

        /// <summary>The same place, by the way that is nearer from where it looks now. Otherwise the head would swing round through the front whenever she steps past its back.</summary>
        public static float OverTheShoulder(float looks, float yaw)
        {
            float nearer = looks + Mathf.DeltaAngle(looks, yaw);
            return Mathf.Abs(nearer) <= RoundAtMost ? nearer : yaw;
        }
    }
}
