using UnityEngine;

namespace Drawdown
{
    /// <summary>What she hunts: its name and how far it is, what it has left in it while she fights it, and what she has from it when it falls.</summary>
    public class HuntHud : MonoBehaviour
    {
        const float Fades = 3f, Told = 9f, Stays = 7f, Runs = 0.9f; // shares a second, seconds, seconds, shares of the bar a second
        const int Steps = 5; // metres

        [SerializeField] Hunt hunt;
        [SerializeField] CanvasGroup corner, fight, over;
        [SerializeField] HandLettering number, level, where;
        [SerializeField] HandLettering called, how;
        [SerializeField] RectTransform bar, filled;
        [SerializeField] HandLettering won, reward;
        [SerializeField] AudioSource voice;
        [SerializeField] AudioClip comes, falls;

        float told, stays, shown = 1f;

        public string Words => number.Words + ", " + level.Words + " " + where.Words;
        /// <summary>What stands in the corner. Three short rows, because on a tablet somebody speaks right beside them.</summary>
        public static string[] Rows(int number, HuntLadder.Rung next, bool isOut, int metres) => new[] { "LEVEL " + number, next.Name, (isOut ? "IT IS OUT" : next.Where) + ", " + metres + " M" };
        public string Called => called.Words;
        public string Says => won.Words + " " + reward.Words;
        /// <summary>How much of the bar is filled.</summary>
        public float Bar => shown;
        public float CornerShown => corner.alpha;
        public float FightShown => fight.alpha;
        public float OverShown => over.alpha;

        void Awake()
        {
            hunt.Began += Comes;
            hunt.Won += Falls;
            corner.alpha = fight.alpha = over.alpha = 0f;
        }

        void OnDestroy()
        {
            if (hunt != null)
            {
                hunt.Began -= Comes;
                hunt.Won -= Falls;
            }
            MapPage.Hunted = null;
        }

        void Comes(HuntLadder.Rung rung)
        {
            called.Words = rung.Name;
            how.Words = rung.How;
            told = Told;
            shown = 1f;
            voice.PlayOneShot(comes, 0.8f);
        }

        void Falls(HuntLadder.Rung rung)
        {
            bool last = hunt.Done;
            won.Words = last ? "THE LAMPLIGHTER IS DEAD" : "LEVEL " + hunt.Level;
            reward.Words = last ? "NOTHING WALKS IN HIS COAT ANY MORE." : rung.Name + (rung.Name.EndsWith("S") || rung.Count > 1 ? " HAVE FALLEN. " : " HAS FALLEN. ") + "THE " + Weapon.Of(rung.Reward).Label + " IS YOURS.";
            stays = Stays;
            shown = 0f;
            voice.PlayOneShot(falls, 1f);
        }

        void LateUpdate()
        {
            float dt = Menu.Passing;
            told -= dt;
            stays -= dt;
            bool open = hunt.Open && !hunt.Done;
            MapPage.Hunted = open ? hunt.Where : (Vector3?)null;
            if (open)
            {
                string[] rows = Rows(hunt.Level + 1, hunt.Next, hunt.Out, Mathf.RoundToInt(hunt.Away / Steps) * Steps);
                number.Words = rows[0];
                level.Words = rows[1];
                where.Words = rows[2];
            }
            bool fights = open && hunt.Fighting;
            if (fights)
            {
                shown = Mathf.MoveTowards(shown, hunt.Left, Runs * dt);
                filled.sizeDelta = new Vector2(bar.sizeDelta.x * shown, filled.sizeDelta.y);
            }
            how.enabled = told > 0f;
            Fade(corner, open && !fights && stays <= 0f, dt);
            Fade(fight, fights, dt);
            Fade(over, stays > 0f, dt);
        }

        static void Fade(CanvasGroup it, bool there, float dt) => it.alpha = Mathf.MoveTowards(it.alpha, there ? 1f : 0f, Fades * dt);
    }
}
