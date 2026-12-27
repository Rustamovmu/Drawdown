using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Ten of them, each somewhere else. One waits until she comes near it; when it has fallen she has its weapon, and the next one waits.</summary>
    [DefaultExecutionOrder(-200)] // it takes its samples before any of them has woken
    public class Hunt : MonoBehaviour
    {
        const float ComesOut = 62f, LosesHer = 170f, BodiesGo = 45f, HearsBetter = 1.6f, WalksFaster = 1.45f, Apart = 3.2f, Close = 38f, TriesAgain = 6f;

        [SerializeField] PlayerMotor wren;
        [SerializeField] WakeOnTheShore wake;
        [Tooltip("In the order of the guests at the gun club.")]
        [SerializeField] GameObject[] samples = new GameObject[0];
        [Tooltip("Where each of them waits.")]
        [SerializeField] Transform[] dens = new Transform[0];
        [Tooltip("Where he goes round at the fair.")]
        [SerializeField] Transform[] lamps = new Transform[0];

        readonly List<GameObject> here = new List<GameObject>(), bodies = new List<GameObject>();
        readonly List<IHunted> alive = new List<IHunted>();
        readonly Dictionary<GunClub.Guest, GameObject> kept = new Dictionary<GunClub.Guest, GameObject>();
        Armed armed;
        float again;

        /// <summary>Tests of other things leave them all where they are.</summary>
        public static bool Wanted { get; set; } = true;

        /// <summary>It has come out, and she has it before her.</summary>
        public event Action<HuntLadder.Rung> Began;
        /// <summary>It has fallen. The level that brings, and what she has from it.</summary>
        public event Action<HuntLadder.Rung> Won;

        /// <summary>How many of the ten have fallen.</summary>
        public int Level { get; private set; }
        /// <summary>She is out in Pell Lake, and nothing else is going on.</summary>
        public bool Open { get; set; }
        public bool Done => Level >= HuntLadder.All.Length;
        public HuntLadder.Rung Next => Done ? null : HuntLadder.All[Level];
        public Transform Den => Done ? null : dens[Level];
        public IReadOnlyList<GameObject> Here => here;
        /// <summary>It has come out.</summary>
        public bool Out => here.Count > 0;
        /// <summary>What they still have in them, all together.</summary>
        public float Left => alive.Count == 0 ? 0f : alive.Sum(a => a.Life) / alive.Count;
        /// <summary>Close enough, or hurt already: she wants to see how it stands.</summary>
        public bool Fighting => Out && (Left < 0.999f || Away < Close);
        /// <summary>Metres to where it is, or where it waits.</summary>
        public float Away => Done ? float.MaxValue : Vector3.Distance(Where, wren.transform.position);

        /// <summary>The nearest of them, or where it waits.</summary>
        public Vector3 Where
        {
            get
            {
                Vector3 her = wren.transform.position, best = Den.position;
                float near = float.MaxValue;
                for (int i = 0; i < here.Count; i++)
                {
                    if (alive[i].Fallen || alive[i] is Echo { Now: Echo.Mood.Away }) continue;
                    Vector3 at = ((Component)alive[i]).transform.position;
                    float away = (at - her).sqrMagnitude;
                    if (away >= near) continue;
                    near = away;
                    best = at;
                }
                return best;
            }
        }

        void Awake()
        {
            armed = wren.GetComponent<Armed>();
            var asleep = new GameObject("As they are before anything has happened to them").transform;
            asleep.SetParent(transform, false);
            asleep.gameObject.SetActive(false);
            foreach (GunClub.Guest who in HuntLadder.All.Select(r => r.Who).Distinct())
            {
                GameObject it = Instantiate(samples[(int)who], asleep);
                it.transform.localScale = samples[(int)who].transform.lossyScale;
                it.SetActive(true);
                kept[who] = it;
            }
            wake.Washed += SheWakes;
        }

        void OnDestroy()
        {
            if (wake != null) wake.Washed -= SheWakes;
        }

        /// <summary>As it was on an evening before.</summary>
        public void Restore(int level)
        {
            SendAway();
            Level = Mathf.Clamp(level, 0, HuntLadder.All.Length);
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            for (int i = bodies.Count - 1; i >= 0; i--)
                if (bodies[i] == null || Vector3.Distance(Body(bodies[i]), wren.transform.position) > BodiesGo) Bury(i);
            again -= deltaTime;
            if (!Open || Done || !Wanted)
            {
                if (Out) SendAway();
                return;
            }
            if (!Out)
            {
                if (again <= 0f && !wake.Happening && Vector3.Distance(Den.position, wren.transform.position) < ComesOut) Bring();
                return;
            }
            if (alive.All(a => a.Fallen)) Win();
            else if (Vector3.Distance(Den.position, wren.transform.position) > LosesHer && Away > LosesHer * 0.4f) SendAway(); // it goes back, and has its wounds closed when she comes again
            else foreach (Pack pack in alive.OfType<Pack>()) if (pack.Now == Pack.Mood.Away && !pack.Beaten && !wake.Happening) pack.ComeFrom(Den.position);
        }

        static Vector3 Body(GameObject it) => it.GetComponentInChildren<IHunted>() is Component one ? one.transform.position : it.transform.position;

        // ---- it comes ----

        void Bring()
        {
            HuntLadder.Rung rung = Next;
            Transform den = Den;
            for (int i = 0; i < rung.Count; i++)
            {
                float turn = i * 2f * Mathf.PI / Mathf.Max(1, rung.Count);
                Vector3 at = rung.Count == 1 ? den.position : den.position + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * Apart;
                at = Footpath.OnGround(at, Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer), true);
                here.Add(One(rung, at));
            }
            Began?.Invoke(rung);
        }

        GameObject One(HuntLadder.Rung rung, Vector3 at)
        {
            GameObject sample = kept[rung.Who];
            bool dogs = rung.Who == GunClub.Guest.Dogs;
            sample.SetActive(false);
            GameObject it = Instantiate(sample, dogs ? Vector3.zero : at, dogs ? Quaternion.identity : Quaternion.LookRotation(Footpath.Flat(wren.transform.position - at)), transform);
            sample.SetActive(true);
            it.name = "Hunted, " + rung.Name;
            if (!dogs) it.transform.localScale = sample.transform.localScale * rung.Size;
            else foreach (Hound dog in it.GetComponentsInChildren<Hound>(true)) dog.transform.localScale *= rung.Size;
            var one = it.GetComponentInChildren<IHunted>(true);
            // What it has to know before it wakes.
            if (one is Stag stag) stag.Configure(wren.transform, new[] { new Pose(at, it.transform.rotation), new Pose(at + it.transform.right * 9f, it.transform.rotation) });
            if (one is MossGiant giant) giant.Lies(new[] { at, at + it.transform.forward * 12f });
            if (one is Echo echo)
            {
                echo.Called = echo.Before = true;
                echo.Knows = 2;
            }
            one.Harden(rung.Skin);
            it.SetActive(true);
            // And what it does once it is awake.
            if (one is Drowned drowned) drowned.Sharpen(HearsBetter, WalksFaster);
            if (one is MossGiant hill) hill.Rouse();
            if (one is Pack pack) pack.ComeFrom(at);
            if (one is Lamplighter lamp)
            {
                lamp.LearnsTheStreets();
                lamp.BeginRounds(lamps.Select(l => l.position).ToArray(), 0);
            }
            alive.Add(one);
            foreach (IHunter each in Hunting(it)) wake.Include(each);
            return it;
        }

        static IEnumerable<IHunter> Hunting(GameObject it) => it.GetComponentsInChildren<MonoBehaviour>(true).OfType<IHunter>();

        // ---- it goes ----

        void Win()
        {
            HuntLadder.Rung rung = Next;
            Level++;
            foreach (GameObject it in here)
            {
                foreach (IHunter one in Hunting(it)) wake.Forget(one);
                bodies.Add(it);
            }
            here.Clear();
            alive.Clear();
            again = TriesAgain;
            if (rung.Reward != Weapon.Make.Plain) armed.Earn(rung.Reward);
            Won?.Invoke(rung);
        }

        void SheWakes()
        {
            SendAway();
            again = TriesAgain;
        }

        void SendAway()
        {
            foreach (GameObject it in here)
            {
                foreach (IHunter one in Hunting(it)) wake.Forget(one);
                it.SetActive(false);
                Destroy(it);
            }
            here.Clear();
            alive.Clear();
        }

        void Bury(int i)
        {
            if (bodies[i] != null)
            {
                bodies[i].SetActive(false);
                Destroy(bodies[i]);
            }
            bodies.RemoveAt(i);
        }
    }
}
