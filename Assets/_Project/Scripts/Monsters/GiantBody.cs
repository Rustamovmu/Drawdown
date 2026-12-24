using UnityEngine;

namespace Drawdown
{
    /// <summary>What one sees, hears and feels of the hill behind Holt's cabin.</summary>
    [RequireComponent(typeof(Animator))]
    public class GiantBody : MonoBehaviour
    {
        const float Felt = 55f;

        static readonly int StrideValue = Animator.StringToHash("Stride");
        static readonly int ProgressValue = Animator.StringToHash("Progress");
        static readonly int PaceValue = Animator.StringToHash("Pace");
        static readonly int MoodNumber = Animator.StringToHash("Mood");
        static readonly int Own = Shader.PropertyToID("_Own");

        [SerializeField] MossGiant mind;
        [SerializeField] SkinnedMeshRenderer body;
        [SerializeField] AudioSource breath, voice, feet;
        [SerializeField] AudioClip rise, call, smash;
        [SerializeField] AudioClip[] steps = new AudioClip[0], stirs = new AudioClip[0];
        [SerializeField] ParticleSystem dust;
        [Tooltip("Firs and ferns that have grown on its back.")]
        [SerializeField] MeshRenderer[] plants = new MeshRenderer[0];
        [Tooltip("How deep it has sunk into the ground while it lies there.")]
        [SerializeField] float sunk = 1.7f;
        [SerializeField] Transform chest;

        Animator moves;
        MossGiant.Mood last;
        float untilStir, untilCrumble, pace;

        void Awake()
        {
            moves = GetComponent<Animator>();
            mind.FootFell += Tread;
            mind.Smashed += Smash;
            Lie(1f);
            var paint = new MaterialPropertyBlock();
            for (int i = 0; i < plants.Length; i++)
            {
                paint.SetFloat(Own, 0.08f + 0.85f * i / plants.Length); // or their green would change with every step it takes
                plants[i].SetPropertyBlock(paint);
            }
        }

        void OnDestroy()
        {
            if (mind == null) return;
            mind.FootFell -= Tread;
            mind.Smashed -= Smash;
        }

        void Lie(float lying)
        {
            body.SetBlendShapeWeight(0, 100f * lying);
            transform.localPosition = new Vector3(0f, -sunk * lying, 0f);
        }

        void Update()
        {
            MossGiant.Mood mood = mind.State;
            pace = Mathf.Lerp(pace, Mathf.Clamp01(mind.Speed / 1.2f), 1f - Mathf.Exp(-5f * Time.deltaTime));
            moves.SetInteger(MoodNumber, (int)mood);
            moves.SetFloat(StrideValue, mind.Stride);
            moves.SetFloat(ProgressValue, mind.Progress);
            moves.SetFloat(PaceValue, pace);
            Lie(mood <= MossGiant.Mood.Stirring ? 1f : mood == MossGiant.Mood.Rising ? 1f - Mathf.SmoothStep(0f, 1f, mind.Progress * 1.6f)
                : mood == MossGiant.Mood.LyingDown ? Mathf.SmoothStep(0f, 1f, mind.Progress * 1.6f - 0.6f) : 0f);

            breath.volume = Mathf.MoveTowards(breath.volume, mood == MossGiant.Mood.Sleeping ? 0.8f : mood == MossGiant.Mood.Stirring ? 0.25f : 0.5f, 0.6f * Time.deltaTime);
            if (mood != last)
            {
                if (mood == MossGiant.Mood.Rising) voice.PlayOneShot(rise);
                else if (mood == MossGiant.Mood.Listening) voice.PlayOneShot(call, 0.7f);
                last = mood;
            }
            untilStir -= Time.deltaTime;
            if (mood == MossGiant.Mood.Stirring && untilStir <= 0f)
            {
                untilStir = Random.Range(2.6f, 4.4f);
                voice.PlayOneShot(stirs[Random.Range(0, stirs.Length)]);
                Tremor.Shake(transform.position, 0.35f, 30f);
                Crumble(14, 0.7f);
            }
            if (mood != MossGiant.Mood.Rising && mood != MossGiant.Mood.LyingDown) return;
            untilCrumble -= Time.deltaTime;
            if (untilCrumble > 0f) return;
            untilCrumble = 0.11f;
            Tremor.Shake(transform.position, 0.45f, Felt);
            Crumble(5, 1f);
        }

        /// <summary>What has lain on it for years comes down.</summary>
        void Crumble(int many, float size)
        {
            for (int i = 0; i < many; i++)
            {
                Vector3 from = chest.position + Vector3.Scale(Random.insideUnitSphere, new Vector3(2.8f, 1.2f, 2.8f));
                Puff(from, Vector3.down * Random.Range(0.5f, 2f) + Random.insideUnitSphere * 0.5f, Random.Range(0.4f, 1.3f) * size, Random.Range(1f, 2.4f));
            }
        }

        void Tread(Vector3 at)
        {
            feet.transform.position = at;
            feet.pitch = Random.Range(0.92f, 1.06f);
            feet.PlayOneShot(steps[Random.Range(0, steps.Length)]);
            Tremor.Shake(at, 0.8f, Felt);
            Ring(at, 12, 1.2f, 1.5f);
        }

        void Smash(Vector3 at)
        {
            feet.transform.position = at;
            feet.pitch = 1f;
            feet.PlayOneShot(smash);
            Tremor.Shake(at, 1.6f, Felt * 1.4f);
            Ring(at, 30, 1.8f, 3.4f);
        }

        void Ring(Vector3 at, int many, float size, float speed)
        {
            for (int i = 0; i < many; i++)
            {
                Vector3 out_ = Quaternion.Euler(0f, i * 360f / many + Random.Range(-9f, 9f), 0f) * Vector3.forward;
                Puff(at + out_ * 0.8f + Vector3.up * 0.15f, out_ * Random.Range(0.5f, 1f) * speed + Vector3.up * Random.Range(0.1f, 0.9f), Random.Range(0.5f, 1f) * size, Random.Range(1f, 2.6f));
            }
        }

        void Puff(Vector3 at, Vector3 velocity, float size, float seconds) => dust.Emit(new ParticleSystem.EmitParams
        {
            position = at, velocity = velocity, startSize = size, startLifetime = seconds, rotation = Random.Range(0f, 360f)
        }, 1);
    }
}
