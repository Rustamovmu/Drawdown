using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drawdown
{
    /// <summary>It opens gate two. Nobody has turned it since 1954, and it says so.</summary>
    public class HandWheel : MonoBehaviour
    {
        const int Turns = 6;
        const float Takes = 1.25f, By = 64f, Gives = 0.12f;

        [SerializeField] Transform wheel;
        [SerializeField] AudioSource squeals, rush;
        [SerializeField] SoundCue scream;
        [SerializeField] AudioClip opens;
        [SerializeField] float roars = 0.8f;

        Quaternion atRest;
        float turned;
        int times;

        public bool Turning { get; private set; }
        public bool Open => times >= Turns;
        public event Action Opened;

        void Awake() => atRest = wheel.localRotation;

        /// <summary>As it was left.</summary>
        public void Set(bool open)
        {
            StopAllCoroutines();
            Turning = false;
            times = open ? Turns : 0;
            turned = open ? Turns * By : 0f;
            Show();
        }

        void Show() => wheel.localRotation = atRest * Quaternion.Euler(0f, 0f, turned);

        void Update()
        {
            rush.volume = Mathf.MoveTowards(rush.volume, Open ? roars : 0f, 0.35f * Time.deltaTime);
            if (rush.volume > 0f && !rush.isPlaying) rush.Play();
            else if (rush.volume <= 0f && rush.isPlaying) rush.Stop();
        }

        public void Turn()
        {
            if (!Turning && !Open) StartCoroutine(Go());
        }

        IEnumerator Go()
        {
            Turning = true;
            int take = Random.Range(0, scream.clips.Length);
            squeals.pitch = Random.Range(0.93f, 1.05f);
            squeals.PlayOneShot(scream.clips[take]);
            WorldSound.Make(new WorldSound(scream, take, transform.position + Vector3.up, scream.carry));
            float from = turned;
            for (float t = 0f; t < Takes; t += Time.deltaTime)
            {
                // It sticks, and then it lets go all at once.
                float share = t / Takes;
                turned = from + By * (share < 0.35f ? Gives * share / 0.35f : Mathf.Lerp(Gives, 1f, Mathf.SmoothStep(0f, 1f, (share - 0.35f) / 0.65f)));
                Show();
                yield return null;
            }
            turned = from + By;
            Show();
            times++;
            Turning = false;
            if (!Open) yield break;
            squeals.pitch = 1f;
            squeals.PlayOneShot(opens);
            Opened?.Invoke();
        }
    }
}
