using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Where the player wants the buttons for fingers, how large, and how clear. On foot and driving are two screens.
    /// A place counts from the nearest corner, so that it is still right on another screen.
    /// </summary>
    public static class OwnButtons
    {
        public struct Place
        {
            public Vector2 Corner, At;
            /// <summary>Times as large as usual, and from 1 to nearly not there.</summary>
            public float Size, Clear;
            public bool Moved;
        }

        /// <summary>Units. A thumb does not find anything smaller.</summary>
        public const float Smallest = 80f;
        const float Least = 0.6f, Most = 2f, Faintest = 0.2f, Step = 0.1f, Furthest = 4000f;
        const int TheStick = -1;
        const string OnFoot = "foot", Driving = "drive", Stick = "Stick";

        static readonly Dictionary<(bool rides, int key), Place> places = new Dictionary<(bool, int), Place>();
        static readonly Vector2 StickStands = new Vector2(225f, 205f);

        public static void Forget() => places.Clear();

        public static void Forget(bool rides)
        {
            foreach (var one in places.Keys.Where(k => k.rides == rides).ToArray()) places.Remove(one);
        }

        public static Place Of(bool rides, FingerKey key) => Of(rides, (int)key);
        public static Place OfStick => Of(false, TheStick);
        static Place Of(bool rides, int key) => places.TryGetValue((rides, key), out Place place) ? place : new Place { Size = 1f, Clear = 1f };

        public static void Put(bool rides, FingerKey key, Vector2 at, Vector2 screen) => Put(rides, (int)key, at, screen);
        public static void PutStick(Vector2 at, Vector2 screen) => Put(false, TheStick, at, screen);
        public static void Resize(bool rides, FingerKey key, int steps) => Change(rides, (int)key, steps, 0);
        public static void ResizeStick(int steps) => Change(false, TheStick, steps, 0);
        public static void Fade(bool rides, FingerKey key, int steps) => Change(rides, (int)key, 0, steps);
        public static void FadeStick(int steps) => Change(false, TheStick, 0, steps);

        static void Put(bool rides, int key, Vector2 at, Vector2 screen)
        {
            Place place = Of(rides, key);
            place.Corner = new Vector2(at.x > screen.x * 0.5f ? 1f : 0f, at.y > screen.y * 0.5f ? 1f : 0f);
            place.At = at - Vector2.Scale(place.Corner, screen) - FingerScreen.Aside(place.Corner);
            place.Moved = true;
            places[(rides, key)] = place;
        }

        static void Change(bool rides, int key, int larger, int clearer)
        {
            Place place = Of(rides, key);
            place.Size = Mathf.Clamp(Mathf.Round((place.Size + larger * Step) / Step) * Step, Least, Most);
            place.Clear = Mathf.Clamp(Mathf.Round((place.Clear + clearer * Step) / Step) * Step, Faintest, 1f);
            places[(rides, key)] = place;
        }

        /// <summary>The buttons that are there now, put where the player wants them. None of them leaves the screen.</summary>
        public static void Arrange(bool rides, List<FingerPlan.Button> list, Vector2 screen)
        {
            if (places.Count == 0) return;
            for (int i = 0; i < list.Count; i++)
            {
                FingerPlan.Button one = list[i];
                if (!places.TryGetValue((rides, (int)one.Key), out Place place)) continue;
                float wide = Mathf.Max(one.Wide * place.Size, Smallest);
                Vector2 corner = place.Moved ? place.Corner : one.Corner, at = Within(place.Moved ? place.At : one.At, corner, wide * 0.5f, screen);
                list[i] = new FingerPlan.Button(one.Key, one.Sign, new FingerPlan.Button(at.x, at.y, wide, corner.y, corner.x));
            }
        }

        public static void Arrange(ThumbStick stick, Vector2 screen)
        {
            Place place = OfStick;
            stick.Size = place.Size;
            stick.Middle = (place.Moved ? Vector2.Scale(place.Corner, screen) + Within(place.At, place.Corner, stick.Far, screen) : StickStands) + FingerScreen.Aside(place.Corner);
        }

        static Vector2 Within(Vector2 at, Vector2 corner, float half, Vector2 screen)
        {
            Vector2 from = Vector2.Scale(corner, screen);
            at += from;
            return new Vector2(Mathf.Clamp(at.x, half, Mathf.Max(half, screen.x - half)), Mathf.Clamp(at.y, half, Mathf.Max(half, screen.y - half))) - from;
        }

        /// <summary>All of it in one line, to be kept. What cannot be read is as it usually is.</summary>
        public static string Written
        {
            get => string.Join(";", places.Select(p => string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4} {5} {6} {7} {8}", p.Key.rides ? Driving : OnFoot, p.Key.key == TheStick ? Stick : ((FingerKey)p.Key.key).ToString(),
                p.Value.Corner.x, p.Value.Corner.y, p.Value.At.x, p.Value.At.y, p.Value.Size, p.Value.Clear, p.Value.Moved ? 1 : 0)));
            set
            {
                places.Clear();
                foreach (string line in (value ?? "").Split(';'))
                {
                    string[] words = line.Split(' ');
                    if (words.Length != 9 || words[0] != OnFoot && words[0] != Driving) continue;
                    int key = TheStick;
                    if (words[1] != Stick)
                    {
                        if (!Enum.TryParse(words[1], out FingerKey known) || !Enum.IsDefined(typeof(FingerKey), known)) continue;
                        key = (int)known;
                    }
                    var numbers = new float[7];
                    bool right = true;
                    for (int i = 0; i < numbers.Length; i++) right &= float.TryParse(words[i + 2], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i]) && Mathf.Abs(numbers[i]) < Furthest;
                    if (!right) continue;
                    places[(words[0] == Driving, key)] = new Place
                    {
                        Corner = new Vector2(numbers[0] > 0.5f ? 1f : 0f, numbers[1] > 0.5f ? 1f : 0f),
                        At = new Vector2(numbers[2], numbers[3]),
                        Size = Mathf.Clamp(numbers[4], Least, Most),
                        Clear = Mathf.Clamp(numbers[5], Faintest, 1f),
                        Moved = numbers[6] > 0.5f
                    };
                }
            }
        }
    }
}
