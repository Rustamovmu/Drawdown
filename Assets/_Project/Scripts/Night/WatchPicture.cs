using System.IO;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// A photograph of the clock on the table, with the paper of that night in it. The photograph has been taken once, with an empty paper;
    /// the stamps, the red pencil and the note under it belong to whoever was out. Made by ArtSource/Blender/watch_photo.py.
    /// </summary>
    public static class WatchPicture
    {
        // As watch_photo.py and make_watch_dial.py say: where the paper is, and where on it the rings of the six keys are.
        static readonly Vector2 Middle = new Vector2(540f, 555.8f);
        const float Radius = 372.4f, FirstRing = 0.800f, LastRing = 0.350f, Rim = 0.955f, Hub = 0.115f;
        const float NoteLeft = 138f, NoteWide = 640f;

        static readonly Color Stamp = new Color(0.10f, 0.15f, 0.20f), Red = new Color(0.72f, 0.13f, 0.09f), Pencil = new Color(0.20f, 0.20f, 0.24f);

        static Vector2 On(float share, float degrees) => Middle + new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), -Mathf.Cos(degrees * Mathf.Deg2Rad)) * (Radius * share);

        public static Texture2D Of(Texture2D photo, NightResult night)
        {
            var ink = new Ink(photo);
            const float ring = (FirstRing - LastRing) / NightPlan.Keys;
            foreach (NightResult.Stamp stamp in night.stamps)
            {
                float angle = Hours.Angle(stamp.minute), share = FirstRing - (stamp.key - 0.5f) * ring;
                ink.Write(stamp.key.ToString(), On(share, angle), Radius * ring * 0.72f, 3.4f, Stamp, angle, true, 1f);
                ink.Line(Stamp, 3f, 1f, On(share + ring * 0.46f, angle - 1.6f), On(share + ring * 0.46f, angle + 1.6f));
            }
            // How far it goes: to the rim, and there a cross. Or six o'clock, with a ring round it.
            float ends = Hours.Angle(night.lived ? NightPlan.Dawn : night.minute);
            if (night.lived) ink.Ring(On(0.885f, 180f), 38f, 34f, Red, 5f);
            else
            {
                ink.Line(Red, 3.6f, 0.85f, On(Hub, ends), On(Rim, ends));
                Vector2 at = On(Rim - 0.03f, ends);
                ink.Line(Red, 6f, 0.95f, at + new Vector2(-17f, -15f), at + new Vector2(16f, 17f));
                ink.Line(Red, 6f, 0.95f, at + new Vector2(15f, -17f), at + new Vector2(-16f, 15f));
            }
            Note(ink, "NIGHT " + night.number, 1196f, 46f, 5.2f, Pencil);
            Note(ink, night.lived ? "STILL HERE AT DAWN." : "UNTIL " + Hours.Digits(night.minute) + (night.by == "" ? "." : ", THEN " + night.by + "."), 1258f, 30f, 3.6f, Pencil);
            Note(ink, (night.keys == 1 ? "1 KEY" : night.keys + " KEYS") + (night.fallen > 0 ? ", " + night.fallen + " PUT DOWN" : "") + ".", 1313f, 30f, 3.6f, Pencil);
            // The stamp of the office it has to be handed in at.
            const float leans = -6f;
            ink.Write("DRAWDOWN", new Vector2(792f, 1151f), 29f, 4.4f, Red, leans, true, 0.8f);
            ink.Write("PELL LAKE 1987", new Vector2(796f, 1189f), 15f, 2.6f, Red, leans, true, 0.8f);
            ink.Line(Red, 3f, 0.75f, new Vector2(664f, 1138f), new Vector2(911f, 1112f), new Vector2(920f, 1196f), new Vector2(673f, 1222f), new Vector2(664f, 1138f));
            return ink.Dry();
        }

        /// <summary>As large as the slip of paper allows.</summary>
        static void Note(Ink ink, string words, float line, float tall, float pen, Color colour) =>
            ink.Write(words, new Vector2(NoteLeft, line), Mathf.Min(tall, tall * NoteWide / Ink.Wide(words, tall)), pen, colour, -0.8f);

        /// <summary>Writes it where pictures belong, and says where that is.</summary>
        public static string Keep(Texture2D picture, NightResult night, string folder)
        {
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "Drawdown night " + night.number + (night.lived ? " dawn" : " " + Mathf.FloorToInt(night.minute)) + " " + night.keys + ".png");
            File.WriteAllBytes(path, picture.EncodeToPNG());
            return path;
        }
    }
}
