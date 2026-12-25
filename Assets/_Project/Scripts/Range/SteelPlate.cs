using UnityEngine;

namespace Drawdown
{
    /// <summary>A plate of steel that hangs from a pipe. It rings when it is hit, and everybody hears that.</summary>
    public class SteelPlate : MonoBehaviour, IBreaks
    {
        const float Pulls = 26f, Tires = 0.85f;        // a second squared, a second
        const float Pushes = 1.55f, Fastest = 5.2f, Furthest = 74f; // radians a second, degrees
        const float Still = 0.012f, Again = 0.12f;

        [SerializeField] SoundCue rings;

        Quaternion hangs;
        float angle, speed, struck = -99f;

        public void Configure(SoundCue sound) => rings = sound;

        void Awake() => hangs = transform.rotation;

        public void Struck(Blow blow)
        {
            float along = Vector3.Dot(blow.Way.normalized, hangs * Vector3.forward);
            speed = Mathf.Clamp(speed - along * Pushes * Mathf.Sqrt(blow.Power), -Fastest, Fastest);
            enabled = true;
            if (Time.time - struck < Again) return;
            struck = Time.time;
            WorldSound.Make(new WorldSound(rings, rings.clips.Length > 0 ? Random.Range(0, rings.clips.Length) : 0, transform.position, rings.carry));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            speed += (-Pulls * Mathf.Sin(angle) - Tires * speed) * dt;
            angle = Mathf.Clamp(angle + speed * dt, -Furthest * Mathf.Deg2Rad, Furthest * Mathf.Deg2Rad);
            if (Mathf.Abs(speed) < Still && Mathf.Abs(angle) < Still)
            {
                angle = speed = 0f;
                enabled = false;
            }
            transform.rotation = hangs * Quaternion.Euler(angle * Mathf.Rad2Deg, 0f, 0f);
        }
    }
}
