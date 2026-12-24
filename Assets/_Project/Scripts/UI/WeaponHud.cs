using UnityEngine;

namespace Drawdown
{
    /// <summary>What she could pick up, what is left in the gun, and where she aims. Nothing of it is there when it is not needed.</summary>
    public class WeaponHud : MonoBehaviour
    {
        const float FadePerSecond = 6f, TellsFor = 3f, ExplainsFor = 12f, BeforeTheWords = 40f;

        [SerializeField] Armed armed;
        [SerializeField] Handy handy;
        [SerializeField] CanvasGroup prompt, hand, aim;
        [SerializeField] HandLettering promptKey, promptWords, label, spare;
        [SerializeField] RoundsDrawn rounds;
        [SerializeField] AimMark mark;
        [SerializeField] HandLettering[] keys = new HandLettering[4], hints = new HandLettering[4];

        float told = 99f, drawn = 99f;
        string news = "";

        /// <summary>What it says in the middle of the screen now.</summary>
        public string Words { get; private set; } = "";

        void Awake()
        {
            armed.Took += found =>
            {
                news = found.OnlyRounds ? found.Label : found.Label.Substring(4);
                told = 0f;
            };
            armed.Drawn += _ => drawn = 0f;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            told += dt;
            drawn += dt;
            Found near = armed.Near;
            Usable story = handy != null ? handy.Near : null;
            Words = story != null ? story.Words : near != null ? "TAKE " + near.Label : told < TellsFor ? news : "";
            if (Words != "")
            {
                promptWords.Words = Words;
                promptKey.Words = near != null || story != null ? "E" : "";
                promptKey.rectTransform.anchoredPosition = new Vector2(-promptWords.Width * 0.5f - BeforeTheWords, 0f);
            }
            Fade(prompt, Words != "");

            Weapon weapon = armed.InHand;
            Fade(hand, weapon != null);
            Fade(aim, armed.Aiming && armed.Raise > 0.6f && !armed.Lowered);
            mark.Gap = Mathf.Lerp(mark.Gap, (weapon != null ? 5f + weapon.Can.Spread * 7f : 6f) + 26f * Mathf.Exp(-armed.SinceShot * 6f), 1f - Mathf.Exp(-22f * dt));
            if (weapon == null) return;
            label.Words = weapon.Can.Label;
            rounds.Show(weapon.Is, weapon.Loaded, weapon.Can.Holds);
            spare.Words = weapon.Can.Swings ? "" : weapon.Spare > 0 ? "AND " + weapon.Spare : "NO MORE";

            bool explains = drawn < ExplainsFor;
            Show(0, explains ? "RIGHT" : "", weapon.Can.Swings ? "RAISE IT" : "AIM");
            Show(1, weapon.NeedsRounds ? "R" : "", armed.Loading ? "LOADING" : "LOAD");
            Show(2, explains ? "1 2" : "", "CHANGE");
            Show(3, "X", "PUT AWAY");
        }

        void Show(int row, string key, string hint)
        {
            keys[row].Words = key;
            hints[row].Words = key == "" ? "" : hint;
        }

        static void Fade(CanvasGroup group, bool visible) => group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, FadePerSecond * Time.deltaTime);
    }
}
