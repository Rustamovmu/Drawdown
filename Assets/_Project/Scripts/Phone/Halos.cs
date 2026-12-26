using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown
{
    /// <summary>
    /// The soft light round a lamp when the air is damp. A computer works out what hangs in the air. A phone gets a picture of it, at every lamp
    /// that a computer shows in the air, also at those which are too far away to light anything.
    /// </summary>
    [DefaultExecutionOrder(90)] // the cars have driven, the lamps have flickered, the mist has settled
    public class Halos : MonoBehaviour
    {
        const float Reach = 6.6f, Core = 0.3f, Farthest = 130f; // metres
        const float Faintest = 0.004f;
        const float InFront = 0.35f; // of its reach, so that the wall behind a lamp does not cut it in two
        static readonly int[] Square = { 0, 2, 1, 1, 2, 3 };

        struct One
        {
            public Vector3 At;
            public Color Colour;
            public float Reach;
        }

        class Lamp
        {
            public Light Light;
            public VolumetricAdditionalLight Seen;
        }

        [SerializeField] Material paint;
        [SerializeField] Air air;

        readonly List<Lamp> lamps = new List<Lamp>();
        readonly List<One> now = new List<One>();
        readonly List<Vector3> points = new List<Vector3>(), places = new List<Vector3>();
        readonly List<Color> colours = new List<Color>();
        readonly List<int> corners = new List<int>();
        Mesh mesh;

        /// <summary>How many there are now, wherever one looks.</summary>
        public int Count => now.Count;

        void Start()
        {
            foreach (var seen in FindObjectsByType<VolumetricAdditionalLight>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                lamps.Add(new Lamp { Light = seen.GetComponent<Light>(), Seen = seen });
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += Draw;

        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Draw;

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        void LateUpdate()
        {
            now.Clear();
            Camera eye = Camera.main;
            if (!Phone.Here || eye == null) return;
            foreach (Lamp lamp in lamps)
            {
                Light light = lamp.Light;
                if (light == null || !light.isActiveAndEnabled || light.intensity <= 0f) continue;
                Vector3 at = light.transform.position;
                float away = Vector3.Distance(at, eye.transform.position);
                if (away > Farthest) continue;
                float reach = Mathf.Min(Reach, light.range * 0.8f);
                Color colour = light.color.linear * (light.intensity * Shine(lamp, at, eye.transform.position, away, reach));
                if (colour.maxColorComponent > Faintest) now.Add(new One { At = at, Colour = colour, Reach = reach });
            }
        }

        /// <summary>How much of a lamp one sees in the air right before it: all that its light meets on the way past it.</summary>
        float Shine(Lamp lamp, Vector3 at, Vector3 eye, float away, float reach)
        {
            float even = lamp.Seen.Anisotropy, towards = 0f, open = 1f;
            if (lamp.Light.type == LightType.Spot)
            {
                // A beam is seen like this only by whoever looks into it.
                towards = Vector3.Dot((eye - at) / Mathf.Max(away, 0.01f), lamp.Light.transform.forward);
                float edge = Mathf.Cos(lamp.Light.spotAngle * 0.5f * Mathf.Deg2Rad);
                open = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge - 0.12f, edge + 0.04f, towards));
            }
            float scatters = (1f - even * even) / (4f * Mathf.PI * Mathf.Pow(1f + even * even - 2f * even * towards, 1.5f));
            float fog = away * RenderSettings.fogDensity, thick = air.Thick(at);
            float near = Mathf.SmoothStep(0f, 1f, (away - 0.5f) / reach); // whoever stands in it does not see it
            return scatters * Mathf.PI * lamp.Seen.Scattering * thick * (1f / Core - 1f / (reach + Core)) * open * near * Mathf.Exp(-fog * fog - thick * away * 0.3f);
        }

        void Draw(ScriptableRenderContext _, Camera camera)
        {
            if (now.Count == 0 || camera.cameraType != CameraType.Game || Mirror.Is(camera)) return;
            Vector3 eye = camera.transform.position, ahead = camera.transform.forward;
            points.Clear();
            places.Clear();
            colours.Clear();
            corners.Clear();
            foreach (One one in now)
            {
                Vector3 to = eye - one.At;
                float away = to.magnitude;
                if (Vector3.Dot(ahead, to) > one.Reach || away < 0.5f) continue;
                to /= away;
                // Closer to the eye and as much smaller: that looks the same.
                float forward = Mathf.Min(one.Reach * InFront, away - 0.4f), size = one.Reach * (away - forward) / away;
                Vector3 right = Vector3.Cross(Vector3.up, to).normalized * size, up = Vector3.Cross(to, right), middle = one.At + to * forward;
                int first = points.Count;
                for (int i = 0; i < 4; i++)
                {
                    float x = i % 2, y = i / 2;
                    points.Add(middle + right * (x * 2f - 1f) + up * (y * 2f - 1f));
                    places.Add(new Vector3(x, y, 0f));
                    colours.Add(one.Colour);
                }
                foreach (int corner in Square) corners.Add(first + corner);
            }
            if (points.Count == 0) return;
            if (mesh == null)
            {
                mesh = new Mesh { name = "Halos", hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
            }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, places);
            mesh.SetColors(colours);
            mesh.SetTriangles(corners, 0, false);
            Graphics.RenderMesh(new RenderParams(paint) { camera = camera, worldBounds = new Bounds(eye, Vector3.one * 2000f), shadowCastingMode = ShadowCastingMode.Off }, mesh, 0, Matrix4x4.identity);
        }
    }
}
