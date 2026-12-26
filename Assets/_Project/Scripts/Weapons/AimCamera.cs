using Unity.Cinemachine;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Comes up over her right shoulder when she aims or shoots, and is thrown up a little by every shot.</summary>
    [RequireComponent(typeof(CinemachineOrbitalFollow), typeof(CinemachineRotationComposer), typeof(CinemachineCamera))]
    [DefaultExecutionOrder(-25)] // before RideCamera takes its distance from it
    public class AimCamera : MonoBehaviour
    {
        const float Behind = 1.35f, Aside = 0.44f, Above = 0.16f;
        const float Settles = 9f, KickUp = 2.4f, KickAside = 0.8f;

        [SerializeField] Armed armed;

        CinemachineCamera lens;
        CinemachineOrbitalFollow orbit;
        CinemachineRotationComposer looks;
        RideCamera ride;
        float walks, wide, close;
        Vector2 damping, kick;

        void Awake()
        {
            lens = GetComponent<CinemachineCamera>();
            orbit = GetComponent<CinemachineOrbitalFollow>();
            looks = GetComponent<CinemachineRotationComposer>();
            ride = GetComponent<RideCamera>();
            walks = orbit.Radius;
            wide = lens.Lens.FieldOfView;
            damping = looks.Damping;
            armed.Fired += Kick;
        }

        void OnDestroy()
        {
            if (armed != null) armed.Fired -= Kick;
        }

        void Kick(Weapon weapon, int _) => kick += new Vector2(Random.Range(-KickAside, KickAside), KickUp) * weapon.Can.Kick;

        void LateUpdate()
        {
            close = Mathf.Lerp(close, armed.Levelled ? 1f : 0f, 1f - Mathf.Exp(-Settles * Time.deltaTime));
            if (close < 0.001f) close = 0f;
            Weapon weapon = armed.InHand;
            ride.OnFoot = Mathf.Lerp(walks, Behind, close);
            var aside = new Vector3(Aside, Above, 0f) * close;
            orbit.TargetOffset = aside;
            looks.TargetOffset = aside;
            looks.Damping = Vector2.Lerp(damping, Vector2.zero, close * 4f);
            float narrow = weapon != null && weapon.Is == Weapon.Kind.Rifle ? 34f : weapon != null && weapon.Can.Swings ? 47f : 41f;
            lens.Lens.FieldOfView = Mathf.Lerp(wide, narrow, close);

            // Thrown up at once, and only half of it comes back by itself.
            Vector2 now = kick * (1f - Mathf.Exp(-26f * Time.deltaTime));
            kick -= now;
            InputAxis pitch = orbit.VerticalAxis, yaw = orbit.HorizontalAxis;
            pitch.Value = pitch.ClampValue(pitch.Value - now.y);
            yaw.Value = yaw.ClampValue(yaw.Value + now.x);
            orbit.VerticalAxis = pitch;
            orbit.HorizontalAxis = yaw;
            if (now.y > 0.02f) kick.y -= now.y * 0.35f;
        }
    }
}
