using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Drawdown.EditorTools
{
    /// <summary>The small map in the corner of the screen, and the whole one on its own page.</summary>
    static class MapSetup
    {
        static readonly Color Paper = new Color32(0xE2, 0xD4, 0xB0, 0xFF), Halo = new Color(0.90f, 0.85f, 0.71f, 0.92f), Ink = new Color32(0x30, 0x22, 0x1A, 0xFF), Red = new Color32(0xA6, 0x26, 0x1C, 0xFF), Blue = new Color32(0x24, 0x48, 0x54, 0xFF);

        public static PaperMap Add(GameObject wren, GoalHud goal)
        {
            MapArt.Draw();
            Transform game = Object.FindFirstObjectByType<TapeHud>().transform;
            Corner(game, wren, goal);
            return Whole(wren, goal);
        }

        static void Corner(Transform game, GameObject wren, GoalHud goal)
        {
            const float wide = 290f, tall = 226f, strip = 28f, rim = 5f;
            var panel = ChapterSetup.Corner(game, "Map in the corner", Vector2.zero, new Vector2(30f + wide * 0.5f + rim, 28f + (tall + strip) * 0.5f + rim), new Vector2(wide + rim * 2f, tall + strip + rim * 2f));
            // It moves in every frame, and nothing else has to be drawn again for that.
            panel.gameObject.AddComponent<Canvas>();
            Filled(panel, Paper);
            var window = RecorderSetup.Panel("Window", panel, new Vector2(0f, strip * 0.5f), new Vector2(wide, tall));
            var page = Page(window, 9.5f, 13f, 8.5f, 9, 13f, true);
            var where = Written("Where she is", panel, new Vector2(-14f, -tall * 0.5f + 0.5f), new Vector2(wide - 44f, 13f), Ink, 0f, 1.15f);
            var key = Written("Key", panel, new Vector2(wide * 0.5f - 14f, -tall * 0.5f + 0.5f), new Vector2(20f, 13f), Red, 0.5f, 1.2f);
            key.Words = "M";
            RecorderSetup.Wire(panel.gameObject.AddComponent<CornerMap>(), ("all", ChapterSetup.Faded(panel)), ("page", page), ("where", where), ("key", key), ("wren", wren.GetComponent<Rider>()), ("goal", goal),
                ("crossing", Object.FindFirstObjectByType<Crossing>()));
        }

        static PaperMap Whole(GameObject wren, GoalHud goal)
        {
            const float side = 856f, beside = 430f;
            var screen = new GameObject("Map screen", typeof(Canvas), typeof(CanvasScaler));
            var canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 4; // over the game, under the story
            FingerSetup.Fit(screen.GetComponent<CanvasScaler>());

            var dark = ChapterSetup.Dark(screen.transform, "The whole map", 0.88f);
            var window = RecorderSetup.Panel("Page", dark.transform, new Vector2(-250f, 0f), new Vector2(side, side));
            var page = Page(window, 11.5f, 22f, 10f, 30, 15f, false);

            HandLettering Line(string name, float y, float tall, Color colour, float x = beside, float wide = 440f) => RecorderSetup.Lettering(name, dark.transform, new Vector2(x, y), new Vector2(wide, tall), colour, 0f, 1.05f);
            Line("Title", 372f, 40f, RecorderSetup.Bone).Words = "PELL LAKE";
            Line("When", 330f, 14f, RecorderSetup.Mustard).Words = "OCTOBER 1987";
            Line("Next", 246f, 14f, RecorderSetup.Mustard).Words = "WHAT I WANT TO DO";
            var words = Line("Goal", 216f, 17f, RecorderSetup.Bone, beside + 60f, 560f);

            const float signs = 226f, meaning = beside + 45f;
            var you = Arrow(dark.transform, new Vector2(signs, 130f), 26f);
            you.name = "Sign: her";
            Line("Sign 1", 130f, 15f, RecorderSetup.Bone, meaning).Words = "YOU, AND WHERE YOU LOOK";
            Ring(dark.transform, "Sign: goal", new Vector2(signs, 88f), 26f, RecorderSetup.Mustard);
            Line("Sign 2", 88f, 15f, RecorderSetup.Bone, meaning).Words = "WHERE YOU WANT TO GO";
            Ring(dark.transform, "Sign: weapon", new Vector2(signs, 46f), 20f, new Color32(0xD8, 0x4A, 0x38, 0xFF));
            var rings = Line("Sign 3", 46f, 15f, RecorderSetup.Bone, meaning);
            rings.Words = MapPage.Weapons;

            HandLettering Key(string key, float y, float wide = 100f)
            {
                var line = Line("Key " + key, y, 16f, RecorderSetup.Mustard, 210f + wide * 0.5f, wide);
                line.Words = key;
                return line;
            }
            var forKeys = new List<GameObject> { Key("E", -60f).gameObject };
            var closer = Line("Closer", -60f, 16f, RecorderSetup.Bone, beside + 110f);
            var moveKeys = Key("W A S D", -96f);
            var move = Line("Move", -96f, 16f, RecorderSetup.Bone, beside + 110f);
            forKeys.Add(Key("1", -132f).gameObject);
            var corner = Line("In the corner", -132f, 16f, RecorderSetup.Bone, beside + 110f);
            forKeys.Add(Key("M", -168f).gameObject);
            var away = Line("Away", -168f, 16f, RecorderSetup.Bone, beside + 110f);
            away.Words = "PUT IT AWAY";
            forKeys.Add(away.gameObject);
            var close = FingerSetup.Button(dark.transform, "Put it away", FingerSign.Close, Vector2.one, new Vector2(-66f, -66f), 100f, false);
            var topRight = new Placed.Spot(1f, 1f, -66f, -66f, 1f);
            close.gameObject.AddComponent<Placed>().Configure(topRight, topRight);
            var cornerRow = RecorderSetup.Panel("Touch it for the small map", dark.transform, corner.rectTransform.anchoredPosition, new Vector2(480f, 70f));

            var hands = RecorderSetup.Source("Paper in her hands", screen.transform, 1f, 10f, 1f);
            hands.spatialBlend = 0f;
            hands.ignoreListenerPause = true;
            var map = screen.AddComponent<PaperMap>();
            RecorderSetup.Wire(map, ("all", dark), ("page", page), ("goalWords", words), ("closerWords", closer), ("cornerWords", corner), ("moveKeys", moveKeys), ("moveWords", move), ("ringWords", rings), ("forKeys", forKeys.ToArray()), ("forFingers", new[] { close.gameObject }), ("close", close.rectTransform), ("cornerRow", cornerRow),
                ("wren", wren.GetComponent<PlayerInputReader>()), ("goal", goal), ("hands", hands), ("unfold", RecorderSetup.Sound("Story/Unfold")));
            return map;
        }

        static MapPage Page(RectTransform window, float tall, float lake, float road, int weapons, float ring, bool small)
        {
            window.gameObject.AddComponent<RectMask2D>();
            var sheet = RecorderSetup.Panel("Land", window, Vector2.zero, window.sizeDelta);
            var paper = sheet.gameObject.AddComponent<RawImage>();
            paper.texture = MapArt.Picture();
            paper.raycastTarget = false;

            var rings = new RectTransform[weapons];
            var kinds = new HandLettering[weapons];
            for (int i = 0; i < weapons; i++)
            {
                rings[i] = Ring(window, "Weapon " + (i + 1), Vector2.zero, ring, Red);
                kinds[i] = Written("Kind", rings[i], new Vector2(0f, -ring * 0.5f - tall * 0.5f - 1f), new Vector2(120f, tall * 0.86f), Red, 0.5f, 1.15f);
                rings[i].gameObject.SetActive(false);
            }
            var names = PlaceNames.All.Select(place =>
            {
                bool water = place.Name == "PELL LAKE" || place.Name == "OLD PELL" || place.Name == "CHAPEL" || place.Name == "MERCANTILE";
                float high = place.Name == "PELL LAKE" ? lake : place.Beside == PlaceNames.Side.On ? road : tall;
                var name = Written(place.Name, window, Vector2.zero, new Vector2(600f, high), water ? Blue : Ink, 0.5f, 1.15f);
                name.Words = place.Name;
                name.rectTransform.sizeDelta = new Vector2(name.Width + 2f, high); // no wider than the word, so that it can stand right beside a wall
                name.rectTransform.localRotation = Quaternion.Euler(0f, 0f, place.Turned);
                return name;
            }).ToArray();
            var goal = Ring(window, "Where she wants to go", Vector2.zero, ring * 1.9f, RecorderSetup.Mustard);
            var arrow = Arrow(window, Vector2.zero, ring * 1.7f);
            var page = window.gameObject.AddComponent<MapPage>();
            RecorderSetup.Wire(page, ("paper", paper), ("names", names), ("arrow", arrow), ("goal", goal), ("rings", rings), ("ringNames", kinds));
            var settings = new UnityEditor.SerializedObject(page);
            settings.FindProperty("small").boolValue = small;
            settings.ApplyModifiedPropertiesWithoutUndo();
            return page;
        }

        /// <summary>Dark ink with the paper showing round it, so that it can be read across a road.</summary>
        static HandLettering Written(string name, Transform parent, Vector2 at, Vector2 size, Color colour, float align, float pen)
        {
            var words = RecorderSetup.Panel(name, parent, at, size).gameObject.AddComponent<HandLettering>();
            words.Style(align, pen);
            words.color = colour;
            words.raycastTarget = false;
            var halo = words.gameObject.AddComponent<Outline>();
            halo.effectColor = Halo;
            halo.effectDistance = new Vector2(1.7f, -1.7f);
            return words;
        }

        static RectTransform Ring(Transform parent, string name, Vector2 at, float wide, Color colour)
        {
            var ring = RecorderSetup.Panel(name, parent, at, new Vector2(wide, wide * 0.94f));
            var drawn = ring.gameObject.AddComponent<RingDrawn>();
            drawn.color = colour;
            drawn.raycastTarget = false;
            var edge = ring.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0.12f, 0.08f, 0.05f, 0.55f);
            edge.effectDistance = new Vector2(0.8f, -0.8f);
            return ring;
        }

        static RectTransform Arrow(Transform parent, Vector2 at, float tall)
        {
            var arrow = RecorderSetup.Panel("Her", parent, at, new Vector2(tall, tall));
            var drawn = arrow.gameObject.AddComponent<ArrowDrawn>();
            drawn.color = new Color32(0xFF, 0xB0, 0x3A, 0xFF);
            drawn.raycastTarget = false;
            return arrow;
        }

        static void Filled(RectTransform panel, Color colour)
        {
            var image = panel.gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
        }
    }
}
