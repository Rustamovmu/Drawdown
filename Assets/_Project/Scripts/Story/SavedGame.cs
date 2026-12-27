using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>What is kept between two evenings: what has happened, what is on her tapes, and what she has found.</summary>
    [Serializable]
    public class SavedGame
    {
        const int Newest = 1;

        [Serializable] public struct Heard { public string cue; public float at, loudness; public int take; }
        [Serializable] public struct Reel { public float length; public Heard[] marks; }
        [Serializable] public struct Arm { public Weapon.Kind kind; public Weapon.Make make; public int loaded, spare; public bool onlyRounds; }

        public int version = Newest;
        public Story.Fact happened;
        public int selected;
        public Reel[] tapes = new Reel[0];
        public Arm[] weapons = new Arm[0];
        /// <summary>What does not lie about any more.</summary>
        public string[] taken = new string[0];
        /// <summary>Which of the monsters will not get up again.</summary>
        public string[] fallen = new string[0];
        /// <summary>Whose voices she has on tape, and which names stand on the stone.</summary>
        public string[] known = new string[0], written = new string[0];
        /// <summary>Where something has come up behind her already.</summary>
        public Vector3[] places = new Vector3[0];
        /// <summary>How badly she is hurt, and how many bandages she has left.</summary>
        public int hurt, bandages;
        /// <summary>How many of the ten she has brought down.</summary>
        public int level;
        /// <summary>What she has in her purse.</summary>
        public int coins;

        /// <summary>Where it is kept. Tests keep theirs somewhere else.</summary>
        public static string Folder { get; set; }
        static string File_ => Path.Combine(string.IsNullOrEmpty(Folder) ? Application.persistentDataPath : Folder, "first chapter.json");

        public string Written() => JsonUtility.ToJson(this, true);

        /// <summary>Null if it cannot be read.</summary>
        public static SavedGame Read(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            try
            {
                var game = JsonUtility.FromJson<SavedGame>(text);
                return game != null && game.version == Newest ? game : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public static Reel Pack(Tape tape) => new Reel
        {
            length = tape.Length,
            marks = tape.Marks.Where(m => !m.Cue.spoken).Select(m => new Heard { cue = m.Cue.name, at = m.At, loudness = m.Loudness, take = m.Take }).ToArray()
        };

        public static Tape Unpack(Reel reel, Func<string, SoundCue> find)
        {
            var tape = new Tape();
            foreach (Heard one in (reel.marks ?? new Heard[0]).OrderBy(m => m.at))
            {
                SoundCue cue = find(one.cue);
                if (cue == null) continue;
                tape.Advance(Mathf.Max(0f, one.at - tape.Length));
                tape.Write(cue, one.take, one.loudness);
            }
            tape.Advance(Mathf.Max(0f, reel.length - tape.Length));
            return tape;
        }

        // ---- on the disk ----

        public static SavedGame Load()
        {
            try
            {
                return File.Exists(File_) ? Read(File.ReadAllText(File_)) : null;
            }
            catch (IOException problem)
            {
                Debug.LogWarning("The saved game cannot be read: " + problem.Message);
                return null;
            }
        }

        public void Store()
        {
            try
            {
                // First beside it: if the power fails in the middle, the last one is still whole.
                string fresh = File_ + ".new";
                File.WriteAllText(fresh, Written());
                if (File.Exists(File_)) File.Replace(fresh, File_, null);
                else File.Move(fresh, File_);
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogWarning("The game could not be saved: " + problem.Message);
            }
        }

        public static void Forget()
        {
            try
            {
                if (File.Exists(File_)) File.Delete(File_);
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogWarning("The saved game could not be deleted: " + problem.Message);
            }
        }
    }
}
