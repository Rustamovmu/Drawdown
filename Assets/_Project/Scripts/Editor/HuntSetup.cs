using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Drawdown.EditorTools
{
    /// <summary>The ten she can hunt: where each of them waits, and what the screen says about them.</summary>
    public static class HuntSetup
    {
        const float Furthest = 110f, CloseBy = 46f, Dry = 0.4f, Rises = 0.28f, Uneven = 0.2f;
        static readonly Color Blood = new Color32(0xC2, 0x34, 0x26, 0xFF), Empty = new Color(0.03f, 0.03f, 0.03f, 0.72f);

        /// <summary>They have to be there already, so this comes after all of them.</summary>
        public static void Add(Transform parent, GameObject wren)
        {
            var hunt = parent.gameObject.AddComponent<Hunt>();
            Transform Spot(string name, Vector3 at)
            {
                var spot = new GameObject(name).transform;
                spot.SetParent(parent, false);
                spot.position = at;
                return spot;
            }
            Transform[] dens = HuntLadder.All.Select((rung, i) => Spot("Den " + (i + 1) + ", " + rung.Name, Den(rung))).ToArray();
            Vector3 fair = dens[dens.Length - 1].position;
            var lamps = new List<Transform> { dens[dens.Length - 1] };
            for (int i = 0; i < 4; i++)
            {
                float turn = (i * 90f + 45f) * Mathf.Deg2Rad;
                var near = new Vector2(fair.x + Mathf.Cos(turn) * 17f, fair.z + Mathf.Sin(turn) * 17f);
                lamps.Add(Spot("He goes by here " + (i + 1), Room(near, 0f, 1.6f)));
            }
            RecorderSetup.Wire(hunt, ("wren", wren.GetComponent<PlayerMotor>()), ("wake", Object.FindFirstObjectByType<WakeOnTheShore>()), ("samples", RangeSetup.Samples()), ("dens", dens), ("lamps", lamps.ToArray()));
        }

        static Vector3 Den(HuntLadder.Rung rung)
        {
            Vector2 place = PlaceNames.All.First(p => p.Name == rung.Where).At;
            bool big = rung.Who == GunClub.Guest.Giant || rung.Who == GunClub.Guest.Stag;
            return Room(place, 16f, big ? 6.5f : rung.Count > 2 ? 5f : 4f);
        }

        /// <summary>The nearest spot that is level and empty all round. It has to be the same one every time.</summary>
        internal static Vector3 Room(Vector2 near, float from, float wide)
        {
            foreach (var (room, most) in new[] { (1f, CloseBy), (0.7f, CloseBy), (0.45f, CloseBy), (1f, Furthest) }) // rather a little less room than far away from where the map says
                for (float far = from; far < most; far += 2f)
                    for (int i = 0; i < 24; i++)
                    {
                        float turn = i * 15f * Mathf.Deg2Rad;
                        if (Roomy(near + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * far, wide * room, out Vector3 floor)) return floor;
                        if (far == 0f) break;
                    }
            throw new InvalidOperationException("There is no room for anybody near " + near);
        }

        static bool Roomy(Vector2 at, float wide, out Vector3 floor)
        {
            if (!MoneySetup.Open(at, out floor) || floor.y < Lake.Full + Dry) return false;
            for (int ring = 1; ring <= 3; ring++)
                for (int i = 0; i < 10; i++)
                {
                    float off = wide * ring / 3f, turn = i * 36f * Mathf.Deg2Rad;
                    if (!MoneySetup.Open(at + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * off, out Vector3 beside) || Mathf.Abs(beside.y - floor.y) > off * Rises + Uneven) return false;
                }
            return true;
        }

        // ---- the screen ----

        public static void Screen(Hunt hunt, Transform sounds)
        {
            Transform game = Object.FindFirstObjectByType<TapeHud>().transform;

            var corner = ChapterSetup.Corner(game, "Her next hunt", Vector2.zero, new Vector2(180f, 340f), new Vector2(300f, 84f));
            var behindCorner = ChapterSetup.Shade(corner);
            MapSetup.Prey(corner, "Its sign", new Vector2(-136f, 0f), 26f);
            var number = RecorderSetup.Lettering("Which level", corner, new Vector2(110f, 25f), new Vector2(440f, 14f), RecorderSetup.Mustard, 0f, 1.05f);
            var level = RecorderSetup.Lettering("Which one", corner, new Vector2(110f, 0f), new Vector2(440f, 15f), RecorderSetup.Bone, 0f, 1.05f);
            var where = RecorderSetup.Lettering("Where", corner, new Vector2(110f, -25f), new Vector2(440f, 14f), RecorderSetup.Bone, 0f, 1.05f);
            ChapterSetup.Darken(behindCorner, number, level, where);

            var fight = ChapterSetup.Corner(game, "How it stands", new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(520f, 90f));
            var behindFight = ChapterSetup.Shade(fight);
            var called = RecorderSetup.Lettering("Its name", fight, new Vector2(0f, 24f), new Vector2(520f, 20f), RecorderSetup.Bone, 0.5f, 1.15f);
            var bar = RecorderSetup.Panel("What it had", fight, Vector2.zero, new Vector2(460f, 11f));
            Filled(bar, Empty);
            var filled = RecorderSetup.Panel("What it has left", bar, Vector2.zero, new Vector2(460f, 11f));
            filled.anchorMin = filled.anchorMax = filled.pivot = new Vector2(0f, 0.5f);
            filled.anchoredPosition = Vector2.zero;
            Filled(filled, Blood);
            var how = RecorderSetup.Lettering("How to fight it", fight, new Vector2(0f, -26f), new Vector2(900f, 15f), RecorderSetup.Mustard, 0.5f, 1.05f);
            ChapterSetup.Darken(behindFight, called, how);

            var over = ChapterSetup.Corner(game, "It has fallen", new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(900f, 110f));
            var behindOver = ChapterSetup.Shade(over);
            var won = RecorderSetup.Lettering("Level", over, new Vector2(0f, 22f), new Vector2(900f, 42f), RecorderSetup.Mustard, 0.5f, 1.4f);
            var reward = RecorderSetup.Lettering("What she has from it", over, new Vector2(0f, -26f), new Vector2(1100f, 20f), RecorderSetup.Bone, 0.5f, 1.1f);
            ChapterSetup.Darken(behindOver, won, reward);

            var voice = RecorderSetup.Source("The hunt", sounds, 1f, 10f, 0.8f);
            voice.spatialBlend = 0f;
            RecorderSetup.Wire(hunt.gameObject.AddComponent<HuntHud>(), ("hunt", hunt), ("corner", ChapterSetup.Faded(corner)), ("fight", ChapterSetup.Faded(fight)), ("over", ChapterSetup.Faded(over)),
                ("number", number), ("level", level), ("where", where), ("called", called), ("how", how), ("bar", bar), ("filled", filled), ("won", won), ("reward", reward), ("voice", voice),
                ("comes", RecorderSetup.Sound("Story/Underneath")), ("falls", RecorderSetup.Sound("LowTown/Bell")));
        }

        static void Filled(RectTransform panel, Color colour)
        {
            var image = panel.gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
        }
    }
}
