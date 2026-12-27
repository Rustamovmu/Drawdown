using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown
{
    /// <summary>
    /// Hundreds of them on the wires. Whoever walks is let pass. At a loud step they all stop and look; at the next they scream,
    /// and everything that hunts comes to where the noise was, whoever made it. Nothing of them is an object: they are drawn all together.
    /// </summary>
    [ExecuteAlways]
    public class WireBirds : MonoBehaviour
    {
        public enum Mood { Sitting, Uneasy, Screaming, Settling, Gone }

        [Serializable]
        public class Flock
        {
            public Vector3[] perches = new Vector3[0];
        }

        /// <summary>One flock, and how it is just now.</summary>
        class Life
        {
            public Vector3 Middle, From, To, About;
            public float Reach, In, UntilScream, Rests;
            public Mood Now;
            public float[] Fell;                     // seconds since it was hit, or less than nothing
            public int Alive;
            public Matrix4x4[] Sitting;
            public bool Fresh;
        }

        const float Ears = 1f, Startles = 60f;                              // how much of what carries they hear; a sound like that needs no second one
        const float Notes = 0.3f, LooksFor = 5f;                            // seconds: one step is not two
        const float ScreamsFor = 9f, ScreamsEvery = 1.7f, SettlesFor = 6f, Wary = 12f, UpIn = 1.3f;
        const float FallsFor = 1.6f, StaysAway = 0.35f;                     // seconds; the share of them below which the rest do not come back
        const float Wide = 0.85f;                                           // metres round a shot
        const float NearTo = 26f, FarTo = 150f;                             // metres
        const float Big = 1f;

        [SerializeField] Flock[] flocks = new Flock[0];
        [SerializeField] Mesh near, far, flying;
        [SerializeField] Material feathers;
        [SerializeField] SoundCue scream;
        [Tooltip("What they have known for years: engines, the dog, and what the others make.")]
        [SerializeField] SoundCue[] deafTo = new SoundCue[0];
        [SerializeField] AudioSource[] voices = new AudioSource[0];
        [SerializeField] AudioClip wings;
        [SerializeField] AudioClip[] murmurs = new AudioClip[0];
        [SerializeField] Transform wren;
        [SerializeField] Crossing crossing;

        readonly List<Matrix4x4> sit = new List<Matrix4x4>(), away = new List<Matrix4x4>(), fly = new List<Matrix4x4>();
        readonly Plane[] frustum = new Plane[6];
        Life[] lives = new Life[0];
        float untilMurmur;

        /// <summary>They have told where somebody is.</summary>
        public static event Action<Vector3> Told;

        public int Count => lives.Length;
        public Mood Of(int flock) => lives[flock].Now;
        public int Alive(int flock) => lives[flock].Alive;
        public Vector3 Middle(int flock) => lives[flock].Middle;
        public Flock[] Flocks => flocks;

        public void Configure(Flock[] all, SoundCue screaming, SoundCue[] hearsNot)
        {
            flocks = all;
            scream = screaming;
            deafTo = hearsNot;
            Sit();
        }

        void Awake() => WorldSound.Made += Hear;
        void OnDestroy() => WorldSound.Made -= Hear;

        void OnEnable()
        {
            Sit();
            RenderPipelineManager.beginCameraRendering += Draw;
        }

        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Draw;

        void Sit()
        {
            lives = new Life[flocks.Length];
            for (int i = 0; i < flocks.Length; i++)
            {
                Vector3[] at = flocks[i].perches;
                var life = lives[i] = new Life { Alive = at.Length, Fell = new float[at.Length], Sitting = new Matrix4x4[at.Length], Fresh = true };
                if (at.Length == 0) continue;
                var bounds = new Bounds(at[0], Vector3.zero);
                foreach (Vector3 one in at) bounds.Encapsulate(one);
                life.Middle = bounds.center;
                life.From = at[0];
                life.To = at[at.Length - 1];
                life.Reach = bounds.extents.magnitude + 1f;
                for (int k = 0; k < at.Length; k++) life.Fell[k] = -1f;
            }
        }

        // ---- they listen ----

        /// <summary>While the towns change places, the edge between them takes the birds with it.</summary>
        bool Seen => Here || crossing.Underway;
        bool Here => crossing == null || !Application.isPlaying || !crossing.Underway && crossing.Here == Town.PellLake;

        void Hear(WorldSound sound)
        {
            if (!isActiveAndEnabledOrTested || !Here || sound.Echo || sound.Carry <= 0f || sound.Cue != null && (sound.Cue == scream && !sound.FromTape || !sound.FromTape && Array.IndexOf(deafTo, sound.Cue) >= 0)) return;
            foreach (Life one in lives)
            {
                if (one.Now == Mood.Gone || one.Now == Mood.Screaming || one.Rests > 0f || Away(one, sound.Position) > sound.Carry * WorldSound.Air * Ears) continue;
                if (sound.Carry >= Startles || one.Now == Mood.Uneasy && one.In >= Notes) Scream(one, sound.Position);
                else if (one.Now != Mood.Uneasy) Turn(one, Mood.Uneasy);
            }
        }

        // The tests switch it off to move time along themselves; in the other town its whole group sleeps.
        bool isActiveAndEnabledOrTested => gameObject.activeInHierarchy;

        static float Away(Life one, Vector3 from)
        {
            Vector3 along = one.To - one.From;
            float share = along.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(from - one.From, along) / along.sqrMagnitude) : 0f;
            return Vector3.Distance(from, one.From + along * share);
        }

        static void Turn(Life one, Mood mood)
        {
            one.Now = mood;
            one.In = 0f;
        }

        void Scream(Life one, Vector3 about)
        {
            bool up = one.Now != Mood.Screaming;
            Turn(one, Mood.Screaming);
            one.About = about;
            one.UntilScream = 0f;
            if (up) Voice(wings, one.Middle, 1f);
            Told?.Invoke(about);
            Tell(one);
        }

        void Tell(Life one)
        {
            one.UntilScream = ScreamsEvery;
            int take = scream != null && scream.clips.Length > 0 ? UnityEngine.Random.Range(0, scream.clips.Length) : 0;
            if (scream == null) return;
            if (scream.clips.Length > 0) Voice(scream.clips[take], Vector3.Lerp(one.Middle, one.About, 0.4f), 1f);
            WorldSound.Make(new WorldSound(scream, take, one.About, Mathf.Max(scream.carry, 90f)));
        }

        void Voice(AudioClip clip, Vector3 at, float volume)
        {
            if (clip == null || voices.Length == 0) return;
            AudioSource free = Array.Find(voices, v => !v.isPlaying) ?? voices[0];
            free.transform.position = at;
            free.pitch = UnityEngine.Random.Range(0.93f, 1.06f);
            free.PlayOneShot(clip, volume);
        }

        void Update()
        {
            if (Application.isPlaying) Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            foreach (Life one in lives)
            {
                one.In += deltaTime;
                one.Rests -= deltaTime;
                for (int i = 0; i < one.Fell.Length; i++) if (one.Fell[i] >= 0f) one.Fell[i] += deltaTime;
                switch (one.Now)
                {
                    case Mood.Uneasy:
                        if (one.In > LooksFor) Turn(one, Mood.Sitting);
                        break;
                    case Mood.Screaming:
                        if ((one.UntilScream -= deltaTime) <= 0f && one.In < ScreamsFor - 1f) Tell(one);
                        if (one.In < ScreamsFor) break;
                        Turn(one, one.Alive < one.Fell.Length * StaysAway ? Mood.Gone : Mood.Settling);
                        break;
                    case Mood.Settling:
                        if (one.In < SettlesFor) break;
                        Turn(one, Mood.Sitting);
                        one.Rests = Wary;
                        break;
                }
            }
            Murmur(deltaTime);
        }

        /// <summary>As long as they talk among themselves, all is well.</summary>
        void Murmur(float deltaTime)
        {
            if (wren == null || murmurs.Length == 0 || (untilMurmur -= deltaTime) > 0f || !Here) return;
            untilMurmur = UnityEngine.Random.Range(1.4f, 3.6f);
            foreach (Life one in lives)
                if (one.Now == Mood.Sitting && Away(one, wren.position) < 40f)
                {
                    Voice(murmurs[UnityEngine.Random.Range(0, murmurs.Length)], Vector3.Lerp(one.From, one.To, UnityEngine.Random.value), 0.4f);
                    return;
                }
        }

        // ---- somebody shoots at them ----

        public void Struck(int flock, Blow blow)
        {
            Life one = lives[flock];
            if (one.Now == Mood.Gone) return;
            for (int i = 0, down = 0; i < one.Fell.Length && down < 2; i++)
            {
                if (one.Fell[i] >= 0f || (Where(flock, i) - blow.At).sqrMagnitude > Wide * Wide) continue;
                one.Fell[i] = 0f;
                one.Alive--;
                Bounty.Tell(Quarry.WireBird, Where(flock, i));
                one.Fresh = true;
                down++;
            }
            if (one.Now != Mood.Screaming) Scream(one, blow.At - blow.Way * 2f);
        }

        // ---- where each of them is ----

        static float Roll(int i, int salt) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f, 1f);

        public Vector3 Where(int flock, int bird)
        {
            Life one = lives[flock];
            Vector3 perch = flocks[flock].perches[bird];
            float up = Up(one, bird);
            if (up <= 0f) return perch;
            // Round and round over whoever it was, each at its own height and pace.
            float t = one.In + (one.Now == Mood.Settling ? ScreamsFor : 0f), wide = 4f + 7f * Roll(bird, 2), pace = (1.1f + 0.7f * Roll(bird, 3)) * (Roll(bird, 4) < 0.25f ? -1f : 1f);
            float angle = Roll(bird, 5) * 6.283f + t * pace;
            Vector3 over = one.About + new Vector3(Mathf.Cos(angle) * wide, 6.5f + 6f * Roll(bird, 6) + 1.4f * Mathf.Sin(t * 2.1f + bird), Mathf.Sin(angle) * wide);
            return Vector3.Lerp(perch, over, up);
        }

        /// <summary>0 on the wire, 1 in the air.</summary>
        static float Up(Life one, int bird)
        {
            float late = 0.5f * Roll(bird, 1);
            if (one.Now == Mood.Screaming) return Mathf.SmoothStep(0f, 1f, (one.In - late) / UpIn);
            if (one.Now == Mood.Settling) return Mathf.SmoothStep(1f, 0f, (one.In - 4f * late) / (SettlesFor - 2.2f));
            return 0f;
        }

        // ---- drawing ----

        void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (feathers == null || near == null || camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection || !Seen) return;
            sit.Clear();
            away.Clear();
            fly.Clear();
            Vector3 eye = camera.transform.position;
            GeometryUtility.CalculateFrustumPlanes(camera, frustum);
            for (int f = 0; f < lives.Length; f++)
            {
                Life one = lives[f];
                float distance = Vector3.Distance(eye, one.Middle) - one.Reach;
                if (one.Now == Mood.Gone || distance > FarTo) continue;
                bool up = one.Now == Mood.Screaming || one.Now == Mood.Settling;
                if (!up && !GeometryUtility.TestPlanesAABB(frustum, new Bounds(one.Middle, Vector3.one * (one.Reach * 2f)))) continue;
                if (one.Fresh || one.Now == Mood.Uneasy) Perch(f, one);
                for (int i = 0; i < one.Fell.Length; i++)
                {
                    if (one.Fell[i] >= 0f) Falling(f, one, i);
                    else if (up && Up(one, i) > 0.02f) fly.Add(Flying(f, one, i));
                    else (distance < NearTo ? sit : away).Add(one.Sitting[i]);
                }
            }
            Send(camera, near, sit);
            Send(camera, far, away);
            Send(camera, flying, fly);
        }

        /// <summary>Along the wire they look to one side or the other. When something is wrong they all look at the same place.</summary>
        void Perch(int flock, Life one)
        {
            one.Fresh = one.Now == Mood.Uneasy;
            Vector3 along = Footpath.Flat(one.To - one.From).normalized, across = Vector3.Cross(Vector3.up, along);
            bool looks = one.Now == Mood.Uneasy && wren != null;
            for (int i = 0; i < one.Sitting.Length; i++)
            {
                Vector3 at = flocks[flock].perches[i], ahead = Quaternion.Euler(0f, (Roll(i, 7) - 0.5f) * 40f, 0f) * across * (Roll(i, 8) < 0.62f ? 1f : -1f);
                if (looks) ahead = Vector3.Slerp(ahead, Footpath.Flat(wren.position - at).normalized, Mathf.Clamp01((one.In - 0.15f * Roll(i, 9)) * 7f));
                if (ahead.sqrMagnitude < 0.01f) ahead = across;
                one.Sitting[i] = Matrix4x4.TRS(at, Quaternion.LookRotation(ahead) * Quaternion.Euler(looks ? 14f : 0f, 0f, 0f), Vector3.one * Size(i));
            }
        }

        static float Size(int i) => Big * (0.88f + 0.24f * Roll(i, 10));

        Matrix4x4 Flying(int flock, Life one, int i)
        {
            Vector3 at = Where(flock, i);
            one.In += 0.05f;
            Vector3 ahead = Where(flock, i) - at;
            one.In -= 0.05f;
            if (ahead.sqrMagnitude < 1e-6f) ahead = Vector3.forward;
            return Matrix4x4.TRS(at, Quaternion.LookRotation(ahead), Vector3.one * Size(i));
        }

        /// <summary>It turns over and over on its way down.</summary>
        void Falling(int flock, Life one, int i)
        {
            float t = one.Fell[i];
            if (t > FallsFor) return;
            Vector3 at = flocks[flock].perches[i] + new Vector3(Roll(i, 11) - 0.5f, 0f, Roll(i, 12) - 0.5f) * t + Vector3.down * (4.9f * t * t);
            fly.Add(Matrix4x4.TRS(at, Quaternion.Euler(t * 420f, i * 40f, t * 310f), Vector3.one * Size(i)));
        }

        void Send(Camera camera, Mesh mesh, List<Matrix4x4> places)
        {
            if (mesh == null || places.Count == 0) return;
            var how = new RenderParams(feathers) { camera = camera, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(camera.transform.position, Vector3.one * 2000f) };
            const int Most = 511;
            for (int start = 0; start < places.Count; start += Most) Graphics.RenderMeshInstanced(how, mesh, 0, places, Mathf.Min(Most, places.Count - start), start);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetListeners() => Told = null;
    }
}
