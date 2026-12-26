using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Drawdown
{
    /// <summary>What the lighter picture of a phone needs: a small picture of patches for its shaders, and an eye that does less with what it has seen.</summary>
    [ExecuteAlways, DefaultExecutionOrder(-60)]
    public class PhoneLook : MonoBehaviour
    {
        static readonly int Patches = Shader.PropertyToID("_PhoneNoise");

        [SerializeField] Texture2D patches;
        [SerializeField] Camera eye;
        [Tooltip("Bright things glow for less work.")]
        [SerializeField] Volume glow;

        void OnEnable()
        {
            Shader.SetGlobalTexture(Patches, patches);
            if (!Application.isPlaying) return;
            glow.enabled = Phone.Here;
            if (Phone.Here) eye.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.None; // edges are smooth already when they are drawn
        }
    }
}
