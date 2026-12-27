using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Drawdown
{
    /// <summary>The list with the settings, for the title and for the pause. It also notices when the computer cannot keep up.</summary>
    public class SettingsPage : MonoBehaviour
    {
        const float JudgesAfter = 4f;    // seconds of play
        const float NotAPicture = 0.4f; // so long takes only a place that is being loaded

        [SerializeField] Menu menu;
        [SerializeField] VoicePage microphone;
        [SerializeField] Volume brightness;
        [SerializeField] ButtonsPage buttons;

        Action afterwards;
        float seconds;
        int pictures, lines;

        public bool IsOpen { get; private set; }

        void Awake()
        {
            Choices.Lit += Lighten;
            Choices.Read();
        }

        void OnDestroy() => Choices.Lit -= Lighten;

        void Lighten(float by)
        {
            if (brightness.profile.TryGet(out LiftGammaGain lift)) lift.gamma.value = new Vector4(1f, 1f, 1f, by);
        }

        /// <param name="whenDone">Back to where the player came from.</param>
        public void Open(Action whenDone)
        {
            afterwards = whenDone;
            Show();
        }

        void Show()
        {
            IsOpen = true;
            var rows = new List<Menu.Row>
            {
                new Menu.Row(() => "PICTURE  " + Choices.Picture.ToString().ToUpperInvariant(), by => Choices.Picture = (Choices.Quality)Mathf.Clamp((int)Choices.Picture + by, 0, 2)),
                new Menu.Row(() => "BRIGHTNESS  " + Choices.Brightness, by => Choices.Brightness += by),
                new Menu.Row(() => "LOOK AROUND  " + Choices.Look, by => Choices.Look += by),
                new Menu.Row(() => "WRITING  " + (Choices.Large ? "LARGE" : "NORMAL"), by => Choices.Large = by > 0),
                new Menu.Row(() => "SOUND  " + Choices.Sound, by => Choices.Sound += by),
                new Menu.Row(() => microphone.Row, Ask),
                new Menu.Row("GO BACK", Close)
            };
            // A phone has nothing else to play with, and only a thumb needs help.
            if (!Phone.Here) rows.Insert(rows.Count - 2, new Menu.Row(() => PlayWith + (Choices.WithFingers ? "FINGERS" : "KEYS"), PlayWithThem));
            if (Fingers.On)
            {
                rows.Insert(3, new Menu.Row(() => "AIM HELP  " + (Choices.HelpWithAim ? "ON" : "OFF"), by => Choices.HelpWithAim = by > 0));
                rows.Insert(4, new Menu.Row(() => "AUTO SHOOT  " + (Choices.ShootsAlone ? "ON" : "OFF"), by => Choices.ShootsAlone = by > 0));
                rows.Insert(5, new Menu.Row(() => "VIEW FOLLOWS  " + (Choices.ViewFollowsHer ? "ON" : "OFF"), by => Choices.ViewFollowsHer = by > 0));
                rows.Insert(6, new Menu.Row(MoveThem, Move));
            }
            if (Phone.Here) rows.Insert(1, new Menu.Row(() => "FRAME RATE  " + Choices.Pace, by => Choices.Pace = by > 0 ? Choices.Smooth : Choices.Sparing));
            menu.Open(rows.ToArray());
        }

        const string PlayWith = "PLAY WITH  ", MoveThem = "MOVE THE BUTTONS";

        void Move()
        {
            menu.Close();
            buttons.Open(() =>
            {
                Show();
                menu.Select(MoveThem);
            });
        }

        void PlayWithThem(int by)
        {
            Choices.WithFingers = by > 0;
            Show(); // there is more to choose with fingers
            menu.Select(PlayWith);
        }

        void Ask()
        {
            IsOpen = false;
            microphone.Open(() =>
            {
                Show();
                menu.Select("YOUR VOICE");
            });
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (buttons.IsOpen)
            {
                buttons.Close(); // one page after the other
                return;
            }
            IsOpen = false;
            PlayerPrefs.Save();
            afterwards?.Invoke();
        }

        void Update()
        {
            if (lines != Screen.height) Choices.Fit(); // another window, another screen
            lines = Screen.height;
            Phone.StaysAwake = Phone.Here && Time.timeScale > 0f;
            if (!Application.isBatchMode && Application.isFocused && Time.timeScale > 0f) Judge(Time.unscaledDeltaTime);
        }

        /// <summary>One more picture took so many seconds. If they take too long, the next ones are simpler, unless the player has chosen.</summary>
        public void Judge(float took)
        {
            if (Choices.PictureWasChosen || took > NotAPicture) return;
            seconds += took;
            pictures++;
            if (seconds < JudgesAfter) return;
            if (seconds / pictures > Choices.TooSlow) Choices.Simpler();
            seconds = 0f;
            pictures = 0;
        }
    }
}
