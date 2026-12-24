using UnityEngine;

namespace Drawdown
{
    /// <summary>A lamp that fails now and then. Whatever else sets how bright it is comes before this, and this only takes away from it.</summary>
    [RequireComponent(typeof(Light)), DefaultExecutionOrder(60)]
    public class BadContact : MonoBehaviour
    {
        const float Rests = 0.045f;
        static readonly Vector2 Works = new Vector2(1.2f, 7f), Fails = new Vector2(0.15f, 1.1f);

        Light lamp;
        float full, given, left, step, level = 1f;
        bool failing;

        void Awake()
        {
            lamp = GetComponent<Light>();
            full = given = lamp.intensity;
            left = Random.Range(Works.x, Works.y * 0.5f);
        }

        void Update()
        {
            if (lamp.intensity != given) full = lamp.intensity;
            left -= Time.deltaTime;
            step -= Time.deltaTime;
            if (left <= 0f)
            {
                failing = !failing;
                left = failing ? Random.Range(Fails.x, Fails.y) : Random.Range(Works.x, Works.y);
                level = failing ? 0.05f : 1f;
                step = Rests;
            }
            else if (failing && step <= 0f)
            {
                step = Rests * Random.Range(1f, 4f);
                level = Random.value < 0.45f ? 0.05f : Random.Range(0.2f, 0.9f);
            }
            lamp.intensity = given = full * level;
        }
    }
}
