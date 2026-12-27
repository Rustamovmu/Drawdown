using UnityEngine;

namespace Drawdown
{
    /// <summary>Both of them go about on the same bones, so whatever one can do the other can do. One sees whoever was chosen.</summary>
    public class Skins : MonoBehaviour
    {
        [SerializeField] WrenBody body;
        [Tooltip("The one with the face comes first.")]
        [SerializeField] SkinnedMeshRenderer[] hers = new SkinnedMeshRenderer[0], his = new SkinnedMeshRenderer[0];

        void Awake()
        {
            Hero.Changed += Wear;
            Wear();
        }

        void OnDestroy() => Hero.Changed -= Wear;

        void Wear()
        {
            bool jay = Hero.Now == Kid.Jay;
            foreach (SkinnedMeshRenderer one in hers) one.gameObject.SetActive(!jay);
            foreach (SkinnedMeshRenderer one in his) one.gameObject.SetActive(jay);
            body.Wears((jay ? his : hers)[0]);
        }
    }
}
