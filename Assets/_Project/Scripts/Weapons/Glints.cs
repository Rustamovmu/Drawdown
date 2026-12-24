using UnityEngine;

namespace Drawdown
{
    /// <summary>Now and then something that lies about catches the light, when she is near enough to walk over to it.</summary>
    public class Glints : MonoBehaviour
    {
        const float Near = 15f, EverySeconds = 1.5f, Lasts = 0.55f;

        [SerializeField] Transform wren;
        [SerializeField] ParticleSystem glint;
        float next;

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + EverySeconds;
            foreach (Found one in Found.All)
            {
                if ((one.transform.position - wren.position).sqrMagnitude > Near * Near) continue;
                glint.Emit(new ParticleSystem.EmitParams { position = one.transform.position + Vector3.up * 0.05f + Random.insideUnitSphere * 0.05f, startLifetime = Lasts, startSize = Random.Range(0.16f, 0.24f), rotation = Random.Range(-12f, 12f) }, 1);
            }
        }
    }
}
