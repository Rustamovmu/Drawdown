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

        /// <summary>
        /// From the edges of the glass a swipe goes "back" on most phones, and the stick is right beside one of them.
        /// While she walks the lower part of both is hers, or a thumb that lands too far out would stop the evening in the middle of a chase.
        /// </summary>
        public static bool KeepsEdges
        {
            get => keeps;
            set
            {
                if (keeps == value) return;
                keeps = value;
                Ask(value);
            }
        }

        static bool keeps;
        const float ThumbsReach = 0.72f, Deep = 0.08f; // shares of the height and of the width

        /// <summary>What she keeps, as a phone counts it: in dots, and downwards. Higher up a swipe still goes back.</summary>
        public static RectInt[] Edges(int wide, int high)
        {
            int top = Mathf.RoundToInt(high * (1f - ThumbsReach)), deep = Mathf.RoundToInt(wide * Deep);
            return new[] { new RectInt(0, top, deep, high - top), new RectInt(wide - deep, top, deep, high - top) };
        }

        static void Ask(bool forThem)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                try // whatever goes wrong on that side would take the whole game with it
                {
                    using var window = activity.Call<AndroidJavaObject>("getWindow");
                    using var glass = window.Call<AndroidJavaObject>("getDecorView");
                    using var these = new AndroidJavaObject("java.util.ArrayList");
                    if (forThem)
                        foreach (RectInt one in Edges(glass.Call<int>("getWidth"), glass.Call<int>("getHeight")))
                        {
                            using var edge = new AndroidJavaObject("android.graphics.Rect", one.xMin, one.yMin, one.xMax, one.yMax);
                            these.Call<bool>("add", edge);
                        }
                    glass.Call("setSystemGestureExclusionRects", these);
                }
                catch (Exception why)
                {
                    Debug.LogWarning("The edges of the glass stay with the phone: " + why.Message);
                }
                finally
                {
                    activity.Dispose();
                }
            }));
#endif
        }
    }
}
