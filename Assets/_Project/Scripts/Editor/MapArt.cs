using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>
    /// Draws the map from the land itself: its hills, its shore, its roads, its forest, and every house as it stands in the street.
    /// So the map is always right. The names are not on this picture: they are written over it, and stay sharp and upright.
    /// </summary>
    static class MapArt
    {
        const string File = "Assets/_Project/Art/Map/PellLake.jpg";
        const int Size = 4096, Coarse = 1024;
        const float Metres = Land.East - Land.West, Pixel = Metres / Size;
        const float Contour = 8f, TreeEvery = 8.5f, HouseFrom = 1.9f, SmallHouse = 1.8f;

        static readonly Color Paper = Rgb(222, 208, 174), Wood = Rgb(170, 176, 132), Fir = Rgb(98, 112, 78), Hill = Rgb(164, 128, 88);
        static readonly Color Water = Rgb(150, 178, 180), Shore = Rgb(62, 92, 102), Pencil = Rgb(74, 98, 108), Ink = Rgb(66, 48, 38);
        static readonly Color MainRoad = Rgb(210, 104, 60), SideRoad = Rgb(248, 239, 212), Lane = Rgb(126, 98, 68), House = Rgb(84, 58, 46), Corn = Rgb(196, 160, 80), Concrete = Rgb(176, 168, 152);

        /// <summary>Everything that has a roof, and what stands among it that has none.</summary>
        static readonly string[] Towns = { "Buildings", "Out of town", "Places", "Shore", "Old Pell" }, NoHouses = { "Main Street", "Under the dam", "Round the fire", "Dam", "Bank", "Radio mast", "Cemetery" };

        static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        public static Texture2D Picture() => AssetDatabase.LoadAssetAtPath<Texture2D>(File);

        public static void Draw()
        {
            float[] height = Field(Land.Height), inshore = Field((x, z) => Mathf.Min(Land.Inshore(x, z), Land.DamX - x)), // behind the dam it is dry
                 woods = Field((x, z) => { float thick = Forest.Thickness(x, z); return Land.Smooth(0f, 0.12f, thick) * (0.74f + 0.26f * thick); }), old = Field((x, z) => Mathf.PerlinNoise(x / 90f + 5f, z / 90f + 9f) * 0.6f + Mathf.PerlinNoise(x / 21f, z / 21f) * 0.4f);
            float[] main = Far(), side = Far(), lane = Far(), path = Far();
            foreach (Land.Road road in Land.Roads)
                Stroke(road.Name == "County road" || road.Name == "Main Street" ? main : road.Surface == Surface.Gravel ? lane : side, road.Points.Select(p => new Vector2(p.x, p.z)).ToArray(), Mathf.Max(road.Width, 5f) * 0.5f);
            Stroke(side, new[] { new Vector2(0f, -34f), new Vector2(0f, Land.StreetLength) }, 4f);
            Stroke(side, new[] { new Vector2(Land.DamX, Land.DamSouth - 12f), new Vector2(Land.DamX, Land.DamNorth + 12f) }, 3f);
            Stroke(path, new[] { new Vector2(0f, Land.StreetLength + 14f), new Vector2(0f, 214f) }, 1.4f);
            byte[] houses = Houses();

            var picture = new Color[Size * Size];
            Parallel.For(0, Size, row =>
            {
                for (int column = 0; column < Size; column++)
                {
                    int i = row * Size + column;
                    float x = Land.West + (column + 0.5f) * Pixel, z = Land.South + (row + 0.5f) * Pixel, wet = At(inshore, column, row), age = At(old, column, row);
                    Color paint = Paper * (0.93f + 0.13f * age);
                    paint = Color.Lerp(paint, Wood * (0.93f + 0.13f * age), At(woods, column, row) * 0.92f);

                    float high = At(height, column, row), across = At(height, column + 6, row) - high, along = At(height, column, row + 6) - high;
                    float steep = Mathf.Sqrt(across * across + along * along) / (6f * Pixel), off = Mathf.Abs(Mathf.Repeat(high / Contour + 0.5f, 1f) - 0.5f) * Contour;
                    if (wet < 0f && steep > 0.02f) paint = Color.Lerp(paint, Hill, 0.55f * Line(off / steep, 0.75f));

                    if (wet > -1f)
                    {
                        Color lake = Water * (0.97f + 0.06f * age);
                        foreach (float ring in new[] { 5f, 12f, 22f }) lake = Color.Lerp(lake, Shore, (0.42f - ring * 0.012f) * Line(Mathf.Abs(wet - ring), 0.55f));
                        paint = Color.Lerp(paint, lake, Mathf.Clamp01(wet + 0.5f));
                        paint = Color.Lerp(paint, Shore, 0.9f * Line(Mathf.Abs(wet), 1.1f));
                    }
                    if (Land.Corn.Contains(new Vector2(x, z))) paint = Color.Lerp(paint, Corn, Mathf.Repeat(x, 4f) < 1.7f ? 0.85f : 0.25f);

                    paint = Road(paint, path[i], Pencil, Pencil, 0f, Mathf.Repeat(z, 7f) < 4.2f ? 0.7f : 0f);
                    paint = Road(paint, lane[i], Lane, Lane, 0f, 0.9f);
                    paint = Road(paint, Mathf.Min(side[i], main[i]), Ink, Ink, 1.3f, 0.9f);
                    paint = Road(paint, side[i], SideRoad, SideRoad, 0f, 1f);
                    paint = Road(paint, main[i], MainRoad, MainRoad, 0f, 1f);
                    picture[i] = paint;
                }
            });
            Trees(picture);
            Graves(picture);
            Paint(picture, houses);
            Folds(picture);

            var drawn = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            drawn.SetPixels(picture);
            Directory.CreateDirectory(Path.GetDirectoryName(File));
            System.IO.File.WriteAllBytes(File, drawn.EncodeToJPG(90));
            Object.DestroyImmediate(drawn);
            AssetDatabase.ImportAsset(File);
            var importer = (TextureImporter)AssetImporter.GetAtPath(File);
            importer.maxTextureSize = Size;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 1;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        // ---- the land ----

        static float[] Field(System.Func<float, float, float> of)
        {
            var field = new float[Coarse * Coarse];
            float step = Metres / Coarse;
            of(0f, 0f); // whatever it has to look up first, it looks up here
            Parallel.For(0, Coarse, row =>
            {
                for (int column = 0; column < Coarse; column++) field[row * Coarse + column] = of(Land.West + (column + 0.5f) * step, Land.South + (row + 0.5f) * step);
            });
            return field;
        }

        static float At(float[] field, int column, int row)
        {
            float x = Mathf.Clamp((column + 0.5f) * Coarse / Size - 0.5f, 0f, Coarse - 1.001f), z = Mathf.Clamp((row + 0.5f) * Coarse / Size - 0.5f, 0f, Coarse - 1.001f);
            int left = (int)x, low = (int)z, at = low * Coarse + left;
            return Mathf.Lerp(Mathf.Lerp(field[at], field[at + 1], x - left), Mathf.Lerp(field[at + Coarse], field[at + Coarse + 1], x - left), z - low);
        }

        /// <summary>1 on a line that is so many metres to each side of nought, and softly nothing beside it.</summary>
        static float Line(float away, float half) => Mathf.Clamp01((half - away) / Pixel + 0.5f);

        // ---- the roads ----

        static float[] Far() => Enumerable.Repeat(99f, Size * Size).ToArray();

        /// <summary>Metres to the edge of a road; less than nothing on it.</summary>
        static void Stroke(float[] into, Vector2[] points, float half)
        {
            for (int p = 1; p < points.Length; p++)
            {
                Vector2 a = points[p - 1], b = points[p], way = b - a;
                float reach = half + 4f;
                int left = Column(Mathf.Min(a.x, b.x) - reach), right = Column(Mathf.Max(a.x, b.x) + reach), low = Row(Mathf.Min(a.y, b.y) - reach), high = Row(Mathf.Max(a.y, b.y) + reach);
                for (int row = low; row <= high; row++)
                    for (int column = left; column <= right; column++)
                    {
                        var at = new Vector2(Land.West + (column + 0.5f) * Pixel, Land.South + (row + 0.5f) * Pixel);
                        float share = way.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(at - a, way) / way.sqrMagnitude) : 0f, away = Vector2.Distance(at, a + way * share) - half;
                        int i = row * Size + column;
                        if (away < into[i]) into[i] = away;
                    }
            }
        }

        static int Column(float x) => Mathf.Clamp(Mathf.FloorToInt((x - Land.West) / Pixel), 0, Size - 1);
        static int Row(float z) => Mathf.Clamp(Mathf.FloorToInt((z - Land.South) / Pixel), 0, Size - 1);

        static Color Road(Color under, float away, Color _, Color paint, float wider, float strong) => away > 6f ? under : Color.Lerp(under, paint, strong * Line(away - wider, 0f));

        // ---- the forest ----

        static void Trees(Color[] picture)
        {
            var chance = new System.Random(1987);
            for (float z = Land.South; z < Land.North; z += TreeEvery)
                for (float x = Land.West; x < Land.East; x += TreeEvery)
                {
                    float at = x + (float)chance.NextDouble() * TreeEvery * 0.8f, up = z + (float)chance.NextDouble() * TreeEvery * 0.8f, tall = 3.2f + 1.6f * (float)chance.NextDouble();
                    if (chance.NextDouble() > Forest.Thickness(at, up) * 0.85f) continue;
                    // Two strokes and a trunk, as one draws a fir with a pencil.
                    for (int row = Row(up - 1f); row <= Row(up + tall); row++)
                    {
                        float share = Mathf.InverseLerp(up, up + tall, Land.South + (row + 0.5f) * Pixel), half = (1f - share) * tall * 0.34f;
                        for (int column = Column(at - half - 0.6f); column <= Column(at + half + 0.6f); column++)
                        {
                            float beside = Mathf.Abs(Land.West + (column + 0.5f) * Pixel - at);
                            float ink = share <= 0f ? 0.75f * Line(beside, 0.25f) : Mathf.Max(0.35f * Line(beside, half), 0.85f * Line(Mathf.Abs(beside - half), 0.35f));
                            int i = row * Size + column;
                            picture[i] = Color.Lerp(picture[i], Fir, ink);
                        }
                    }
                }
        }

        /// <summary>A small cross for every few of them.</summary>
        static void Graves(Color[] picture)
        {
            Land.Plot yard = Land.Plot.Named("Cemetery");
            for (float z = -15f; z <= 15f; z += 7.5f)
                for (float x = -18f; x <= 18f; x += 7.2f)
                {
                    Vector2 at = yard.Centre + new Vector2(x + (Mathf.Repeat(z, 15f) < 1f ? 1.8f : -1.8f), z);
                    for (int row = Row(at.y - 2f); row <= Row(at.y + 2f); row++)
                        for (int column = Column(at.x - 1.4f); column <= Column(at.x + 1.4f); column++)
                        {
                            float across = Mathf.Abs(Land.West + (column + 0.5f) * Pixel - at.x), up = Land.South + (row + 0.5f) * Pixel - at.y;
                            float ink = Mathf.Max(Line(across, 0.35f), across < 1.2f ? Line(Mathf.Abs(up - 0.7f), 0.35f) : 0f);
                            int i = row * Size + column;
                            picture[i] = Color.Lerp(picture[i], Ink, 0.8f * ink);
                        }
                }
        }

        // ---- the houses ----

        /// <summary>Looks straight down on every house: 1 where there is a roof, 2 where the roof is under water.</summary>
        static byte[] Houses()
        {
            Physics.SyncTransforms();
            var roofs = new byte[Size * Size];
            foreach (string town in Towns)
            {
                var group = GameObject.Find(town);
                if (group == null) throw new System.InvalidOperationException("The map finds no " + town);
                byte kind = (byte)(town == "Old Pell" ? 2 : 1);
                foreach (Transform house in group.transform)
                {
                    if (NoHouses.Contains(house.name)) continue;
                    foreach (Collider wall in house.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger))
                    {
                        Bounds box = wall.bounds;
                        if (box.size.y < HouseFrom || Mathf.Max(box.size.x, box.size.z) < SmallHouse) continue; // a post is no house
                        for (int row = Row(box.min.z); row <= Row(box.max.z); row++)
                            for (int column = Column(box.min.x); column <= Column(box.max.x); column++)
                            {
                                int i = row * Size + column;
                                if (roofs[i] != 0) continue;
                                var from = new Vector3(Land.West + (column + 0.5f) * Pixel, box.max.y + 1f, Land.South + (row + 0.5f) * Pixel);
                                if (wall.Raycast(new Ray(from, Vector3.down), out RaycastHit roof, box.size.y + 2f) && roof.point.y > Land.Height(from.x, from.z) + HouseFrom) roofs[i] = kind;
                            }
                    }
                }
            }
            return roofs;
        }

        static void Paint(Color[] picture, byte[] houses)
        {
            const int shade = 5, edge = 2;
            for (int row = shade; row < Size - shade; row++)
                for (int column = shade; column < Size - shade; column++)
                {
                    int i = row * Size + column;
                    byte here = houses[i];
                    if (here == 0)
                    {
                        if (houses[i + shade * Size - shade] == 1) picture[i] = Color.Lerp(picture[i], Ink, 0.32f); // its shadow, to the right and below
                        continue;
                    }
                    bool rim = houses[i - edge] == 0 || houses[i + edge] == 0 || houses[i - edge * Size] == 0 || houses[i + edge * Size] == 0;
                    if (here == 1) picture[i] = rim ? Ink : House;
                    else picture[i] = Color.Lerp(picture[i], Pencil, rim ? 0.9f : 0.28f); // she has drawn those in herself
                }
        }

        /// <summary>It has been folded and unfolded many times.</summary>
        static void Folds(Color[] picture)
        {
            var across = new[] { Size / 4, Size / 2, Size * 3 / 4 };
            Parallel.For(0, Size, row =>
            {
                for (int column = 0; column < Size; column++)
                {
                    float light = 1f;
                    foreach (int fold in across)
                    {
                        light *= Fold(column - fold);
                        if (fold == Size / 2) light *= Fold(row - fold);
                    }
                    Color paint = picture[row * Size + column] * light;
                    paint.a = 1f;
                    picture[row * Size + column] = paint;
                }
            });
        }

        static float Fold(int away) => away < 0 ? 1f + 0.05f * Mathf.Exp(away / 14f) : 1f - 0.13f * Mathf.Exp(-away / 9f);
    }
}
