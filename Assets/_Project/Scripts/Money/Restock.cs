using UnityEngine;

namespace Drawdown
{
    /// <summary>Somebody goes round and puts new boxes of rounds where she has taken some.</summary>
    public class Restock : MonoBehaviour
    {
        const float Every = 1f;

        [SerializeField] Transform wren;
        float passed;

        void Update()
        {
            passed += Time.deltaTime;
            if (passed < Every) return;
            Found.LieAgain(wren.position, passed);
            passed = 0f;
        }
    }
}
