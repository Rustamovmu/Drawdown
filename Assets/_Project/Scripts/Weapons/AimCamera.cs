using Unity.Cinemachine;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// With a gun in her hand it looks past her right shoulder, so that she is not in the way of what she could shoot. It stays there when she shoots,
    /// comes closer when she takes aim, and is thrown up a little by every shot.
    /// </summary>
    [RequireComponent(typeof(CinemachineOrbitalFollow), typeof(CinemachineRotationComposer), typeof(CinemachineCamera))]
    [DefaultExecutionOrder(-25)] // before RideCamera takes its distance from it
    public class AimCamera : MonoBehaviour
    {
        const float Behind = 1.35f, Aside = 0.44f, Above = 0.16f;
        const float WithAGun = 2.5f, BesideHer = 0.62f, OverHer = 0.24f;
        const float Settles = 9f, KickUp = 2.4f, KickAside = 0.8f;

        [SerializeField] Armed armed;

        CinemachineCamera lens;
        CinemachineOrbitalFollow orbit;
        CinemachineRotationComposer looks;
        RideCamera ride;
        float walks, wide, close, beside;
        Vector2 damping, kick;
        Vector3 lags;

        void Awake()
        {
            lens = GetComponent<CinemachineCamera>();
            orbit = GetComponent<CinemachineOrbitalFollow>();
            looks = GetComponent<CinemachineRotationComposer>();
            ride = GetComponent<RideCamera>();
            walks = orbit.Radius;
            wide = lens.Lens.FieldOfView;
            damping = looks.Damping;
            lags = orbit.TrackerSettings.PositionDamping;
            armed.Fired += Kick;
        }

        void OnDestroy()
        {
            if (armed != null) armed.Fired -= Kick;
        }

        void Kick(Weapon weapon, int _) => kick += new Vector2(Random.Range(-KickAside, KickAside), KickUp) * weapon.Can.Kick;

        void LateUpdate()
        {
            Weapon weapon = armed.InHand;
            bool gun = weapon != null && !weapon.Can.Swings;
            float share = 1f - Mathf.Exp(-Settles * Time.deltaTime);
            close = Mathf.Lerp(close, armed.Aiming ? 1f : 0f, share);
            beside = Mathf.Lerp(beside, gun || armed.Aiming ? 1f : 0f, share);
            if (close < 0.001f) close = 0f;
            if (beside < 0.001f) beside = 0f;
            ride.OnFoot = Mathf.Lerp(Mathf.Lerp(walks, WithAGun, beside), Behind, close);
            Vector3 aside = Vector3.Lerp(new Vector3(BesideHer, OverHer, 0f) * beside, new Vector3(Aside, Above, 0f), close);
            orbit.TargetOffset = aside;
            orbit.TrackerSettings.PositionDamping = lags * (1f - beside); // or every step to the side would pull the sight away
            looks.TargetOffset = aside;
            looks.Damping = Vector2.Lerp(damping, Vector2.zero, beside * 4f);
            float narrow = weapon != null && weapon.Made == Weapon.Make.LongRifle ? 24f : weapon != null && weapon.Is == Weapon.Kind.Rifle && weapon.HasABolt && weapon.Can.Pellets == 1 ? 34f : weapon != null && weapon.Can.Swings ? 47f : 41f;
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
