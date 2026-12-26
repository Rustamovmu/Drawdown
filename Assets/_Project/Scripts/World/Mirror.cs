using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Drawdown
{
    /// <summary>
    /// What still water shows: a second camera hangs as far under the lake as the player's stands over it, and looks up.
    /// The way of placing it follows Planar Reflections by Rafael Bordoni (MIT); written anew for Unity 6, where one camera may no longer draw another.
    /// It sleeps wherever no water can be seen.
    /// </summary>
    [ExecuteAlways, DefaultExecutionOrder(90)] // after the camera has gone where it goes
    public class Mirror : MonoBehaviour
    {
        /// <summary>The surface of the lake lies on this layer, and is not drawn in its own mirror.</summary>
        public const int WaterLayer = 4;
        const int PlainRenderer = 1;                             // in the list of each picture setting
        const float Whole = 48f, None = 70f, SeenFrom = 260f;    // metres to the nearest water
        const float Pools = 2f;                                  // the mud stands full of water, up to so far above the lake
        const float Tiny = 0.03f, NeverTiny = 6f;                // how large it looks: its size through how far away it is; metres
        const float Far = 100f, SmallAshore = 45f;               // houses on land that are so far away: the waves and the mist leave nothing of them
        const int InSoManyFrames = 12;
        const float Wider = 1.12f, Above = 0.03f, Reach = 300f;  // waves bend the look past the edge of the picture

        static readonly int Map = Shader.PropertyToID("_MirrorMap"), From = Shader.PropertyToID("_MirrorFrom"), How = Shader.PropertyToID("_MirrorHow");

        [SerializeField] Lake lake;
        [SerializeField] Crossing crossing;

        static float fineness = 0.5f;
        static Camera lens;

        readonly Plane[] edges = new Plane[6];
        readonly List<Renderer> parts = new List<Renderer>(), hidden = new List<Renderer>();
        readonly List<float> sizes = new List<float>();
        readonly List<bool> tiny = new List<bool>(), ashore = new List<bool>();
        float[] lowest;
        int wide, deep, next;
        Camera follows;
        float strength;

        /// <summary>How many dots it has for each one on the screen, from side to side. 0: there is no mirror at all.</summary>
        public static float Fineness { get => fineness; set => fineness = value <= 0f ? 0f : Mathf.Clamp(value, 0.1f, 1f); }

        /// <summary>For whoever draws something for every camera: this one needs no shadows and no small plants.</summary>
        public static bool Is(Camera camera) => lens != null && camera == lens;

        public bool Shows { get; private set; }
        public Camera Lens => lens;
        public RenderTexture Picture { get; private set; }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Before;
            RenderPipelineManager.endCameraRendering += After;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Before;
            RenderPipelineManager.endCameraRendering -= After;
            Shader.SetGlobalVector(How, Vector4.zero);
            Shows = false;
            Back();
            if (lens != null) Remove(lens.gameObject);
            lens = null;
            parts.Clear();
            sizes.Clear();
            tiny.Clear();
            ashore.Clear();
            Forget();
        }

        void Forget()
        {
            if (Picture == null) return;
            Picture.Release();
            Remove(Picture);
            Picture = null;
        }

        static void Remove(Object thing)
        {
            if (Application.isPlaying) Destroy(thing);
            else DestroyImmediate(thing);
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            Camera eye = Camera.main;
            if (eye != null) Look(eye);
        }

        /// <summary>For pictures that are taken while the game is not running.</summary>
        public void LookAndDraw(Camera eye)
        {
            Look(eye);
            if (Shows) lens.Render();
        }

        void Look(Camera eye)
        {
            follows = eye;
            bool gone = Application.isPlaying && crossing != null && !crossing.Underway && crossing.Here == Town.LowTown;
            strength = fineness <= 0f || gone || eye.transform.position.y < lake.Level + 0.05f ? 0f : Mathf.InverseLerp(None, Whole, Nearest(eye, out bool seen)) * (seen ? 1f : 0f);
            Shows = strength > 0f;
            if (Shows && lens == null) Make();
            if (lens != null) lens.enabled = Shows && Application.isPlaying;
            if (!Shows) return;
            Fit(eye);
            Hang(eye, lake.Level);
            Judge(eye.transform.position);
        }

        // ---- is there any water to look at ----

        /// <summary>How far it is to the nearest water, and whether any of it is in the picture.</summary>
        float Nearest(Camera eye, out bool seen)
        {
            if (lowest == null) Sound();
            Vector3 at = eye.transform.position;
            float level = lake.Level, nearest = float.MaxValue;
            seen = false;
            if (Away(at, Lake.Covers) > None) return nearest;
            GeometryUtility.CalculateFrustumPlanes(eye, edges);
            for (int k = 0; k < deep; k++)
                for (int i = 0; i < wide; i++)
                {
                    if (lowest[k * wide + i] > level + Pools) continue;
                    var square = new Rect(Lake.Covers.xMin + i * Lake.Square, Lake.Covers.yMin + k * Lake.Square, Lake.Square, Lake.Square);
                    float away = Away(at, square);
                    nearest = Mathf.Min(nearest, away);
                    if (seen || away > SeenFrom) continue;
                    seen = GeometryUtility.TestPlanesAABB(edges, new Bounds(new Vector3(square.center.x, level, square.center.y), new Vector3(Lake.Square, 0.1f, Lake.Square)));
                }
            return nearest;
        }

        static float Away(Vector3 at, Rect from) =>
            new Vector2(Mathf.Max(from.xMin - at.x, at.x - from.xMax, 0f), Mathf.Max(from.yMin - at.z, at.z - from.yMax, 0f)).magnitude;

        /// <summary>The deepest spot of every square of the lake.</summary>
        void Sound()
        {
            wide = Mathf.CeilToInt(Lake.Covers.width / Lake.Square);
            deep = Mathf.CeilToInt(Lake.Covers.height / Lake.Square);
            lowest = new float[wide * deep];
            for (int k = 0; k < deep; k++)
                for (int i = 0; i < wide; i++)
                {
                    float low = float.MaxValue;
                    for (int j = 0; j < 9; j++)
                        low = Mathf.Min(low, Land.Drawn(Lake.Covers.xMin + (i + j % 3 * 0.5f) * Lake.Square, Lake.Covers.yMin + (k + j / 3 * 0.5f) * Lake.Square));
                    lowest[k * wide + i] = low;
                }
        }

        // ---- the second camera ----

        void Make()
        {
            var holder = new GameObject("The mirror in the lake") { hideFlags = HideFlags.DontSave };
            lens = holder.AddComponent<Camera>();
            lens.depth = -100f; // before the picture that needs it
            lens.allowMSAA = false;
            lens.useOcclusionCulling = false;
            var more = lens.GetUniversalAdditionalCameraData();
            more.renderPostProcessing = false;
            more.renderShadows = false;
            more.requiresColorOption = CameraOverrideOption.Off;
            more.requiresDepthOption = CameraOverrideOption.Off;
            more.antialiasing = AntialiasingMode.None;
            foreach (var part in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                float size = part.bounds.size.magnitude;
                bool onLand = Away(part.bounds.center, Lake.Covers) > 0f || Land.Inshore(part.bounds.center.x, part.bounds.center.z) < 0f;
                if (part is ParticleSystemRenderer || size > (onLand ? SmallAshore : NeverTiny) || Away(part.bounds.center, Lake.Covers) > SeenFrom) continue;
                parts.Add(part);
                sizes.Add(size);
                tiny.Add(false);
                ashore.Add(onLand);
            }
            next = -1;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipe && pipe.rendererDataList.Length > PlainRenderer) more.SetRenderer(PlainRenderer);
        }

        void Fit(Camera eye)
        {
            int across = Mathf.Max(16, Mathf.RoundToInt(eye.pixelWidth * fineness)), down = Mathf.Max(16, Mathf.RoundToInt(eye.pixelHeight * fineness));
            if (Picture != null && Picture.width == across && Picture.height == down) return;
            lens.targetTexture = null;
            Forget();
            Picture = new RenderTexture(across, down, 24, RenderTextureFormat.DefaultHDR)
            {
                name = "What the lake shows", hideFlags = HideFlags.DontSave, useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp
            };
            lens.targetTexture = Picture;
        }

        static Vector3 Turned(Vector3 way) => new Vector3(way.x, -way.y, way.z);

        void Hang(Camera eye, float level)
        {
            Transform from = eye.transform;
            Vector3 at = from.position;
            lens.transform.SetPositionAndRotation(new Vector3(at.x, 2f * level - at.y, at.z), Quaternion.LookRotation(Turned(from.forward), Turned(from.up)));
            lens.clearFlags = eye.clearFlags;
            lens.backgroundColor = eye.backgroundColor;
            lens.cullingMask = eye.cullingMask & ~(1 << WaterLayer);
            lens.nearClipPlane = eye.nearClipPlane;
            lens.farClipPlane = Reach;
            lens.aspect = eye.aspect;
            lens.fieldOfView = Mathf.Min(eye.fieldOfView * Wider, 120f);
            lens.ResetProjectionMatrix();

            Matrix4x4 straight = lens.projectionMatrix, view = lens.worldToCameraMatrix;
            lens.cullingMatrix = straight * view; // the slanted one below would throw away things that can be seen
            Shader.SetGlobalMatrix(From, Matrix4x4.TRS(new Vector3(0.5f, 0.5f, 0f), Quaternion.identity, new Vector3(0.5f, 0.5f, 1f)) * straight * view);
            // Its near end lies on the water, so that nothing from under it gets in.
            Vector3 up = view.MultiplyVector(Vector3.up), surface = view.MultiplyPoint(new Vector3(at.x, level + Above, at.z));
            lens.projectionMatrix = lens.CalculateObliqueMatrix(new Vector4(up.x, up.y, up.z, -Vector3.Dot(surface, up)));
        }

        // ---- most of what is down there is too small to be made out in the waves, and costs as much as the dam ----

        void Judge(Vector3 from)
        {
            bool all = next < 0 || !Application.isPlaying;
            if (all) next = 0;
            for (int i = all ? parts.Count : parts.Count / InSoManyFrames + 1; i > 0 && parts.Count > 0; i--)
            {
                next = (next + 1) % parts.Count;
                if (parts[next] == null) continue;
                float away = Vector3.Distance(from, parts[next].bounds.center);
                tiny[next] = sizes[next] < NeverTiny && sizes[next] < Tiny * away || ashore[next] && away > Far;
            }
        }

        void LeaveOut()
        {
            for (int i = 0; i < parts.Count; i++)
            {
                if (!tiny[i] || parts[i] == null || parts[i].forceRenderingOff) continue;
                parts[i].forceRenderingOff = true;
                hidden.Add(parts[i]);
            }
        }

        void Back()
        {
            foreach (var part in hidden) if (part != null) part.forceRenderingOff = false;
            hidden.Clear();
        }

        void Before(ScriptableRenderContext context, Camera camera)
        {
            if (Is(camera)) LeaveOut();
            bool his = Shows && camera == follows;
            Shader.SetGlobalVector(How, new Vector4(his ? strength : 0f, lake.Level, 0f, 0f));
            Shader.SetGlobalTexture(Map, his ? Picture : (Texture)Texture2D.blackTexture);
        }

        void After(ScriptableRenderContext context, Camera camera)
        {
            if (!Is(camera)) return;
            Back();
            if (Picture != null) Picture.GenerateMips(); // far away, many waves share one dot
        }
    }
}
