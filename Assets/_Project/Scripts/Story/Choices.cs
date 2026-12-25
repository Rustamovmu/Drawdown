using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>What the player has chosen on the page with the settings. It takes effect at once, and this computer keeps it.</summary>
    public static class Choices
    {
        public enum Quality { Low, Medium, High }

        /// <summary>1 to 10 for all of them. 5 is what the game was made for, and sound is best loud.</summary>
        public const int Least = 1, Most = 10, Middle = 5;

        static string drawer = "";
        static int look, sound, brightness;
        static Quality picture;

        /// <summary>Somebody who wants to know how bright the picture should be, from -1 to 1.</summary>
        public static event Action<float> Lit;

        /// <summary>Tests keep theirs somewhere else.</summary>
        public static void UseDrawer(string name)
        {
            drawer = name;
            if (name != "") foreach (string what in new[] { "look", "sound", "brightness", "picture" }) PlayerPrefs.DeleteKey(name + what);
            Read();
        }

        /// <summary>Everything as it was the last time.</summary>
        public static void Read()
        {
            Look = PlayerPrefs.GetInt(drawer + "look", Middle);
            Sound = PlayerPrefs.GetInt(drawer + "sound", Most);
            Brightness = PlayerPrefs.GetInt(drawer + "brightness", Middle);
            Show((Quality)Mathf.Clamp(PlayerPrefs.GetInt(drawer + "picture", (int)Quality.High), 0, 2));
        }

        public static int Look
        {
            get => look;
            set
            {
                look = Kept("look", value);
                PlayerInputReader.LookSpeed = look / (float)Middle;
            }
        }

        public static int Sound
        {
            get => sound;
            set
            {
                sound = Kept("sound", value);
                AudioListener.volume = sound * sound / (float)(Most * Most);
            }
        }

        public static int Brightness
        {
            get => brightness;
            set
            {
                brightness = Kept("brightness", value);
                Lit?.Invoke(Light);
            }
        }

        public static float Light => (brightness - Middle) * 0.06f;

        /// <summary>How much work the picture may be. Setting it is the player's word; see <see cref="Simpler"/>.</summary>
        public static Quality Picture
        {
            get => picture;
            set
            {
                PlayerPrefs.SetInt(drawer + "picture", (int)value);
                Show(value);
            }
        }

        public static bool PictureWasChosen => PlayerPrefs.HasKey(drawer + "picture");

        /// <summary>One step down, because this computer cannot keep up. That is not the player's word, and it is tried again the next time.</summary>
        public static void Simpler()
        {
            if (picture > Quality.Low) Show(picture - 1);
        }

        static void Show(Quality wanted)
        {
            picture = wanted;
            Air.Steps = wanted == Quality.High ? 28 : wanted == Quality.Medium ? 18 : 12;
            Mirror.Fineness = wanted == Quality.High ? 0.5f : wanted == Quality.Medium ? 0.4f : 0.3f;
            int level = Array.IndexOf(QualitySettings.names, wanted.ToString());
            if (level >= 0 && level != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(level, true);
        }

        static int Kept(string what, int value)
        {
            value = Mathf.Clamp(value, Least, Most);
            PlayerPrefs.SetInt(drawer + what, value);
            return value;
        }
    }
}
