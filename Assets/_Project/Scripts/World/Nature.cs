using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Wind, crickets, boughs and the odd owl. It is also a warning: crickets stop for whatever is loud, and for what walks in Old Pell.
    /// </summary>
    public class Nature : MonoBehaviour
    {
        public enum Bed { Wind, Crickets, ForestNight, Boughs }

        const float Startling = 8.5f, WithinReach = 40f; // metres: a running step is enough
        const float LookEvery = 0.25f;

        [SerializeField] AudioSource[] beds;
        [SerializeField] AudioLowPassFilter[] walls;
        [SerializeField] AudioSource call;
        [SerializeField] AudioClip[] calls;
        [SerializeField] Transform wren;
        [SerializeField] Crossing crossing;
        [SerializeField] Lamplighter it;

        float sinceNoise = 60f, untilLook, untilCall = 12f, wooded, inside;

        public bool Indoors { get; private set; }
        public float Wind => beds[(int)Bed.Wind].volume;

        /// <summary>How many of them dare to sing: 0 is silence.</summary>
        public static float Crickets(float nearness, float sinceNoise, float wooded) =>
            (1f - 0.55f * wooded) * (1f - Mathf.Clamp01(nearness / 0.2f)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 10f, sinceNoise));

        void Awake()
        {
            WorldSound.Made += Heard;
            foreach (var bed in beds) bed.volume = 0f;
        }

        void OnDestroy() => WorldSound.Made -= Heard;

        void Heard(WorldSound sound)
        {
            if (sound.Carry > Startling && (sound.Position - wren.position).sqrMagnitude < WithinReach * WithinReach) sinceNoise = 0f;
        }

        void Update()
        {
            float step = Time.deltaTime;
            sinceNoise += step;
            untilLook -= step;
            if (untilLook <= 0f)
            {
                untilLook = LookEvery;
                Indoors = UnderARoof(wren.position);
            }
            Vector3 at = wren.position;
            wooded = Mathf.MoveTowards(wooded, Wooded(at), step / 3f);
            inside = Mathf.MoveTowards(inside, Indoors ? 1f : 0f, step / 0.5f);

            float here = (1f - crossing.LowTownShare) * Mathf.Lerp(1f, 0.3f, inside);
            float crickets = Crickets(Mathf.Max(it.Nearness, Hunters.Threat), sinceNoise, wooded);
            Hear(Bed.Wind, Mathf.Lerp(0.30f, 0.75f, wooded) * here, step);
            Hear(Bed.ForestNight, 0.6f * wooded * here, step);
            Hear(Bed.Boughs, 0.7f * wooded * here, step);
            // They fall silent at once and come back one by one.
            Hear(Bed.Crickets, 0.45f * crickets * here, crickets < 0.5f ? step * 3f : step * 0.5f);
            foreach (var wall in walls) wall.cutoffFrequency = Mathf.Lerp(20000f, 700f, Mathf.Sqrt(inside));

            untilCall -= step;
            if (untilCall > 0f) return;
            untilCall = Random.Range(14f, 42f);
            if (wooded < 0.15f || here < 0.9f || it.Nearness > 0.05f) return;
            float turn = Random.value * 2f * Mathf.PI, away = Random.Range(16f, 42f);
            Vector3 there = at + new Vector3(Mathf.Cos(turn) * away, 0f, Mathf.Sin(turn) * away);
            if (Forest.Thickness(there.x, there.z) < 0.2f) return;
            call.transform.position = there + Vector3.up * 5f;
            call.pitch = Random.Range(0.94f, 1.05f);
            call.PlayOneShot(calls[Random.Range(0, calls.Length)]);
        }

        void Hear(Bed bed, float volume, float most) => beds[(int)bed].volume = Mathf.MoveTowards(beds[(int)bed].volume, volume, most * 0.6f);

        static float Wooded(Vector3 at)
        {
            float sum = Forest.Thickness(at.x, at.z);
            for (int i = 0; i < 6; i++) sum += Forest.Thickness(at.x + 14f * Mathf.Cos(i * 1.047f), at.z + 14f * Mathf.Sin(i * 1.047f));
            return sum / 7f;
        }

        /// <summary>A roof above and walls on most sides, looked for below the windows. The filling station's canopy is not a room.</summary>
        static bool UnderARoof(Vector3 feet)
        {
            Vector3 head = feet + Vector3.up * 1.95f, knee = feet + Vector3.up * 0.5f;
            if (!Physics.Raycast(head, Vector3.up, 7f, ~0, QueryTriggerInteraction.Ignore)) return false;
            int walls = 0;
            for (int i = 0; i < 8; i++)
                if (Physics.Raycast(knee, new Vector3(Mathf.Cos(i * 0.785f), 0f, Mathf.Sin(i * 0.785f)), 13f, ~0, QueryTriggerInteraction.Ignore)) walls++;
            return walls >= 6;
        }
    }
}
