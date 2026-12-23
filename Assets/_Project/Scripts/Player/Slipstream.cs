using Unity.Animations.SpringBones;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Spring bones feel all the air she runs through, as if she stood in a gale. This carries most of that air along
    /// with her, so her hair and satchel swing when she starts, stops and turns, and only lift a little at full speed.
    /// </summary>
    public class Slipstream : ForceProvider
    {
        const float AirCarriedAlong = 0.82f;

        Vector3 last;
        Vector3 velocity;

        void OnEnable() => last = transform.position;

        void Update()
        {
            if (Time.deltaTime > 0f) velocity = Vector3.ClampMagnitude((transform.position - last) / Time.deltaTime, 8f);
            last = transform.position;
        }

        public override Vector3 GetForceOnBone(SpringBone springBone) =>
            Time.deltaTime > 0f ? velocity * (AirCarriedAlong * 2f * springBone.dragForce / Time.deltaTime) : Vector3.zero;
    }
}
