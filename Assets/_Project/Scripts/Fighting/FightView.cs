using UnityEngine;

namespace Drawdown
{
    /// <summary>What one hears and sees when she jumps, strikes, is hurt and binds herself up.</summary>
    [RequireComponent(typeof(Fists), typeof(Wounds), typeof(Struggle))]
    public class FightView : MonoBehaviour
    {
        const float Jolt = 0.22f, Knock = 0.7f, Close = 9f;     // how hard the picture shakes, and how far away that is felt
        const float ClothEvery = 0.55f;

        [SerializeField] AudioSource body, mouth, blows;
        [SerializeField] AudioClip[] punches = new AudioClip[0], kicks = new AudioClip[0], falls = new AudioClip[0], cloth = new AudioClip[0], stabs = new AudioClip[0], gasps = new AudioClip[0], swings = new AudioClip[0];
        [SerializeField] AudioClip roll, bandage, relief;
        [SerializeField] ParticleSystem splash;

        PlayerMotor motor;
        Fists fists;
        Wounds wounds;
        Struggle struggle;
        Armed armed;
        Rider rider;
        int level;
        bool binding;
        float untilCloth;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            fists = GetComponent<Fists>();
            wounds = GetComponent<Wounds>();
            struggle = GetComponent<Struggle>();
            armed = GetComponent<Armed>();
            rider = GetComponent<Rider>();
            motor.Began += Begin;
            motor.Landed += ComeDown;
            fists.Threw += Throw;
            fists.Landed += Hit;
            wounds.Changed += Feel;
            wounds.Bound += Bind;
            struggle.Seized += Seize;
            struggle.Freed += Free;
            if (armed != null) armed.Landed += Cut;
        }

        void OnDestroy()
        {
            motor.Began -= Begin;
            motor.Landed -= ComeDown;
            fists.Threw -= Throw;
            fists.Landed -= Hit;
            wounds.Changed -= Feel;
            wounds.Bound -= Bind;
            struggle.Seized -= Seize;
            struggle.Freed -= Free;
            if (armed != null) armed.Landed -= Cut;
        }

        void Begin(PlayerMotor.Act act)
        {
            if (act == PlayerMotor.Act.Dodging) body.PlayOneShot(roll, 0.8f);
            else if (act == PlayerMotor.Act.Down)
            {
                Say(body, falls, 1f);
                Tremor.Shake(transform.position, Knock, Close);
            }
            else Say(body, cloth, 0.6f);
        }

        void ComeDown(float metres)
        {
            if (metres > 2.5f) Say(body, falls, Mathf.InverseLerp(1.5f, 6f, metres));
        }

        void Throw(Fists.Move move)
        {
            Say(body, swings, move == Fists.Move.Kick ? 0.55f : 0.35f);
            Say(body, cloth, 0.35f);
        }

        void Hit(Fists.Move move, Vector3 at, bool alive)
        {
            blows.transform.position = at;
            Say(blows, move == Fists.Move.Kick ? kicks : punches, alive ? 1f : 0.6f);
            Tremor.Shake(at, Jolt * (move == Fists.Move.Kick ? 1.5f : 1f), Close);
            if (alive) Splash(at, move == Fists.Move.Kick ? 9 : 5);
        }

        void Cut(Weapon weapon, RaycastHit hit)
        {
            if (!weapon.Can.Swings || hit.collider.GetComponentInParent<ITakesAHit>() == null) return;
            blows.transform.position = hit.point;
            if (weapon.Made == Weapon.Make.Sword && weapon.Report != null) Say(blows, weapon.Report.clips, 1f);
            else if (weapon.With == Means.Edge) Say(blows, stabs, 1f);
            Tremor.Shake(hit.point, Jolt * 1.6f, Close);
            Splash(hit.point, 10);
        }

        void Splash(Vector3 at, int drops)
        {
            Vector3 towards = Vector3.ProjectOnPlane(transform.position - at, Vector3.up).normalized;
            for (int i = 0; i < drops; i++)
                splash.Emit(new ParticleSystem.EmitParams
                {
                    position = at + Random.insideUnitSphere * 0.06f, velocity = towards * Random.Range(0.2f, 1.2f) + Vector3.up * Random.Range(0.3f, 1.8f) + Random.insideUnitSphere * 0.7f,
                    startSize = Random.Range(0.05f, 0.16f), startLifetime = Random.Range(0.35f, 0.8f), rotation = Random.Range(0f, 360f)
                }, 1);
        }

        void Feel(int now)
        {
            if (now > level && Time.timeSinceLevelLoad > 0.5f) Say(mouth, gasps, 1f, Hero.Voice);
            level = now;
        }

        void Bind(bool done)
        {
            if (done) mouth.PlayOneShot(relief, 0.7f);
        }

        void Seize()
        {
            Say(mouth, gasps, 1f, Hero.Voice);
            Tremor.Shake(transform.position, Knock, Close);
        }

        void Free()
        {
            Say(blows, kicks, 1f);
            Tremor.Shake(transform.position, Knock * 0.7f, Close);
        }

        void Update()
        {
            bool now = wounds.Binding >= 0f;
            if (now && !binding) body.PlayOneShot(bandage, 0.8f);
            binding = now;
            untilCloth -= Time.deltaTime;
            if (!struggle.Held || untilCloth > 0f) return;
            untilCloth = ClothEvery * Random.Range(0.7f, 1.2f);
            Say(body, cloth, 0.8f);
        }

        static void Say(AudioSource from, AudioClip[] takes, float loud, float high = 1f)
        {
            if (takes.Length == 0) return;
            from.pitch = Random.Range(0.93f, 1.07f) * high;
            from.PlayOneShot(takes[Random.Range(0, takes.Length)], loud);
        }
    }
}
