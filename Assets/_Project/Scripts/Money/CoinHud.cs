using UnityEngine;

namespace Drawdown
{
    /// <summary>How many coins she has, in the upper corner.</summary>
    public class CoinHud : MonoBehaviour
    {
        const float Settles = 5f, Counts = 40f, Grows = 0.35f; // shares a second, coins a second

        [SerializeField] Purse purse;
        [SerializeField] RectTransform panel, sign;
        [SerializeField] HandLettering number;
        [SerializeField] float gap = 16f;

        float shown = -1f, jump;

        public string Words => number.Words;

        void Awake()
        {
            purse.Changed += _ => jump = 1f;
        }

        void LateUpdate()
        {
            float dt = Menu.Passing;
            shown = shown < 0f ? purse.Coins : Mathf.MoveTowards(shown, purse.Coins, Mathf.Max(Counts, Mathf.Abs(purse.Coins - shown) * 4f) * dt);
            jump = Mathf.MoveTowards(jump, 0f, Settles * dt);
            number.Words = Mathf.RoundToInt(shown).ToString();
            sign.anchoredPosition = new Vector2(panel.sizeDelta.x * 0.5f - number.Width - gap - sign.sizeDelta.x * 0.5f, 0f);
            sign.localScale = Vector3.one * (1f + Grows * jump * jump);
        }
    }
}
