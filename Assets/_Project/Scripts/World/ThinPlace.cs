using UnityEngine;

namespace Drawdown
{
    /// <summary>Where the street is thin, the other town can be heard through it every few seconds, and seen in the light it gives off.</summary>
    public class ThinPlace : MonoBehaviour
    {
        const float EchoCarry = 15f;
        const float FirstEcho = 1.5f, Shortest = 4.5f, Longest = 7f;
        const float Dim = 1.5f, Bright = 26f;

        [SerializeField] Crossing crossing;
        [SerializeField] SoundCue pellLake, lowTown;
        [SerializeField] AudioSource echo, rush;
        [SerializeField] Light glow;
        [SerializeField] Color ofPellLake = new Color(1f, 0.62f, 0.28f), ofLowTown = new Color(0.45f, 1f, 0.72f);

        float untilEcho = FirstEcho;
        bool wasUnderway;

        public void Configure(Crossing theCrossing, SoundCue ofPellLakeCue, SoundCue ofLowTownCue)
        {
            crossing = theCrossing;
            pellLake = ofPellLakeCue;
            lowTown = ofLowTownCue;
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (crossing.Underway && !wasUnderway && rush != null) rush.Play();
            wasUnderway = crossing.Underway;
            Glow();

            if (crossing.Underway || crossing.Sleeping)
            {
                untilEcho = Shortest;
                return;
            }
            untilEcho -= deltaTime;
            if (untilEcho > 0f) return;
            untilEcho = Random.Range(Shortest, Longest);
            SoundCue cue = crossing.Here == Town.PellLake ? lowTown : pellLake;
            int take = Random.Range(0, Mathf.Max(1, cue.clips.Length));
            if (echo != null && take < cue.clips.Length) echo.PlayOneShot(cue.clips[take]);
            WorldSound.Make(new WorldSound(cue, take, transform.position, EchoCarry, echo: true));
        }

        void Glow()
        {
            if (glow == null) return;
            glow.color = crossing.Here == Town.PellLake || crossing.Underway && crossing.TownAt(transform.position) == Town.LowTown ? ofLowTown : ofPellLake;
            float breath = 0.75f + 0.25f * Mathf.Sin(Time.time * 1.3f) + 0.12f * Mathf.PerlinNoise(Time.time * 7f, 3f);
            float open = crossing.Underway ? Mathf.Clamp01(1f - Mathf.InverseLerp(6f, 60f, crossing.Front)) : 0f;
            glow.intensity = Mathf.Lerp(Dim * breath * Mathf.Clamp01(crossing.Front / Crossing.RestingRadius), Bright, open);
            glow.range = Mathf.Lerp(5f, 16f, open);
        }
    }
}
