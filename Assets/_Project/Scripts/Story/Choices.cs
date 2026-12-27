using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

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
        static bool? large;
        static int pace = Sparing;

        /// <summary>Somebody who wants to know how bright the picture should be, from -1 to 1.</summary>
        public static event Action<float> Lit;

        /// <summary>Tests keep theirs somewhere else.</summary>
        public static void UseDrawer(string name)
        {
            drawer = name;
            if (name != "") Empty(name);
            Read();
        }

        public static void Empty(string name)
        {
            foreach (string what in new[] { "look", "sound", "brightness", "picture", "large", "fingers", "aim", "alone", "view", "pace", "buttons", "who" }) PlayerPrefs.DeleteKey(name + what);
        }

        /// <summary>Everything as it was the last time.</summary>
        public static void Read()
        {
            Look = PlayerPrefs.GetInt(drawer + "look", Middle);
            Sound = PlayerPrefs.GetInt(drawer + "sound", Most);
            Brightness = PlayerPrefs.GetInt(drawer + "brightness", Middle);
            pace = PlayerPrefs.GetInt(drawer + "pace", Sparing);
            Show((Quality)Mathf.Clamp(PlayerPrefs.GetInt(drawer + "picture", (int)(Phone.Here ? Quality.Medium : Quality.High)), 0, 2));
            large = PlayerPrefs.HasKey(drawer + "large") ? PlayerPrefs.GetInt(drawer + "large") == 1 : (bool?)null;
            AimHelp.Wanted = PlayerPrefs.GetInt(drawer + "aim", 1) == 1;
            OwnTrigger.Wanted = PlayerPrefs.GetInt(drawer + "alone", 0) == 1;
            ViewFollows.Wanted = PlayerPrefs.GetInt(drawer + "view", 1) == 1;
            OwnButtons.Written = PlayerPrefs.GetString(drawer + "buttons", "");
            Hero.Now = PlayerPrefs.GetInt(drawer + "who", 0) == (int)Kid.Jay ? Kid.Jay : Kid.Wren;
            if (!Phone.Here) Fingers.Always = PlayerPrefs.GetInt(drawer + "fingers", 0) == 1;
            Fingers.Tell();
        }

        /// <summary>Whom the player wants to be. It changes nothing that has happened, so it can be changed on any evening.</summary>
        public static Kid Who
        {
            get => Hero.Now;
            set
            {
                PlayerPrefs.SetInt(drawer + "who", (int)value);
                Hero.Now = value;
            }
        }

        /// <summary>Larger writing. Until somebody has chosen, it comes together with the buttons for fingers: a phone is small.</summary>
        public static bool Large
        {
            get => large ?? Fingers.On;
            set
            {
                large = value;
                PlayerPrefs.SetInt(drawer + "large", value ? 1 : 0);
                Fingers.Tell();
            }
        }

        /// <summary>The buttons for fingers are there although nobody has touched the screen. Then the mouse is a finger.</summary>
        public static bool WithFingers
        {
            get => Fingers.Always;
            set
            {
                PlayerPrefs.SetInt(drawer + "fingers", value ? 1 : 0);
                Fingers.Always = value;
            }
        }

        /// <summary>The sight goes by itself to what a thumb nearly had in it.</summary>
        public static bool HelpWithAim
        {
            get => AimHelp.Wanted;
            set
            {
                PlayerPrefs.SetInt(drawer + "aim", value ? 1 : 0);
                AimHelp.Wanted = value;
            }
        }

        /// <summary>With something in the sight the gun goes off without a button.</summary>
        public static bool ShootsAlone
        {
            get => OwnTrigger.Wanted;
            set
            {
                PlayerPrefs.SetInt(drawer + "alone", value ? 1 : 0);
                OwnTrigger.Wanted = value;
            }
        }

        /// <summary>When she turns, the picture turns with her.</summary>
        public static bool ViewFollowsHer
        {
            get => ViewFollows.Wanted;
            set
            {
                PlayerPrefs.SetInt(drawer + "view", value ? 1 : 0);
                ViewFollows.Wanted = value;
            }
        }

        /// <summary>The buttons for fingers stay where the player has put them.</summary>
        public static void KeepButtons()
        {
            PlayerPrefs.SetString(drawer + "buttons", OwnButtons.Written);
            PlayerPrefs.Save();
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

        /// <summary>Pictures in a second that a phone may choose between. A thumb feels the difference, and so does whoever holds the phone: with the many it gets hot.</summary>
        public const int Smooth = 60, Sparing = 30;

        /// <summary>How many of them a phone shows. A computer draws as many as its screen can take.</summary>
        public static int Pace
        {
            get => pace;
            set
            {
                pace = value > Sparing ? Smooth : Sparing;
                PlayerPrefs.SetInt(drawer + "pace", pace);
                Application.targetFrameRate = Wanted;
                Fit();
            }
        }

        static int Wanted => Phone.Here ? pace : -1;

        /// <summary>How many dots are really drawn for each one on the screen, from side to side. The rest is filled in.</summary>
        public static float Finest(Quality picture) => picture == Quality.High ? 1f : picture == Quality.Medium ? 0.85f : 0.67f;

        /// <summary>The same on a screen with so many lines. Except on High, a finer screen is no more work: Low draws about 540 lines, Medium about 920. A phone has a small screen, and is spared a little more.</summary>
        public static float Share(Quality picture, int lines)
        {
            if (Phone.Here) return picture == Quality.High ? Mathf.Min(1080f / lines, 1f) : picture == Quality.Medium ? Mathf.Min(720f / lines, 0.9f) : Mathf.Min(540f / lines, 0.75f);
            if (picture == Quality.High) return 1f;
            float enough = picture == Quality.Medium ? Mathf.Max(920f / lines, 0.5f) : Mathf.Max(540f / lines, 0.4f);
            return Mathf.Min(enough, Finest(picture));
        }

        /// <summary>In the distance a phone shows simpler models. How many lines of the screen they may be wrong by: two of the dots that are really drawn, on High one and a half. A computer draws everything.</summary>
        public static float Rough(Quality picture, int lines) => Phone.Here ? (picture == Quality.High ? 1.5f : 2f) / Share(picture, lines) : 1f;

        /// <summary>Whether a phone has the time to make its small picture larger with care, so that edges stay edges. Without it the picture is simply pulled larger, and soft.</summary>
        static bool Careful => pace == Sparing && picture != Quality.Low;

        /// <summary>For the screen as it is now.</summary>
        public static void Fit()
        {
            var pipe = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipe != null) pipe.renderScale = Share(picture, Screen.height);
            if (!Phone.Here) return;
            if (pipe != null) pipe.upscalingFilter = Careful ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Linear;
            QualitySettings.meshLodThreshold = Rough(picture, Screen.height);
        }

        /// <summary>Longer than so many seconds for one picture, and it is not keeping up.</summary>
        public static float TooSlow => !Phone.Here ? 1f / 40f : pace == Smooth ? 1f / 50f : 1f / 26f;

        static readonly int Bumps = Shader.PropertyToID("_PhoneBumps");

        static void Show(Quality wanted)
        {
            picture = wanted;
            Shader.SetKeyword(GlobalKeyword.Create(Phone.Keyword), Phone.Here);
            Application.targetFrameRate = Wanted;
            if (Phone.Here)
            {
                // No mist that has to be worked out, no second look at the lake, and only as many lamps as it can draw.
                Air.Steps = 0;
                Mirror.Fineness = 0f;
                Forest.Nearness = wanted == Quality.High ? 0.5f : wanted == Quality.Medium ? 0.45f : 0.35f; // leaves behind leaves behind leaves: nothing costs a phone more
                Forest.Thinnest = wanted == Quality.High ? 0.6f : wanted == Quality.Medium ? 0.5f : 0.35f;
                Shader.SetGlobalFloat(Bumps, wanted == Quality.High ? 45f : wanted == Quality.Medium ? 22f : 8f); // metres
                Lamps.Most = wanted == Quality.High ? 28 : wanted == Quality.Medium ? 20 : 12;
                Use("Phone " + wanted);
                return;
            }
            Lamps.Most = 0;
            Forest.Thinnest = 1f;
            Air.Steps = wanted == Quality.High ? 28 : wanted == Quality.Medium ? 18 : 12;
            Forest.Nearness = wanted == Quality.High ? 1f : wanted == Quality.Medium ? 0.8f : 0.5f;
            Mirror.Fineness = wanted == Quality.High ? 0.5f : wanted == Quality.Medium ? 0.4f : 0.3f;
            Use(wanted.ToString());
        }

        static void Use(string name)
        {
            int level = Array.IndexOf(QualitySettings.names, name);
            if (level >= 0 && level != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(level, true);
            Fit();
        }

        static int Kept(string what, int value)
        {
            value = Mathf.Clamp(value, Least, Most);
            PlayerPrefs.SetInt(drawer + what, value);
            return value;
        }
    }
}
