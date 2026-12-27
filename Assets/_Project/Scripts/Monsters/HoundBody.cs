using UnityEngine;

namespace Drawdown
{
    /// <summary>What one sees and hears of a drowned dog.</summary>
    [RequireComponent(typeof(Animator))]
    public class HoundBody : MonoBehaviour
    {
        /// <summary>The same numbers as in its animator.</summary>
        public enum Move { Stands, Howls, Walks, Runs, Crouches, Leaps, Holds, Sprawls, Dies }

        const float StepWalking = 0.62f, Lopes = 1.4f, Gallops = 2.2f;      // metres for one round of its legs
        const float RunsFrom = 1.5f, Slow = 3.9f, Fast = 7.6f;             // metres a second
        const float LeansBy = 0.035f, LeansAtMost = 16f, Comes = 9f;
        const float GrowlsAtMost = 0.55f, Quick = 3f, GoesOut = 0.6f;      // seconds until its eyes give no light back any more

        static readonly int MoveNumber = Animator.StringToHash("Mood"), StrideValue = Animator.StringToHash("Stride"), ShareValue = Animator.StringToHash("Share"), Glow = Shader.PropertyToID("_Glow");

        [SerializeField] Hound mind;
        [SerializeField] Pack pack;
        [SerializeField] SkinnedMeshRenderer skin;
        [SerializeField] AudioSource voice, throat, paws;
        [SerializeField] AudioClip[] leaps = new AudioClip[0];
        [SerializeField] AudioClip worries, yelps, dies, falls;

        Animator moves;
        Hound.Mood last;
        Vector3 was;
        float stride, lean, yaw, shine, shines;
        int blows, eyes;
        MaterialPropertyBlock paint;
        readonly Slope slope = new Slope(0.34f, 0.15f);

        public SkinnedMeshRenderer Skin => skin;
        public Move Does { get; private set; }

        void Awake()
        {
            moves = GetComponent<Animator>();
            paint = new MaterialPropertyBlock();
            eyes = System.Array.FindIndex(skin.sharedMaterials, m => m.name == "Hound_Eyes");
            shine = shines = skin.sharedMaterials[eyes].GetFloat(Glow);
        }

        void OnEnable()
        {
            last = Hound.Mood.Away;
            was = mind.transform.position;
            yaw = mind.transform.eulerAngles.y;
            stride = Mathf.Repeat(transform.GetInstanceID() * 0.137f, 1f);
            lean = 0f;
            slope.Forget();
            blows = mind.Blows;
            throat.volume = paws.volume = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (mind.Now != last) Turn(mind.Now);
            if (blows != mind.Blows)
            {
                blows = mind.Blows;
                if (!mind.Dead) Say(yelps, 0.9f);
            }

            Vector3 at = mind.transform.position;
            float went = Footpath.Flat(at - was).magnitude, pace = Mathf.Min(mind.Speed, went / dt);
            was = at;
            bool goes = mind.Now == Hound.Mood.Running || mind.Now == Hound.Mood.Circling;
            stride = Mathf.Repeat(stride + went / (pace < RunsFrom ? StepWalking : Mathf.Lerp(Lopes, Gallops, Mathf.InverseLerp(Slow, Fast, pace))), 1f);
            Does = What(pace);
            moves.SetInteger(MoveNumber, (int)Does);
            moves.SetFloat(StrideValue, stride);
            moves.SetFloat(ShareValue, mind.Share);

            if (mind.Dead && shine > 0f)
            {
                shine = Mathf.MoveTowards(shine, 0f, shines / GoesOut * dt);
                paint.SetFloat(Glow, shine);
                skin.SetPropertyBlock(paint, eyes);
            }

            // Into the bend, like anything that runs on four legs.
            float turned = Mathf.DeltaAngle(yaw, mind.transform.eulerAngles.y) / dt;
            yaw = mind.transform.eulerAngles.y;
            lean = Mathf.Lerp(lean, goes ? Mathf.Clamp(-turned * pace * LeansBy * 0.2f, -LeansAtMost, LeansAtMost) : 0f, 1f - Mathf.Exp(-Comes * dt));
            transform.localPosition = Vector3.up * mind.Height;
            transform.localRotation = slope.Under(mind.transform, Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer), dt) * Quaternion.Euler(0f, 0f, lean);

            bool near = pack != null && pack.Now == Pack.Mood.Hunting && !mind.Dead && mind.Now != Hound.Mood.Sprawled;
            Loop(throat, near ? GrowlsAtMost * (mind.Now == Hound.Mood.Crouching ? 1.5f : 1f) : 0f, dt);
            Loop(paws, goes ? Mathf.Clamp01(pace / Fast) : 0f, dt);
            paws.pitch = Mathf.Lerp(0.82f, 1.15f, Mathf.InverseLerp(Slow, Fast, pace));
        }

        Move What(float pace)
        {
            switch (mind.Now)
            {
                case Hound.Mood.Crouching: return Move.Crouches;
                case Hound.Mood.Leaping: return Move.Leaps;
                case Hound.Mood.Holding: return Move.Holds;
                case Hound.Mood.Sprawled: return Move.Sprawls;
                case Hound.Mood.Dead: return Move.Dies;
            }
            if (pack != null && pack.Now == Pack.Mood.Howling) return Move.Howls;
            return pace > RunsFrom ? Move.Runs : pace > 0.15f ? Move.Walks : Move.Stands;
        }

        void Turn(Hound.Mood now)
        {
            last = now;
            switch (now)
            {
                case Hound.Mood.Crouching:
                    Say(leaps[Random.Range(0, leaps.Length)], 1f); // it growls, and barks as it leaves the ground
                    break;
                case Hound.Mood.Holding:
                    Say(worries, 1f);
                    break;
                case Hound.Mood.Sprawled:
                    voice.PlayOneShot(falls, 0.8f);
                    break;
                case Hound.Mood.Dead:
                    Say(dies, 1f);
                    voice.PlayOneShot(falls, 0.7f);
                    break;
            }
        }

        void Say(AudioClip what, float volume)
        {
            voice.Stop();
            voice.pitch = Random.Range(0.92f, 1.05f);
            voice.PlayOneShot(what, volume);
        }

        static void Loop(AudioSource source, float volume, float dt)
        {
            source.volume = Mathf.MoveTowards(source.volume, volume, Quick * dt);
            if (source.volume > 0f && !source.isPlaying)
            {
                source.time = Random.Range(0f, source.clip.length * 0.9f);
                source.Play();
            }
            else if (source.volume <= 0f && source.isPlaying) source.Stop();
        }
    }
}
