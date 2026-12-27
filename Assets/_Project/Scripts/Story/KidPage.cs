using System;
using Unity.Cinemachine;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Before it begins: who the player wants to be. Whoever is chosen stands there from head to foot, beside the list.</summary>
    public class KidPage : MonoBehaviour
    {
        public const string Asks = "PLAY AS  ";
        const float Away = 3.1f, Up = 1.12f, Down = 0.86f, Beside = 0.62f; // metres: the eye, what it looks at, and how far she stands to the right of it
        const float LampAside = 1.5f, LampUp = 2.3f;

        [SerializeField] Menu menu;
        [SerializeField] WrenBody body;
        [SerializeField] CinemachineCamera view;
        [Tooltip("It is evening. So that one sees whom one chooses.")]
        [SerializeField] Light lamp;

        Action afterwards;

        public bool IsOpen { get; private set; }

        /// <summary>For the list that leads here.</summary>
        public static string Row => Asks + Hero.Name;

        void Awake() => Show(false);

        /// <param name="whenDone">Back to where the player came from.</param>
        public void Open(Action whenDone)
        {
            afterwards = whenDone;
            IsOpen = true;
            Transform her = body.transform;
            Vector3 aside = -her.right * Beside; // she faces us: her left is on the right of the picture
            Vector3 eye = her.position + her.forward * Away - aside + Vector3.up * Up;
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(her.position - aside + Vector3.up * Down - eye));
            lamp.transform.position = her.position + her.forward * Away * 0.8f + her.right * LampAside + Vector3.up * LampUp;
            lamp.transform.rotation = Quaternion.LookRotation(her.position + Vector3.up - lamp.transform.position);
            Show(true);
            body.RegardsAt = 0f;
            body.Regards = view.transform;
            menu.Open(For(Kid.Wren), For(Kid.Jay), new Menu.Row("GO BACK", Close));
            menu.Select(Hero.Name);
        }

        static Menu.Row For(Kid one) => new Menu.Row(Hero.NameOf(one), () => Choices.Who = one);

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            body.Regards = null;
            body.RegardsAt = WrenBody.EyeLevel;
            Show(false);
            PlayerPrefs.Save();
            afterwards?.Invoke();
        }

        void Show(bool there)
        {
            view.gameObject.SetActive(there);
            lamp.enabled = there;
        }
    }
}
