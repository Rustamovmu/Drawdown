using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// A few crows on the ground. They are real birds, and only crows: they peck, they hop, and at a shot or a step too near they all go up
    /// at once, shouting, and come down somewhere else. The ones on the wires are something different.
    /// </summary>
    public class Crows : MonoBehaviour
    {
        public enum Mood { Feeding, Flying, Gone }

        /// <summary>One of them, and what it is just doing.</summary>
        class Bird
        {
            public Transform It;
            public Vector3 At, From, Over, To;
            public float Yaw, Size, Waits, In, Pecks, Hops, Fell = -1f, Falls, Spin;
            public bool Up;
        }

        const float Range = 5.5f, LetsNear = 15f, Crept = 0.5f, Loud = 0.3f;
        const float Flies = 10f, Climbs = 3.4f, High = 15f;                     // metres a second, seconds, metres
        const float FliesOff = 70f;

        [SerializeField] int many = 7;
        [SerializeField] Transform wren;
        [SerializeField] SoundCue[] deafTo = new SoundCue[0];
        [SerializeField] Mesh stands, flies;
        [SerializeField] SoundCue caw;
        [SerializeField] AudioSource voice;
        [SerializeField] AudioClip alarm, wings;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        Bird[] birds = new Bird[0];
        PlayerMotor hers;
        Vector3 middle;
        float untilLook, untilCaw = 6f;

        public Mood State { get; private set; } = Mood.Gone;
        public int Count => birds.Length;
        public int Alive { get; private set; }
        public Vector3 Middle => middle;
        public Vector3 Where(int bird) => birds[bird].At;
        /// <summary>Where they come down again, if anywhere.</summary>
        public Func<Vector3, Vector3?> NextPlace { get; set; }

        public void Configure(int howMany, Transform her, SoundCue[] hearsNot)
        {
            many = howMany;
            wren = her;
            deafTo = hearsNot ?? new SoundCue[0];
            for (int i = 0; i < many; i++) // each of them stands in the scene, or crossing over would not know about it
            {
                var it = new GameObject("Crow " + (i + 1), typeof(MeshFilter), typeof(MeshRenderer));
                it.transform.SetParent(transform, false);
                var body = it.AddComponent<SphereCollider>();
                body.isTrigger = true;
                body.radius = 0.24f;
                body.center = Vector3.up * 0.14f;
                it.AddComponent<Crow>().Configure(this, i);
            }
        }

        void Awake()
        {
            ground &= ~(1 << Townsperson.Layer);
            WorldSound.Made += Hear;
        }

        void OnDestroy() => WorldSound.Made -= Hear;

        /// <summary>All of them, alive and well, here.</summary>
        public void Lands(Vector3 at)
        {
            if (birds.Length == 0) Hatch();
            transform.position = middle = at;
            Alive = birds.Length;
            State = Mood.Feeding;
            foreach (Bird one in birds)
            {
                one.At = Room(at);
                one.Fell = -1f;
                one.Up = false;
                one.Yaw = UnityEngine.Random.value * 360f;
                one.Waits = UnityEngine.Random.Range(0.2f, 3f);
                one.Pecks = one.Hops = 0f;
                Wears(one, stands);
                Show(one);
            }
        }

        void Hatch()
        {
            birds = Array.ConvertAll(GetComponentsInChildren<Crow>(true), c => new Bird { It = c.transform, Size = UnityEngine.Random.Range(0.92f, 1.08f) });
        }

        Vector3 Room(Vector3 about)
        {
            Vector2 off = UnityEngine.Random.insideUnitCircle * Range;
            var at = about + new Vector3(off.x, 0f, off.y);
            at.y = Floor(at);
            return at;
        }

        float Floor(Vector3 at) => Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 9f, ground, QueryTriggerInteraction.Ignore) ? floor.point.y : at.y;

        static void Wears(Bird one, Mesh mesh)
        {
            var filter = one.It.GetComponent<MeshFilter>();
            if (filter.sharedMesh != mesh) filter.sharedMesh = mesh;
        }

        // ---- what they notice ----

        void Hear(WorldSound sound)
        {
            if (!gameObject.activeInHierarchy || State != Mood.Feeding || sound.Echo || sound.Cue != null && Array.IndexOf(deafTo, sound.Cue) >= 0) return;
            float loud = sound.LoudnessAt(middle);
            if (loud > Loud || loud > 0f && sound.Carry > 100f) Rise(sound.Position);
        }

        void LookAround()
        {
            if (Hunters.Near(middle, LetsNear, out Vector3 hunter))
            {
                Rise(hunter);
                return;
            }
            foreach (Vehicle car in Vehicle.All)
                if (car.Speed > 3f && Vector3.Distance(car.transform.position, middle) < LetsNear) Rise(car.transform.position);
            if (wren == null) return;
            if (hers == null) hers = wren.GetComponent<PlayerMotor>();
            if (Vector3.Distance(wren.position, middle) < LetsNear * (hers != null && hers.Stance == Stance.Crouching ? Crept : 1f)) Rise(wren.position);
        }

        void Rise(Vector3 from)
        {
            if (State != Mood.Feeding) return;
            State = Mood.Flying;
            Vector3 off = Footpath.Flat(middle - from);
            off = off.sqrMagnitude > 0.01f ? off.normalized : transform.forward;
            Vector3? next = NextPlace?.Invoke(middle);
            Vector3 to = next ?? middle + off * FliesOff + Vector3.up * High * 2f;
            foreach (Bird one in birds)
            {
                if (one.Fell >= 0f) continue;
                one.From = one.At;
                one.To = next.HasValue ? Room(to) : to + UnityEngine.Random.insideUnitSphere * 9f;
                one.Over = middle + off * UnityEngine.Random.Range(12f, 22f) + new Vector3(UnityEngine.Random.Range(-9f, 9f), High * UnityEngine.Random.Range(0.8f, 1.3f), UnityEngine.Random.Range(-9f, 9f));
                one.Waits = UnityEngine.Random.Range(0f, 0.55f);
                one.In = 0f;
                one.Up = true;
            }
            middle = to;
            if (voice == null) return;
            voice.transform.position = birds[0].At + Vector3.up * 2f;
            if (alarm != null) voice.PlayOneShot(alarm);
            if (wings != null) voice.PlayOneShot(wings, 0.8f);
        }

        // ---- what they do ----

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f || State == Mood.Gone) return;
            if (State == Mood.Feeding && (untilLook -= dt) <= 0f)
            {
                untilLook = 0.15f;
                LookAround();
            }
            bool up = false;
            foreach (Bird one in birds)
            {
                if (one.Fell >= 0f) Fall(one, dt);
                else if (one.Up) up |= Fly(one, dt);
                else Peck(one, dt);
                Show(one);
            }
            if (State == Mood.Flying && !up) State = NextPlace == null || Alive == 0 ? Mood.Gone : Mood.Feeding;
            if (State == Mood.Feeding && (untilCaw -= dt) <= 0f) Caw();
        }

        void Caw()
        {
            untilCaw = UnityEngine.Random.Range(5f, 17f);
            if (caw == null || voice == null || caw.clips.Length == 0) return;
            int take = UnityEngine.Random.Range(0, caw.clips.Length);
            voice.transform.position = middle + Vector3.up * 0.3f;
            voice.PlayOneShot(caw.clips[take], 0.7f);
            WorldSound.Make(new WorldSound(caw, take, middle, caw.carry, echo: true)); // nobody comes for a crow, but a tape can have it
        }

        void Peck(Bird one, float dt)
        {
            one.Pecks = Mathf.Max(0f, one.Pecks - dt);
            if (one.Hops > 0f)
            {
                one.Hops = Mathf.Max(0f, one.Hops - dt / 0.28f);
                one.At = Vector3.Lerp(one.To, one.From, one.Hops);
                return;
            }
            if ((one.Waits -= dt) > 0f) return;
            one.Waits = UnityEngine.Random.Range(0.5f, 2.6f);
            float dice = UnityEngine.Random.value;
            if (dice < 0.55f) one.Pecks = 0.9f;
            else if (dice < 0.75f) one.Yaw += UnityEngine.Random.Range(-70f, 70f);
            else
            {
                Vector3 back = Footpath.Flat(middle - one.At);
                if (back.magnitude > Range) one.Yaw = Quaternion.LookRotation(back).eulerAngles.y;
                one.From = one.At;
                one.To = one.At + Quaternion.Euler(0f, one.Yaw, 0f) * Vector3.forward * UnityEngine.Random.Range(0.18f, 0.4f);
                one.To.y = Floor(one.To);
                one.Hops = 1f;
            }
        }

        /// <summary>Whether it is still in the air.</summary>
        bool Fly(Bird one, float dt)
        {
            if ((one.Waits -= dt) > 0f) return true;
            Wears(one, flies);
            one.In += dt;
            float across = Vector3.Distance(one.Over, one.To) / Flies + 1.5f;
            Vector3 before = one.At;
            if (one.In < Climbs)
            {
                float s = one.In / Climbs;
                one.At = Vector3.Lerp(Vector3.Lerp(one.From, one.From + Vector3.up * High * 0.55f, s), Vector3.Lerp(one.From + Vector3.up * High * 0.55f, one.Over, s), s);
            }
            else
            {
                float s = Mathf.Min(1f, (one.In - Climbs) / across), eased = s < 1f ? s * (1.35f - 0.35f * s) : 1f;
                one.At = Vector3.Lerp(one.Over, one.To, eased);
                one.At.y = Mathf.Lerp(one.Over.y, one.To.y, eased * eased * eased) + Mathf.Sin(one.In * 1.7f + one.Size * 40f) * 0.4f * (1f - s);
                if (s >= 1f)
                {
                    one.Up = false;
                    one.At = one.To;
                    one.Waits = UnityEngine.Random.Range(0.4f, 2f);
                    Wears(one, stands);
                    return false;
                }
            }
            Vector3 along = one.At - before;
            if (Footpath.Flat(along).sqrMagnitude > 0.00001f) one.Yaw = Mathf.LerpAngle(one.Yaw, Quaternion.LookRotation(Footpath.Flat(along)).eulerAngles.y, 1f - Mathf.Exp(-6f * dt));
            return true;
        }

        public void Struck(int bird, Blow blow)
        {
            Bird one = birds[bird];
            if (one.Fell >= 0f || State == Mood.Gone) return;
            one.Fell = 0f;
            one.Falls = one.Up ? 0f : -1.4f;
            one.Up = false;
            one.Spin = UnityEngine.Random.Range(-300f, 300f);
            one.From = blow.Way.normalized * 1.5f;
            Alive--;
            Bounty.Tell(Quarry.Crow, one.At);
            Rise(blow.At - blow.Way * 3f);
        }

        void Fall(Bird one, float dt)
        {
            float floor = Floor(one.At) + 0.06f;
            one.Fell += dt;
            if (one.At.y <= floor && one.Falls >= 0f)
            {
                one.At.y = floor;
                one.Spin = 0f;
                Wears(one, stands);
                return;
            }
            one.Falls += 9.8f * dt;
            one.Yaw += one.Spin * dt;
            one.At += Footpath.Flat(one.From) * dt;
            one.At.y = Mathf.Max(floor, one.At.y - one.Falls * dt);
        }

        void Show(Bird one)
        {
            if (one.Fell >= 0f) one.It.SetPositionAndRotation(one.At, Quaternion.Euler(0f, one.Yaw, Mathf.Min(1f, one.Fell * 3f) * 96f));
            else
            {
                float nods = one.Pecks > 0f ? Mathf.Abs(Mathf.Sin(one.Pecks * 7f)) * 46f : 0f, hop = one.Hops > 0f ? Mathf.Sin(one.Hops * Mathf.PI) * 0.09f : 0f;
                one.It.SetPositionAndRotation(one.At + Vector3.up * hop, Quaternion.Euler(nods, one.Yaw, 0f));
            }
            one.It.localScale = Vector3.one * one.Size;
        }
    }
}
