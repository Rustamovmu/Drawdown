using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;

namespace Drawdown
{
    /// <summary>He hears her. It really is her this time, so he does what she asks. And then everybody goes up the hill who should have gone up it in 1954.</summary>
    public class LastRound : MonoBehaviour
    {
        const float SecondLine = 4.35f, Warms = 1.6f, SwapsAfter = 1.9f, Blinks = 0.4f;
        const float Walks = 1.36f, Glides = 3.2f, FromTheLake = 64f, AtTheTop = 14f, OutOfSight = 7.5f, Waits = 19.5f;
        const float LongestGap = 3.2f, ShortestGap = 1.35f, AllOfThem = 32f;
        const float OneLight = 9f, HisLight = 2.4f, Fades = 1.4f, SeenFromAfar = 0.0075f;
        static readonly int SpeedValue = Animator.StringToHash("Speed");

        [Header("Over there")]
        [SerializeField] Lamplighter it;
        [SerializeField] LamplighterBody itsBody;
        [SerializeField] GameObject elias;
        [SerializeField] Light hisLamp;
        [SerializeField] Transform wrenStands, comesFrom, stops, goesTo;
        [SerializeField] AudioSource voice, stolen;
        [SerializeField] SoundCue nell;
        [SerializeField] AudioClip breaks, catches;
        [Tooltip("Over her shoulder, up at him, at the man, and after him.")]
        [SerializeField] CinemachineCamera[] views = new CinemachineCamera[4];
        [SerializeField] CanvasGroup nothing;

        [Header("Up the hill")]
        [SerializeField] Ending street;
        [Tooltip("One light with a lantern round it. There will be as many of them as there are voices.")]
        [SerializeField] GameObject lantern;
        [SerializeField] Townsperson gus, mina;
        [SerializeField] Transform gusStands, minaStands;
        [SerializeField] AudioSource passing;

        readonly List<GameObject> carried = new List<GameObject>();
        Transform head;
        float nods;

        /// <summary>The Lamplighter is gone, and somebody stands where it stood.</summary>
        public bool HeIsHimself { get; private set; }
        /// <summary>How many have come past her.</summary>
        public int ComeUp { get; private set; }

        void Awake()
        {
            foreach (var view in views) view.gameObject.SetActive(false);
            elias.SetActive(false);
            lantern.SetActive(false);
            head = elias.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
        }

        void LateUpdate()
        {
            if (nods > 0f && elias.activeInHierarchy) head.rotation = Quaternion.AngleAxis(nods, elias.transform.right) * head.rotation;
        }

        /// <summary>Beside the cottage, with her voice in the recorder.</summary>
        public IEnumerator HearsHer(PlayerMotor wren, Talk words, Action lighten)
        {
            HeIsHimself = false;
            ComeUp = 0;
            Stand(wren.transform, wrenStands);
            it.gameObject.SetActive(true);
            it.enabled = true;
            it.BeginRounds(new[] { comesFrom.position, stops.position }, 0);
            var body = wren.GetComponentInChildren<WrenBody>();
            body.Regards = it.transform;
            Cut(0);
            yield return new WaitForSeconds(0.35f);
            lighten();
            stolen.volume = 1f;
            if (!stolen.isPlaying) stolen.Play();
            voice.clip = nell.clips[0];
            voice.Play();
            words.Show("Nell", "And O! before you hurry by with ladder and with light,", SecondLine - 0.15f);
            for (float t = 0f; t < SecondLine; t += Time.deltaTime)
            {
                // The other one tries to go on, and cannot.
                stolen.pitch = Mathf.Lerp(1f, 0.32f, (t - 0.8f) / 2f);
                stolen.volume = Mathf.Lerp(1f, 0f, (t - 1.4f) / 1.6f);
                yield return null;
            }
            stolen.Stop();
            stolen.pitch = 1f;
            Cut(1);
            words.Show("Nell", "O Leerie, see a little child and nod to him tonight!", 4.2f);
            for (float t = 0f; t < SwapsAfter + Warms; t += Time.deltaTime)
            {
                itsBody.Warmth = Mathf.SmoothStep(0f, 1f, (t - SwapsAfter) / Warms);
                yield return null;
            }
            yield return new WaitForSeconds(0.9f);

            voice.PlayOneShot(breaks, 0.5f);
            nothing.alpha = 1f;
            it.gameObject.SetActive(false);
            elias.transform.SetPositionAndRotation(stops.position, Quaternion.LookRotation(Flat(wrenStands.position - stops.position)));
            elias.SetActive(true);
            body.Regards = elias.transform;
            hisLamp.intensity = 0f;
            Cut(2);
            words.Clear();
            HeIsHimself = true;
            yield return new WaitForSeconds(Blinks);
            nothing.alpha = 0f;
            voice.PlayOneShot(catches, 0.6f);
            yield return Over(0.8f, t => hisLamp.intensity = HisLight * Mathf.SmoothStep(0f, 1f, t));
            yield return new WaitForSeconds(0.7f);
            for (int i = 0; i < 2; i++) yield return Over(0.75f, t => nods = Mathf.Sin(t * Mathf.PI) * (i == 0 ? 19f : 12f));
            nods = 0f;
            yield return new WaitForSeconds(0.5f);
            words.Show("Elias", "Which way did she go?", 2.6f);
            yield return new WaitForSeconds(2.7f);
            words.Show("Wren", "Up the hill. Everybody is going up the hill.", 3.4f);
            yield return new WaitForSeconds(2.6f);

            Cut(3);
            var moves = elias.GetComponentInChildren<Animator>();
            Vector3 way = Flat(goesTo.position - elias.transform.position).normalized;
            for (float t = 0f; t < 3.6f; t += Time.deltaTime)
            {
                float pace = Walks * Mathf.Clamp01(t * 1.6f);
                elias.transform.rotation = Quaternion.RotateTowards(elias.transform.rotation, Quaternion.LookRotation(way), 210f * Time.deltaTime);
                Vector3 next = elias.transform.position + elias.transform.forward * (pace * Time.deltaTime);
                if (Physics.Raycast(next + Vector3.up, Vector3.down, out RaycastHit road, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) next.y = road.point.y;
                elias.transform.position = next;
                moves.SetFloat(SpeedValue, pace, 0.09f, Time.deltaTime);
                yield return null;
            }
            body.Regards = null;
        }

        /// <summary>It is dark, and she is home.</summary>
        public void TakeAway()
        {
            foreach (var view in views) view.gameObject.SetActive(false);
            elias.SetActive(false);
            it.gameObject.SetActive(false);
            itsBody.Warmth = 0f;
        }

        /// <summary>From the lake up the hill, one light for every voice, and then the two who were on duty.</summary>
        public IEnumerator GoesUp(PlayerMotor wren, Townsperson ada, Talk words, IReadOnlyList<string> known, Action lighten)
        {
            street.Gather(wren.transform);
            var body = wren.GetComponentInChildren<WrenBody>();
            var first = Light(new Vector3(-1.2f, 1.0f, FromTheLake));
            ada.Watch(street.AdaStands, first.transform, 0f);
            gus.Watch(gusStands, first.transform, 0f);
            mina.Watch(minaStands, first.transform, 0f);
            body.Regards = first.transform;
            body.RegardsAt = 0f;
            foreach (CinemachineBrain brain in FindObjectsByType<CinemachineBrain>(FindObjectsSortMode.None)) brain.ResetState();
            yield return new WaitForSeconds(0.8f);
            lighten();
            yield return new WaitForSeconds(1.6f);

            Lost[] them = known.Select(Lost.Of).Where(l => l != null).ToArray();
            float gap = Mathf.Clamp(AllOfThem / Mathf.Max(them.Length, 1), ShortestGap, LongestGap);
            for (int i = 0; i < them.Length; i++)
            {
                StartCoroutine(Carry(i == 0 ? first : Light(new Vector3(i % 2 == 0 ? -1.2f : -2.1f, 1.0f + 0.12f * (i * 7 % 3), FromTheLake))));
                yield return new WaitForSeconds(0.4f);
                words.Show("", them[i].Name, gap - 0.4f);
                yield return new WaitForSeconds(gap - 0.4f);
            }
            yield return new WaitForSeconds(1.2f);

            // One of them is very low, and one is high.
            GameObject child = them.Length == 0 ? first : Light(new Vector3(-1.05f, 0.62f, FromTheLake)), man = Light(new Vector3(-1.85f, 1.75f, FromTheLake));
            foreach (Townsperson one in new[] { ada, gus, mina }) one.Look(child.transform, 0f);
            body.Regards = child.transform;
            words.Show("", "ELIAS AND NELL LINDQVIST", 4f);
            float z = FromTheLake;
            while (z > Waits)
            {
                z -= Glides * Mathf.Clamp01((z - Waits) / 3f + 0.12f) * Time.deltaTime;
                Place(child, z, 0f);
                Place(man, z + 0.35f, 0f);
                street.BurnAsBefore(z);
                yield return null;
            }
            voice.clip = nell.clips[0];
            voice.time = SecondLine;
            voice.Play();
            words.Show("Nell", "See a little child and nod to him tonight.", 3.4f);
            yield return new WaitForSeconds(1.7f);
            for (int i = 0; i < 2; i++) yield return Over(0.7f, t => Place(man, z + 0.35f, -0.2f * Mathf.Sin(t * Mathf.PI)));
            yield return new WaitForSeconds(0.6f);
            words.Show("Ada", "Good night, Elias.", 3.4f);
            ada.Speak(1.3f);
            while (z > OutOfSight)
            {
                z -= Walks * 1.25f * Time.deltaTime;
                Place(child, z, 0f);
                Place(man, z + 0.35f, 0f);
                street.BurnAsBefore(z);
                if (ComeUp == them.Length && z < AtTheTop) ComeUp += 2;
                Fade(child, z);
                Fade(man, z);
                yield return null;
            }
            street.BurnAsBefore(-100f);
            yield return new WaitForSeconds(2f);
            words.Clear();
            body.Regards = null;
            body.RegardsAt = WrenBody.EyeLevel;
        }

        IEnumerator Carry(GameObject one)
        {
            float z = FromTheLake;
            bool past = false;
            while (z > OutOfSight)
            {
                z -= Glides * Time.deltaTime;
                Place(one, z, 0f);
                Fade(one, z);
                if (!past && z < AtTheTop)
                {
                    past = true;
                    ComeUp++;
                    passing.transform.position = one.transform.position;
                    passing.pitch = 0.9f + 0.05f * (ComeUp % 5);
                    passing.PlayOneShot(catches, 0.35f);
                }
                yield return null;
            }
            one.SetActive(false);
        }

        GameObject Light(Vector3 at)
        {
            GameObject one = Instantiate(lantern, transform);
            one.name = "Somebody's lantern";
            carried.Add(one);
            one.SetActive(true);
            one.transform.position = at; // x across the road, y above it
            across[one] = new Vector2(at.x, at.y);
            flames[one] = one.transform.Find("Its flame");
            Place(one, at.z, 0f);
            Fade(one, at.z);
            return one;
        }

        readonly Dictionary<GameObject, Vector2> across = new Dictionary<GameObject, Vector2>();
        readonly Dictionary<GameObject, Transform> flames = new Dictionary<GameObject, Transform>();

        /// <summary>Whoever carries it walks: it goes up and down a little, and from side to side.</summary>
        void Place(GameObject one, float z, float lower)
        {
            Vector2 its = across[one];
            float step = z * 4.1f + its.x * 3f;
            // A small light at the end of a long street looks bigger than it is.
            float wide = Mathf.Max(0.05f, (z - street.AdaStands.position.z) * SeenFromAfar);
            flames[one].localScale = new Vector3(wide, wide * 1.5f, wide);
            one.transform.SetPositionAndRotation(new Vector3(its.x + 0.03f * Mathf.Sin(step * 0.5f), Land.StreetY(z) + its.y + lower + 0.025f * Mathf.Sin(step), z), Quaternion.Euler(3f * Mathf.Sin(step * 0.5f), 0f, 4f * Mathf.Cos(step * 0.5f)));
        }

        static void Fade(GameObject one, float z) =>
            one.GetComponentInChildren<Light>().intensity = OneLight * Mathf.Clamp01((FromTheLake - z) / 5f) * Mathf.Clamp01((z - OutOfSight) / Fades);

        /// <summary>The picture goes back to Wren.</summary>
        public void Finish(Townsperson ada)
        {
            foreach (GameObject one in carried) Destroy(one);
            carried.Clear();
            across.Clear();
            flames.Clear();
            street.LookAway();
            foreach (Townsperson one in new[] { ada, gus, mina }) one.Watch(null);
        }

        void Cut(int which)
        {
            for (int i = 0; i < views.Length; i++) views[i].gameObject.SetActive(i == which);
            foreach (CinemachineBrain brain in FindObjectsByType<CinemachineBrain>(FindObjectsSortMode.None)) brain.ResetState();
        }

        static IEnumerator Over(float seconds, Action<float> each)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                each(t / seconds);
                yield return null;
            }
            each(1f);
        }

        static Vector3 Flat(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up);

        internal static void Stand(Transform who, Transform where)
        {
            var body = who.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            who.SetPositionAndRotation(where.position, where.rotation);
            if (who.TryGetComponent(out PlayerMotor motor)) motor.Rest();
            if (body != null) body.enabled = true;
        }
    }
}
