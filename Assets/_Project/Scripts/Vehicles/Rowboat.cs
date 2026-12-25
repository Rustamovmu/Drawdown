using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drawdown
{
    /// <summary>
    /// Patience. Nobody hears her but the ones who stand on the bottom, and they hear every stroke.
    /// Wren sits with her back to where she is going, as one does. A stroke pulls, and then the boat runs on by itself.
    /// </summary>
    public class Rowboat : Vehicle
    {
        /// <summary>A place where one can step out of it with dry feet, and where the boat lies meanwhile.</summary>
        [Serializable]
        public class Landing
        {
            public Transform stands, berth;
        }

        const float Draft = 0.17f, Shallowest = 0.35f;
        const float Bow = 1.65f, Beam = 0.6f;                              // metres from her middle
        const float SlowBeat = 2.7f, QuickBeat = 1.55f, Pull = 0.42f;     // seconds for a stroke, and how much of it is work
        const float Soft = 0.72f, Hard = 1.35f, Astern = 0.5f, Drag = 0.45f; // metres a second for each second, on average
        const float TurnsBy = 34f, Answers = 1.7f, HeldFast = 6f;
        const float SoftCarry = 5f, HardCarry = 14f, KnockCarry = 9f;
        const float StepsOut = 3.6f, DriftsIn = 0.8f, SwingsIn = 38f;
        const float Catch = 28f, Finish = -14f, Dips = 14.5f, Lifts = 7f;  // degrees
        const float Inboard = 0.46f, Rest = 0.7f;
        const float OverTheSide = 1.35f, FromTheBottom = 2.2f;             // how far away hands can still get hold of her
        const float LeansOut = 24f, LeansBack = -13f;

        [SerializeField] Lake lake;
        [Tooltip("The oar on her left as it goes, and the one on her right. They turn where they lie in the locks, the blade ahead.")]
        [SerializeField] Transform[] oars = new Transform[2];
        [SerializeField] Landing[] landings = new Landing[0];
        [SerializeField] AudioSource water, wood;
        [SerializeField] AudioClip[] knocks = new AudioClip[0], creaks = new AudioClip[0];
        [SerializeField] LayerMask solid = Physics.DefaultRaycastLayers;

        readonly Collider[] around = new Collider[16];
        float steer, pedal, speed, yaw, turning, beat = Rest, rock, rocked, side = 1f, sinceKnock = 9f, sunk;
        bool hard;
        Struggle hers;
        Pose? moors;

        public override float Speed => speed;
        public override float SafeToLeave => 0.9f;
        public override float NoiseRadius => Rowing ? hard ? HardCarry : SoftCarry : 0f;
        public override bool Floats => true;
        public override bool ByStrength => true;
        public override float? LeansBy => Mathf.Lerp(LeansOut, LeansBack, Handles);
        /// <summary>She is pulling, or about to.</summary>
        public bool Rowing => Occupied && !HeldFastBy && (pedal != 0f || steer != 0f);
        bool HeldFastBy => hers != null && hers.Held;
        /// <summary>0 with her arms stretched out, 1 with the handles at her chest.</summary>
        float Handles => beat < Pull ? Mathf.SmoothStep(0f, 1f, beat / Pull) : Mathf.SmoothStep(1f, 0f, (beat - Pull) / (1f - Pull));

        void Awake()
        {
            solid &= ~(1 << Townsperson.Layer);
            yaw = transform.eulerAngles.y;
        }

        public override void Drive(float steering, float pushing, bool allHerStrength)
        {
            steer = Mathf.Clamp(steering, -1f, 1f);
            pedal = Mathf.Clamp(pushing, -1f, 1f);
            hard = allHerStrength;
        }

        public override void GetIn()
        {
            base.GetIn();
            hers = Seat.GetComponentInChildren<Struggle>();
            moors = null;
            Rock(0.35f);
        }

        public override void GetOut()
        {
            Landing at = Nearest();
            base.GetOut();
            hers = null;
            speed = turning = 0f;
            beat = Rest;
            if (at != null) moors = new Pose(at.berth.position, at.berth.rotation);
            Rock(0.35f);
        }

        /// <summary>There, at once.</summary>
        public void Lie(Pose at)
        {
            transform.SetPositionAndRotation(at.position, at.rotation);
            yaw = at.rotation.eulerAngles.y;
            speed = turning = rock = 0f;
            moors = null;
            Settle(0f);
            Physics.SyncTransforms();
        }

        /// <summary>It is tipped to one side and swings back. 1 is as far as it goes without letting the lake in.</summary>
        public void Rock(float by)
        {
            if (by <= rock) return;
            rock = by;
            side = Random.value < 0.5f ? 1f : -1f;
            rocked = 0f;
        }

        public override bool InReach(Vector3 hands)
        {
            Vector3 away = hands - Seat.position;
            Vector3 beside = Quaternion.Inverse(transform.rotation) * Vector3.ProjectOnPlane(away, Vector3.up);
            return Mathf.Abs(away.y) < FromTheBottom && new Vector2(beside.x, Mathf.Max(0f, Mathf.Abs(beside.z) - 0.7f)).magnitude < OverTheSide;
        }

        Landing Nearest()
        {
            Landing best = null;
            float near = StepsOut;
            foreach (Landing one in landings)
            {
                float away = Flat(one.berth.position - transform.position).magnitude;
                if (away >= near) continue;
                near = away;
                best = one;
            }
            return best;
        }

        public override bool WayOut(out Vector3 feet)
        {
            Landing at = Nearest();
            if (at == null) return base.WayOut(out feet);
            feet = at.stands.position;
            return true;
        }

        /// <summary>Nobody climbs out where the water is over her knees.</summary>
        protected override bool CanStand(Vector3 feet) => lake.Level - feet.y < Lake.Knee;

        void Update() => Step(Time.deltaTime);

        public void Step(float dt)
        {
            if (dt <= 0f) return;
            sinceKnock += dt;
            if (Occupied) Row(dt);
            else if (moors.HasValue) Swing(dt);
            Settle(dt);
            Oars();
        }

        void Row(float dt)
        {
            if (HeldFastBy)
            {
                speed = Mathf.MoveTowards(speed, 0f, HeldFast * dt);
                turning = Mathf.MoveTowards(turning, 0f, 90f * dt);
                Rock(0.8f);
                return;
            }
            float pulls = 0f;
            if (Rowing || beat < Rest)
            {
                float before = beat;
                beat += dt / (hard ? QuickBeat : SlowBeat);
                if (!Rowing && before < Rest && beat >= Rest) beat = Rest; // she lets the oars rest
                if (beat >= 1f)
                {
                    beat -= 1f;
                    Stroke();
                }
                if (beat < Pull) pulls = Mathf.Sin(beat / Pull * Mathf.PI) * Mathf.PI * 0.5f / Pull;
            }
            float strength = pedal > 0f ? hard ? Hard : Soft : pedal < 0f ? -Soft * Astern : 0f;
            speed += (strength * pulls - Drag * speed) * dt;
            float wanted = Rowing || Mathf.Abs(speed) > 0.3f ? steer * TurnsBy : 0f;
            turning = Mathf.Lerp(turning, wanted, 1f - Mathf.Exp(-Answers * dt));
            Glide(dt);
        }

        void Glide(float dt)
        {
            Quaternion now = Quaternion.Euler(0f, yaw, 0f), then = Quaternion.Euler(0f, yaw + turning * dt, 0f);
            Vector3 at = transform.position, to = at + then * Vector3.forward * (speed * dt);
            var (stuck, aground) = Trouble(at, now);
            if (Better(to, then, stuck, aground))
            {
                yaw += turning * dt;
                transform.position = to;
                return;
            }
            if (Mathf.Abs(speed) > 0.5f) Knock(Mathf.Clamp01(Mathf.Abs(speed) / 3f));
            if (Better(at, then, stuck, aground)) yaw += turning * dt;
            else turning *= -0.3f;
            // Along the edge of whatever is in the way, rather than into it.
            foreach (float aside in new[] { 40f, -40f, 75f, -75f })
            {
                Vector3 slides = at + Quaternion.Euler(0f, yaw + aside, 0f) * Vector3.forward * (speed * 0.35f * dt);
                if (!Better(slides, Quaternion.Euler(0f, yaw, 0f), stuck, aground)) continue;
                transform.position = slides;
                break;
            }
            speed = Mathf.MoveTowards(speed, 0f, 4f * dt);
        }

        bool Better(Vector3 at, Quaternion turned, int stuck, float aground)
        {
            var (more, shallower) = Trouble(at, turned);
            return more <= stuck && (shallower <= 0f || shallower < aground);
        }

        /// <summary>How many things are in the way there, and by how much the water is too shallow.</summary>
        (int, float) Trouble(Vector3 at, Quaternion turned)
        {
            float aground = float.MinValue;
            foreach (Vector3 point in new[] { Vector3.zero, Vector3.forward * Bow, Vector3.back * Bow, Vector3.right * Beam, Vector3.left * Beam })
            {
                Vector3 there = at + turned * point;
                aground = Mathf.Max(aground, Shallowest - lake.DepthAt(there.x, there.z));
            }
            int count = 0, found = Physics.OverlapBoxNonAlloc(new Vector3(at.x, lake.Level + 0.16f, at.z), new Vector3(Beam, 0.2f, Bow), around, turned, solid, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < found; i++)
            {
                Collider one = around[i];
                if (one.transform.IsChildOf(transform) || one.CompareTag("Player")) continue;
                Drowned somebody = one.GetComponentInParent<Drowned>();
                if (somebody != null && somebody.Down) continue; // it lies on the bottom
                count++;
            }
            return (count, aground);
        }

        void Knock(float how)
        {
            Rock(0.3f + 0.3f * how);
            if (sinceKnock < 0.9f) return;
            sinceKnock = 0f;
            if (knocks.Length > 0) wood.PlayOneShot(knocks[Random.Range(0, knocks.Length)], 0.4f + 0.5f * how);
            WorldSound.Make(new WorldSound(null, 0, transform.position + Vector3.up * 0.3f, KnockCarry));
        }

        /// <summary>The blades go in. That is the noise it makes, once for each stroke.</summary>
        void Stroke()
        {
            int take = Sound != null && Sound.clips.Length > 0 ? Random.Range(0, Sound.clips.Length) : 0;
            if (Sound != null && Sound.clips.Length > 0)
            {
                water.pitch = hard ? Random.Range(1.12f, 1.22f) : Random.Range(0.94f, 1.02f);
                water.PlayOneShot(Sound.clips[take], hard ? 1f : 0.5f);
            }
            if (creaks.Length > 0) wood.PlayOneShot(creaks[Random.Range(0, creaks.Length)], hard ? 0.55f : 0.25f);
            WorldSound.Make(new WorldSound(Sound, take, transform.position + Vector3.up * 0.3f, hard ? HardCarry : SoftCarry));
        }

        /// <summary>Nobody is in it: the last bit it drifts by itself.</summary>
        void Swing(float dt)
        {
            Pose to = moors.Value;
            Vector3 at = Vector3.MoveTowards(transform.position, new Vector3(to.position.x, transform.position.y, to.position.z), DriftsIn * dt);
            yaw = Mathf.MoveTowardsAngle(yaw, to.rotation.eulerAngles.y, SwingsIn * dt);
            transform.position = at;
            if (Flat(to.position - at).magnitude < 0.01f && Mathf.Abs(Mathf.DeltaAngle(yaw, to.rotation.eulerAngles.y)) < 0.5f) moors = null;
        }

        /// <summary>On the water, or on the mud where there is none.</summary>
        void Settle(float dt)
        {
            rock = Mathf.MoveTowards(rock, 0f, (0.1f + rock * 0.55f) * dt);
            rocked += dt;
            float time = Time.time, floats = lake.Level - Draft + 0.012f * Mathf.Sin(time * 1.3f);
            Vector3 at = transform.position;
            float mud = Land.Drawn(at.x, at.z) + 0.02f;
            bool lies = mud > floats;
            sunk = Mathf.MoveTowards(sunk, lies ? 1f : 0f, 0.4f * dt);
            at.y = lies ? mud : floats;
            float roll = side * Mathf.Sin(rocked * 4.6f) * rock * 11f + (0.7f * Mathf.Sin(time * 0.9f)) * (1f - sunk) + 9f * sunk;
            float pitch = (0.5f * Mathf.Sin(time * 0.7f + 1f) - (beat < Pull && Occupied ? Mathf.Sin(beat / Pull * Mathf.PI) * (hard ? 1.6f : 0.8f) : 0f)) * (1f - sunk);
            transform.SetPositionAndRotation(at, Quaternion.Euler(pitch, yaw, roll));
        }

        /// <summary>The oars, and her hands on them. They sweep like one, and turn flat on their way back.</summary>
        void Oars()
        {
            bool works = beat < Pull;
            float sweep = Mathf.Lerp(Catch, Finish, Handles) * Mathf.Deg2Rad;
            float deep = works ? Mathf.Sin(Mathf.Clamp01(beat / Pull * 1.15f) * Mathf.PI) : -Mathf.Sin((beat - Pull) / (1f - Pull) * Mathf.PI);
            float dips = Mathf.Lerp(Lifts, Dips, Mathf.Clamp01(0.45f + deep * 0.75f)) * Mathf.Deg2Rad;
            float flat = works ? 0f : Mathf.Sin((beat - Pull) / (1f - Pull) * Mathf.PI) * 80f;
            if (!Occupied) (sweep, dips, flat) = (-62f * Mathf.Deg2Rad, 1.5f * Mathf.Deg2Rad, 80f); // shipped, along the sides
            for (int i = 0; i < oars.Length; i++)
            {
                float outwards = i == 0 ? 1f : -1f; // she looks astern, so her left is the side to starboard
                var blade = new Vector3(outwards * Mathf.Cos(sweep) * Mathf.Cos(dips), -Mathf.Sin(dips), Mathf.Sin(sweep) * Mathf.Cos(dips));
                oars[i].localRotation = Quaternion.LookRotation(blade, Quaternion.AngleAxis(outwards * flat, blade) * Vector3.up);
                Transform hand = Holds[i];
                Vector3 grip = oars[i].localPosition - blade * Inboard;
                hand.SetPositionAndRotation(transform.TransformPoint(grip + Vector3.up * 0.018f), transform.rotation * Quaternion.LookRotation(new Vector3(-outwards * 0.12f, -0.25f, -1f), Vector3.up));
            }
        }

        static Vector3 Flat(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up);
    }
}
