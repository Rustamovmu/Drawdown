using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// A post on the watchman's round. A key hangs in its box on a chain. Turned in the lock it stamps its number on the paper in the clock she carries,
    /// everything near by hears it, and the lamp over it goes out.
    /// </summary>
    [RequireComponent(typeof(Usable))]
    public class KeyPost : MonoBehaviour
    {
        /// <summary>Seconds until the clock has the stamp.</summary>
        public const float Takes = 1.3f;
        const float InTheLock = 0.4f, Turns = 0.55f, HeardFrom = 0.55f, StandsOff = 0.85f, Flickers = 0.35f;

        [SerializeField] string place;
        [SerializeField] Light lamp;
        [SerializeField] Renderer glass;
        [SerializeField] Material burning, dark;
        [SerializeField] Transform key;
        [Tooltip("Where the key hangs, and where it turns.")]
        [SerializeField] Vector3 hook, hole;
        [SerializeField] MeshFilter plate;
        [SerializeField] AudioSource sound;
        [SerializeField] SoundCue turning;

        Usable offer;
        float since = -1f;
        int take;
        bool heard;

        /// <summary>The clock has it.</summary>
        public event Action<KeyPost> Stamped;

        public string Place => place;
        public Light Lamp => lamp;
        public int Number { get; private set; }
        public bool Lit { get; private set; }
        /// <summary>Where one stands to turn the key.</summary>
        public Vector3 Front => transform.position + transform.forward * StandsOff;
        /// <summary>The key is in the lock.</summary>
        public bool Underway => since >= 0f;

        void Awake()
        {
            offer = GetComponent<Usable>();
            offer.Used += Turn;
        }

        /// <summary>Tonight this one has a key.</summary>
        public void Hang(int number, Mesh figure)
        {
            Number = number;
            plate.sharedMesh = figure;
            gameObject.SetActive(true);
            Relight();
        }

        public void Relight()
        {
            Lit = true;
            since = -1f;
            Show(true);
            key.localPosition = hook;
            key.localRotation = Quaternion.identity;
            offer.Words = "TURN THE KEY";
        }

        void Turn()
        {
            if (!Lit || Underway) return;
            since = 0f;
            heard = false;
            offer.Words = "";
            sound.PlayOneShot(turning.clips[take % turning.clips.Length]);
        }

        void Update()
        {
            if (!Underway) return;
            since += Time.deltaTime;
            // Off the hook, into the lock, and round.
            float there = Mathf.SmoothStep(0f, 1f, since / InTheLock), round = Mathf.SmoothStep(0f, 1f, (since - InTheLock) / (Turns - InTheLock + 0.12f));
            key.localPosition = Vector3.Lerp(hook, hole, there) + Vector3.forward * (0.05f * Mathf.Sin(there * Mathf.PI));
            key.localRotation = Quaternion.Euler(0f, 0f, 90f * round) * Quaternion.Euler(90f * there, 0f, 0f);
            if (!heard && since >= HeardFrom)
            {
                heard = true;
                WorldSound.Make(new WorldSound(turning, take++ % turning.clips.Length, transform.position + Vector3.up * 1.3f, turning.carry));
            }
            float left = Takes - since;
            if (left < Flickers) Show(left > 0f && Mathf.PerlinNoise(since * 31f, Number) > 0.45f);
            if (left > 0f) return;
            since = -1f;
            Lit = false;
            Stamped?.Invoke(this);
        }

        void Show(bool shines)
        {
            lamp.gameObject.SetActive(shines); // whether the light itself is on is for TwoTowns to say
            glass.sharedMaterial = shines ? burning : dark;
        }
    }
}
