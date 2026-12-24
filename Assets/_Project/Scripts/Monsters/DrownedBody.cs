using UnityEngine;

namespace Drawdown
{
    /// <summary>What one sees and hears of one of the Drowned. When it stops, everything about it stops, but it goes on dripping.</summary>
    [RequireComponent(typeof(Animator))]
    public class DrownedBody : MonoBehaviour
    {
        const float StepCarry = 7f, ReachesFrom = 2.7f, Grips = 0.94f;
        const float ThrownBack = 8f, HangsBack = 0.5f, BendsBy = 58f;
        const float LiesFor = 6f, SinksFor = 12f, SinksBy = 0.75f; // seconds, seconds, metres

        static readonly int StrideValue = Animator.StringToHash("Stride");
        static readonly int HasteValue = Animator.StringToHash("Haste");
        static readonly int DeadFlag = Animator.StringToHash("Dead");

        [SerializeField] Drowned mind;
        [SerializeField] SoundCue step;
        [SerializeField] AudioSource feet, voice, water;
        [SerializeField] AudioClip take;
        [SerializeField] AudioClip[] voices = new AudioClip[0], drips = new AudioClip[0], ends = new AudioClip[0];
        [Tooltip("From its waist up to its head.")]
        [SerializeField] Transform[] back = new Transform[0];

        readonly Recoil recoil = new Recoil();
        Animator moves;
        Transform left, right;
        float reach, haste, untilDrip, sinceVoice = 9f, still = 9f, dead;
        int blows;
        bool onLeft, taking;

        void Awake()
        {
            moves = GetComponent<Animator>();
            left = moves.GetBoneTransform(HumanBodyBones.LeftFoot);
            right = moves.GetBoneTransform(HumanBodyBones.RightFoot);
            untilDrip = Random.Range(0.5f, 6f);
        }

        void Update()
        {
            if (mind.Dead)
            {
                End();
                return;
            }
            if (mind.Moving) haste = Mathf.MoveTowards(haste, mind.Haste, 2.5f * Time.deltaTime);
            moves.SetFloat(StrideValue, mind.Stride);
            moves.SetFloat(HasteValue, haste);

            // Its arms come up only while it moves. Afterwards they stay where they are.
            float away = mind.Prey == null ? 99f : Vector3.Distance(mind.Prey.position, transform.position);
            if (mind.Taking) reach = Mathf.MoveTowards(reach, 1f, 3.5f * Time.deltaTime);
            else if (mind.Moving && !mind.Down) reach = Mathf.MoveTowards(reach, away < ReachesFrom ? 0.8f : 0f, 1.6f * Time.deltaTime);
            Speak();
        }

        /// <summary>What held it together lets go. It falls, and the mud takes it back.</summary>
        void End()
        {
            if (dead == 0f)
            {
                moves.SetBool(DeadFlag, true);
                sinceVoice = 9f;
                Say(ends[Random.Range(0, ends.Length)], 0f);
            }
            dead += Time.deltaTime;
            reach = 0f;
            transform.localPosition = Vector3.down * (SinksBy * Mathf.SmoothStep(0f, 1f, (dead - LiesFor) / SinksFor));
            if (dead > LiesFor + SinksFor) mind.gameObject.SetActive(false);
        }

        void OnAnimatorIK(int layer)
        {
            if (mind.Prey == null || reach <= 0f) return;
            Vector3 shoulders = mind.Prey.position + Vector3.up * 1.36f, aside = Vector3.Cross(Vector3.up, transform.forward) * 0.17f;
            float hold = reach * Grips;
            Reach(AvatarIKGoal.LeftHand, shoulders - aside, hold);
            Reach(AvatarIKGoal.RightHand, shoulders + aside, hold);
        }

        void Reach(AvatarIKGoal hand, Vector3 to, float weight)
        {
            moves.SetIKPositionWeight(hand, weight);
            moves.SetIKPosition(hand, to);
        }

        void LateUpdate()
        {
            if (mind.Dead) return;
            if (blows != mind.Blows)
            {
                blows = mind.Blows;
                recoil.Kick(ThrownBack);
                Say(voices[Random.Range(0, voices.Length)], 0f);
            }
            if (mind.Down || Mathf.Abs(recoil.Bent) > 0.01f)
            {
                recoil.Tick(Time.deltaTime, mind.Down ? HangsBack : 0f);
                recoil.Bend(back, mind.Pushed, BendsBy);
            }
            bool nowLeft = left.position.y < right.position.y;
            if (nowLeft != onLeft && mind.Moving && !mind.Down) Tread();
            onLeft = nowLeft;
        }

        void Tread()
        {
            int which = Random.Range(0, step.clips.Length);
            feet.pitch = Random.Range(0.9f, 1.08f);
            feet.PlayOneShot(step.clips[which], Mathf.Lerp(0.55f, 1f, mind.Haste));
            WorldSound.Make(new WorldSound(step, which, transform.position, StepCarry));
        }

        void Speak()
        {
            sinceVoice += Time.deltaTime;
            if (mind.Taking && !taking) Say(take, 0f);
            else if (mind.Moving && still > 2.5f) Say(voices[Random.Range(0, voices.Length)], 5f);
            taking = mind.Taking;
            still = mind.Moving ? 0f : still + Time.deltaTime;

            untilDrip -= Time.deltaTime;
            if (untilDrip > 0f) return;
            untilDrip = Random.Range(2.5f, 9f);
            water.pitch = Random.Range(0.85f, 1.2f);
            water.PlayOneShot(drips[Random.Range(0, drips.Length)]);
        }

        void Say(AudioClip what, float notBefore)
        {
            if (sinceVoice < notBefore) return;
            sinceVoice = 0f;
            voice.pitch = Random.Range(0.86f, 1.04f);
            voice.PlayOneShot(what);
        }
    }
}
