using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drawdown
{
    /// <summary>
    /// Somebody who lives in Pell Lake. They go about their round, look up when Wren comes by, have a word with her,
    /// jump out of the way of cars, and run home when they hear a shot.
    /// </summary>
    public class Townsperson : MonoBehaviour, ISpared, IRammed
    {
        /// <summary>People are on a layer of their own, so that neither wheels nor the camera bump into them.</summary>
        public const int Layer = 8;

        public enum Doing { Idle, Breathe, LookAround, Wait, TouchFace, Talk1, Talk2, Sit, SitLook, SitTable, Down, GetUp }

        [Serializable]
        public struct Stop
        {
            public Vector3 at;
            public float yaw;
            public Doing doing;
            public float seconds;
        }

        const float Walks = 1.36f, Runs = 5.5f, GathersPace = 4.5f, TurnsBy = 260f, TurnsOnTheSpotBy = 150f;
        const float SeesFrom = 7f, SeesBeside = 2.2f, SeesAside = 110f;     // degrees to either side
        const float SpeaksFrom = 3f, ForgetsFrom = 6f, SpeaksAgainAfter = 5f;
        const float Alarming = 60f, HeardWell = 0.12f;                      // what carries this far is a shot, or worse
        const float HidesFor = 16f;
        const float FreezeLeast = 0.05f, FreezeMost = 0.5f, SeenLate = 1.1f; // seconds: somebody grown stares at a car before they jump, a child does not
        const float LiesLeast = 2.2f, LiesMost = 3.6f, GetsUpFor = 2.2f;
        const float CarsTooFast = 2.5f, CarsAhead = 1.5f, CarsWide = 1.7f, JumpsAside = 2.6f;
        const float KeepsAway = 0.95f;
        const float WavesFrom = 9f, WavesAgainAfter = 90f;
        const float HipsAbove = 0.095f;
        const float FaceSeenFrom = 14f;
        const float NeckTurns = 68f, NeckNods = 28f;
        const float TallOnes = 2.2f; // where the face of the one who lights the lamps is
        const int Solid = Physics.DefaultRaycastLayers & ~(1 << Layer);

        static readonly int SpeedValue = Animator.StringToHash("Speed"), DoingNumber = Animator.StringToHash("Doing"), WaveTrigger = Animator.StringToHash("Wave");

        /// <summary>Somebody says something to Wren.</summary>
        public static event Action<Townsperson, string> Said;

        [SerializeField] string calledBy = "";
        [SerializeField] Stop[] round = new Stop[0];
        [Tooltip("Where they run when something frightens them.")]
        [SerializeField] Vector3 refuge;
        [SerializeField] string[] says = new string[0];
        [SerializeField] bool seated;
        [Tooltip("How high the seat is.")]
        [SerializeField] float seat = 0.47f;
        [SerializeField] Transform wren;
        [SerializeField] SkinnedMeshRenderer face;
        [Tooltip("Nothing frightens them, and they get out of nobody's way.")]
        [SerializeField] bool calm;
        [Tooltip("Always out of the way in time.")]
        [SerializeField] bool child;

        static readonly string[] Curses = { "ARE YOU OUT OF YOUR MIND?", "THAT WAS MY GOOD COAT!", "I SAW YOU. THE WHOLE TOWN SAW YOU.", "LOOK AT THE ROAD, FOR GOD'S SAKE!", "NOTHING BROKEN. NO THANKS TO YOU." };

        enum Mind { Busy, OnTheWay, Afraid, Hiding, Dodging, Down }

        Animator body;
        Transform hips, head;
        Rider rider;
        Usable expects;
        Mind mind = Mind.Busy;
        int stop, line;
        float left, speed, sinceSpoke = 99f, sinceWaved, talking, attention, listens;
        bool metHer;
        Vector3 aside, noise;
        float frozen = -1f, down, lies;
        int leftLid = -1, rightLid = -1, jaw = -1;
        float nextBlink = 2f, blink = 1f;

        public string CalledBy => calledBy;
        public Stop[] Round => round;
        public Vector3 Refuge => refuge;
        public string[] Lines => says;
        public bool Seated => seated;
        public float Speed => speed;
        public bool Afraid => mind == Mind.Afraid || mind == Mind.Hiding;
        /// <summary>They are looking at Wren.</summary>
        public bool Notices { get; private set; }

        public void Live(string name, Stop[] stops, Vector3 home, string[] lines, bool sits = false, float seatHeight = 0.47f)
        {
            calledBy = name;
            round = stops;
            refuge = home;
            says = lines;
            seated = sits;
            seat = seatHeight;
            transform.SetPositionAndRotation(stops[0].at, Quaternion.Euler(0f, stops[0].yaw, 0f));
        }

        public bool IsChild => child;
        public void Grows(bool up) => child = !up;

        // ---- a car ----

        /// <summary>A car has thrown them over.</summary>
        public bool Lies => mind == Mind.Down;
        public bool There => mind != Mind.Down && !seated && isActiveAndEnabled;

        public bool Rammed(Blow blow)
        {
            Vector3 way = new Vector3(blow.Way.x, 0f, blow.Way.z).normalized;
            mind = Mind.Down;
            down = 0f;
            lies = Random.Range(LiesLeast, LiesMost);
            speed = 0f;
            transform.rotation = Quaternion.LookRotation(-way);
            return true;
        }

        void LieThere(float deltaTime)
        {
            down += deltaTime;
            Notices = false;
            if (down < lies + GetsUpFor) return;
            mind = Mind.Afraid;
            left = HidesFor;
            noise = transform.position;
            Said?.Invoke(this, Curses[Random.Range(0, Curses.Length)]);
        }

        /// <summary>They say something to her, whatever else they do.</summary>
        public void Say(string words)
        {
            sinceSpoke = 0f;
            talking = 1.4f + words.Length * 0.07f;
            Said?.Invoke(this, words);
        }

        public void Knows(Transform player) => wren = player;

        /// <summary>Wren has stopped to talk with them: they stay, turn to her and leave everything else.</summary>
        public bool InTalk { get; private set; }

        public void Converse(bool on)
        {
            InTalk = on;
            speed = 0f;
            metHer = true; // no passing remark on top of it
            sinceSpoke = 0f;
            if (Afraid || mind == Mind.Dodging || mind == Mind.Down) mind = Mind.OnTheWay;
        }

        /// <summary>They say something for so many seconds.</summary>
        public void Speak(float seconds) => talking = seconds;

        Transform watchesFrom, watched;
        float watchedAt = TallOnes;

        /// <summary>They stand there and look the way it looks, until there is nothing to see any more.</summary>
        /// <param name="up">How far above its feet they look at it.</param>
        public void Watch(Transform from, Transform whom = null, float up = TallOnes)
        {
            watched = whom;
            watchedAt = up;
            if (from == null && watchesFrom != null) mind = Mind.OnTheWay;
            watchesFrom = from;
            speed = 0f;
            if (from != null) transform.SetPositionAndRotation(from.position, from.rotation);
        }

        /// <summary>From where they stand, at something else.</summary>
        public void Look(Transform at, float up)
        {
            watched = at;
            watchedAt = up;
        }

        void Awake()
        {
            body = GetComponent<Animator>();
            if (body != null && body.isHuman)
            {
                hips = body.GetBoneTransform(HumanBodyBones.Hips);
                head = body.GetBoneTransform(HumanBodyBones.Head);
            }
            if (wren != null) rider = wren.GetComponent<Rider>();
            expects = GetComponent<Usable>();
            sinceWaved = Random.Range(40f, 95f);
            nextBlink = Random.Range(0.5f, 4f);
            if (round.Length > 0) left = round[0].seconds;
            if (face != null)
            {
                leftLid = Shape("BlinkLeft");
                rightLid = Shape("BlinkRight");
                jaw = Shape("JawOpen");
            }
            WorldSound.Made += Hear;
        }

        void OnDestroy() => WorldSound.Made -= Hear;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetListeners() => Said = null;

        int Shape(string name)
        {
            for (int i = 0; i < face.sharedMesh.blendShapeCount; i++)
                if (face.sharedMesh.GetBlendShapeName(i).EndsWith(name)) return i;
            return -1;
        }

        void Hear(WorldSound sound)
        {
            float loud = sound.LoudnessAt(transform.position);
            if (!isActiveAndEnabled && body != null || loud < HeardWell) return;
            noise = sound.Position;
            if (loud > 0.3f) listens = 2.4f;
            if (sound.Carry < Alarming || sound.Echo) return;
            listens = 4f;
            if (seated || calm || InTalk || watchesFrom != null || mind == Mind.Down) return;
            mind = mind == Mind.Hiding ? Mind.Hiding : Mind.Afraid;
            left = HidesFor;
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (round.Length == 0) return;
            if (InTalk || watchesFrom != null)
            {
                Stay(deltaTime);
                return;
            }
            if (!seated && !calm && mind != Mind.Down) Dodge(deltaTime);
            float wanted = 0f;
            switch (mind)
            {
                case Mind.Busy:
                    TurnTo(Quaternion.Euler(0f, round[stop].yaw, 0f) * Vector3.forward, TurnsOnTheSpotBy, deltaTime);
                    left -= deltaTime;
                    if (left <= 0f && round.Length > 1 && !Chatting)
                    {
                        stop = (stop + 1) % round.Length;
                        mind = Mind.OnTheWay;
                    }
                    break;
                case Mind.OnTheWay:
                    if (Go(round[stop].at, Walks, ref wanted, deltaTime))
                    {
                        mind = Mind.Busy;
                        left = round[stop].seconds;
                    }
                    break;
                case Mind.Afraid:
                    if (Go(refuge, Runs, ref wanted, deltaTime))
                    {
                        mind = Mind.Hiding;
                        left = HidesFor;
                    }
                    break;
                case Mind.Hiding:
                    TurnTo(noise - transform.position, TurnsOnTheSpotBy, deltaTime);
                    left -= deltaTime;
                    if (left <= 0f) mind = Mind.OnTheWay;
                    break;
                case Mind.Down: LieThere(deltaTime); break;
                case Mind.Dodging:
                    if (Go(aside, Runs, ref wanted, deltaTime)) mind = Mind.OnTheWay;
                    break;
            }
            if (wanted <= 0f) speed = 0f;
            if (mind != Mind.Down) Meet(deltaTime);
            listens -= deltaTime;
            if (body == null) return;
            body.SetFloat(SpeedValue, speed, 0.09f, deltaTime);
            body.SetInteger(DoingNumber, mind == Mind.Busy ? (int)(seated && listens > 0f ? Doing.SitLook : round[stop].doing) : mind == Mind.Down ? (int)(down < lies ? Doing.Down : Doing.GetUp) : mind == Mind.Hiding ? (int)Doing.LookAround : (int)Doing.Idle);
        }

        void Stay(float deltaTime)
        {
            talking -= deltaTime;
            Notices = InTalk;
            if (InTalk && !seated) TurnTo(wren.position - transform.position, TurnsOnTheSpotBy, deltaTime);
            if (body == null) return;
            body.SetFloat(SpeedValue, 0f, 0.09f, deltaTime);
            body.SetInteger(DoingNumber, (int)(seated ? Doing.Sit : Chatting ? Doing.Talk1 : Doing.Wait));
        }

        // ---- getting about ----

        /// <summary>One step on the way. True once they are there.</summary>
        bool Go(Vector3 to, float pace, ref float wanted, float deltaTime)
        {
            Vector3 way = to - transform.position;
            way.y = 0f;
            float far = way.magnitude;
            if (far < 0.04f) return true;
            Vector3 along = way / far;
            if (mind == Mind.OnTheWay && InTheWay(along)) return false;

            float facing = Vector3.Dot(transform.forward, along);
            TurnTo(along, mind == Mind.Dodging ? 900f : TurnsBy, deltaTime);
            if (mind == Mind.OnTheWay && facing < 0.2f && speed < 0.5f) return false; // first they turn round
            wanted = Mathf.Min(pace, Mathf.Sqrt(2f * GathersPace * far) + 0.15f);
            speed = mind == Mind.Dodging ? pace : Mathf.MoveTowards(speed, wanted, GathersPace * deltaTime);
            float step = Mathf.Min(speed * deltaTime, far);
            // They walk where they look, bending round to the straight line, but never past the end of it.
            Vector3 ahead = far > 0.7f && mind != Mind.Dodging ? Vector3.Slerp(transform.forward, along, 0.35f).normalized : along;
            Vector3 next = transform.position + ahead * step;
            if (Physics.Raycast(next + Vector3.up * 0.9f, Vector3.down, out RaycastHit floor, 2.2f, Solid, QueryTriggerInteraction.Ignore)) next.y = floor.point.y;
            transform.position = next;
            return false;
        }

        void TurnTo(Vector3 way, float degrees, float deltaTime)
        {
            way.y = 0f;
            if (way.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), degrees * deltaTime);
        }

        bool InTheWay(Vector3 along)
        {
            if (wren == null) return false;
            Vector3 to = wren.position - transform.position;
            return Mathf.Abs(to.y) < 1.5f && new Vector2(to.x, to.z).magnitude < KeepsAway && Vector3.Dot(to.normalized, along) > 0.3f;
        }

        void Dodge(float deltaTime)
        {
            if (mind == Mind.Dodging) return;
            float sees = child ? CarsAhead : SeenLate;
            foreach (Vehicle one in Vehicle.All)
            {
                float pace = Mathf.Abs(one.Speed);
                if (pace < CarsTooFast) continue;
                Vector3 ahead = Vector3.ProjectOnPlane(one.transform.forward * Mathf.Sign(one.Speed), Vector3.up).normalized, right = new Vector3(ahead.z, 0f, -ahead.x);
                Vector3 off = transform.position - one.transform.position;
                float along = Vector3.Dot(off, ahead), beside = Vector3.Dot(off, right);
                if (Mathf.Abs(off.y) > 3f || along < -1f || along > pace * sees + 3f || Mathf.Abs(beside) > CarsWide) continue;
                if (!child)
                {
                    if (frozen < 0f) frozen = Random.Range(FreezeLeast, FreezeMost);
                    frozen = Mathf.Max(0f, frozen - deltaTime);
                    if (frozen > 0f) return;
                    frozen = -1f;
                }
                float side = beside >= 0f ? 1f : -1f;
                Vector3 jump = right * (side * (JumpsAside - Mathf.Abs(beside)));
                if (Physics.Raycast(transform.position + Vector3.up * 0.8f, jump.normalized, jump.magnitude, Solid, QueryTriggerInteraction.Ignore)) jump = right * (-side * (JumpsAside + Mathf.Abs(beside)));
                aside = transform.position + jump;
                mind = Mind.Dodging;
                return;
            }
        }

        // ---- Wren ----

        bool Chatting => talking > 0f;

        void Meet(float deltaTime)
        {
            sinceSpoke += deltaTime;
            sinceWaved += deltaTime;
            talking -= deltaTime;
            Notices = false;
            if (wren == null || Afraid || mind == Mind.Dodging) return;
            Vector3 to = wren.position - transform.position;
            float far = to.magnitude;
            if (far > ForgetsFrom && sinceSpoke > SpeaksAgainAfter) metHer = false;
            if (far > WavesFrom) return;
            bool seen = Vector3.Angle(transform.forward, new Vector3(to.x, 0f, to.z)) < SeesAside;
            Notices = far < SeesFrom && seen || far < SeesBeside;
            bool talks = round[stop].doing == Doing.Talk1 || round[stop].doing == Doing.Talk2;
            if (seen && far > 4.5f && !seated && !talks && mind == Mind.Busy && sinceWaved > WavesAgainAfter)
            {
                sinceWaved = 0f;
                if (body != null) body.SetTrigger(WaveTrigger);
            }
            if (!Notices || metHer || far > SpeaksFrom || says.Length == 0 || expects != null && expects.Open || (rider != null && rider.Riding != null)) return;
            metHer = true;
            sinceSpoke = 0f;
            string words = says[line++ % says.Length];
            talking = 1.4f + words.Length * 0.07f;
            Said?.Invoke(this, words);
        }

        void OnAnimatorIK(int layer)
        {
            bool sound = !Notices && mind != Mind.Down && (watched != null || listens > 0f);
            attention = Mathf.MoveTowards(attention, Notices || sound ? 1f : 0f, 2.6f * Time.deltaTime);
            if (attention <= 0f) return;
            float share = Mathf.SmoothStep(0f, 1f, attention);
            body.SetLookAtWeight(share, seated ? 0.06f : 0.12f, 0.9f, 0.7f, 0.45f);
            Vector3 at = Notices ? wren.position + Vector3.up * (rider != null && rider.Riding != null ? 0.75f : 1.42f) : watched != null ? watched.position + Vector3.up * watchedAt : Source();
            if (Notices || sound)
            {
                // A neck only turns so far. What is behind them, they look for over the shoulder.
                Vector3 way = transform.InverseTransformDirection(at - head.position);
                float aside = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -NeckTurns, NeckTurns);
                float up = Mathf.Clamp(Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -NeckNods, NeckNods);
                looking = Vector2.Lerp(looking, new Vector2(aside, up), 1f - Mathf.Exp(-7f * Time.deltaTime));
            }
            body.SetLookAtPosition(head.position + transform.rotation * Quaternion.Euler(-looking.y, looking.x, 0f) * Vector3.forward * 3f);
        }

        /// <summary>Most noises come from the ground, and what makes them stands on it. What hangs or stands higher is looked at itself.</summary>
        Vector3 Source() => new Vector3(noise.x, Mathf.Min(noise.y + 1f, Mathf.Max(noise.y, head.position.y)), noise.z);

        Vector2 looking;

        // ---- the body ----

        void LateUpdate()
        {
            if (hips == null) return;
            if (seated) hips.position = transform.position + Vector3.up * (seat + HipsAbove);
            if (face == null || wren == null || (wren.position - transform.position).sqrMagnitude > FaceSeenFrom * FaceSeenFrom) return;
            const float closing = 0.07f, opening = 0.13f;
            nextBlink -= Time.deltaTime;
            if (nextBlink <= 0f)
            {
                nextBlink = Random.Range(1.8f, 5.5f);
                blink = 0f;
            }
            blink += Time.deltaTime;
            float shut = blink < closing ? blink / closing : 1f - Mathf.Clamp01((blink - closing) / opening);
            if (leftLid >= 0) face.SetBlendShapeWeight(leftLid, shut * 100f);
            if (rightLid >= 0) face.SetBlendShapeWeight(rightLid, shut * 100f);
            if (jaw < 0) return;
            bool chats = Chatting || mind == Mind.Busy && (round[stop].doing == Doing.Talk1 || round[stop].doing == Doing.Talk2) && Mathf.PerlinNoise(Time.time * 0.35f, transform.position.x) > 0.5f;
            float open = chats ? Mathf.Clamp01(Mathf.PerlinNoise(Time.time * 7.5f, transform.position.z) * 1.6f - 0.35f) * 32f : 0f;
            face.SetBlendShapeWeight(jaw, Mathf.Lerp(face.GetBlendShapeWeight(jaw), open, 1f - Mathf.Exp(-22f * Time.deltaTime)));
        }
    }
}
