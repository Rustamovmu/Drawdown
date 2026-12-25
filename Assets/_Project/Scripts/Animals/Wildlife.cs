using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Keeps the woods alive round Wren: a herd of deer, two foxes and some crows. Wherever she goes there are some of them, just out of sight.
    /// Whoever is left behind, or lies dead and forgotten, begins again as another one somewhere else.
    /// </summary>
    public class Wildlife : MonoBehaviour
    {
        /// <summary>Most tests want the woods empty.</summary>
        public static bool Wanted { get; set; } = true;

        /// <summary>Animals that belong together, and when they may come again.</summary>
        class Group
        {
            public Animal[] All;
            public Crows Birds;
            public float Rests;
            public bool There;
        }

        const float Every = 0.4f;
        const float From = 46f, To = 95f, Lost = 135f;                      // metres from her
        const float InHerEyes = 55f, SeesFrom = 80f, Unseen = 90f;          // degrees to either side, metres
        const float Forgotten = 45f, Quiet = 48f;                           // seconds; metres to the next thing that hunts
        const float Thickest = 0.72f, Open = 0.10f, FromPlots = 7f, FromWater = 5f, FromRoads = 3f, TownWide = 64f, TownSouth = -46f, TownNorth = 110f;

        [SerializeField] Animal[] deer = new Animal[0], foxes = new Animal[0];
        [SerializeField] Crows[] crows = new Crows[0];
        [SerializeField] Transform wren, eyes;
        [SerializeField] Crossing crossing;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        Group[] groups = new Group[0];
        float untilLook;
        int next;
        bool stays;

        public Animal[] Deer => deer;
        public Animal[] Foxes => foxes;
        public Crows[] Birds => crows;

        void Awake()
        {
            groups = new Group[1 + foxes.Length + crows.Length];
            groups[0] = new Group { All = deer };
            for (int i = 0; i < foxes.Length; i++) groups[1 + i] = new Group { All = new[] { foxes[i] } };
            for (int i = 0; i < crows.Length; i++) groups[1 + foxes.Length + i] = new Group { All = new Animal[0], Birds = crows[i] };
            for (int i = 0; i < deer.Length; i++) if (i > 0) deer[i].Follows = deer[0];
            foreach (Group one in groups)
            {
                foreach (Animal it in one.All) it.MayGo = to => MayGo(it.transform.position, to);
                if (one.Birds != null) one.Birds.NextPlace = from => FindRoom(true, out Vector3 at) ? at : (Vector3?)null;
                Hide(one);
            }
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            foreach (Group one in groups) one.Rests -= dt;
            if ((untilLook -= dt) > 0f) return;
            untilLook = Every;
            bool may = Wanted && wren != null && (crossing == null || crossing.Here == Town.PellLake && !crossing.Underway);
            Group it = groups[next = (next + 1) % groups.Length];
            if (it.There && !stays && crossing != null && crossing.Here != Town.PellLake && !crossing.Underway) Hide(it);
            if (it.There && (stays ? Over(it) : !Wanted || Over(it) || Gone(it))) Hide(it);
            if (it.There || !may || stays || it.Rests > 0f) return;
            if (FindRoom(it.Birds != null, out Vector3 at)) Put(it, at);
        }

        /// <summary>All of them come here, at once, and none comes on its own any more. Which: 0 the deer, 1 a fox, 2 the crows.</summary>
        public void Call(int which, Vector3 at)
        {
            stays = true;
            Put(groups[which == 0 ? 0 : which == 1 ? 1 : 1 + foxes.Length], at);
        }

        /// <summary>None of them is there, and none comes until it is called.</summary>
        public void SendAway()
        {
            stays = true;
            foreach (Group one in groups) Hide(one);
        }

        void Put(Group one, Vector3 at)
        {
            one.There = true;
            if (one.Birds != null)
            {
                one.Birds.gameObject.SetActive(true);
                one.Birds.Lands(at);
            }
            for (int i = 0; i < one.All.Length; i++)
            {
                Vector2 off = i == 0 ? Vector2.zero : UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(3.5f, 8f);
                Vector3 its = at + new Vector3(off.x, 0f, off.y);
                its.y = Floor(its);
                one.All[i].gameObject.SetActive(true);
                one.All[i].Lives(its, UnityEngine.Random.value * 360f);
            }
        }

        void Hide(Group one)
        {
            one.There = false;
            foreach (Animal it in one.All) it.gameObject.SetActive(false);
            if (one.Birds != null) one.Birds.gameObject.SetActive(false);
        }

        /// <summary>None of them is alive any more, and she has gone away from where they lie.</summary>
        bool Over(Group one)
        {
            if (one.Birds != null ? one.Birds.State != Crows.Mood.Gone && one.Birds.Alive > 0 : Array.Exists(one.All, a => !a.Dead)) return false;
            Vector3 lies = one.Birds != null ? one.Birds.Middle : one.All[0].transform.position;
            if (Away(lies) < Unseen || Sees(lies)) return false;
            one.Rests = Forgotten;
            return true;
        }

        bool Gone(Group one)
        {
            if (one.Birds != null) return Away(one.Birds.Middle) > Lost;
            foreach (Animal it in one.All) if (!it.Dead && Away(it.transform.position) < Lost) return false;
            return true;
        }

        float Away(Vector3 at) => wren == null ? float.MaxValue : Footpath.Flat(at - wren.position).magnitude;

        bool Sees(Vector3 at)
        {
            Transform looks = eyes != null ? eyes : wren;
            return looks != null && Away(at) < SeesFrom && Vector3.Angle(Footpath.Flat(looks.forward), Footpath.Flat(at - looks.position)) < InHerEyes;
        }

        // ---- where they live ----

        bool FindRoom(bool open, out Vector3 at)
        {
            at = default;
            if (wren == null) return false;
            for (int i = 0; i < 14; i++)
            {
                float turn = UnityEngine.Random.value * Mathf.PI * 2f, away = UnityEngine.Random.Range(From, To);
                float x = wren.position.x + Mathf.Sin(turn) * away, z = wren.position.z + Mathf.Cos(turn) * away;
                if (!Fits(x, z, open)) continue;
                at = new Vector3(x, Land.Height(x, z), z);
                at.y = Floor(at);
                if (Sees(at) || Hunters.Near(at, Quiet, out _)) continue;
                return true;
            }
            return false;
        }

        /// <summary>Dry land outside the town and its yards. Crows like it open, the others like a tree to stand beside.</summary>
        public static bool Fits(float x, float z, bool open)
        {
            if (!Dry(x, z, FromWater) || Mathf.Abs(x) < TownWide && z > TownSouth && z < TownNorth || Land.RoadEdge(x, z) < FromRoads) return false;
            foreach (var plot in Land.PlotsNear(x, z)) if (plot.Outside(x, z) < FromPlots) return false;
            float thick = Forest.Thickness(x, z);
            return open ? thick < Open : thick > 0.02f && thick < Thickest;
        }

        static bool Dry(float x, float z, float from) =>
            x > Land.West + 12f && x < Land.East - 12f && z > Land.South + 12f && z < Land.North - 12f && Land.Inshore(x, z) < -from;

        /// <summary>Not into the water and not into a yard. Whatever stands in a yard already may cross it, or it would never get out.</summary>
        static bool MayGo(Vector3 from, Vector3 at)
        {
            if (!Dry(at.x, at.z, 1.5f)) return false;
            foreach (var plot in Land.PlotsNear(at.x, at.z)) if (!plot.Gravel && plot.Outside(at.x, at.z) < 0f && plot.Outside(from.x, from.z) >= 0f) return false;
            return true;
        }

        float Floor(Vector3 at) => Physics.Raycast(at + Vector3.up * 4f, Vector3.down, out RaycastHit floor, 12f, ground & ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore) ? floor.point.y : at.y;
    }
}
