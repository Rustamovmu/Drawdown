using UnityEngine;

namespace Drawdown
{
    /// <summary>Says at the bottom of the screen which key gets her into a car, and for a while how to drive it.</summary>
    public class RideHud : MonoBehaviour
    {
        const float Explains = 9f, FadePerSecond = 4f;

        [SerializeField] Rider rider;
        [SerializeField] Handy handy;
        [SerializeField] CanvasGroup all;
        [SerializeField] HandLettering[] keys = new HandLettering[3];
        [SerializeField] HandLettering[] hints = new HandLettering[3];

        Vehicle last;
        float since;

        /// <summary>What it says now, on one line.</summary>
        public string Words { get; private set; } = "";

        void LateUpdate()
        {
            Vehicle riding = rider.Riding, near = rider.Near;
            since = riding != last ? 0f : since + Time.deltaTime;
            last = riding;
            if (Fingers.On) Say(); // there are buttons for all of it
            else if (riding is Rowboat && since < Explains) Say(("W", "ROW SOFTLY"), ("SHIFT", "ROW HARD"), ("E", "GET OUT"));
            else if (riding != null && since < Explains) Say(("E", riding.Astride ? "GET OFF" : "GET OUT"), (riding.Astride ? "SHIFT" : "SPACE", riding.Astride ? "PEDAL HARD" : "HANDBRAKE"), ("Q", riding.Astride ? "BELL" : "HORN"));
            else if (riding == null && near != null && (handy == null || handy.Near == null)) Say(("E", near.Astride ? "GET ON" : "GET IN"));
            else Say();
        }

        void Say(params (string key, string hint)[] rows)
        {
            bool any = rows.Length > 0;
            all.alpha = Mathf.MoveTowards(all.alpha, any ? 1f : 0f, FadePerSecond * Time.deltaTime);
            Words = "";
            foreach (var (key, hint) in rows) Words += key + " " + hint + "  ";
            if (!any && all.alpha > 0f) return; // the words stay while they fade
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i].Words = i < rows.Length ? rows[i].key : "";
                hints[i].Words = i < rows.Length ? rows[i].hint : "";
            }
        }
    }
}
