using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Steps behind Wren, on the way she has just come. They stop when she stops: one too late.</summary>
    public class Stalker : MonoBehaviour
    {
        const float Spacing = 0.4f, Trail = 30f;            // metres
        const float Soonest = 0.24f, Latest = 0.36f;        // seconds after one of hers
        const float ComesNearer = 0.17f, NearEnough = 4.5f; // metres a second, metres
        const float LooksBack = 62f;                        // degrees

        [SerializeField] Transform wren, eyes;
        [SerializeField] SoundCue hers, its;
        [SerializeField] AudioSource feet;

        readonly List<Vector3> trail = new List<Vector3>();
        readonly Queue<float> due = new Queue<float>();
        float now, behind, began;
        int last = -1;

        public bool Follows { get; private set; }
        /// <summary>Where it would be standing.</summary>
        public Vector3 At { get; private set; }

        public void Configure(Transform prey, Transform herEyes, SoundCue herStep, SoundCue itsStep, AudioSource source = null)
        {
            wren = prey;
            eyes = herEyes;
            hers = herStep;
            its = itsStep;
            feet = source;
        }

        void Awake() => WorldSound.Made += Hear;
        void OnDestroy() => WorldSound.Made -= Hear;

        public void Begin(float metresBehind)
        {
            Follows = true;
            behind = began = metresBehind;
            due.Clear();
        }

        public void End()
        {
            Follows = false;
            due.Clear();
        }

        void Hear(WorldSound sound)
        {
            if (Follows && sound.Cue == hers && !sound.FromTape) due.Enqueue(now + Random.Range(Soonest, Latest));
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            now += deltaTime;
            Leave(wren.position);
            if (!Follows) return;
            At = OnTheTrail(behind);
            bool looks = Vector3.Angle(Footpath.Flat(eyes.forward), Footpath.Flat(At - wren.position)) < LooksBack;
            behind = looks ? began : Mathf.MoveTowards(behind, NearEnough, ComesNearer * deltaTime);
            while (due.Count > 0 && due.Peek() <= now)
            {
                due.Dequeue();
                if (!looks) Tread();
            }
        }

        void Tread()
        {
            int take = Random.Range(0, its.clips.Length);
            if (take == last) take = (take + 1) % its.clips.Length;
            last = take;
            if (feet != null)
            {
                feet.transform.position = At;
                feet.pitch = Random.Range(0.86f, 0.98f);
                feet.PlayOneShot(its.clips[take]);
            }
            WorldSound.Make(new WorldSound(its, take, At, its.carry, echo: true)); // a tape can catch it, and then she knows
        }

        void Leave(Vector3 at)
        {
            if (trail.Count > 0 && (trail[trail.Count - 1] - at).sqrMagnitude > 9f) trail.Clear(); // she has been put somewhere else
            if (trail.Count > 0 && (trail[trail.Count - 1] - at).sqrMagnitude < Spacing * Spacing) return;
            trail.Add(at);
            if (trail.Count > Trail / Spacing) trail.RemoveAt(0);
        }

        Vector3 OnTheTrail(float metres)
        {
            Vector3 from = wren.position;
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                float piece = Vector3.Distance(from, trail[i]);
                if (piece >= metres) return Vector3.Lerp(from, trail[i], metres / piece);
                metres -= piece;
                from = trail[i];
            }
            return from;
        }
    }
}
