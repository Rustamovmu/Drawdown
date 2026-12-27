using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown.EditorTools
{
    /// <summary>What moves in the air of Pell Lake late in October: leaves, smoke from the chimneys, fireflies by the shore, rags of mist on the water.</summary>
    static class AutumnSetup
    {
        // Where the pipe stands on the Blender model of each house where somebody has lit a fire. Whoever is out has a cold chimney.
        static readonly (string house, float x, float y)[] Fires =
        {
            ("Ada's house", 0.95f, 2.1f), ("Wren's house", -1.9f, 0.9f), ("Holt cabin", -2.6f, 2.2f), ("Marsh house", 3.3f, 1.6f), ("Kline house", -3.4f, 1.8f),
            ("House A", -3.9f, 2.6f), ("House C", 3.9f, 2.6f)
        };

        public static void Add(Transform parent, Forest forest)
        {
            var crossing = Object.FindFirstObjectByType<Crossing>();
            var leaves = new GameObject("Leaves in the wind", typeof(MeshFilter), typeof(MeshRenderer));
            leaves.transform.SetParent(parent, false);
            var part = leaves.GetComponent<MeshRenderer>();
            part.sharedMaterial = PellLakeArt.LoadOrCreate("Forest", Shader.Find("Drawdown/Forest"));
            part.shadowCastingMode = ShadowCastingMode.Off;
            RecorderSetup.Wire(leaves.AddComponent<Leaves>(), ("forest", forest), ("crossing", crossing));

            var smoke = WeaponSetup.Puff("ChimneySmoke", 0, new Color(0.62f, 0.62f, 0.66f, 1f), false);
            smoke.SetFloat("_World", (float)Town.PellLake);
            foreach (var (house, x, y) in Fires) Smoke(parent, smoke, Mouth(house, x, y));

            Flies(parent, crossing);
            Mist(Object.FindFirstObjectByType<Lake>());
            // All this came after the two towns were told what belongs to which.
            Object.FindFirstObjectByType<TwoTowns>().Configure(crossing, Object.FindObjectsByType<BelongsTo>(FindObjectsSortMode.InstanceID));
        }

        // ---- smoke ----

        /// <summary>The top of the pipe.</summary>
        static Vector3 Mouth(string house, float x, float y)
        {
            Transform home = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(t => t.name == house && t.GetComponentsInChildren<MeshFilter>(true).Any());
            Vector3 foot = home.TransformPoint(new Vector3(-x, 0f, -y));
            float top = float.MinValue;
            foreach (var part in home.GetComponentsInChildren<MeshFilter>(true))
                foreach (Vector3 v in part.sharedMesh.vertices)
                {
                    Vector3 p = part.transform.TransformPoint(v);
                    if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(foot.x, foot.z)) < 0.17f) top = Mathf.Max(top, p.y);
                }
            if (top < foot.y + 3f) throw new System.InvalidOperationException(house + " has no chimney there");
            return new Vector3(foot.x, top, foot.z);
        }

        static void Smoke(Transform parent, Material paint, Vector3 mouth)
        {
            var it = Drifting(parent, "Chimney smoke", paint, 64, 13f, 4f);
            it.transform.position = mouth;
            var main = it.main;
            main.startSize = new ParticleSystem.MinMaxCurve(0.42f, 0.62f);
            var shape = it.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;
            // Up out of the warm pipe, then the wind takes it.
            Go(it, new Vector3(Breeze.Way.x * 0.9f, 0f, Breeze.Way.z * 0.9f), new Vector3(0f, 1.5f, 0f), 0.42f);
            Grows(it, 7f);
            Shows(it, 0.85f, 0.04f, 0.4f);
        }

        // ---- fireflies ----

        static void Flies(Transform parent, Crossing crossing)
        {
            var glow = WeaponSetup.Puff("Firefly", 5, new Color(5.5f, 5.5f, 5.5f, 1f), true);
            glow.SetFloat("_World", (float)Town.PellLake);
            var lights = WeaponSetup.Particles(parent.gameObject, "Fireflies", glow, 0f, 1f, 0f, 0f);
            var main = lights.main;
            main.maxParticles = 200;
            main.loop = false;
            main.playOnAwake = false;
            RecorderSetup.Wire(lights.gameObject.AddComponent<Fireflies>(), ("lights", lights), ("crossing", crossing));
            var data = new SerializedObject(lights.GetComponent<Fireflies>());
            data.FindProperty("colour").colorValue = new Color(0.62f, 1f, 0.22f);
            var homes = data.FindProperty("homes");
            var found = Shore();
            homes.arraySize = found.Count;
            for (int i = 0; i < found.Count; i++) homes.GetArrayElementAtIndex(i).vector3Value = found[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>In the grass above the bank and out over its edge, in loose swarms.</summary>
        static List<Vector3> Shore()
        {
            var dice = new System.Random(1987);
            float Roll(float from, float to) => Mathf.Lerp(from, to, (float)dice.NextDouble());
            var found = new List<Vector3>();
            Rect lake = Lake.Covers;
            for (int i = 0; i < 90000 && found.Count < 1000; i++)
            {
                float x = Roll(lake.xMin - 14f, lake.xMax - 24f), z = Roll(lake.yMin - 16f, lake.yMax + 12f), inshore = Land.Inshore(x, z);
                if (inshore < -11f || inshore > 7f || Land.RoadEdge(x, z) < 1f || Land.PlotsNear(x, z).Any(p => p.Outside(x, z) < 2f)) continue;
                if (Mathf.PerlinNoise(x / 21f + 7f, z / 21f + 3f) < Roll(0.36f, 0.62f)) continue; // here a swarm, there none
                float ground = Mathf.Max(Land.Drawn(x, z), Lake.Full);
                found.Add(new Vector3(x, ground + Roll(0.35f, 2.3f), z));
            }
            return found;
        }

        // ---- mist ----

        static void Mist(Lake lake)
        {
            var above = new GameObject("Above the water").transform;
            above.SetParent(lake.transform, false);
            above.gameObject.AddComponent<BelongsTo>().town = Town.PellLake;
            above.position = new Vector3(0f, Lake.Full, 0f);
            RecorderSetup.Wire(lake, ("above", above));
            var paint = WeaponSetup.Puff("LakeMist", 4, new Color(0.86f, 0.88f, 0.95f, 1f), false);
            paint.SetFloat("_World", (float)Town.PellLake);
            Rect all = Lake.Covers;
            const int Across = 4, Deep = 3;
            for (int i = 0; i < Across; i++)
                for (int k = 0; k < Deep; k++)
                {
                    var it = Drifting(above, "Mist on the water", paint, 26, 24f, 0.95f);
                    it.gameObject.layer = Mirror.WaterLayer; // the mirror leaves it out
                    it.transform.position = new Vector3(Mathf.Lerp(all.xMin, all.xMax, (i + 0.5f) / Across), Lake.Full + 0.55f, Mathf.Lerp(all.yMin, all.yMax, (k + 0.5f) / Deep));
                    var main = it.main;
                    main.startSize3D = true;
                    main.startSizeX = new ParticleSystem.MinMaxCurve(16f, 32f);
                    main.startSizeY = new ParticleSystem.MinMaxCurve(1.5f, 2.8f);
                    main.startSizeZ = 1f;
                    main.startRotation = 0f;
                    var shape = it.shape;
                    shape.enabled = true;
                    shape.shapeType = ParticleSystemShapeType.Box;
                    shape.scale = new Vector3(all.width / Across, 0.4f, all.height / Deep);
                    Go(it, Breeze.Way * 0.35f, Vector3.zero, 1f);
                    Shows(it, 0.6f, 0.25f, 0.7f);
                    var looks = it.GetComponent<ParticleSystemRenderer>();
                    looks.renderMode = ParticleSystemRenderMode.VerticalBillboard;
                }
        }

        // ---- all of them ----

        /// <summary>Something that goes on by itself for ever, costs nothing while nobody looks, and has always been going on when somebody comes.</summary>
        internal static ParticleSystem Drifting(Transform parent, string name, Material paint, int most, float lives, float often)
        {
            var it = WeaponSetup.Particles(parent.gameObject, name, paint, 0f, 1f, 0f, 0f);
            var main = it.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.duration = lives;
            main.startLifetime = lives;
            main.prewarm = true;
            main.maxParticles = most;
            main.cullingMode = ParticleSystemCullingMode.Automatic;
            var emission = it.emission;
            emission.enabled = true;
            emission.rateOverTime = often;
            return it;
        }

        /// <summary>At first one way, then more and more the other. "after" is when, as a part of its life.</summary>
        internal static void Go(ParticleSystem it, Vector3 later, Vector3 first, float after)
        {
            var way = it.velocityOverLifetime;
            way.enabled = true;
            way.space = ParticleSystemSimulationSpace.World;
            ParticleSystem.MinMaxCurve Line(float from, float to) => new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, from, 0f, (to - from) * 1.6f), new Keyframe(after, Mathf.Lerp(from, to, 0.8f)), new Keyframe(1f, to)));
            bool still = first == Vector3.zero;
            way.x = Line(still ? later.x : 0f, later.x);
            way.y = still ? new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 0f)) : Line(first.y, first.y * 0.22f);
            way.z = Line(still ? later.z : 0f, later.z);
        }

        internal static void Grows(ParticleSystem it, float times)
        {
            var size = it.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f, 0f, times), new Keyframe(1f, times, times * 0.6f, 0f)));
        }

        /// <summary>How thick it is at most, when it has come, and when it begins to go.</summary>
        internal static void Shows(ParticleSystem it, float most, float comes, float goes)
        {
            var fade = it.colorOverLifetime;
            fade.enabled = true;
            var line = new Gradient();
            line.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(most, comes), new GradientAlphaKey(most * 0.8f, goes), new GradientAlphaKey(0f, 1f) });
            fade.color = line;
        }
    }
}
