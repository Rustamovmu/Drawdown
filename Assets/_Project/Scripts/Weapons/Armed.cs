using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drawdown
{
    /// <summary>
    /// Wren with a weapon. She finds them, takes them, aims and shoots, and she never points one at a person or a dog.
    /// A shot ends some things and costs silence: everything within a hundred and fifty metres hears it.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class Armed : MonoBehaviour
    {
        const float Reach = 1.7f, ReachUp = 2.1f, ReachDown = -0.6f;
        const float RaisesBy = 5f, LowersBy = 7f;       // shares a second
        const float Raised = 0.8f;                      // far enough up to shoot
        const float Shoulder = 1.35f;                   // metres above her shoes
        const float Furthest = 220f;
        const float BlowLands = 0.24f, StabLands = 0.16f, BlowWide = 0.55f, BlowFrom = 1.15f;
        const float NoticesPeople = 45f;
        const int MostGlass = 3;
        const float StrikesWithin = 0.8f, LetsItDown = 0.3f; // seconds
        const float StaysUp = 2f, StaysUpOnTheRun = 0.65f;   // after a shot, for the next one

        [SerializeField] Weapon[] rack = new Weapon[0];
        [SerializeField] RecorderCarrier carrier;
        [Tooltip("Where the recorder hangs while both her hands are full.")]
        [SerializeField] Transform belt;

        readonly RaycastHit[] hits = new RaycastHit[24];
        readonly Collider[] around = new Collider[24];
        PlayerMotor motor;
        Rider rider;
        Weapon last;
        Fists fists;
        Struggle struggle;
        bool wantsToAim, means, hurried, runs;
        float ready, pause, loading, swing = -1f;
        bool landed;
        Vector3 eye, look = Vector3.forward, blow = Vector3.forward;

        /// <summary>What she holds, or nothing.</summary>
        public Weapon InHand { get; private set; }
        /// <summary>What she could take from here.</summary>
        public Found Near { get; private set; }
        public bool Aiming => InHand != null && wantsToAim && !Loading;
        /// <summary>She looks along it, because she takes aim or because one press was enough.</summary>
        public bool Levelled => Aiming || Striking && !InHand.Can.Swings;
        /// <summary>She strikes or shoots without taking aim first.</summary>
        bool Striking => InHand != null && ready > 0f && !Loading;
        /// <summary>Somebody is in the way, so she holds it down.</summary>
        public bool Lowered { get; private set; }
        public bool Loading => loading > 0f;
        /// <summary>0 while she carries it, 1 when it is at her shoulder.</summary>
        public float Raise { get; private set; }
        /// <summary>0 to 1 through a swing, less than nothing when there is none.</summary>
        public float Swing => swing < 0f || InHand == null ? -1f : Mathf.Clamp01(swing / InHand.Can.Pause);
        /// <summary>0 to 1 through loading, less than nothing when she is not.</summary>
        public float LoadingShare => Loading ? 1f - loading / InHand.Can.Loads : -1f;
        public float SinceShot { get; private set; } = 99f;
        /// <summary>The point she aims at.</summary>
        public Vector3 Mark { get; private set; }
        public Weapon[] Rack => rack;

        /// <summary>In the middle of the picture is something that a shot would hit, and it is known for what it is.</summary>
        public bool OnTarget { get; private set; }
        /// <summary>And it lives, or something like it.</summary>
        public bool OnLife { get; private set; }

        /// <summary>The trigger is held down. Only what fires by itself cares about that, and only after a press.</summary>
        public bool Holding { get; set; }

        /// <summary>A shot has left the barrel, or a swing has begun.</summary>
        public event Action<Weapon, int> Fired;
        /// <summary>One bullet, pellet or blow ends here. The collider is what it hit.</summary>
        public event Action<Weapon, RaycastHit> Landed;
        public event Action<Weapon> Empty, Reloading, Loaded, Drawn;
        public event Action<Found> Took;
        /// <summary>A muzzle has lit up everything around this place.</summary>
        public static event Action<Vector3> Flashed;

        public static void Flash(Vector3 at) => Flashed?.Invoke(at);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetListeners() => Flashed = null;

        public void Configure(Weapon[] everything, RecorderCarrier recorder, Transform hangsRecorderHere)
        {
            rack = everything;
            carrier = recorder;
            belt = hangsRecorderHere;
        }

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            rider = GetComponent<Rider>();
            fists = GetComponent<Fists>();
            struggle = GetComponent<Struggle>();
        }

        void Update() => Tick(Time.deltaTime);

        /// <summary>Whether she means to aim, where the player looks from and to, and whether she would rather run.</summary>
        public void Point(bool aim, Vector3 from, Vector3 way, bool hurries = false)
        {
            wantsToAim = aim;
            hurried = hurries;
            eye = from;
            if (way != Vector3.zero) look = way.normalized;
        }

        public void Tick(float deltaTime)
        {
            SinceShot += deltaTime;
            pause -= deltaTime;
            bool driving = rider != null && rider.Riding != null;
            Near = driving ? null : Nearest();
            if (driving) PutAway();
            if (Loading)
            {
                loading -= deltaTime;
                if (loading <= 0f)
                {
                    InHand.Load();
                    Loaded?.Invoke(InHand);
                }
            }
            ready -= deltaTime;
            if (means && !Free || hurried && !means && SinceShot > StaysUpOnTheRun && InHand != null && !InHand.Can.Swings) ready = 0f; // she gets away faster without it at her shoulder
            Look();
            bool up = Aiming || Striking;
            float goal = up && !Lowered ? 1f : 0f;
            Raise = Mathf.MoveTowards(Raise, goal, (goal > Raise ? RaisesBy : LowersBy) * deltaTime);
            motor.Facing = up ? Quaternion.LookRotation(swing >= 0f && InHand.Can.Swings ? blow : Flat(look)).eulerAngles.y : fists != null ? fists.Faces : null;
            if (means && !Striking) means = false;
            if (means && CanStrike) Strike();
            if (!Holding || InHand == null || !InHand.Can.Runs) runs = false;
            else if (runs && CanStrike && Levelled) Strike();
            if (InHand != null && InHand.Made != Weapon.Make.Plain && InHand.Loaded == 0 && pause <= 0f) Reload(); // these she knows how to keep ready
            if (swing < 0f) return;
            swing += deltaTime;
            if (!landed && swing >= (InHand != null && InHand.Is == Weapon.Kind.Knife ? StabLands : BlowLands)) Land();
            if (InHand == null || swing >= InHand.Can.Pause) swing = -1f;
        }

        // ---- finding and changing ----

        Found Nearest()
        {
            Found nearest = null;
            float best = Reach;
            foreach (Found one in Found.All)
            {
                Vector3 way = one.transform.position - transform.position;
                if (way.y > ReachUp || way.y < ReachDown) continue;
                way.y = 0f;
                if (way.magnitude >= best || Hidden(one.transform.position)) continue;
                best = way.magnitude;
                nearest = one;
            }
            return nearest;
        }

        /// <summary>There is a wall between her and what lies there. What it lies on or in does not count.</summary>
        public bool Hidden(Vector3 thing)
        {
            Vector3 from = transform.position + Vector3.up * Shoulder, to = thing + Vector3.up * 0.12f;
            if (!Physics.Linecast(from, to, out RaycastHit wall, Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore) || wall.transform.IsChildOf(transform)) return false;
            return Vector3.Distance(wall.point, to) > 0.35f;
        }

        public bool Take()
        {
            if (Near == null || (rider != null && rider.Riding != null)) return false;
            Found found = Near;
            Weapon weapon = Array.Find(rack, w => w.Is == found.Is && w.Made == Weapon.Make.Plain);
            if (weapon == null) return false;
            Near = null;
            if (found.OnlyRounds) weapon.Find(0, found.Rounds);
            else
            {
                bool first = !weapon.Hers;
                weapon.Receive(found.Rounds);
                if (first) Hold(weapon);
            }
            found.Take();
            Took?.Invoke(found);
            return true;
        }

        /// <summary>Something that is hers from the start. She does not take it in her hand for that.</summary>
        public void Own(Weapon.Kind kind, int rounds)
        {
            Weapon weapon = Array.Find(rack, w => w.Is == kind && w.Made == Weapon.Make.Plain);
            if (weapon == null) return;
            last ??= weapon; // also what she has from an evening before: it is the first thing she reaches for
            if (weapon.Hers) return;
            weapon.Receive(rounds);
        }

        /// <summary>One of those that have to be earned. It is full, and she has it in her hands at once if they are free. False if she has it already.</summary>
        public bool Earn(Weapon.Make make)
        {
            Weapon weapon = Array.Find(rack, w => w.Made == make);
            if (weapon == null || weapon.Hers) return false;
            weapon.Receive(weapon.Can.Holds);
            Hold(weapon);
            last = weapon;
            return true;
        }

        public void PutAwayOrDraw()
        {
            if (InHand != null) PutAway();
            else if (last != null) Hold(last);
        }

        public void PutAway()
        {
            if (InHand == null) return;
            last = InHand;
            Hold(null);
        }

        /// <summary>The next thing she has, forwards or backwards.</summary>
        public void Change(int by)
        {
            if (InHand == null) return;
            int at = Array.IndexOf(rack, InHand);
            for (int i = 1; i <= rack.Length; i++)
            {
                Weapon next = rack[((at + by * i) % rack.Length + rack.Length) % rack.Length];
                if (!next.Hers) continue;
                if (next != InHand) Hold(next);
                return;
            }
        }

        void Hold(Weapon weapon)
        {
            if (rider != null && rider.Riding != null && weapon != null) return;
            if (InHand != null) InHand.Take(false);
            loading = 0f;
            swing = -1f;
            Raise = ready = 0f;
            means = false;
            pause = 0.35f;
            InHand = weapon;
            if (weapon == null)
            {
                carrier.TakeAlong();
                return;
            }
            last = weapon;
            weapon.Take(true);
            carrier.Stow(belt, withinReach: false);
            Drawn?.Invoke(weapon);
        }

        // ---- shooting ----

        /// <summary>Finds the point in the middle of the picture, and who stands there.</summary>
        void Look()
        {
            Lowered = OnTarget = OnLife = false;
            if (InHand == null) return;
            // What stands between the camera and her does not count: she is the one who aims.
            float skip = Mathf.Max(0f, Vector3.Dot(transform.position + Vector3.up * Shoulder - eye, look));
            Vector3 from = eye + look * skip;
            bool something = First(from, look, Furthest, out RaycastHit there);
            Mark = something ? there.point : from + look * Furthest;
            ITakesAHit whom = something && (Levelled || !InHand.Can.Swings) ? Marked(there) : null;
            OnTarget = whom != null;
            OnLife = OnTarget && !(whom is Lantern);
            if (!wantsToAim && !Striking) return;
            Vector3 sight = Sight;
            if (InHand.Can.Swings)
            {
                Lowered = Struck(swing < 0f ? Flat(look) : blow, out ITakesAHit _, out bool friend) && friend;
                return;
            }
            Vector3 way = (Mark - sight).normalized;
            Lowered = First(sight, way, NoticesPeople, out RaycastHit first) && first.collider.GetComponentInParent<ISpared>() != null;
        }

        Vector3 Sight => transform.position + Vector3.up * (motor.Stance == Stance.Crouching ? Shoulder - 0.5f : Shoulder);

        static Vector3 Flat(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up).normalized;

        /// <summary>Who that is, if it can feel a bullet and is known for what it is.</summary>
        static ITakesAHit Marked(RaycastHit hit)
        {
            var it = hit.collider.GetComponentInParent<ITakesAHit>();
            return it is IUnmarked { Unmarked: true } ? null : it;
        }

        /// <summary>Whom a shot would hit that goes this way from the middle of the picture, and where.</summary>
        public ITakesAHit Meets(Vector3 from, Vector3 way, out Vector3 at)
        {
            float skip = Mathf.Max(0f, Vector3.Dot(transform.position + Vector3.up * Shoulder - from, way));
            bool something = First(from + way * skip, way, Furthest, out RaycastHit hit);
            at = hit.point;
            return something ? Marked(hit) : null;
        }

        /// <summary>Nothing stands between this and the picture, nor between this and her.</summary>
        public bool CanHit(Vector3 from, Vector3 at, ITakesAHit whom) =>
            Meets(from, (at - from).normalized, out _) == whom && First(Sight, (at - Sight).normalized, Furthest, out RaycastHit hit) && Marked(hit) == whom;

        /// <summary>One press is enough: she shoots or swings, and if it is not up yet, she raises it first. False if nothing will come of it.</summary>
        public bool Trigger()
        {
            Look(); // where she looks now, and not where she looked in the last picture
            if (InHand == null || !Free || Loading || Lowered) return false;
            if (CanStrike && Levelled) return Strike();
            if (means || swing >= 0f || pause > StrikesWithin * 0.5f) return false;
            means = true;
            ready = StrikesWithin;
            return true;
        }

        /// <summary>Now. It is up, and nobody stands in the way.</summary>
        bool Strike()
        {
            means = false;
            var can = InHand.Can;
            if (!Aiming) ready = can.Pause + (can.Swings ? LetsItDown : StaysUp);
            if (can.Swings)
            {
                pause = can.Pause;
                SinceShot = swing = 0f;
                landed = false;
                blow = Fists.Nearest(transform, Flat(look), out _);
                if (Struck(blow, out _, out bool friend) && friend) blow = Flat(look); // there somebody is in the way
                Fired?.Invoke(InHand, AnyTake);
                return true;
            }
            if (InHand.Loaded == 0)
            {
                pause = 0.3f;
                Empty?.Invoke(InHand);
                return false;
            }
            pause = can.Runs && runs ? Mathf.Max(pause, -can.Pause) + can.Pause : can.Pause; // as fast on a slow machine as on a fast one
            runs = can.Runs;
            SinceShot = 0f;
            int take = AnyTake;
            InHand.Spend();
            Fired?.Invoke(InHand, take);
            Flash(transform.position + Vector3.up * Shoulder + transform.forward * 0.8f);
            Vector3 straight = (Mark - Sight).normalized;
            for (int i = 0; i < can.Pellets; i++)
            {
                Vector2 off = Random.insideUnitCircle * can.Spread;
                Vector3 way = Quaternion.LookRotation(straight) * Quaternion.Euler(off.y, off.x, 0f) * Vector3.forward;
                Fly(way, can);
            }
            WorldSound.Make(new WorldSound(InHand.Report, take, transform.position + Vector3.up * Shoulder + transform.forward * 0.6f, can.Carry));
            return true;
        }

        /// <summary>One bullet or pellet. Glass on its way breaks, and it goes on behind it.</summary>
        void Fly(Vector3 way, Weapon.Nature can)
        {
            Vector3 from = Sight;
            float gone = 0f;
            for (int glass = 0; glass <= MostGlass; glass++)
            {
                if (!First(from, way, can.Reach - gone, out RaycastHit hit)) return;
                if (hit.collider.GetComponentInParent<ISpared>() != null) return; // it goes past them
                gone += hit.distance;
                float fades = 1f / (1f + Mathf.Pow(gone / can.Fades, 2f));
                var blow = new Blow(hit.point, way, can.Power * fades, InHand.With);
                var alive = hit.collider.GetComponentInParent<ITakesAHit>();
                var gives = alive != null ? null : hit.collider.GetComponentInParent<IBreaks>();
                alive?.Struck(blow);
                gives?.Struck(blow);
                if (InHand.With == Means.Fire && alive is Component burns) Burning.Light(burns.gameObject, hit.point);
                Landed?.Invoke(InHand, hit);
                if (!(gives is Pane pane) || !pane.Broken) return;
                from = hit.point + way * 0.02f;
            }
        }

        /// <summary>Nothing holds her, and she is on her feet.</summary>
        bool Free => motor.Doing == PlayerMotor.Act.None && !(struggle != null && struggle.Held);
        /// <summary>A press would be a shot at once.</summary>
        public bool Ready => InHand != null && CanStrike && Levelled;
        bool CanStrike => Free && !Lowered && !Loading && pause <= 0f && Raise >= Raised;
        int AnyTake => InHand.Report != null && InHand.Report.clips.Length > 0 ? Random.Range(0, InHand.Report.clips.Length) : 0;

        public void Reload()
        {
            if (InHand == null || Loading || swing >= 0f || !InHand.NeedsRounds) return;
            loading = InHand.Can.Loads;
            ready = 0f;
            Reloading?.Invoke(InHand);
        }

        /// <summary>The nearest thing along a line, leaving out herself and whatever only she would call solid.</summary>
        bool First(Vector3 from, Vector3 way, float reach, out RaycastHit first)
        {
            first = default;
            int count = Physics.RaycastNonAlloc(from, way, hits, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.distance >= best || hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.collider.isTrigger && hit.collider.GetComponentInParent<ITakesAHit>() == null) continue;
                best = hit.distance;
                first = hit;
            }
            return best < float.MaxValue;
        }

        // ---- a bat ----

        /// <summary>What a blow this way would hit now.</summary>
        bool Struck(Vector3 ahead, out ITakesAHit thing, out bool friend)
        {
            thing = null;
            friend = false;
            float reach = InHand.Can.Reach;
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * BlowFrom + ahead * (reach - BlowWide), BlowWide, around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider one = around[i];
                if (one.transform.IsChildOf(transform)) continue;
                if (one.GetComponentInParent<ISpared>() != null) friend = true;
                var it = one.GetComponentInParent<ITakesAHit>();
                if (it == null) continue;
                float away = (one.bounds.center - transform.position).sqrMagnitude;
                if (away >= best) continue;
                best = away;
                thing = it;
            }
            return thing != null || friend;
        }

        void Land()
        {
            landed = true;
            if (InHand == null) return;
            var can = InHand.Can;
            Vector3 ahead = blow, up = Quaternion.FromToRotation(Flat(look), blow) * look;
            Vector3 from = transform.position + Vector3.up * BlowFrom;
            bool somebody = Struck(ahead, out ITakesAHit thing, out bool friend) && !friend && thing != null;
            bool something = First(from, up, can.Reach, out RaycastHit hit) || First(from, Quaternion.AngleAxis(35f, transform.right) * ahead, can.Reach, out hit);
            if (somebody) thing.Struck(new Blow(from + ahead * can.Reach, ahead, can.Power, InHand.With));
            if (!somebody && !something) return;
            if (something && !somebody) hit.collider.GetComponentInParent<IBreaks>()?.Struck(new Blow(hit.point, ahead, can.Power, InHand.With));
            if (something && hit.collider.GetComponentInParent<ISpared>() == null) Landed?.Invoke(InHand, hit);
            if (InHand.Report != null) WorldSound.Make(new WorldSound(InHand.Report, Random.Range(0, InHand.Report.clips.Length), from + ahead * can.Reach, can.Carry));
        }
    }
}
