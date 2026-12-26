using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown
{
    /// <summary>
    /// The lake: how high it stands, what it looks like from above, and what it does to somebody who walks into it.
    /// Wren cannot swim. Deeper than her knees it brings her back to the shore, and so it does with whatever she throws in.
    /// </summary>
    [ExecuteAlways, DefaultExecutionOrder(-40)] // before her body looks where the ground is
    public class Lake : MonoBehaviour
    {
        /// <summary>On Friday, after they have closed the gates again, and once somebody has opened the one under the dam.</summary>
        public const float Full = -8.9f, LetOut = -9.2f;
        public const float Knee = 0.45f;
        /// <summary>Everywhere there can be water, and the size of the squares in which it is looked for.</summary>
        public static readonly Rect Covers = Rect.MinMaxRect(-176f, 88f, Land.DamX, 306f);
        public const float Square = 12f;
        const float Carries = 2.5f, Turns = 9f, JustTooDeep = 0.25f;     // metres a second, and how much too deep that is
        const float DrownsAnEngine = 0.5f;
        const float DamFace = Land.DamX - 2.6f;                          // behind that it is dry, however deep the tunnels lie
        const float NeverWet = 1.5f;                                     // ground so high above it: no water has to be drawn there
        const float Floats = 1.3f, TakesItOut = 1.5f, Under = 0.12f;

        [SerializeField] Material water;
        [SerializeField] PlayerMotor wren;
        [SerializeField] AudioSource splashes;
        [SerializeField] AudioClip[] small = new AudioClip[0];
        [Tooltip("The mist on it: it goes up and down with the water.")]
        [SerializeField] Transform above;

        Transform surface;
        CharacterController body;
        Rider rider;
        RecorderCarrier carrier;
        TapeRecorder recorder;
        float goal, falls;
        bool floating;

        public float Level { get; private set; } = Land.WaterY;

        void Awake()
        {
            goal = Level;
            if (wren == null) return;
            body = wren.GetComponent<CharacterController>();
            rider = wren.GetComponent<Rider>();
            carrier = wren.GetComponent<RecorderCarrier>();
        }

        void OnEnable()
        {
            if (water != null && surface == null) Build();
        }

        void OnDisable()
        {
            if (surface == null) return;
            Remove(surface.GetComponent<MeshFilter>().sharedMesh);
            Remove(surface.gameObject);
            surface = null;
        }

        static void Remove(Object thing)
        {
            if (Application.isPlaying) Destroy(thing);
            else DestroyImmediate(thing);
        }

        /// <summary>Where the points of the ground are, there it has one, too, and that knows how high the ground is: a phone sees from it how deep the water is.</summary>
        void Build()
        {
            var points = new List<Vector3>();
            var ground = new List<Vector2>();
            var corners = new List<int>();
            float west = Land.West + Mathf.Floor((Covers.xMin - Land.West) / Land.Net) * Land.Net, south = Land.South + Mathf.Floor((Covers.yMin - Land.South) / Land.Net) * Land.Net;
            int wide = Mathf.CeilToInt((Covers.xMax - west) / Land.Net), deep = Mathf.CeilToInt((Covers.yMax - south) / Land.Net);
            for (int k = 0; k <= deep; k++)
                for (int i = 0; i <= wide; i++)
                {
                    float x = Mathf.Min(west + i * Land.Net, Covers.xMax), z = south + k * Land.Net;
                    points.Add(new Vector3(x, 0f, z));
                    ground.Add(new Vector2(Land.Drawn(x, z), 0f));
                }
            for (int k = 0; k < deep; k++)
                for (int i = 0; i < wide; i++)
                {
                    int a = k * (wide + 1) + i, b = a + 1, c = a + wide + 1, d = c + 1; // cut in two the same way as the ground
                    float lowest = Mathf.Min(Mathf.Min(ground[a].x, ground[b].x), Mathf.Min(ground[c].x, ground[d].x));
                    if (lowest < Full + NeverWet) corners.AddRange(new[] { a, c, d, a, d, b });
                }
            var mesh = new Mesh { name = "The water", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points);
            mesh.SetUVs(0, ground);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateNormals();
            var thing = new GameObject("The water", typeof(MeshFilter), typeof(MeshRenderer)) { hideFlags = HideFlags.DontSave, layer = Mirror.WaterLayer };
            surface = thing.transform;
            surface.SetParent(transform, false);
            thing.GetComponent<MeshFilter>().sharedMesh = mesh;
            var part = thing.GetComponent<MeshRenderer>();
            part.sharedMaterial = water;
            part.shadowCastingMode = ShadowCastingMode.Off;
            Lie();
        }

        void Lie()
        {
            if (surface != null) surface.position = new Vector3(0f, Level, 0f);
            if (above != null) above.position = new Vector3(0f, Level, 0f);
        }

        /// <summary>So high, at once.</summary>
        public void Stand(float level)
        {
            Level = goal = level;
            Lie();
        }

        /// <summary>From where it is now to there, in so many seconds.</summary>
        public void Sink(float to, float seconds)
        {
            goal = to;
            falls = Mathf.Abs(Level - to) / Mathf.Max(seconds, 0.01f);
        }

        /// <summary>How much water stands over the ground there. Less than nothing on dry land.</summary>
        public float DepthAt(float x, float z) => Level - Land.Drawn(x, z);

        /// <summary>The shortest way out of it.</summary>
        static Vector3 Uphill(Vector3 from)
        {
            const float apart = 1.5f;
            var slope = new Vector3(Land.Drawn(from.x + apart, from.z) - Land.Drawn(from.x - apart, from.z), 0f, Land.Drawn(from.x, from.z + apart) - Land.Drawn(from.x, from.z - apart));
            slope /= 2f * apart;
            return (slope + Vector3.back * 0.06f).normalized; // where the ground is level, the town is to the south
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            float dt = Time.deltaTime;
            if (Level != goal)
            {
                Level = Mathf.MoveTowards(Level, goal, falls * dt);
                Lie();
            }
            if (wren == null || dt <= 0f) return;
            Wade(dt);
            Float(dt);
        }

        void Wade(float dt)
        {
            if (rider != null && rider.Riding != null)
            {
                Vehicle hers = rider.Riding;
                if (hers.Floats || hers.transform.position.x > DamFace || Level - hers.transform.position.y < DrownsAnEngine) return;
                Splash(hers.transform.position, 1f);
                rider.Fall();
                return;
            }
            float tooDeep = Level - Knee - wren.transform.position.y;
            if (tooDeep <= 0f || !body.enabled || wren.transform.position.x > DamFace) return;
            // She can lean against it, but not walk on: just over her knees it is as strong as she is.
            float speed = tooDeep < JustTooDeep ? Turns : Carries;
            Vector3 step = Uphill(wren.transform.position) * (speed * dt);
            if (tooDeep < JustTooDeep) step *= Mathf.Clamp01(tooDeep / 0.06f);
            body.Move(step);
        }

        /// <summary>Whatever falls in comes up again and drifts to where she stands.</summary>
        void Float(float dt)
        {
            if (carrier == null) return;
            if (recorder == null) recorder = FindFirstObjectByType<TapeRecorder>();
            if (recorder == null || carrier.Holding || carrier.Stowed || carrier.InFlight || recorder.transform.position.x > DamFace || Level - recorder.transform.position.y < 0.02f && !floating)
            {
                floating = false;
                return;
            }
            Transform it = recorder.transform;
            if (!floating)
            {
                floating = true;
                Splash(it.position, 0.7f);
            }
            Vector3 way = Vector3.ProjectOnPlane(wren.transform.position - it.position, Vector3.up);
            Vector3 at = it.position + Vector3.ClampMagnitude(way, Floats * dt);
            at.y = Mathf.MoveTowards(it.position.y, Mathf.Max(Level - Under, Land.Drawn(at.x, at.z) + 0.05f), 1.2f * dt);
            it.position = at;
            if (way.magnitude < TakesItOut && carrier.WithinReach) carrier.PutDownOrPickUp();
        }

        public void Splash(Vector3 at, float loud)
        {
            if (splashes == null || small.Length == 0) return;
            splashes.transform.position = new Vector3(at.x, Level, at.z);
            splashes.PlayOneShot(small[Random.Range(0, small.Length)], loud);
        }
    }
}
