using UnityEngine;

namespace Drawdown
{
    /// <summary>What a car or a bicycle sounds like: the engine, the tyres, the doors, the horn or the bell, and whatever it runs into.</summary>
    [RequireComponent(typeof(Vehicle))]
    public class VehicleSounds : MonoBehaviour
    {
        const float FullRoadAt = 22f, FullWheelsAt = 7f;

        [SerializeField] AudioSource engine, road, skid, scrape, once;
        [SerializeField] AudioClip start, open, close, warning;

        Vehicle vehicle;
        Car car;
        Bicycle bicycle;
        bool occupied;
        float running;

        void Awake()
        {
            vehicle = GetComponent<Vehicle>();
            car = vehicle as Car;
            bicycle = vehicle as Bicycle;
            vehicle.Warned += Warn;
            if (car != null) car.Crashed += Crash;
        }

        void OnDestroy()
        {
            vehicle.Warned -= Warn;
            if (car != null) car.Crashed -= Crash;
        }

        void OnDisable()
        {
            foreach (var source in new[] { engine, road, skid, scrape }) if (source != null) source.Stop();
        }

        void Warn() => Once(warning, 1f);
        void Crash(AudioClip clip, float hard) => Once(clip, Mathf.Lerp(0.3f, 1f, hard));

        void Once(AudioClip clip, float volume)
        {
            if (clip != null) once.PlayOneShot(clip, volume);
        }

        void Update()
        {
            if (occupied != vehicle.Occupied)
            {
                occupied = vehicle.Occupied;
                Once(occupied ? open : close, 0.7f);
                if (occupied) Once(start, 0.8f);
                running = 0f;
            }
            float pace = Mathf.Abs(vehicle.Speed);
            if (car != null)
            {
                running = Mathf.MoveTowards(running, occupied ? 1f : 0f, Time.deltaTime * (occupied ? 0.9f : 3f)); // it takes a moment to catch
                Loop(engine, running * Mathf.Lerp(0.42f, 0.95f, car.Effort), Mathf.Lerp(0.72f, 1.75f, car.Revs));
                Loop(road, Mathf.Clamp01(pace / FullRoadAt) * 0.6f, Mathf.Lerp(0.75f, 1.2f, pace / FullRoadAt));
                bool hard = car.Underneath == Surface.Road || car.Underneath == Surface.Wood;
                Loop(skid, hard ? car.Sliding * 0.7f : 0f, Mathf.Lerp(0.8f, 1.05f, car.Sliding));
                Loop(scrape, car.Scraping * 0.6f, Mathf.Lerp(0.75f, 1.15f, car.Scraping));
            }
            else
            {
                Loop(road, Mathf.Clamp01(pace / FullWheelsAt) * 0.55f, Mathf.Lerp(0.7f, 1.2f, pace / 9f));
                // The hub only ticks while she lets it roll.
                Loop(engine, pace > 0.6f && bicycle.Pushing <= 0f ? 0.4f : 0f, Mathf.Lerp(0.5f, 1.35f, pace / 9f));
            }
        }

        static void Loop(AudioSource source, float volume, float pitch)
        {
            if (source == null) return;
            source.volume = Mathf.MoveTowards(source.volume, volume, 3f * Time.deltaTime);
            source.pitch = pitch;
            bool heard = source.volume > 0.004f;
            if (heard && !source.isPlaying) source.Play();
            else if (!heard && source.isPlaying) source.Stop();
        }
    }
}
