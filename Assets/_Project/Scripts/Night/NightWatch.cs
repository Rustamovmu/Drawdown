using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>In the corner of the screen: the clock she carries, what time it is, and which of the six lamps still burn.</summary>
    public class NightWatch : MonoBehaviour
    {
        const float Beats = 5f; // a wind-up clock moves on five times a second
        const float Fades = 4f; // like everything else on the screen

        [SerializeField] CanvasGroup all;
        [SerializeField] RectTransform hour, minute;
        [SerializeField] HandLettering words, round;
        [SerializeField] HandLettering[] numbers = new HandLettering[NightPlan.Keys];
        [SerializeField] Color burning = Color.yellow, done = Color.grey;

        public string Words => words.Words;
        public bool Shown { get; set; }
        /// <summary>She is looking at something that needs the whole screen, a map for instance.</summary>
        public bool Quiet { get; set; }

        void Awake() => all.alpha = 0f;
        void Update() => all.alpha = Mathf.MoveTowards(all.alpha, Shown && !Quiet ? 1f : 0f, Menu.Passing * Fades);

        public void Show(float at, int rounds, IReadOnlyList<KeyPost> posts)
        {
            float hours = Hours.Angle(at);
            hour.localRotation = Quaternion.Euler(0f, 0f, -hours);
            minute.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Floor(hours * 12f * Beats) / Beats);
            words.Words = Hours.Say(at);
            round.Words = rounds > 1 ? "ROUND " + rounds : "";
            for (int i = 0; i < numbers.Length && i < posts.Count; i++) numbers[i].color = posts[i].Lit ? burning : done;
        }
    }
}
