using Unity.Cinemachine;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Steps back to see all of a car, comes round behind it as soon as she sits in it, turns with it,
    /// and swings in behind it again when nobody looks round any more.
    /// </summary>
    [RequireComponent(typeof(CinemachineOrbitalFollow))]
    [DefaultExecutionOrder(-20)] // before the camera itself moves
    public class RideCamera : MonoBehaviour
    {
        const float StepsBack = 3.4f, QuicklyIn = 11f, Near = 2.5f;
        const float LooksBackAfter = 1.4f, SwingsBehind = 1.6f, Moving = 1.5f;
        const float ComesRound = 0.24f, IsBehind = 1.5f, LooksRound = 4f; // seconds, degrees, degrees

        [SerializeField] Rider rider;

        CinemachineOrbitalFollow orbit;
        Vehicle vehicle;
        float untouched, lastYaw, lastValue, swing, looked;
        bool comesRound;

        /// <summary>How far behind her it stays while she walks.</summary>
        public float OnFoot { get; set; }

        void Awake()
        {
            orbit = GetComponent<CinemachineOrbitalFollow>();
            OnFoot = orbit.Radius;
        }

        void LateUpdate()
        {
            Vehicle now = rider.Riding;
            orbit.Radius = Mathf.Lerp(orbit.Radius, now != null ? now.CameraDistance : OnFoot, 1f - Mathf.Exp(-(now == null && OnFoot < Near ? QuicklyIn : StepsBack) * Time.deltaTime));
            if (now == null)
            {
                vehicle = null;
                return;
            }
            float yaw = now.transform.eulerAngles.y;
            InputAxis axis = orbit.HorizontalAxis;
            if (vehicle != now)
            {
                vehicle = now;
                lastYaw = yaw;
                lastValue = axis.Value;
                comesRound = true;
                swing = looked = 0f;
            }
            float looks = Mathf.Abs(Mathf.DeltaAngle(axis.Value, lastValue));
            untouched = looks > 0.05f ? 0f : untouched + Time.deltaTime;
            looked += looks;
            float turned = Mathf.DeltaAngle(lastYaw, yaw);
            lastYaw = yaw;
            if (comesRound && looked < LooksRound)
            {
                // Seen from the front, whoever steers to the right goes to the left. So it does not wait until she sets off.
                float off = Mathf.DeltaAngle(axis.Value + turned, yaw), left = Mathf.SmoothDamp(off, 0f, ref swing, ComesRound);
                turned += off - left;
                comesRound = Mathf.Abs(left) > IsBehind;
            }
            else if (untouched > LooksBackAfter && now.Speed > Moving) turned += Mathf.DeltaAngle(axis.Value + turned, yaw) * (1f - Mathf.Exp(-SwingsBehind * Time.deltaTime));
            axis.Value = lastValue = axis.ClampValue(axis.Value + turned);
            orbit.HorizontalAxis = axis;
        }
    }
}
