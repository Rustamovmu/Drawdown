using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;

namespace Drawdown
{
    /// <summary>The bell, and then the lamps of 1987 going green one after the other from the lake up the hill, because somebody is still on his round.</summary>
    public class Ending : MonoBehaviour
    {
        const float LampAfterLamp = 2.7f, Reach = 13f, Flare = 21f, Settles = 7f;
        const float SecondLine = 5.7f;

        [Tooltip("From the lake up to Ada's house.")]
        [SerializeField] Light[] lamps = new Light[0];
        [SerializeField] Renderer[] poles = new Renderer[0];
        [SerializeField] Material green, amber;
        [SerializeField] Color ofOldPell = Color.green;
        [SerializeField] CinemachineCamera view;
        [Tooltip("Where the two of them stand and look down the road.")]
        [SerializeField] Transform wrenStands, adaStands;
        [SerializeField] AudioSource voice, bell, catches;
        [SerializeField] AudioClip toll, lastVerse, catching;
        [SerializeField] LamplighterRounds rounds;

        const float Stage = 7f;

        readonly Dictionary<Vehicle, Pose> parked = new Dictionary<Vehicle, Pose>();
        int lit;
        Color warm;

        public int Lit => lit;
        public Transform AdaStands => adaStands;

        void Awake()
        {
            view.gameObject.SetActive(false);
            warm = lamps[0].color;
            foreach (Vehicle one in FindObjectsByType<Vehicle>(FindObjectsInactive.Include, FindObjectsSortMode.None)) parked[one] = new Pose(one.transform.position, one.transform.rotation);
        }

        /// <summary>She may have come by car. What was left where they stand is back where it belongs.</summary>
        void ClearTheRoad()
        {
            foreach (var (one, home) in parked)
            {
                if (one == null || Vector3.Distance(one.transform.position, wrenStands.position) > Stage || Vector3.Distance(one.transform.position, home.position) < 1f) continue;
                var body = one.GetComponent<Rigidbody>();
                if (body != null && !body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
                one.transform.SetPositionAndRotation(home.position, home.rotation);
            }
            Physics.SyncTransforms();
        }

        public IEnumerator Play(PlayerMotor wren, Townsperson ada, Talk words, Action lighten)
        {
            ClearTheRoad();
            Stand(wren.transform, wrenStands);
            rounds.WalkUpTheStreet();
            ada.Watch(adaStands, rounds.Lamplighter);
            var body = wren.GetComponentInChildren<WrenBody>();
            body.Regards = rounds.Lamplighter;
            view.gameObject.SetActive(true);
            foreach (CinemachineBrain brain in FindObjectsByType<CinemachineBrain>(FindObjectsSortMode.None)) brain.ResetState();
            yield return new WaitForSeconds(0.8f);
            lighten();
            bell.PlayOneShot(toll);
            yield return new WaitForSeconds(3.6f);

            bool began = false;
            for (int i = 0; i < lamps.Length; i++)
            {
                StartCoroutine(Catch(i));
                if (i == 1)
                {
                    voice.PlayOneShot(lastVerse);
                    StartCoroutine(Say(words));
                    began = true;
                }
                yield return new WaitForSeconds(LampAfterLamp);
            }
            if (began) yield return new WaitForSeconds(Mathf.Max(0f, lastVerse.length + 1.2f - LampAfterLamp * (lamps.Length - 1)));
            words.Show("Ada", "Oh. Elias.", 4f);
            ada.Speak(1.2f);
            yield return new WaitForSeconds(5f);
            words.Clear();
            body.Regards = null;
        }

        static IEnumerator Say(Talk words)
        {
            words.Show("The voice", Broadcast.LastVerse[0], SecondLine - 0.2f);
            yield return new WaitForSeconds(SecondLine);
            words.Show("The voice", Broadcast.LastVerse[1], 6.5f);
        }

        IEnumerator Catch(int which)
        {
            Light lamp = lamps[which];
            Turn(which);
            catches.transform.position = lamp.transform.position;
            catches.PlayOneShot(catching);
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                // It blows out for a moment, comes up too bright, and then burns steadily.
                lamp.range = t < 0.16f ? 1f : Mathf.Lerp(Flare, Reach, (t - 0.16f) * Settles / 7f);
                yield return null;
            }
            lamp.range = Reach;
        }

        void Turn(int which)
        {
            lamps[which].color = ofOldPell;
            poles[which].sharedMaterials = poles[which].sharedMaterials.Select(m => m == amber ? green : m).ToArray();
            lit = Mathf.Max(lit, which + 1);
        }

        public void LeaveTheLampsGreen()
        {
            for (int i = 0; i < lamps.Length; i++) Turn(i);
        }

        /// <summary>She stands at the top of the road again, and looks down to the lake.</summary>
        public void Gather(Transform wren)
        {
            ClearTheRoad();
            Stand(wren, wrenStands);
            view.gameObject.SetActive(true);
        }

        /// <summary>Whoever goes up the hill has come this far. The lamps behind them burn as they did before.</summary>
        public void BurnAsBefore(float z)
        {
            for (int i = 0; i < lamps.Length; i++)
            {
                if (lamps[i].color == warm || lamps[i].transform.position.z < z) continue;
                lamps[i].color = warm;
                poles[i].sharedMaterials = poles[i].sharedMaterials.Select(m => m == green ? amber : m).ToArray();
                catches.transform.position = lamps[i].transform.position;
                catches.PlayOneShot(catching, 0.5f);
            }
        }

        public void LookAway() => view.gameObject.SetActive(false);

        /// <summary>The picture goes back to Wren, and he back to the lake.</summary>
        public void Finish(Townsperson ada)
        {
            view.gameObject.SetActive(false);
            ada.Watch(null);
            rounds.GoBackToTheLake();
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
