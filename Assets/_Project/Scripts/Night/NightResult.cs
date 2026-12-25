using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>What is left of a night: how long she was out, and what the paper in the clock says.</summary>
    [Serializable]
    public class NightResult
    {
        [Serializable]
        public struct Stamp
        {
            /// <summary>The number on the key, from 1 to 6.</summary>
            public int key;
            public float minute;
        }

        public int number, keys, fallen, shots;
        public bool lived;
        public float minute;
        /// <summary>What it was that got hold of her.</summary>
        public string by = "";
        public Stamp[] stamps = new Stamp[0];

        /// <summary>To compare two of them: first how long, then how many keys.</summary>
        public float Worth => (lived ? NightPlan.Dawn : minute) * 100f + keys;

        /// <summary>In one row of a list.</summary>
        public string InShort => $"NIGHT {number}. {(lived ? "DAWN" : Hours.Digits(minute))}, {(keys == 1 ? "1 KEY" : keys + " KEYS")}";

        /// <summary>For a message to somebody who may want to do better.</summary>
        public static string Tell(NightResult it)
        {
            string many = it.keys == 1 ? "1 key" : it.keys + " keys";
            string end = it.lived ? "Still there at dawn" : "Lasted until " + Hours.Digits(it.minute) + (it.by == "" ? "" : ", then " + it.by.ToLowerInvariant());
            return $"DRAWDOWN, NIGHT {it.number}\n{end}. {many}, {it.fallen} put down.\nSame night, same number: can you do better?";
        }
    }

    /// <summary>The nights so far, kept beside the story and never mixed with it.</summary>
    [Serializable]
    public class NightBook
    {
        const int Most = 40;

        public List<NightResult> nights = new List<NightResult>();

        static string File_ => Path.Combine(string.IsNullOrEmpty(SavedGame.Folder) ? Application.persistentDataPath : SavedGame.Folder, "nights.json");

        public NightResult Best => nights.OrderByDescending(n => n.Worth).FirstOrDefault();

        public static NightBook Load()
        {
            try
            {
                return File.Exists(File_) ? JsonUtility.FromJson<NightBook>(File.ReadAllText(File_)) ?? new NightBook() : new NightBook();
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
            {
                return new NightBook(); // whatever is in it, she can still go out
            }
        }

        /// <summary>The best one always stays, and otherwise the last ones.</summary>
        public void Add(NightResult one)
        {
            nights.Add(one);
            NightResult best = Best;
            while (nights.Count > Most) nights.RemoveAt(nights[0] == best ? 1 : 0);
            try
            {
                File.WriteAllText(File_, JsonUtility.ToJson(this, true));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("The night could not be written down: " + e.Message);
            }
        }
    }
}
