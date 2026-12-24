using UnityEngine;

namespace Drawdown
{
    /// <summary>A blow throws the shoulders back, and they swing before they come up again.</summary>
    public class Recoil
    {
        const float Springs = 70f, Settles = 7f;

        float speed;

        /// <summary>0 when it stands as it always does.</summary>
        public float Bent { get; private set; }

        public void Kick(float hard) => speed = Mathf.Max(speed, hard);

        public void Tick(float deltaTime, float rest)
        {
            for (float left = Mathf.Min(deltaTime, 0.1f); left > 0f; left -= 0.01f)
            {
                float step = Mathf.Min(left, 0.01f);
                speed += ((rest - Bent) * Springs - speed * Settles) * step;
                Bent += speed * step;
            }
        }

        /// <summary>Shared out over the bones from the waist to the head.</summary>
        public void Bend(Transform[] back, Vector3 pushed, float degrees)
        {
            if (Mathf.Abs(Bent) < 0.002f || back.Length == 0) return;
            var turn = Quaternion.AngleAxis(Bent * degrees / back.Length, Vector3.Cross(Vector3.up, pushed));
            foreach (Transform bone in back) bone.rotation = turn * bone.rotation;
        }
    }
}
