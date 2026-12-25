using UnityEngine;

namespace Drawdown
{
    /// <summary>What the Pack gives tongue to is heard from where it is, whether that is close to her or on the other side of the valley.</summary>
    public class PackVoices : MonoBehaviour
    {
        [SerializeField] Pack pack;
        [SerializeField] AudioSource[] voices = new AudioSource[0];

        int next;

        void Awake() => pack.Says += Say;
        void OnDestroy() => pack.Says -= Say;

        void Say(SoundCue what, int take, Vector3 at)
        {
            if (take >= what.clips.Length || voices.Length == 0) return;
            AudioSource voice = voices[next = (next + 1) % voices.Length];
            voice.transform.position = at;
            voice.pitch = Random.Range(0.95f, 1.04f);
            voice.PlayOneShot(what.clips[take]);
        }
    }
}
