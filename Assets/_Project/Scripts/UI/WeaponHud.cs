using UnityEngine;

namespace Drawdown
{
    /// <summary>What she could pick up, what is left in the gun, and where she aims. Nothing of it is there when it is not needed.</summary>
    public class WeaponHud : MonoBehaviour
    {
        const float FadePerSecond = 6f, TellsFor = 3f, ExplainsFor = 12f, BeforeTheWords = 80f, RemindsFor = 25f;
        const float Waits = 0.7f; // how clear the sight is while the gun is down
        const float ReddensBy = 20f, Within = 30f; // shares a second; metres: what is further away she has to see herself

        [SerializeField] Armed armed;
        [SerializeField] Handy handy;
        [SerializeField] Wounds wounds;
        [SerializeField] Struggle struggle;
        [SerializeField] CanvasGroup prompt, hand, aim;
        [SerializeField] HandLettering promptKey, promptWords, label, spare;
        [SerializeField] RoundsDrawn rounds;
        [SerializeField] AimMark mark;
        [SerializeField] Color wouldHit = new Color32(0xE2, 0x4B, 0x33, 0xFF);
        [SerializeField] HandLettering[] keys = new HandLettering[4], hints = new HandLettering[4];

        float told = 99f, drawn = 99f, reminded;
        bool everDrawn;
        Rider rider;
        Color usual;
        string news = "";

        /// <summary>What it says in the middle of the screen now.</summary>
        public string Words { get; private set; } = "";

        void Awake()
        {
            rider = armed.GetComponent<Rider>();
            usual = mark.color;
            armed.Took += found =>
            {
                news = found.OnlyRounds ? found.Label : found.Label.Substring(4);
                told = 0f;
            };
            armed.Drawn += _ =>
            {
                drawn = 0f;
                everDrawn = true;
            };
            Bandage.Took += Keep;
            Supplies.Took += Stock;
        }

        void OnDestroy()
        {
            Bandage.Took -= Keep;
            Supplies.Took -= Stock;
        }

        void Stock(Supplies _)
        {
            news = "ROUNDS FOR EVERY GUN";
            told = 0f;
        }

        void Keep(Bandage _)
        {
            news = wounds.Bandages == 1 ? "A BANDAGE" : wounds.Bandages + " BANDAGES";
            told = 0f;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            told += dt;
            drawn += dt;
            Found near = armed.Near;
            Usable story = handy != null ? handy.Near : null;
            (string key, string words) = Says(story, near);
            Words = words;
            if (Words != "")
            {
                promptWords.Words = Words;
                promptKey.Words = Fingers.On ? "" : key;
                promptKey.rectTransform.anchoredPosition = new Vector2(-promptWords.Width * 0.5f - BeforeTheWords, 0f);
                promptWords.rectTransform.anchoredPosition = new Vector2(Fingers.On ? -promptWords.Width * 0.5f : 0f, 0f); // they end where the button begins
            }
            Fade(prompt, Words != "");

            Weapon weapon = armed.InHand;
            Fade(hand, weapon != null);
            // Before she shoots it is already there, a little paler. Where it would go is no secret.
            bool gun = weapon != null && !weapon.Can.Swings && rider.Riding == null && !armed.Loading;
            Fade(aim, armed.Lowered ? 0f : armed.Levelled && armed.Raise > 0.6f ? 1f : gun ? Waits : 0f);
            mark.Gap = Mathf.Lerp(mark.Gap, (weapon != null ? 5f + weapon.Can.Spread * 7f : 6f) + 26f * Mathf.Exp(-armed.SinceShot * 6f), 1f - Mathf.Exp(-22f * dt));
            bool hits = armed.OnTarget && Vector3.Distance(armed.Mark, armed.transform.position) < Within;
            mark.color = Color.Lerp(mark.color, hits ? wouldHit : usual, 1f - Mathf.Exp(-ReddensBy * dt));
            if (weapon == null) return;
            label.Words = weapon.Can.Label;
            rounds.Show(weapon.Can.Pellets > 1 ? Weapon.Kind.Shotgun : weapon.Is, weapon.Loaded, weapon.Can.Holds);
            spare.Words = weapon.Can.Swings ? "" : weapon.Can.Holds > RoundsDrawn.Most ? weapon.Loaded + " OF " + weapon.Can.Holds : weapon.Endless ? "NO LIMIT" : weapon.Spare > 0 ? "AND " + weapon.Spare : "NO MORE";

            bool explains = drawn < ExplainsFor;
            Show(0, explains ? "RIGHT" : "", weapon.Can.Swings ? "RAISE IT" : "AIM");
            Show(1, weapon.NeedsRounds ? "R" : "", armed.Loading ? "LOADING" : "LOAD");
            Show(2, explains ? "1 2" : "", "CHANGE");
            Show(3, "X", "PUT AWAY");
        }

        (string, string) Says(Usable story, Found near)
        {
            if (struggle.Held) return ("SPACE", "KICK IT OFF");
            if (wounds.Binding >= 0f) return ("", "HOLD STILL");
            if (story != null) return ("E", story.Words);
            if (near != null) return ("E", "TAKE " + near.Label);
            if (Fingers.On && rider.Riding == null && rider.Near != null) return ("", rider.Near.Astride ? "GET ON" : "GET IN");
            if (told < TellsFor) return ("", news);
            if (wounds.Level > 0 && wounds.Bandages > 0) return ("H", "BIND IT UP");
            return !Fingers.On && Reminds() ? ("X", "DRAW YOUR PISTOL") : ("", "");
        }

        /// <summary>For the first half minute, as long as she has never had it in her hand.</summary>
        bool Reminds()
        {
            if (everDrawn || reminded > RemindsFor || System.Array.Find(armed.Rack, w => w.Is == Weapon.Kind.Pistol && w.Hers) == null) return false;
            reminded += Time.deltaTime;
            return true;
        }

        void Show(int row, string key, string hint)
        {
            if (Fingers.On) key = "";
            keys[row].Words = key;
            hints[row].Words = key == "" ? "" : hint;
        }

        static void Fade(CanvasGroup group, bool visible) => Fade(group, visible ? 1f : 0f);
        static void Fade(CanvasGroup group, float to) => group.alpha = Mathf.MoveTowards(group.alpha, to, FadePerSecond * Time.deltaTime);
    }
}
