using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Fireflies along the shore, in October, which is wrong already. They blink in waves that run along the water.
    /// They are a warning, and one that can be seen: they all go out when something is loud, and round whatever hunts there is a hole in them that moves when it moves.
    /// </summary>
    public class Fireflies : MonoBehaviour
    {
        public struct Fly
        {
            public Vector3 at;
            public float glow;
            internal Vector3 home;
            internal float own, hushed, untilLook;
            internal bool afraid;
        }

        /// <summary>So near to something that hunts none of them burns.</summary>
        public const float Fears = 12f;
        const int Most = 200;
        const float InSight = 58f, OutOfSight = 64f;                // metres
        const float Startling = 8.5f;                               // the same as for the crickets: a running step is enough
        const float Every = 4.8f, Burns = 0.46f;                    // seconds from one blink to the next, and which part of them they burn
        const float Wanders = 1.1f, LookEvery = 0.25f;

        [SerializeField] Vector3[] homes = new Vector3[0];
        [SerializeField] ParticleSystem lights;
        [SerializeField] Crossing crossing;
        [SerializeField] Color colour = Color.green;

        readonly Fly[] near = new Fly[Most];
        readonly ParticleSystem.Particle[] shown = new ParticleSystem.Particle[Most];
        readonly HashSet<int> taken = new HashSet<int>();
        readonly int[] which = new int[Most];
        int many;
        float untilNear;

        public IReadOnlyList<Vector3> Homes => homes;
        public int Burning { get; private set; }

        public IEnumerable<Fly> Lights
        {
            get
            {
                for (int i = 0; i < many; i++) yield return near[i];
            }
        }

        void OnEnable() => WorldSound.Made += Heard;
        void OnDisable() => WorldSound.Made -= Heard;

        void Heard(WorldSound sound)
        {
            if (sound.Echo || sound.Carry <= Startling) return;
            float reach = Mathf.Min(sound.Carry, OutOfSight);
            for (int i = 0; i < many; i++)
                if ((near[i].at - sound.Position).sqrMagnitude < reach * reach) near[i].hushed = Mathf.Max(near[i].hushed, 4f + 9f * near[i].own);
        }

        void LateUpdate()
        {
            Camera camera = Camera.main;
            if (camera == null) return;
            if (crossing.Here != Town.PellLake && !crossing.Underway)
            {
                many = Burning = 0;
                taken.Clear();
                lights.SetParticles(shown, 0);
                return;
            }
            float dt = Time.deltaTime, time = Time.time;
            Vector3 eye = camera.transform.position;
            untilNear -= dt;
            if (untilNear <= 0f)
            {
                untilNear = 0.5f;
                Gather(eye);
            }
            Burning = 0;
            for (int i = 0; i < many; i++)
            {
                ref Fly fly = ref near[i];
                Move(ref fly, time, dt);
                if (fly.glow > 0.05f) Burning++;
                shown[i].position = fly.at;
                shown[i].startSize = 0.30f;
                shown[i].startColor = new Color(colour.r, colour.g, colour.b, fly.glow);
                shown[i].startLifetime = shown[i].remainingLifetime = 10f;
            }
            lights.SetParticles(shown, many);
        }

        /// <summary>The ones she can see. The rest are only numbers.</summary>
        void Gather(Vector3 eye)
        {
            for (int i = many - 1; i >= 0; i--)
            {
                if ((near[i].home - eye).sqrMagnitude < OutOfSight * OutOfSight) continue;
                taken.Remove(which[i]);
                many--;
                near[i] = near[many];
                which[i] = which[many];
            }
            for (int i = 0; i < homes.Length && many < Most; i++)
            {
                if ((homes[i] - eye).sqrMagnitude > InSight * InSight || !taken.Add(i)) continue;
                which[many] = i;
                near[many++] = new Fly { home = homes[i], at = homes[i], own = Mathf.Repeat(i * 0.618034f, 1f), untilLook = Mathf.Repeat(i * 0.37f, LookEvery) };
            }
        }

        void Move(ref Fly fly, float time, float dt)
        {
            float t = time * 0.21f + fly.own * 40f;
            Vector3 off = new Vector3(Mathf.PerlinNoise(t, fly.own * 90f) - 0.5f, (Mathf.PerlinNoise(t * 1.3f, fly.own * 70f + 9f) - 0.5f) * 0.5f, Mathf.PerlinNoise(fly.own * 50f + 5f, t) - 0.5f);
            fly.at = fly.home + off * (2f * Wanders);
            fly.hushed -= dt;
            fly.untilLook -= dt;
            if (fly.untilLook <= 0f)
            {
                fly.untilLook = LookEvery;
                fly.afraid = Hunters.Near(fly.at, Fears, out _);
                if (fly.afraid) fly.hushed = Mathf.Max(fly.hushed, 1.5f + 3f * fly.own);
            }
            // A wave runs along the shore, and nobody is quite in time.
            float beat = Mathf.Repeat((time - fly.home.x * 0.055f) / Every + (fly.own - 0.5f) * 0.28f, 1f);
            float blink = beat < Burns ? Mathf.Sin(beat / Burns * Mathf.PI) : 0f;
            float goal = fly.hushed > 0f ? 0f : blink * blink;
            fly.glow = Mathf.MoveTowards(fly.glow, goal, dt * (fly.hushed > 0f ? 9f : 4f));
        }
    }
}
