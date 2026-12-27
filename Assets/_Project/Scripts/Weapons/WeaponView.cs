using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown
{
    /// <summary>What one sees and hears of a weapon: the flash, the smoke, a hole in a plank, the bolt, and brass on the road.</summary>
    [RequireComponent(typeof(Armed))]
    public class WeaponView : MonoBehaviour
    {
        const float FlashSeconds = 0.055f, Brightest = 9f;
        const int MostHoles = 40;
        const float BoltAfter = 0.34f, BrassAfterBolt = 0.75f, BrassAtOnce = 0.05f, BrassFalls = 0.55f;

        [SerializeField] AudioSource shots, hands, ground;
        [SerializeField] AudioClip bolt, slide, breech, dry;
        [SerializeField] AudioClip[] loads = new AudioClip[0], brass = new AudioClip[0], swings = new AudioClip[0];
        [SerializeField] Light flash;
        [SerializeField] ParticleSystem fire, smoke, dust, sparks, cases;
        [SerializeField] Material hole;
        [SerializeField] Mesh square;
        [SerializeField] Crossing crossing;

        readonly List<Transform> holes = new List<Transform>();
        readonly List<(float at, AudioSource from, AudioClip clip, float volume)> soon = new List<(float, AudioSource, AudioClip, float)>();
        Armed armed;
        float lit, caseIn = -1f;
        int nextHole;
        Weapon caseFrom;

        [Tooltip("What a flare lays on whatever it hits.")]
        [SerializeField] ParticleSystem flames;

        void Awake()
        {
            Burning.Flames = flames;
            armed = GetComponent<Armed>();
            flash.enabled = false;
            armed.Fired += Fire;
            armed.Landed += Hit;
            armed.Empty += _ => hands.PlayOneShot(dry);
            armed.Reloading += Load;
            armed.Drawn += _ => hands.PlayOneShot(loads[0], 0.5f);
            armed.Took += _ => hands.PlayOneShot(loads[loads.Length - 1], 0.8f);
        }

        /// <summary>How many shots have left their mark so far.</summary>
        public int Holes => holes.FindAll(h => h.gameObject.activeSelf).Count;

        void Fire(Weapon weapon, int take)
        {
            if (weapon.Can.Swings)
            {
                hands.pitch = Random.Range(0.92f, 1.08f);
                hands.PlayOneShot(swings[Random.Range(0, swings.Length)]);
                return;
            }
            shots.pitch = Random.Range(0.97f, 1.03f);
            shots.PlayOneShot(weapon.Report.clips[take]);
            lit = FlashSeconds;
            Vector3 at = weapon.Muzzle.position, way = weapon.Muzzle.forward;
            flash.transform.position = at + way * 0.55f + Vector3.up * 0.1f;
            float size = weapon.Is == Weapon.Kind.Shotgun ? 1.35f : weapon.Is == Weapon.Kind.Pistol ? 0.7f : 1f;
            for (int i = 0; i < 5; i++) Puff(fire, at + way * (0.02f + i * 0.055f) * size, way * 0.5f, (0.24f - i * 0.035f) * size, FlashSeconds, 1); // a tongue, not a star
            for (int i = 0; i < 6; i++) Puff(smoke, at + way * (0.05f + i * 0.09f) * size, way * Random.Range(0.5f, 2.2f) * size + Vector3.up * 0.18f + Random.insideUnitSphere * 0.2f, Random.Range(0.10f, 0.26f) * size, Random.Range(0.8f, 1.9f), 1);
            if (weapon.HasABolt)
            {
                Later(BoltAfter, hands, bolt, 0.8f);
                caseIn = BrassAfterBolt;
            }
            else if (weapon.Is != Weapon.Kind.Shotgun) caseIn = BrassAtOnce;
            caseFrom = weapon;
        }

        void Load(Weapon weapon)
        {
            float seconds = weapon.Can.Loads;
            Later(0.05f, hands, weapon.Is == Weapon.Kind.Shotgun ? breech : slide, 0.8f);
            int rounds = weapon.Is == Weapon.Kind.Pistol ? 1 : 2;
            for (int i = 0; i < rounds; i++) Later(seconds * (0.36f + 0.24f * i), hands, loads[i % loads.Length], 0.9f);
            Later(seconds * 0.86f, hands, weapon.Is == Weapon.Kind.Rifle ? bolt : slide, 0.7f);
            if (weapon.Is != Weapon.Kind.Shotgun) return;
            for (int i = weapon.Loaded; i < Mathf.Min(weapon.Can.Holds, weapon.Loaded + 6); i++) Later(0.6f + i * 0.09f, ground, brass[i % brass.Length], 0.6f);
        }

        void Later(float seconds, AudioSource from, AudioClip clip, float volume) => soon.Add((Time.time + seconds, from, clip, volume));

        void Hit(Weapon weapon, RaycastHit hit)
        {
            Surface surface = hit.collider.TryGetComponent(out SurfaceTag tag) ? tag.At(hit.point) : Surface.Wood;
            bool alive = hit.collider.GetComponentInParent<ITakesAHit>() != null, soft = surface == Surface.Grass || surface == Surface.Leaves || surface == Surface.Mud;
            float size = weapon.Can.Pellets > 1 ? 0.6f : 1f;
            for (int i = 0; i < (weapon.Can.Pellets > 1 ? 2 : 6); i++)
                Puff(dust, hit.point + hit.normal * 0.03f, hit.normal * Random.Range(0.4f, 2.2f) + Random.insideUnitSphere * 0.5f, Random.Range(0.07f, 0.24f) * size, Random.Range(0.4f, 1.2f), 1);
            if (!soft && !weapon.Can.Swings)
                for (int i = 0; i < 5; i++) Puff(sparks, hit.point, hit.normal * Random.Range(1f, 4f) + Random.insideUnitSphere * 2f, 0.018f, Random.Range(0.1f, 0.35f), 1);
            if (weapon.Can.Swings || alive || soft || hit.rigidbody != null || hit.collider.GetComponentInParent<Pane>() != null) return;
            Mark(hit);
        }

        void Mark(RaycastHit hit)
        {
            Transform mark;
            if (holes.Count < MostHoles)
            {
                mark = new GameObject("Hole", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                mark.GetComponent<MeshFilter>().sharedMesh = square;
                var part = mark.GetComponent<MeshRenderer>();
                part.sharedMaterial = hole;
                part.shadowCastingMode = ShadowCastingMode.Off;
                holes.Add(mark);
            }
            else mark = holes[nextHole++ % MostHoles];
            mark.gameObject.SetActive(true);
            mark.SetPositionAndRotation(hit.point + hit.normal * 0.004f, Quaternion.LookRotation(-hit.normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            mark.localScale = Vector3.one * Random.Range(0.035f, 0.05f);
        }

        static void Puff(ParticleSystem from, Vector3 at, Vector3 velocity, float size, float seconds, int count)
        {
            var one = new ParticleSystem.EmitParams { position = at, velocity = velocity, startSize = size, startLifetime = seconds, rotation = Random.Range(0f, 360f) };
            from.Emit(one, count);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            lit -= dt;
            flash.enabled = lit > 0f;
            flash.intensity = Brightest * Mathf.Clamp01(lit / FlashSeconds);
            for (int i = soon.Count - 1; i >= 0; i--)
            {
                if (Time.time < soon[i].at) continue;
                soon[i].from.PlayOneShot(soon[i].clip, soon[i].volume);
                soon.RemoveAt(i);
            }
            if (caseIn >= 0f && (caseIn -= dt) < 0f && caseFrom != null)
            {
                Transform it = caseFrom.transform;
                var one = new ParticleSystem.EmitParams { position = it.TransformPoint(new Vector3(0.03f, 0.05f, 0.12f)), velocity = it.right * Random.Range(1.4f, 2.1f) + Vector3.up * Random.Range(1.2f, 1.9f), rotation3D = Random.insideUnitSphere * 180f, angularVelocity3D = Random.insideUnitSphere * 900f };
                cases.Emit(one, 1);
                Later(BrassFalls, ground, brass[Random.Range(0, brass.Length)], 0.7f);
            }
            if (crossing != null && crossing.Underway)
                foreach (Transform mark in holes) mark.gameObject.SetActive(false); // the wall they were in is going away
        }

        void OnDestroy()
        {
            foreach (Transform mark in holes) if (mark != null) Destroy(mark.gameObject);
        }
    }
}
