using UnityEngine;

namespace Drawdown
{
    /// <summary>An empty tin somebody has put on a rail.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Tin : MonoBehaviour, IBreaks
    {
        const float Flies = 4.2f, Up = 0.5f, Fastest = 9f, Tumbles = 14f; // metres and radians a second
        const float Tilted = 35f, Sunk = 0.12f, Again = 0.25f;           // degrees, metres, seconds

        [SerializeField] SoundCue clatter;

        Rigidbody body;
        Vector3 stood;
        Quaternion faced;
        float struck = -99f;

        /// <summary>It is not where it was put any more.</summary>
        public bool Fell => stood.y - transform.position.y > Sunk || Vector3.Angle(transform.up, Vector3.up) > Tilted;
        /// <summary>Seconds it has been lying there.</summary>
        public float Lies { get; private set; }

        public void Configure(SoundCue sound) => clatter = sound;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            stood = transform.position;
            faced = transform.rotation;
        }

        void Update() => Lies = Fell ? Lies + Time.deltaTime : 0f;

        public void Struck(Blow blow)
        {
            Vector3 way = blow.Way.normalized * (Flies * Mathf.Sqrt(blow.Power)) + Vector3.up * (Flies * Up);
            body.linearVelocity = Vector3.ClampMagnitude(body.linearVelocity + way, Fastest);
            body.angularVelocity = Random.onUnitSphere * Tumbles;
            if (Time.time - struck < Again) return;
            struck = Time.time;
            WorldSound.Make(new WorldSound(clatter, clatter.clips.Length > 0 ? Random.Range(0, clatter.clips.Length) : 0, transform.position, clatter.carry));
        }

        public void StandsUp()
        {
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(stood, faced);
            body.position = stood;
            body.rotation = faced;
            Lies = 0f;
        }
    }
}
