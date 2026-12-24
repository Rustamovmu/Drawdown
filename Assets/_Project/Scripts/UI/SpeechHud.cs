using UnityEngine;

namespace Drawdown
{
    /// <summary>What somebody says to Wren, written at the bottom of the screen.</summary>
    public class SpeechHud : MonoBehaviour
    {
        const float FadePerSecond = 4f, Shortest = 2.6f, EachLetter = 0.075f;

        [SerializeField] CanvasGroup all;
        [SerializeField] HandLettering who, what;

        float left;

        public string Words { get; private set; } = "";

        void OnEnable() => Townsperson.Said += Show;
        void OnDisable() => Townsperson.Said -= Show;

        public void Show(Townsperson person, string words)
        {
            Words = "";
            who.Words = person.CalledBy;
            what.Words = Words = words;
            left = Shortest + words.Length * EachLetter;
        }

        void Update()
        {
            left -= Time.deltaTime;
            if (left <= 0f) Words = "";
            all.alpha = Mathf.MoveTowards(all.alpha, left > 0f ? 1f : 0f, FadePerSecond * Time.deltaTime);
        }
    }
}
