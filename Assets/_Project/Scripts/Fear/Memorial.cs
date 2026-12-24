using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>The town's stone at the top of the boat ramp. It says that everyone came up the hill. Underneath there is room.</summary>
    public class Memorial : MonoBehaviour
    {
        const float LettersPerSecond = 5.5f, StepsBack = 0.5f;

        [SerializeField] Roll roll;
        [SerializeField] Usable hand;
        [SerializeField] ChalkWriting[] rows = new ChalkWriting[0];
        [SerializeField] AudioSource chalk;
        [SerializeField] AudioClip[] strokes = new AudioClip[0];

        Lost writes;
        float since;

        public bool Writing => writes != null;
        public ChalkWriting[] Rows => rows;

        public void Configure(Roll theRoll, Usable theHand, ChalkWriting[] theRows, AudioSource source = null, AudioClip[] sounds = null)
        {
            Let();
            roll = theRoll;
            hand = theHand;
            rows = theRows;
            chalk = source;
            strokes = sounds ?? new AudioClip[0];
            hand.Used += Begin;
        }

        void Awake()
        {
            if (hand != null) hand.Used += Begin;
        }

        void OnDestroy() => Let();

        void Let()
        {
            if (hand != null) hand.Used -= Begin;
        }

        void Begin()
        {
            if (Writing || roll.NextToWrite == null || roll.Written.Count >= rows.Length) return;
            writes = roll.NextToWrite;
            since = 0f;
            if (chalk != null && strokes.Length > 0) chalk.PlayOneShot(strokes[UnityEngine.Random.Range(0, strokes.Length)]);
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (Writing)
            {
                since += deltaTime;
                ChalkWriting row = rows[roll.Written.Count];
                row.Letters = Mathf.FloorToInt(since * LettersPerSecond);
                row.Words = writes.Name;
                if (since > writes.Name.Length / LettersPerSecond + StepsBack)
                {
                    if (chalk != null) chalk.Stop();
                    Lost done = writes;
                    writes = null;
                    roll.Write(done);
                }
            }
            for (int i = 0; i < rows.Length; i++)
            {
                if (Writing && i == roll.Written.Count) continue;
                rows[i].Words = i < roll.Written.Count ? Lost.Of(roll.Written[i]).Name : "";
                rows[i].Letters = int.MaxValue;
            }
            Lost next = Writing ? null : roll.NextToWrite;
            hand.Words = next == null ? "" : "WRITE DOWN " + next.Name;
        }
    }
}
