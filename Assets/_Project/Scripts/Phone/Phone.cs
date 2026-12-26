using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Whether the game is played on a phone. Whatever is lighter there asks here. In the editor a computer can pretend to be one:
    /// choose "Simulator" instead of "Game" over the picture, or start the editor with "-phone".
    /// </summary>
    public static class Phone
    {
        public const string Word = "-phone";
        /// <summary>What the shaders ask.</summary>
        public const string Keyword = "DRAWDOWN_PHONE";

        static string[] words;
        static bool? pretends;
        static bool here, asked;

        public static bool Here
        {
            get
            {
                if (!asked)
                {
                    asked = true;
                    here = pretends ?? (UnityEngine.Device.Application.isMobilePlatform || Said(Words) && CanPretend);
                }
                return here;
            }
        }

        /// <summary>The game for computers does not carry the shaders for it.</summary>
        static bool CanPretend => Application.isEditor || Debug.isDebugBuild;

        /// <summary>Tests say it like this. Nothing: it is what it is.</summary>
        public static bool? Pretends
        {
            get => pretends;
            set
            {
                pretends = value;
                asked = false;
            }
        }

        public static bool Said(string[] these) => Array.IndexOf(these, Word) >= 0;

        /// <summary>The words the game was started with. Android has no command line: there they come with the wish to open it (docs/android/try.sh sends them).</summary>
        public static string[] Words => words ??= Read();

        static string[] Read()
        {
            string[] these = Environment.GetCommandLineArgs();
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var wish = activity.Call<AndroidJavaObject>("getIntent");
            string more = wish.Call<string>("getStringExtra", "words");
            if (!string.IsNullOrEmpty(more)) these = more.Split(' ');
#endif
            return these;
        }

        /// <summary>A phone goes dark when nobody touches it. While she walks it must not, and during a pause it may.</summary>
        public static bool StaysAwake
        {
            get => awake;
            set
            {
                if (awake == value) return;
                awake = value;
                Screen.sleepTimeout = value ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
            }
        }

        static bool awake;
    }
}
