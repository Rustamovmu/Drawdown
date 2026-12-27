using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Drawdown.EditorTools
{
    /// <summary>The glass for fingers: a stick, buttons, ten digits, what the signs mean, and where everything else goes to make room for thumbs.</summary>
    public static class FingerSetup
    {
        static readonly Color Pen = new Color(RecorderSetup.Bone.r, RecorderSetup.Bone.g, RecorderSetup.Bone.b, 0.92f);

        public static void Add(GameObject wren)
        {
            Transform game = Object.FindFirstObjectByType<TapeHud>().transform;
            var chapter = Object.FindFirstObjectByType<Chapter>();
            Transform story = In(chapter.transform, "Story screen");
            Glass(wren, chapter, game);
            Move(game, story);
            RecorderSetup.Wire(chapter, ("digits", Digits(story)), ("signs", Signs(In(story, "Veil"))));
            RecorderSetup.Wire(chapter.Settings, ("buttons", OwnPlaces()));
        }

        static Transform In(Transform parent, string name) =>
            parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) ?? throw new InvalidOperationException("There is no " + name + " in " + parent.name);

        static void Glass(GameObject wren, Chapter chapter, Transform game)
        {
            var screen = new GameObject("Finger screen", typeof(Canvas), typeof(CanvasScaler));
            var canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1; // over the game, under the map and the story
            Fit(screen.GetComponent<CanvasScaler>());
            var all = Everything(screen.transform, "All of it");

            var lesson = RecorderSetup.Panel("What the thumbs are for", all.transform, Vector2.zero, Vector2.zero);
            lesson.anchorMin = Vector2.zero;
            lesson.anchorMax = Vector2.one;
            var overTheStick = RecorderSetup.Panel("Over the stick", lesson, new Vector2(225f, 205f), Vector2.zero);
            overTheStick.anchorMin = overTheStick.anchorMax = Vector2.zero;
            var walking = ChapterSetup.Faded(overTheStick);
            var looking = Everything(lesson, "In the middle");
            void Words(Transform on, string words, Vector2 anchor, Vector2 at, float tall)
            {
                var line = RecorderSetup.Lettering("Words", on, at, new Vector2(420f, tall), RecorderSetup.Bone, 0.5f, 1.05f);
                line.Words = words;
                line.rectTransform.anchorMin = line.rectTransform.anchorMax = anchor;
            }
            Words(overTheStick, "WALK", Vector2.one * 0.5f, new Vector2(0f, ThumbStick.Reach + 58f), 24f);
            Words(overTheStick, "PUSH FURTHER TO RUN", Vector2.one * 0.5f, new Vector2(0f, ThumbStick.Reach + 25f), 15f);
            Words(looking.transform, "LOOK ROUND", new Vector2(0.6f, 0.5f), new Vector2(0f, -30f), 24f);
            var hand = Button(looking.transform, "Look", FingerSign.Look, new Vector2(0.6f, 0.5f), new Vector2(0f, -100f), 88f, true);
            hand.raycastTarget = false;

            var place = RecorderSetup.Panel("Ring of the stick", all.transform, new Vector2(225f, 205f), Vector2.one * (ThumbStick.Reach * 2f));
            place.anchorMin = place.anchorMax = Vector2.zero;
            var ring = place.gameObject.AddComponent<StickDrawn>();
            ring.Style(RecorderSetup.Mustard);
            ring.color = Pen;
            ring.raycastTarget = false;
            var runsOn = Button(all.transform, "Runs on", FingerSign.Run, Vector2.zero, Vector2.zero, 84f, false);
            // A child of what it belongs to: it moves, grows and fades with it.
            var nextOne = Button(In(game, "In her hand"), "The next one", FingerSign.Change, Vector2.one * 0.5f, new Vector2(-92f, -32f), 60f, false);
            foreach (SignDrawn one in new[] { runsOn, nextOne }) one.gameObject.SetActive(false);

            var buttons = Enum.GetNames(typeof(FingerKey)).Select(name => Button(all.transform, name, FingerSign.Use, Vector2.right, Vector2.zero, 104f, false)).ToArray();
            foreach (SignDrawn one in buttons) one.gameObject.SetActive(false);

            RecorderSetup.Wire(screen.AddComponent<FingerScreen>(), ("canvas", canvas), ("all", all), ("game", game.GetComponent<CanvasGroup>()), ("walking", walking), ("looking", looking), ("wren", wren.GetComponent<PlayerInputReader>()), ("chapter", chapter),
                ("buttons", buttons), ("ring", ring), ("overTheStick", overTheStick), ("runsOn", runsOn), ("nextOne", nextOne),
                ("smallMap", In(game, "Map in the corner").GetComponent<CanvasGroup>()), ("tape", In(game, "Tape").GetComponent<CanvasGroup>()), ("inHerHand", In(game, "In her hand").GetComponent<CanvasGroup>()),
                ("couldTake", In(game, "What she could take").GetComponent<RectTransform>()));
        }

        /// <summary>The page where the player moves the buttons. The panel stands where no button ever is by itself.</summary>
        static ButtonsPage OwnPlaces()
        {
            var screen = new GameObject("Own buttons", typeof(Canvas), typeof(CanvasScaler));
            var canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 6; // over the story
            Fit(screen.GetComponent<CanvasScaler>());
            var all = Everything(screen.transform, "All of it");
            ChapterSetup.Dark(all.transform, "Dark", 0.86f).alpha = 1f;

            var box = RecorderSetup.Panel("Panel", all.transform, new Vector2(-65f, 20f), new Vector2(560f, 520f));
            box.anchorMin = box.anchorMax = Vector2.one * 0.5f;
            HandLettering Words(string name, string words, float x, float y, float wide, float tall, Color colour, float align = 0.5f)
            {
                var line = RecorderSetup.Lettering(name, box, new Vector2(x, y), new Vector2(wide, tall), colour, align, 1.05f);
                line.Words = words;
                return line;
            }
            RectTransform Touched(string name, float x, float y, float wide)
            {
                var place = RecorderSetup.Panel(name, box, new Vector2(x, y), new Vector2(wide, 78f));
                return place;
            }
            var onFoot = Words("On foot", "ON FOOT", -140f, 206f, 250f, 28f, RecorderSetup.Mustard);
            var driving = Words("Driving", "DRIVING", 140f, 206f, 250f, 28f, RecorderSetup.Bone);
            var chosenIs = Words("Which one", ButtonsPage.Asks, 0f, 120f, 540f, 24f, RecorderSetup.Bone);
            var size = Words("Size", "SIZE", -110f, 34f, 320f, 24f, RecorderSetup.Bone, 0f);
            var clear = Words("How clear", "HOW CLEAR", -110f, -50f, 320f, 24f, RecorderSetup.Bone, 0f);
            foreach (float y in new[] { 34f, -50f })
            {
                Words("Less", "-", 128f, y, 60f, 40f, RecorderSetup.Bone);
                Words("More", "+", 228f, y, 60f, 40f, RecorderSetup.Bone);
            }
            Words("Start again", "START AGAIN", -125f, -190f, 270f, 26f, RecorderSetup.Bone);
            Words("Done", "DONE", 170f, -190f, 200f, 32f, RecorderSetup.Mustard);
            var rows = new[]
            {
                Touched("Touch on foot", -140f, 206f, 270f), Touched("Touch driving", 140f, 206f, 270f),
                Touched("Touch smaller", 128f, 34f, 98f), Touched("Touch larger", 228f, 34f, 98f),
                Touched("Touch fainter", 128f, -50f, 98f), Touched("Touch clearer", 228f, -50f, 98f),
                Touched("Touch start again", -125f, -190f, 290f), Touched("Touch done", 170f, -190f, 210f)
            };

            var place = RecorderSetup.Panel("Ring", all.transform, new Vector2(225f, 205f), Vector2.one * (ThumbStick.Reach * 2f));
            place.anchorMin = place.anchorMax = Vector2.zero;
            var ring = place.gameObject.AddComponent<StickDrawn>();
            ring.Style(RecorderSetup.Mustard);
            ring.color = Pen;
            ring.raycastTarget = false;
            var buttons = Enum.GetNames(typeof(FingerKey)).Select(name => Button(all.transform, name, FingerSign.Use, Vector2.right, Vector2.zero, 104f, false)).ToArray();

            var page = screen.AddComponent<ButtonsPage>();
            RecorderSetup.Wire(page, ("canvas", canvas), ("all", all), ("panel", ChapterSetup.Faded(box)), ("buttons", buttons), ("ring", ring), ("chosenIs", chosenIs), ("size", size), ("clear", clear), ("rows", rows), ("onFoot", onFoot), ("driving", driving));
            var colours = new SerializedObject(page);
            colours.FindProperty("plain").colorValue = RecorderSetup.Bone;
            colours.FindProperty("lit").colorValue = RecorderSetup.Mustard;
            colours.ApplyModifiedPropertiesWithoutUndo();
            return page;
        }

        /// <summary>Everything is made for 1600 by 900. A longer screen has more room at the sides, and a squarer one above and below, but never less.</summary>
        internal static void Fit(CanvasScaler scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        static CanvasGroup Everything(Transform parent, string name)
        {
            var panel = RecorderSetup.Panel(name, parent, Vector2.zero, Vector2.zero);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            return ChapterSetup.Faded(panel);
        }

        internal static SignDrawn Button(Transform parent, string name, FingerSign sign, Vector2 anchor, Vector2 at, float wide, bool bare)
        {
            var panel = RecorderSetup.Panel(name, parent, at, Vector2.one * wide);
            panel.anchorMin = panel.anchorMax = anchor;
            var drawn = panel.gameObject.AddComponent<SignDrawn>();
            drawn.Style(sign, RecorderSetup.Mustard, bare);
            drawn.color = Pen;
            drawn.raycastTarget = false;
            return drawn;
        }

        /// <summary>Thumbs need the lower corners, so the map and the tape go up, and what is said over the radio too.</summary>
        static void Move(Transform game, Transform story)
        {
            void Stands(Transform screen, string name, Placed.Spot large, Placed.Spot fingers)
            {
                if (screen.GetComponentsInChildren<Transform>(true).Count(t => t.name == name) > 1) throw new InvalidOperationException("Which " + name + "?");
                In(screen, name).gameObject.AddComponent<Placed>().Configure(large, fingers);
            }

            Stands(game, "Map in the corner", new Placed.Spot(0f, 0f, 203f, 180f, 1.15f), new Placed.Spot(0f, 1f, 174f, -156f, 1f));
            Stands(game, "Tape", new Placed.Spot(1f, 0f, -210f, 150f, 1.22f), new Placed.Spot(1f, 1f, -362f, -98f, 0.95f));
            Stands(game, "Meter", new Placed.Spot(1f, 0f, -144f, 320f, 1.22f), new Placed.Spot(1f, 1f, -226f, -226f, 1f));
            Stands(game, "In her hand", new Placed.Spot(1f, 0f, -210f, 150f, 1.22f), new Placed.Spot(1f, 1f, -362f, -108f, 1.1f));
            Stands(game, "What she could take", new Placed.Spot(0.5f, 0f, 0f, 240f, 1.35f), new Placed.Spot(1f, 0f, -596f, 150f, 1.5f));
            Stands(game, "How to drive", new Placed.Spot(0.5f, 0f, 0f, 92f, 1.3f), new Placed.Spot(0.5f, 0f, 0f, 92f, 1.3f));
            Stands(game, "What people say", new Placed.Spot(0.5f, 0f, 0f, 355f, 1f), new Placed.Spot(0.5f, 1f, 0f, -328f, 0.92f)); // as far from the sight as the bar above it lets it
            Stands(game, "Her next hunt", new Placed.Spot(0f, 0f, 203f, 390f, 1.2f), new Placed.Spot(0f, 1f, 196f, -345f, 1.15f));
            Stands(game, "Coins she has", new Placed.Spot(1f, 1f, -316f, -54f, 1.2f), new Placed.Spot(1f, 1f, -119f, -156f, 1.1f));
            Stands(game, "How it stands", new Placed.Spot(0.5f, 1f, 0f, -160f, 1.2f), new Placed.Spot(0.5f, 1f, 0f, -186f, 1f));
            Stands(game, "It has fallen", new Placed.Spot(0.5f, 1f, 0f, -262f, 1.2f), new Placed.Spot(0.5f, 1f, 0f, -470f, 0.9f));
            Stands(story, "Over the air", new Placed.Spot(0.5f, 0f, 0f, 355f, 1f), new Placed.Spot(0.5f, 1f, 0f, -328f, 0.92f));
            Stands(story, "What she wants to do", new Placed.Spot(0f, 1f, 480f, -74f, 1f), new Placed.Spot(0f, 1f, 770f, -52f, 1f));
            Stands(story, "Her clock", new Placed.Spot(1f, 1f, -190f, -104f, 1.2f), new Placed.Spot(0f, 1f, 170f, -355f, 0.9f));
            Stands(story, "Somebody listens", new Placed.Spot(1f, 1f, -140f, -232f, 1.2f), new Placed.Spot(0f, 1f, 430f, -176f, 1f));
            Stands(In(story, "Veil"), "Keys", new Placed.Spot(0.5f, 0.5f, 400f, 40f, 1.2f), new Placed.Spot(0.5f, 0.5f, 400f, 40f, 1.2f));
        }

        static NumberPad Digits(Transform story)
        {
            var panel = RecorderSetup.Panel("Ten digits", story, new Vector2(-330f, -30f), new Vector2(380f, 500f));
            panel.anchorMin = panel.anchorMax = new Vector2(1f, 0.5f);
            var digits = new Placed.Spot(1f, 0.5f, -330f, -30f, 1f);
            panel.gameObject.AddComponent<Placed>().Configure(digits, digits);
            var keys = new RectTransform[11];
            for (int i = 0; i < keys.Length; i++)
            {
                // Like a telephone: 1 to 9, then 0 in the middle, and beside it what rubs the last one out.
                int place = i == 0 ? 10 : i == 10 ? 11 : i - 1;
                var ring = RecorderSetup.Panel("Digit " + i, panel, new Vector2(place % 3 * 122f - 122f, 183f - place / 3 * 122f), new Vector2(110f, 110f));
                var drawn = ring.gameObject.AddComponent<RingDrawn>();
                drawn.color = Pen;
                drawn.raycastTarget = false;
                RecorderSetup.Lettering("Words", ring, new Vector2(-2f, 0f), new Vector2(70f, i == 10 ? 17f : 40f), i == 10 ? RecorderSetup.Mustard : RecorderSetup.Bone, 0.5f, 1.1f).Words = i == 10 ? "RUB" : i.ToString();
                keys[i] = ring;
            }
            var pad = panel.gameObject.AddComponent<NumberPad>();
            RecorderSetup.Wire(pad, ("all", ChapterSetup.Faded(panel)), ("keys", keys));
            return pad;
        }

        static SignList Signs(Transform veil)
        {
            var panel = RecorderSetup.Panel("What the signs mean", veil, Vector2.zero, new Vector2(760f, 700f));
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = new Vector2(386f, 0f);
            int each = (SignList.Lines.Length + 1) / 2;
            for (int i = 0; i < SignList.Lines.Length; i++)
            {
                float x = -340f + i / each * 396f, y = 300f - i % each * 75f;
                Button(panel, "Sign " + (i + 1), SignList.Lines[i].sign, new Vector2(0.5f, 0.5f), new Vector2(x, y), 66f, false);
                RecorderSetup.Lettering("Means " + (i + 1), panel, new Vector2(x + 192f, y), new Vector2(286f, 19f), RecorderSetup.Bone, 0f, 1f).Words = SignList.Lines[i].does;
            }
            var list = veil.gameObject.AddComponent<SignList>();
            RecorderSetup.Wire(list, ("keys", In(veil, "Keys").gameObject), ("signs", panel.gameObject));
            return list;
        }
    }
}
