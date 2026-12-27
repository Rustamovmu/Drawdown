using UnityEngine;

namespace Drawdown
{
    /// <summary>Now and then something that lies about catches the light, when she is near enough to walk over to it.</summary>
    public class Glints : MonoBehaviour
    {
        const float Near = 30f, Large = 14f, EverySeconds = 1.5f, Lasts = 0.55f;

        [SerializeField] Transform wren;
        [SerializeField] ParticleSystem glint;
        float next;

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + EverySeconds;
            foreach (Found one in Found.All) Glint(one.transform.position);
            foreach (Bandage one in Bandage.All) Glint(one.transform.position);
            foreach (Coins one in Coins.All) Glint(one.transform.position);
        }

        void Glint(Vector3 at)
        {
            if ((at - wren.position).sqrMagnitude > Near * Near) return;
            glint.Emit(new ParticleSystem.EmitParams { position = at + Vector3.up * 0.05f + Random.insideUnitSphere * 0.05f, startLifetime = Lasts, startSize = Random.Range(0.16f, 0.24f) * Mathf.Max(1f, Vector3.Distance(at, wren.position) / Large), // from further away it has to be larger to be seen
                rotation = Random.Range(-12f, 12f) }, 1);
        }
    }
}
