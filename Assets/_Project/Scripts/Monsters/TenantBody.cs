using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Its paper. It does not move like something alive: it is always a little further on than it was, as if somebody took hold of it and put it down again.
    /// In the light it does not even do that.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class TenantBody : MonoBehaviour
    {
        const float Every = 1f / 8f, EveryWhenItHasHer = 1f / 14f;      // seconds between two places
        const float Step = 1.62f;                                       // metres for two steps with legs like that
        const float ReachesFrom = 3.6f, ReachesAt = 1.3f, Grips = 0.95f, Shoulders = 1.36f, Apart = 0.19f;
        const float ThrownBack = 9f, BendsBy = 66f, HangsBack = 0.7f, HeadTurns = 72f, HeadTilts = 16f;

        static readonly int StrideValue = Animator.StringToHash("Stride"), GaitValue = Animator.StringToHash("Gait");

        [SerializeField] Tenant mind;
        [SerializeField] SkinnedMeshRenderer skin;
        [Tooltip("From its waist up to its head.")]
        [SerializeField] Transform[] back = new Transform[0];
        [SerializeField] Transform neck, head;

        readonly Recoil recoil = new Recoil();
        Animator moves;
        Vector3 place, hers;
        Quaternion faces, looks = Quaternion.identity;
        float untilNext, reach, reaches, stands = 1f;
        int blows;

        public SkinnedMeshRenderer Skin => skin;

        void Awake() => moves = GetComponent<Animator>();

        void OnEnable()
        {
            blows = mind.Blows;
            reach = reaches = untilNext = 0f;
            stands = 1f;
            Take(true);
        }

        void Update()
        {
            bool thrown = mind.Now == Tenant.Mood.Folded;
            if (!thrown && mind.Lit) return; // in the middle of a step, with its hands in the air
            untilNext -= Time.deltaTime;
            if (untilNext > 0f && !thrown) return;
            untilNext = mind.Now == Tenant.Mood.Taking ? EveryWhenItHasHer : Every;
            Take(false);
        }

        /// <summary>It is put down in the next place.</summary>
        void Take(bool first)
        {
            place = mind.transform.position;
            faces = mind.transform.rotation;
            bool has = mind.Now == Tenant.Mood.Taking, thrown = mind.Now == Tenant.Mood.Folded;
            if (mind.Prey != null)
            {
                hers = mind.Prey.position + Vector3.up * Shoulders;
                float away = Footpath.Flat(mind.Prey.position - place).magnitude;
                reaches = thrown ? 0f : has ? 1f : 0.8f * Mathf.InverseLerp(ReachesFrom, ReachesAt, away);
                Vector3 to = Quaternion.Inverse(faces) * (mind.Prey.position + Vector3.up * 1.5f - (place + Vector3.up * 1.7f));
                float side = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -HeadTurns, HeadTurns);
                looks = Quaternion.AngleAxis(side, Vector3.up) * Quaternion.AngleAxis(-Mathf.Clamp(Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -30f, 30f), Vector3.right)
                    * Quaternion.AngleAxis(HeadTilts * Mathf.InverseLerp(8f, 2f, away), Vector3.forward); // like somebody who wants to see better
            }
            reach = first ? 0f : Mathf.MoveTowards(reach, reaches, has ? 0.3f : 0.12f);
            stands = first ? 1f : Mathf.MoveTowards(stands, mind.Speed > 0.05f ? 0f : 1f, 0.25f);
            moves.SetFloat(StrideValue, Mathf.Repeat(mind.Walked / Step, 1f));
            moves.SetFloat(GaitValue, -stands);
        }

        void OnAnimatorIK(int layer)
        {
            Vector3 aside = faces * Vector3.right * Apart;
            Reach(AvatarIKGoal.LeftHand, AsItStands(hers - aside));
            Reach(AvatarIKGoal.RightHand, AsItStands(hers + aside));
        }

        /// <summary>Its mind has gone on already. Seen from there, or its hands would go on with it.</summary>
        Vector3 AsItStands(Vector3 at) => transform.position + transform.rotation * (Quaternion.Inverse(faces) * (at - place));

        void Reach(AvatarIKGoal hand, Vector3 to)
        {
            moves.SetIKPositionWeight(hand, reach * Grips);
            moves.SetIKPosition(hand, to);
        }

        void LateUpdate()
        {
            transform.SetPositionAndRotation(place, faces);
            if (blows != mind.Blows)
            {
                blows = mind.Blows;
                recoil.Kick(ThrownBack);
            }
            bool folded = mind.Now == Tenant.Mood.Folded;
            if (folded || !mind.Lit && Mathf.Abs(recoil.Bent) > 0.01f) recoil.Tick(Time.deltaTime, folded ? HangsBack : 0f);
            recoil.Bend(back, mind.Pushed, BendsBy);
            Quaternion half = Quaternion.Slerp(Quaternion.identity, looks, 0.35f), rest = Quaternion.Slerp(Quaternion.identity, looks, 0.65f);
            Turn(neck, half);
            Turn(head, rest);
        }

        /// <summary>Turned as seen from its whole body, whichever way the bone lies.</summary>
        void Turn(Transform bone, Quaternion by) => bone.rotation = faces * by * Quaternion.Inverse(faces) * bone.rotation;
    }
}
