using UnityEngine;

namespace Drawdown
{
    /// <summary>What somebody says to Wren, written at the bottom of the screen.</summary>
    public class SpeechHud : MonoBehaviour
    {
        const float FadePerSecond = 4f, Shortest = 2.6f, EachLetter = 0.075f;

        [SerializeField] CanvasGroup all;
        [SerializeField] HandLettering who;
        [SerializeField] HandLettering[] rows = new HandLettering[3];

        Caption caption;
        float left;

        public string Words { get; private set; } = "";

        /// <summary>Somebody else is being written there. It can still be heard.</summary>
        public bool Quiet { get; set; }

        void Awake() => caption = new Caption(who, rows);

        void OnEnable()
        {
            Townsperson.Said += Show;
            Broadcast.Understand += Hear;
            Roll.Speaks += Write;
            Echo.Speaks += Write;
            Guard.Speaks += Write;
        }

        void OnDisable()
        {
            Townsperson.Said -= Show;
            Broadcast.Understand -= Hear;
            Roll.Speaks -= Write;
            Echo.Speaks -= Write;
            Guard.Speaks -= Write;
        }

        void Hear(string words, float seconds) => Write("THE VOICE", words, seconds);

        public void Show(Townsperson person, string words) => Write(person.CalledBy, words, Shortest + words.Length * EachLetter);

        void Write(string speaker, string words, float seconds)
        {
            Words = Hero.Calls(words);
            caption.Write(speaker, Words);
            left = seconds;
        }

        void Update()
        {
            left -= Time.deltaTime;
            if (left <= 0f) Words = "";
            all.alpha = Mathf.MoveTowards(all.alpha, left > 0f && !Quiet ? 1f : 0f, FadePerSecond * Time.deltaTime);
        }
    }
}
