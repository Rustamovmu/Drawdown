using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// One night as the dam's watchman, from ten until six. Six keys have to be turned, again and again. Nobody is out but her and what hunts her,
    /// and nothing is where it was the night before. It is all in the number of the night, see <see cref="NightPlan"/>.
    /// Nothing is made for it that the town does not have: those who live there come nearer.
    /// </summary>
    public class NightShift : MonoBehaviour
    {
        [Serializable]
        public struct Way
        {
            public Vector3[] steps;
        }

        struct Coming
        {
            public Visit Visit;
            public int Left;
            public float Since;
        }

        /// <summary>Metres: how near a post something comes up, and how far from her at least.</summary>
        public const float Around = 22f, FromHer = 20f;
        const float Lasts = 12f * 60f;                              // seconds from ten until six
        const float AnHour = 60f, StrikesEvery = 1.9f, BellCarries = 60f;
        const float AtLeast = 5f, Climbs = 5f, TriesEvery = 0.2f, GivesUpAfter = 25f;
        const int Tries = 6;
        const float LightsAgainAfter = 1.4f, AnotherIsNearer = 12f;
        const float HurriesBy = 1.4f;                               // how much more there is of everything at six than at ten
        const float Ears = 1.3f, Legs = 1.25f;
        const float Elsewhere = 45f;                                // metres: those who stand further off may come up again somewhere else
        const int HerRounds = 16;
        const float GusLooksAtTheClock = 422f;

        /// <summary>The night to begin at once when the street has been built up again. Nothing: the title.</summary>
        public static int Next { get; set; }

        [SerializeField] PlayerMotor wren;
        [SerializeField] Transform eyes;
        [SerializeField] KeyPost[] posts = new KeyPost[0];
        [SerializeField] Mesh[] figures = new Mesh[NightPlan.Keys];
        [SerializeField] Way[] beds = new Way[0];
        [SerializeField] Pose[] bends = new Pose[0];
        [SerializeField] Texture2D photo;
        [SerializeField] NightSky sky;
        [SerializeField] NightWatch watch;
        [SerializeField] AudioSource chapel, ticks;
        [SerializeField] SoundCue bell;

        [Header("Who is about")]
        [SerializeField] Director director;
        [SerializeField] Crossing crossing;
        [SerializeField] WakeOnTheShore wake;
        [SerializeField] Lamplighter lamplighter;
        [SerializeField] Echo echo;
        [SerializeField] Pack pack;
        [SerializeField] Stag stag;
        [SerializeField] MossGiant hill;
        [SerializeField] LayerMask solid = Physics.DefaultRaycastLayers;

        [Header("What is left of it")]
        [SerializeField] CanvasGroup left;
        [SerializeField] UnityEngine.UI.RawImage picture;
        [SerializeField] HandLettering[] lines = new HandLettering[3];

        readonly List<Coming> coming = new List<Coming>();
        readonly List<Drowned> came = new List<Drowned>();
        readonly List<NightResult.Stamp> stamps = new List<NightResult.Stamp>();
        KeyPost[] tonight = new KeyPost[0];
        Pose[] stands;
        System.Random dice;
        Spots spots;
        GoalHud goal;
        Texture2D drawn;
        int next, hour, strokes, shots, fallen;
        float untilStroke, untilTry, untilLight = -1f;
        bool saidFive, heWalks;

        public NightPlan Plan { get; private set; }
        /// <summary>Minutes since ten in the evening.</summary>
        public float Minute { get; private set; }
        /// <summary>How often all six have been lit.</summary>
        public int Round { get; private set; } = 1;
        public IReadOnlyList<KeyPost> Posts => tonight;
        /// <summary>The lamp she is on her way to.</summary>
        public KeyPost Nearest { get; private set; }
        public IReadOnlyList<NightResult.Stamp> Stamps => stamps;
        /// <summary>What the bell has said last.</summary>
        public string Tells { get; private set; } = "";
        public IReadOnlyList<Vector3[]> Beds => beds.Select(b => b.steps).ToArray();
        public IReadOnlyList<Pose> Bends => bends;
        public bool Over { get; private set; }
        public NightResult Result { get; private set; }
        /// <summary>Seconds from the end until it is dark.</summary>
        public float HoldsFor { get; private set; }
        /// <summary>For looking at something else: nothing comes, or nothing takes her.</summary>
        public bool Nobody { get; set; }
        public bool Alone { get; set; }
        /// <summary>No clock in the corner for now.</summary>
        public bool Quiet { set => watch.Quiet = value; }
        /// <summary>Something Gus has to say about it.</summary>
        public event Action<string> Says;

        void Awake()
        {
            left.alpha = 0f;
            foreach (KeyPost post in posts)
            {
                post.gameObject.SetActive(false);
                post.Stamped += Write;
            }
        }

        void OnDestroy()
        {
            Mortals.Died -= Count;
            Armed.Flashed -= Count;
            MapPage.Marks.Clear();
            MapPage.RingsMean = MapPage.Weapons;
            if (drawn != null) Destroy(drawn);
        }

        // ---- it begins ----

        public void Begin(int number, GoalHud goals)
        {
            goal = goals;
            List<Component> large = Scattered.Long, small = Scattered.Small;
            Vector3 start = wren.transform.position;
            Plan = new NightPlan(number, posts.Select(p => new Vector2(p.transform.position.x, p.transform.position.z)).ToArray(), new Vector2(start.x, start.z), large.Count, small.Count, beds.Length, bends.Length);
            dice = new System.Random(number);
            spots = new Spots(wren.transform, eyes, crossing, solid, dice) { Rider = wren.GetComponent<Rider>() };

            foreach (Townsperson one in FindObjectsByType<Townsperson>(FindObjectsInactive.Include, FindObjectsSortMode.None)) one.gameObject.SetActive(false); // they have shut their doors
            foreach (Guard one in Guard.All.ToArray()) one.gameObject.SetActive(false); // and nobody pays the men for a night like this
            Scattered.Change(large, Plan.Large);
            Scattered.Change(small, Plan.Small);
            var armed = wren.GetComponent<Armed>();
            armed.Own(Weapon.Kind.Pistol, HerRounds);
            armed.Own(Weapon.Kind.Knife, 0);

            tonight = Plan.Posts.Select(i => posts[i]).ToArray();
            for (int i = 0; i < tonight.Length; i++) tonight[i].Hang(i + 1, figures[i]);
            hill.Lies(beds[Plan.Bed].steps);
            stands = Enumerable.Range(0, bends.Length).Select(i => bends[(Plan.Bend + i) % bends.Length]).ToArray();
            stag.Configure(wren.transform, stands);
            echo.Knows = 2;
            echo.Before = true;

            wake.Instead = Have;
            Mortals.Died += Count;
            Armed.Flashed += Count;
            MapPage.Told = 0f; // nobody knows tonight where anything lies
            MapPage.RingsMean = "KEYS THAT STILL HANG";
            sky.Begin();
            ticks.Play();
            watch.Shown = true;
            Aim();
            watch.Show(Minute, Round, tonight);
        }

        void Count(IMortal _) => fallen++;
        void Count(Vector3 _) => shots++;

        // ---- every frame ----

        public void Tick(float dt)
        {
            if (Over || Plan == null || dt <= 0f) return;
            Minute = Mathf.Min(NightPlan.Dawn, Minute + dt * NightPlan.Dawn / Lasts);
            Strike(dt);
            sky.Show(Minute);
            watch.Show(Minute, Round, tonight);
            director.Haste = 1f + HurriesBy * Minute / NightPlan.Dawn;
            if (untilLight > 0f && (untilLight -= dt) <= 0f) LightAgain();
            Aim();
            if (!saidFive && Minute >= GusLooksAtTheClock)
            {
                saidFive = true;
                Says?.Invoke("NightFive");
            }
            while (next < Plan.Visits.Length && Plan.Visits[next].Minute <= Minute)
            {
                Visit one = Plan.Visits[next++];
                if (!Nobody) coming.Add(new Coming { Visit = one, Left = one.Several });
            }
            if ((untilTry -= dt) <= 0f)
            {
                untilTry = TriesEvery;
                Come();
            }
            if (Minute >= NightPlan.Dawn) End(true, "", 0f);
        }

        /// <summary>Nothing happens for that long. For looking at what comes after it.</summary>
        public void Pass(float minutes)
        {
            Minute = Mathf.Clamp(Minute + minutes, 0f, NightPlan.Dawn);
            hour = Mathf.FloorToInt(Minute / AnHour);
            strokes = 0;
            while (next < Plan.Visits.Length && Plan.Visits[next].Minute <= Minute) next++;
            coming.Clear();
        }

        /// <summary>The bell of the drowned chapel, once for every hour.</summary>
        void Strike(float dt)
        {
            int now = Mathf.FloorToInt(Minute / AnHour);
            if (now > hour)
            {
                hour = now;
                strokes = Hours.Strokes(hour);
                untilStroke = 0f;
                Tells = Hours.Say(hour * AnHour);
            }
            if (strokes <= 0 || (untilStroke -= dt) > 0f) return;
            strokes--;
            untilStroke = StrikesEvery;
            chapel.PlayOneShot(bell.clips[0]);
            WorldSound.Make(new WorldSound(bell, 0, chapel.transform.position, BellCarries, echo: true));
        }

        // ---- the keys ----

        void Write(KeyPost post)
        {
            if (Over) return;
            stamps.Add(new NightResult.Stamp { key = post.Number, minute = Minute });
            if (tonight.All(p => !p.Lit)) untilLight = LightsAgainAfter;
            Aim();
        }

        void LightAgain()
        {
            Round++;
            foreach (KeyPost post in tonight) post.Relight();
            if (Round == 2) Says?.Invoke("NightRound");
        }

        /// <summary>The nearest one that burns. It does not change its mind at every step.</summary>
        void Aim()
        {
            KeyPost best = null;
            foreach (KeyPost post in tonight)
                if (post.Lit && (best == null || Away(post) < Away(best))) best = post;
            if (best == null || Nearest == null || !Nearest.Lit || Away(best) < Away(Nearest) - AnotherIsNearer) Nearest = best;
            goal.Aim(Nearest == null ? "ALL SIX ARE DONE" : "A KEY HANGS AT " + Nearest.Place, Nearest == null ? null : Nearest.transform);
            MapPage.Marks.Clear();
            foreach (KeyPost post in tonight)
                if (post.Lit) MapPage.Marks.Add((post.transform.position, "KEY " + post.Number));
        }

        float Away(KeyPost post) => Footpath.Flat(post.transform.position - wren.transform.position).magnitude;

        // ---- who comes ----

        void Come()
        {
            for (int i = coming.Count - 1; i >= 0; i--)
            {
                Coming one = coming[i];
                one.Since += TriesEvery;
                if (Arrives(one.Visit) && --one.Left <= 0 || one.Since > GivesUpAfter) coming.RemoveAt(i);
                else coming[i] = one;
            }
        }

        bool Arrives(Visit visit)
        {
            KeyPost post = tonight[visit.Post];
            switch (visit.Who)
            {
                case Visit.Kind.Echo:
                    if (echo.isActiveAndEnabled) echo.ComesNow();
                    return true;
                case Visit.Kind.Lamplighter:
                    if (lamplighter.isActiveAndEnabled) Walks(post);
                    return true;
                case Visit.Kind.Dogs:
                    if (!pack.isActiveAndEnabled || pack.Now != Pack.Mood.Away) return true;
                    if (!Near(post, out Vector3 from)) return false;
                    pack.ComeFrom(from);
                    return true;
                default:
                    if (!Near(post, out Vector3 there)) return false;
                    Drowned one = Free();
                    came.Remove(one);
                    came.Add(one);
                    one.Sharpen(Ears, Legs);
                    one.ComesUp(there, Quaternion.LookRotation(Footpath.Flat(post.Front - there)));
                    return true;
            }
        }

        /// <summary>He goes from lamp to lamp, as he always has. He only hears her.</summary>
        void Walks(KeyPost from)
        {
            if (heWalks) return;
            heWalks = true;
            var way = new List<KeyPost>();
            var others = new List<KeyPost>(tonight);
            KeyPost one = Away(from) > FromHer && !spots.Sees(from.Front) ? from : others.OrderByDescending(Away).First();
            while (one != null)
            {
                way.Add(one);
                others.Remove(one);
                Vector3 here = one.Front;
                one = others.OrderBy(p => (p.Front - here).sqrMagnitude).FirstOrDefault();
            }
            lamplighter.LearnsTheStreets();
            lamplighter.BeginRounds(way.Select(p => Footpath.OnGround(p.Front, solid, true)).ToArray(), 0);
            Says?.Invoke("NightHeWalks");
        }

        /// <summary>Somewhere about that lamp, where she does not see it come, and not beside her.</summary>
        bool Near(KeyPost post, out Vector3 there)
        {
            for (int i = 0; i < Tries; i++)
            {
                there = post.Front + Quaternion.Euler(0f, spots.Between(0f, 360f), 0f) * Vector3.forward * spots.Between(AtLeast, Around);
                if (Footpath.Flat(there - wren.transform.position).magnitude < FromHer) continue;
                if (spots.Good(ref there, post.Front, false, Climbs, at => Footpath.Flat(at - wren.transform.position).magnitude >= FromHer)) return true;
            }
            there = default;
            return false;
        }

        /// <summary>One of those on the lakebed. When all of them have come up, one that stands far away and has nothing to do.</summary>
        Drowned Free()
        {
            Drowned[] idle = Drowned.All.Where(d => d.isActiveAndEnabled && !d.Dead && !d.Moving && !d.Taking && !d.Down && d != director.With && !spots.Sees(d.transform.position, d.transform)).ToArray();
            Drowned one = idle.Where(d => !came.Contains(d)).OrderBy(d => d.name).FirstOrDefault()
                ?? came.FirstOrDefault(d => Array.IndexOf(idle, d) >= 0 && Footpath.Flat(d.transform.position - wren.transform.position).magnitude > Elsewhere);
            if (one != null) return one;
            Drowned like = Drowned.All.First(d => d != director.With);
            one = Instantiate(like, like.transform.parent);
            one.name = "One more of them";
            one.gameObject.SetActive(true);
            wake.Include(one);
            return one;
        }

        // ---- the end ----

        void Have(IHunter by)
        {
            if (Over) return;
            if (Alone) by.LetGo();
            else End(false, NameOf(by), by.HoldsFor);
        }

        public static string NameOf(IHunter by) => by switch
        {
            Drowned => "THE DROWNED",
            Pack => "THE DOGS",
            Lamplighter => "THE LAMPLIGHTER",
            Echo => "THE VOICE",
            Tenant => "THE TENANT",
            Stag => "THE STAG",
            MossGiant => "THE HILL",
            _ => "THE DARK"
        };

        void End(bool lived, string by, float holdsFor)
        {
            Over = true;
            HoldsFor = holdsFor;
            goal.Aim("", null);
            Result = new NightResult
            {
                number = Plan.Number, lived = lived, minute = Minute, by = by, keys = stamps.Count, stamps = stamps.ToArray(), shots = shots, fallen = fallen
            };
        }

        /// <summary>It is light. Whatever was about is not there any more.</summary>
        public void SendThemHome()
        {
            foreach (IHunter one in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IHunter>().ToArray())
            {
                one.LetGo();
                ((MonoBehaviour)one).gameObject.SetActive(false);
            }
        }

        /// <summary>The clock on the table, and beside it what has become of her.</summary>
        public void ShowWhatIsLeft()
        {
            watch.Shown = false;
            ticks.Stop();
            drawn = WatchPicture.Of(photo, Result);
            picture.texture = drawn;
            lines[0].Words = Result.lived ? "YOU ARE STILL HERE" : "THEY FOUND THE CLOCK";
            lines[1].Words = "NIGHT " + Result.number + (Result.lived ? ". DAWN." : ". " + Hours.Say(Result.minute) + ".");
            lines[2].Words = (Result.keys == 1 ? "1 KEY" : Result.keys + " KEYS") + (Result.by == "" ? "." : ". IT WAS " + Result.by + ".");
            left.alpha = 1f;
        }

        /// <summary>Keeps the picture of a night as a file.</summary>
        public string Keep(NightResult night, string folder)
        {
            Texture2D one = night == Result && drawn != null ? drawn : WatchPicture.Of(photo, night);
            string path = WatchPicture.Keep(one, night, folder);
            if (one != drawn) Destroy(one);
            return path;
        }
    }
}
