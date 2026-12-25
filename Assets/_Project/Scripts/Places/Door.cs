using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// A door that turns on its hinge. Opening it is heard, unless she takes her time. Shut, it is in the way of whoever hunts her, for as long as it lasts.
    /// It stands at the foot of its hinge, and its right is the way to the handle.
    /// </summary>
    public class Door : MonoBehaviour, IBreaks
    {
        public const string WordsShut = "OPEN THE DOOR", WordsOpen = "SHUT THE DOOR", WordsTry = "TRY THE DOOR", WordsLocked = "LOCKED. KICK IT IN", WordsSteel = "LOCKED";
        const float Swings = 0.55f, Creeps = 1.9f, Flies = 0.2f, Tips = 0.55f;                 // seconds
        const float CreakCarry = 9f, QuietCarry = 1.6f, RattleCarry = 5f, KickCarry = 22f, GivesCarry = 44f;
        const float Kick = 1.2f, Steel = 8f;                                                   // power; what takes more than this is steel
        const float Keeps = 0.5f, Beside = 0.2f, SameFloor = 1.6f, Bangs = 0.8f, Forgets = 4f;  // metres; seconds

        static readonly List<Door> all = new List<Door>();
        static readonly Collider[] inside = new Collider[8];

        [SerializeField] Transform leaf;
        [SerializeField] BoxCollider wood;
        [SerializeField] Usable handle;
        [SerializeField] float opensBy = 100f;
        [SerializeField] bool locked, ajar;
        [Tooltip("Seconds of something heavy against it, and the power of the blows, until it gives way.")]
        [SerializeField] float strength = 3.4f;

        float share, seconds = Swings, strain, banged, quiet, fallen;
        bool wantsOpen, ready;
        Vector3 falls;

        /// <summary>Whole, and in the way.</summary>
        public bool Shut => !Broken && !wantsOpen && share <= 0f;
        public bool Locked => locked;
        public bool Broken { get; private set; }
        /// <summary>She has shut it herself, and nobody has opened it since.</summary>
        public bool SheShut { get; private set; }

        float Wide => wood.size.x;
        Vector3 Middle => transform.position + transform.right * (Wide * 0.5f);

        public void Configure(Transform theLeaf, BoxCollider itsWood, Usable itsHandle, float turns, bool isLocked, bool isAjar, float lasts = 3.4f)
        {
            leaf = theLeaf;
            wood = itsWood;
            handle = itsHandle;
            opensBy = turns;
            locked = isLocked;
            ajar = isAjar;
            strength = lasts;
            if (ready) handle.Used -= Used;
            ready = false;
            if (Application.isPlaying) GetReady();
            else if (ajar) leaf.localRotation = Quaternion.Euler(0f, opensBy, 0f);
        }

        void Awake()
        {
            if (leaf != null) GetReady();
        }

        void GetReady()
        {
            if (ready) return;
            ready = true;
            handle.Used += Used;
            wantsOpen = ajar;
            share = ajar ? 1f : 0f;
            Turn();
            Say();
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);
        void Update() => Tick(Time.deltaTime);

        void Used()
        {
            Use(handle.Quietly);
            SheShut = !Broken && !wantsOpen && !locked;
        }

        /// <summary>Opens it or shuts it. Quietly it takes longer, and only whoever stands beside it hears it.</summary>
        public void Use(bool quietly = false)
        {
            if (Broken) return;
            if (locked && share <= 0f)
            {
                Racket.Make(Racket.Kind.Rattle, Middle + Vector3.up, quietly ? QuietCarry : RattleCarry);
                handle.Words = strength > Steel ? WordsSteel : WordsLocked;
                return;
            }
            wantsOpen = !wantsOpen;
            SheShut = false;
            seconds = quietly ? Creeps : Swings;
            Racket.Make(wantsOpen ? Racket.Kind.Creak : Racket.Kind.Shut, Middle + Vector3.up, quietly ? QuietCarry : CreakCarry, quietly ? 0.25f : 0.8f);
            Say();
        }

        /// <summary>Somebody else has been at it: it simply is so. A broken one stays broken.</summary>
        public void Set(bool locked, bool open)
        {
            GetReady(); // it may still be asleep
            if (Broken) return;
            this.locked = locked;
            wantsOpen = open;
            share = open ? 1f : 0f;
            SheShut = false;
            Turn();
            Say();
        }

        /// <summary>A kick throws it open. If it is locked it takes a few, or something harder.</summary>
        public void Struck(Blow blow)
        {
            if (Broken || !Shut) return;
            bool hard = blow.Power >= Kick;
            if (!locked && hard && blow.With != Means.Shot)
            {
                wantsOpen = true;
                seconds = Flies;
                Racket.Make(Racket.Kind.Slam, Middle + Vector3.up, KickCarry);
                Say();
                return;
            }
            if (hard) strain += blow.Power;
            quiet = 0f;
            if (strain >= strength) Give(blow.Way, GivesCarry);
            else Racket.Make(Racket.Kind.Thump, blow.At, hard ? KickCarry : RattleCarry, hard ? 1f : 0.5f);
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || leaf == null) return;
            banged -= deltaTime;
            quiet += deltaTime;
            if (quiet > Forgets && !Broken) strain = 0f;
            if (Broken)
            {
                if (fallen >= 1f) return;
                fallen = Mathf.Min(1f, fallen + deltaTime / Tips);
                Lie();
                return;
            }
            float goal = wantsOpen ? 1f : 0f;
            if (share != goal)
            {
                share = Mathf.MoveTowards(share, goal, deltaTime / seconds);
                wood.isTrigger = true; // it would push her through the wall
                Turn();
            }
            else if (wood.isTrigger && !SheIsInIt()) wood.isTrigger = false;
        }

        void Turn()
        {
            float eased = Mathf.SmoothStep(0f, 1f, share);
            leaf.localRotation = Quaternion.Euler(0f, opensBy * eased, 0f);
        }

        void Say() => handle.Words = Broken ? "" : wantsOpen ? WordsOpen : locked ? WordsTry : WordsShut;

        bool SheIsInIt()
        {
            int count = Physics.OverlapBoxNonAlloc(leaf.TransformPoint(wood.center), wood.size * 0.5f, inside, leaf.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (inside[i] is CharacterController) return true;
            return false;
        }

        // ---- when it gives way ----

        void Give(Vector3 way, float carry)
        {
            Broken = true;
            falls = way;
            fallen = 0f;
            wood.isTrigger = true;
            Say();
            Racket.Make(Racket.Kind.Gives, Middle + Vector3.up, carry);
        }

        /// <summary>It tips over the way it was pushed, and lies on the floor a little out of its frame.</summary>
        void Lie()
        {
            float forward = Vector3.Dot(falls, transform.forward) >= 0f ? 1f : -1f, down = fallen * fallen;
            leaf.localRotation = Quaternion.Euler(forward * 88f * down, 6f * fallen, 0f);
            leaf.localPosition = new Vector3(0.06f, 0.05f, forward * 0.16f) * fallen;
        }

        // ---- whoever wants to get to her ----

        /// <summary>How far something heavy gets that wants to go from here to there. At a shut door it stops, and bangs on it until it gives way.</summary>
        public static Vector3 Holds(Vector3 from, Vector3 to, float deltaTime)
        {
            foreach (Door door in all)
            {
                if (!door.Shut || !door.InTheWay(from, to)) continue;
                door.Pushed(to - from, deltaTime);
                return from;
            }
            return to;
        }

        /// <summary>The shut door that whoever goes from here to there would run into, if there is one.</summary>
        public static Door Ahead(Vector3 from, Vector3 to)
        {
            foreach (Door door in all)
                if (door.Shut && door.InTheWay(from, to)) return door;
            return null;
        }

        /// <summary>Is there a shut door between the two? Nobody reaches through it.</summary>
        public static bool Between(Vector3 one, Vector3 other)
        {
            foreach (Door door in all)
            {
                if (!door.Shut) continue;
                Vector3 a = door.transform.InverseTransformPoint(one), b = door.transform.InverseTransformPoint(other);
                if (a.z * b.z >= 0f || Mathf.Abs(a.y) > SameFloor && Mathf.Abs(b.y) > SameFloor) continue;
                float x = Mathf.Lerp(a.x, b.x, a.z / (a.z - b.z));
                if (x > -Beside && x < door.Wide + Beside) return true;
            }
            return false;
        }

        bool InTheWay(Vector3 from, Vector3 to)
        {
            Vector3 a = transform.InverseTransformPoint(from), b = transform.InverseTransformPoint(to), way = b - a;
            if (Mathf.Abs(a.y) > SameFloor || b.x < -Beside || b.x > Wide + Beside) return false;
            if (a.z * b.z < 0f) return true;
            // Whoever only walks past it does not stop.
            return Mathf.Abs(b.z) < Keeps && Mathf.Abs(b.z) < Mathf.Abs(a.z) && Mathf.Abs(way.z) > Mathf.Abs(way.x) * 0.6f;
        }

        void Pushed(Vector3 way, float deltaTime)
        {
            quiet = 0f;
            strain += deltaTime;
            if (strain >= strength) Give(way, 0f);
            else if (banged <= 0f && deltaTime > 0f)
            {
                banged = Bangs;
                Racket.Make(Racket.Kind.Thump, Middle + Vector3.up * 1.2f, 0f);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => all.Clear();
    }
}
