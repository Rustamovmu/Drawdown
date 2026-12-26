using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown
{
    /// <summary>
    /// A phone draws about thirty lamps at once, and each of them costs. So only the nearest burn, and the furthest of those are already dim:
    /// none goes on or off where somebody sees it. That holds for as long as a picture is being drawn. The rest of the game never notices.
    /// </summary>
    public class Lamps : MonoBehaviour
    {
        const float Fades = 0.3f, AtLeast = 6f; // over the last part of the way, or over so many metres

        /// <summary>So many may burn. 0: all of them.</summary>
        public static int Most { get; set; }

        class Lamp
        {
            public Light Light;
            public float Away, Was;
            public bool Changed, Out;
        }

        readonly List<Lamp> all = new List<Lamp>(), lit = new List<Lamp>();

        /// <summary>How many burnt in the last picture.</summary>
        public int Lit { get; private set; }

        void Start()
        {
            if (all.Count == 0) Look(FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        }

        void OnEnable()
        {
            RenderPipelineManager.beginContextRendering += Before;
            RenderPipelineManager.endContextRendering += After;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginContextRendering -= Before;
            RenderPipelineManager.endContextRendering -= After;
            Undo();
        }

        /// <summary>Looks after these. The sun and the moon are none of them.</summary>
        public void Look(Light[] these)
        {
            all.Clear();
            foreach (Light light in these)
                if (light.type != LightType.Directional) all.Add(new Lamp { Light = light });
        }

        void Before(ScriptableRenderContext _, List<Camera> cameras)
        {
            if (Most > 0 && cameras.Count > 0) Dim(cameras[0].transform.position);
        }

        void After(ScriptableRenderContext _, List<Camera> cameras) => Undo();

        /// <summary>For whoever looks from here: the others are out until <see cref="Undo"/>.</summary>
        public void Dim(Vector3 eye)
        {
            Undo();
            lit.Clear();
            foreach (Lamp lamp in all)
            {
                Light light = lamp.Light;
                if (light == null || !light.isActiveAndEnabled || light.intensity <= 0f) continue;
                lamp.Away = Vector3.Distance(light.transform.position, eye);
                lit.Add(lamp);
            }
            Lit = lit.Count;
            if (Most <= 0 || lit.Count <= Most) return;
            Lit = Most;
            lit.Sort((a, b) => a.Away.CompareTo(b.Away));
            // The first one that has no place any more says where the light ends.
            float end = lit[Most].Away, from = Mathf.Min(end * (1f - Fades), end - AtLeast);
            for (int i = 0; i < lit.Count; i++)
            {
                Lamp lamp = lit[i];
                if (lamp.Away <= from) continue;
                lamp.Was = lamp.Light.intensity;
                lamp.Changed = true;
                lamp.Out = i >= Most;
                if (lamp.Out) lamp.Light.enabled = false;
                else lamp.Light.intensity = lamp.Was * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(from, end, lamp.Away));
            }
        }

        public void Undo()
        {
            foreach (Lamp lamp in lit)
            {
                if (!lamp.Changed) continue;
                lamp.Changed = false;
                if (lamp.Light == null) continue;
                lamp.Light.intensity = lamp.Was;
                if (lamp.Out) lamp.Light.enabled = true;
            }
        }
    }
}
