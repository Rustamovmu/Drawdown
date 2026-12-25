using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace Drawdown
{
    /// <summary>The end of the second chapter: a girl of nine reads a poem about her father, on a tape that lay under a gate book for thirty-three years.</summary>
    public class NellsReel : MonoBehaviour
    {
        /// <summary>What she reads: "The Lamplighter" by Robert Louis Stevenson, from 1885. The second verse is talked over.</summary>
        public static readonly string[] FirstVerse =
        {
            "My tea is nearly ready and the sun has left the sky.", "It's time to take the window to see Leerie going by;",
            "For every night at teatime and before you take your seat,", "With lantern and with ladder he comes posting up the street."
        };
        public static readonly string[] LastVerse =
        {
            "For we are very lucky, with a lamp before the door,", "And Leerie stops to light it as he lights so many more;",
            "And oh! before you hurry by with ladder and with light;", "O Leerie, see a little child and nod to him tonight!"
        };

        /// <summary>Everything that is said, in seconds from the moment the tape begins to run. The times of her lines are measured on the recording.</summary>
        static readonly (float at, string who, string words, float seconds)[] Script =
        {
            (1.8f, "Nell", FirstVerse[0], 4.9f), (7.2f, "Nell", FirstVerse[1], 4.2f), (11.7f, "Nell", FirstVerse[2], 4.8f), (16.8f, "Nell", FirstVerse[3], 3.8f),
            (22.6f, "Gus", "It's a poem. It's about a lamplighter.", 3.4f), (27f, "Mina", "How old is she?", 2.2f), (30f, "Wren", "Nine. It says so on the box.", 3.2f),
            (36.4f, "Ada", "That is my girl.", 4.4f),
            (42.6f, "Nell", LastVerse[0], 3.9f), (46.8f, "Nell", LastVerse[1], 4.9f), (52.3f, "Nell", LastVerse[2], 5.1f), (57.7f, "Nell", LastVerse[3], 4.6f),
            (68.2f, "Ada", "I thought she was with him. And he thought she was with me.", 5.6f), (74.6f, "Wren", "He heard her.", 3f)
        };
        const float AdaComes = 22f, Fails = 62.6f, Ends = 78.4f;
        const float GoesDark = 1.4f, StaysDark = 0.6f, ComesBack = 0.7f;
        const float ThreadsIt = 0.9f, TurnsPerSecond = 0.83f; // as on the recording

        /// <summary>Where the camera is from one moment on, in metres of the garage: x to the left of whoever looks in, z out to the street.</summary>
        [Serializable]
        public class Shot
        {
            public float at, seconds;
            public Vector3 from, to, lookFrom, lookTo;
        }

        [SerializeField] Transform garage, wrenStands, gusStands, minaStands, adaStands;
        [SerializeField] Townsperson gus, mina;
        [SerializeField] Transform[] spools = new Transform[2];
        [SerializeField] CinemachineCamera view;
        [SerializeField] Shot[] shots = new Shot[0];
        [SerializeField] AudioSource speaker, keys, street;
        [SerializeField] AudioClip on, off, reel, dip;
        [SerializeField] PowerCut lamps;

        Townsperson ada;
        bool turning;

        void Awake() => view.gameObject.SetActive(false);

        void Update()
        {
            if (!turning) return;
            foreach (Transform one in spools) one.Rotate(Vector3.up, 360f * TurnsPerSecond * Time.deltaTime, Space.Self);
        }

        public IEnumerator Play(PlayerMotor wren, Townsperson her, Talk words, Action lighten)
        {
            ada = her;
            Stand(wren.transform, wrenStands);
            var body = wren.GetComponentInChildren<WrenBody>();
            body.Regards = spools[0];
            body.RegardsAt = 0f;
            Transform machine = spools[0];
            gus.Watch(gusStands, machine, 0f);
            mina.Watch(minaStands, machine, 0f);
            view.gameObject.SetActive(true);
            Cut(shots[0]);
            foreach (CinemachineBrain brain in FindObjectsByType<CinemachineBrain>(FindObjectsSortMode.None)) brain.ResetState();
            yield return new WaitForSeconds(0.4f);
            lighten();
            keys.PlayOneShot(on);
            yield return new WaitForSeconds(ThreadsIt);
            speaker.clip = reel;
            speaker.Play();
            turning = true;

            int next = 0, seen = 1;
            bool here = false, failed = false;
            for (float t = 0f; t < Ends; t += Time.deltaTime)
            {
                if (!here && t >= AdaComes)
                {
                    here = true;
                    ada.Watch(adaStands, machine, 0.4f);
                }
                if (seen < shots.Length && t >= shots[seen].at) Cut(shots[seen++]);
                if (next < Script.Length && t >= Script[next].at)
                {
                    var (_, who, said, seconds) = Script[next++];
                    words.Show(who, said, seconds);
                    Townsperson speaks = who == "Gus" ? gus : who == "Mina" ? mina : who == "Ada" ? ada : null;
                    if (speaks != null) speaks.Speak(seconds * 0.7f);
                }
                if (!failed && t >= Fails)
                {
                    failed = true;
                    StartCoroutine(Dip());
                }
                if (turning && t >= reel.length)
                {
                    turning = false;
                    keys.PlayOneShot(off);
                }
                yield return null;
            }
            turning = false;
            words.Clear();
            body.Regards = null;
            body.RegardsAt = WrenBody.EyeLevel;
        }

        void Cut(Shot shot)
        {
            view.GetComponent<Drift>().Configure(garage.TransformPoint(shot.from), garage.TransformPoint(shot.to), garage.TransformPoint(shot.lookFrom), garage.TransformPoint(shot.lookTo), shot.seconds);
            view.PreviousStateIsValid = false;
        }

        /// <summary>Every lamp in the street goes out, and comes on again. He has nodded.</summary>
        IEnumerator Dip()
        {
            street.PlayOneShot(dip);
            for (float t = 0f; t < GoesDark; t += Time.deltaTime)
            {
                lamps.Level = Mathf.Lerp(1f, 0f, t / GoesDark) * (0.7f + 0.3f * Mathf.PerlinNoise(t * 17f, 3f));
                yield return null;
            }
            lamps.Level = 0f;
            yield return new WaitForSeconds(StaysDark);
            for (float t = 0f; t < ComesBack; t += Time.deltaTime)
            {
                lamps.Level = t / ComesBack;
                yield return null;
            }
            lamps.Level = 1f;
        }

        /// <summary>The picture goes back to Wren, and everybody to whatever they were doing.</summary>
        public void Finish()
        {
            lamps.Level = 1f;
            view.gameObject.SetActive(false);
            foreach (Townsperson one in new[] { gus, mina, ada }) if (one != null) one.Watch(null);
        }

        static void Stand(Transform who, Transform where)
        {
            var body = who.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            who.SetPositionAndRotation(where.position, where.rotation);
            if (who.TryGetComponent(out PlayerMotor motor)) motor.Rest();
            if (body != null) body.enabled = true;
        }
    }
}
