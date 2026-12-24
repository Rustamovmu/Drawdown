using UnityEngine;

namespace Drawdown
{
    /// <summary>A lamp that warns: half the time on, half the time off. Whoever else sets its light comes first.</summary>
    [RequireComponent(typeof(Light)), DefaultExecutionOrder(60)]
    public class Blinks : MonoBehaviour
    {
        [SerializeField] GameObject bulb;
        [SerializeField] float round = 1.4f, at;

        Light lamp;

        public void Configure(GameObject theBulb, float seconds, float startsAt)
        {
            bulb = theBulb;
            round = seconds;
            at = startsAt;
        }

        void Awake() => lamp = GetComponent<Light>();
        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            at = Mathf.Repeat(at + deltaTime / round, 1f);
            bool on = at < 0.5f;
            if (!on) lamp.intensity = 0f; // how bright it is otherwise, and whether it is there at all, is not ours
            if (bulb != null && bulb.activeSelf != on) bulb.SetActive(on);
        }
    }
}
