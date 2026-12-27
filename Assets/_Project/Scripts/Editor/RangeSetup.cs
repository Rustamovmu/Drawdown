using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drawdown.EditorTools
{
    /// <summary>
    /// The gun club in the woods north of the county road. Its models are made by ArtSource/Blender/gun_club.py.
    /// Who can be called there is copied from those that live in the town.
    /// </summary>
    static class RangeSetup
    {
        const string PlotName = "Gun club", Line = "ClubLines";
        const float SeesTargets = 120f;
        static readonly float[] PolesAt = { 12f, 44f };
        const float PolesX = 306f;

        static readonly List<Tin> tins = new List<Tin>();
        static Home house;

        static Vector3 At(float x, float z, float up = 0f) => new Vector3(x, Land.Plot.Named(PlotName).Height + up, z);

        /// <summary>The place itself, which is there in the story too.</summary>
        public static void Stand()
        {
            tins.Clear();
            var shelter = PlacesSetup.On("RangeShelter", PlotName, new Vector2(8f, -20f));
            var lodge = PlacesSetup.On("HouseA", PlotName, new Vector2(-15f, -33f), 90f);
            lodge.name = "The club house";
            PlacesSetup.Home(lodge);
            house = lodge.GetComponent<Home>();
            PlacesSetup.Stand("RangeSign", "The sign of the gun club", new Vector3(266.5f, Land.Drawn(266.5f, -42f), -42f), 200f);

            var ring = RecorderSetup.Cue("SteelRings", "STEEL, RINGING", 62f, "Animals/Steel1", "Animals/Steel2", "Animals/Steel3");
            var clatter = RecorderSetup.Cue("TinClatters", "A TIN, FALLING", 24f, "Animals/Can1", "Animals/Can2", "Animals/Can3");
            var targets = GreyboxStreetBuilder.Group("Targets", shelter);
            foreach (float x in new[] { 288.2f, 295.8f }) Rail(targets, x, 11f, clatter);
            foreach (var (x, z) in new[] { (286.8f, 26f), (292f, 26f), (297.2f, 26f), (289f, 52f), (295f, 52f) }) Plate(targets, x, z, ring);
            foreach (var (x, z) in new[] { (289.4f, 20f), (294.6f, 20f), (289.4f, 37f), (294.6f, 37f) }) PellLakeArt.Place("RangeTarget", targets, At(x, z), 180f, Surface.Wood);
            PlacesSetup.Asleep(targets.gameObject, SeesTargets);

            // Behind it all, so that nothing flies on into the woods, and the car somebody has left there.
            foreach (var (x, turn) in new[] { (276f, 88f), (284f, 92f), (292f, 89f) }) PlacesSetup.Stand("LogPile", "Logs behind the range", At(x, 65f), turn, Surface.Wood);
            PlacesSetup.Asleep(PlacesSetup.Thing("CoveredCar", shelter, At(271f, 25f), 62f).gameObject, SeesTargets);
            Poles(shelter);
        }

        static void Rail(Transform parent, float x, float z, SoundCue clatter)
        {
            PellLakeArt.Place("RangeRail", parent, At(x, z), 0f, Surface.Wood);
            string[] kinds = { "TinRed", "TinBlue", "TinGreen" };
            for (int i = 0; i < 5; i++)
            {
                Vector3 at = At(x + (i - 2) * 0.62f, z, 0.992f);
                var tin = GreyboxStreetBuilder.Group("Tin", parent);
                tin.position = at;
                tin.rotation = Quaternion.Euler(0f, i * 71f, 0f);
                var shape = PellLakeArt.Place(kinds[(i + tins.Count) % kinds.Length], tin, at, i * 71f);
                foreach (var part in shape.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(part);
                var box = tin.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.0575f, 0f);
                box.size = new Vector3(0.076f, 0.115f, 0.076f);
                var body = tin.gameObject.AddComponent<Rigidbody>();
                body.mass = 0.06f;
                body.linearDamping = 0.15f;
                body.angularDamping = 0.6f;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                tin.gameObject.AddComponent<SurfaceTag>().surface = Surface.Road;
                var it = tin.gameObject.AddComponent<Tin>();
                it.Configure(clatter);
                tins.Add(it);
            }
        }

        static void Plate(Transform parent, float x, float z, SoundCue ring)
        {
            PellLakeArt.Place("RangeFrame", parent, At(x, z), 0f, Surface.Road);
            var pipe = GreyboxStreetBuilder.Group("Steel plate", parent);
            pipe.position = At(x, z, 1.5f);
            var shape = PellLakeArt.Place("SteelPlate", pipe, pipe.position, 180f, Surface.Road);
            foreach (var part in shape.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(part);
            var box = pipe.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -0.48f, 0f);
            box.size = new Vector3(0.47f, 0.47f, 0.035f);
            pipe.gameObject.AddComponent<Rigidbody>().isKinematic = true; // it moves, so no hole stays in it
            pipe.gameObject.AddComponent<SurfaceTag>().surface = Surface.Road;
            pipe.gameObject.AddComponent<SteelPlate>().Configure(ring);
        }

        static void Poles(Transform parent)
        {
            var anchors = new List<Vector3[]>();
            foreach (float z in PolesAt)
            {
                PellLakeArt.Place("PowerPole", parent, At(PolesX, z), 90f);
                anchors.Add(new[] { -1.05f, -0.55f, 0.55f, 1.05f }.Select(i => At(PolesX, z) + Quaternion.Euler(0f, 90f, 0f) * new Vector3(-0.15f, 8.84f, i)).ToArray());
            }
            PellLakeArt.StringWires(parent, anchors, Line);
        }

        /// <summary>Whom one can call. They have to be there already, so this comes after all of them.</summary>
        public static void Connect(GameObject wren)
        {
            var root = new GameObject("The gun club").transform;
            var club = root.gameObject.AddComponent<GunClub>();
            Transform Spot(string name, Vector3 at, float yaw)
            {
                var spot = GreyboxStreetBuilder.Group(name, root);
                spot.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                return spot;
            }
            var samples = Samples();
            var birds = NeighbourSetup.AtTheClub(root, wren, Line, Object.FindFirstObjectByType<Crossing>());
            RecorderSetup.Wire(club, ("wren", wren.GetComponent<PlayerMotor>()), ("wake", Object.FindFirstObjectByType<WakeOnTheShore>()), ("woods", Object.FindFirstObjectByType<Wildlife>()),
                ("samples", samples), ("birds", birds), ("wire", Spot("The middle of the wire", At(PolesX, (PolesAt[0] + PolesAt[1]) * 0.5f, 6.8f), 0f)), ("house", house),
                ("stand", Spot("Where she stands", At(292f, 2f, 0.2f), 0f)), ("far", Spot("The far end", At(282f, 55f), 180f)),
                ("rounds", new[] { (266f, 50f), (302f, 54f), (303f, 9f), (264f, 10f) }.Select((p, i) => Spot("Corner " + (i + 1), At(p.Item1, p.Item2), 0f)).ToArray()), ("tins", tins.ToArray()));
        }

        /// <summary>One of each, in the order of the guests at the club. They are copied, and never used themselves.</summary>
        internal static GameObject[] Samples()
        {
            GameObject Of<T>() where T : Component => Object.FindFirstObjectByType<T>().gameObject;
            var samples = new GameObject[(int)GunClub.Guest.Birds];
            samples[(int)GunClub.Guest.Drowned] = Object.FindObjectsByType<Drowned>(FindObjectsSortMode.None).OrderBy(d => d.name).First().gameObject;
            samples[(int)GunClub.Guest.Dogs] = Object.FindFirstObjectByType<Pack>().transform.parent.gameObject;
            samples[(int)GunClub.Guest.Stag] = Of<Stag>();
            samples[(int)GunClub.Guest.Giant] = Of<MossGiant>();
            samples[(int)GunClub.Guest.Tenant] = Of<Tenant>();
            samples[(int)GunClub.Guest.Echo] = Of<Echo>();
            samples[(int)GunClub.Guest.Lamplighter] = Of<Lamplighter>();
            return samples;
        }

        /// <summary>The list, and beside it how each one dies.</summary>
        public static GunClub Screen(Transform screen, Transform sounds, GoalHud goal)
        {
            var club = Object.FindFirstObjectByType<GunClub>();
            int rows = Enum.GetValues(typeof(GunClub.Guest)).Length + 2;
            var list = ChapterSetup.List(screen, sounds, "Who shall come", rows, 268f, 41f);
            HandLettering Words(string name, float up, float tall, Color colour, float pen)
            {
                var words = RecorderSetup.Lettering(name, list.transform, new Vector2(490f, up), new Vector2(840f, tall), colour, 0f, pen);
                words.rectTransform.anchorMin = words.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                return words;
            }
            Words("Title", 334f, 30f, RecorderSetup.Bone, 1.1f).Words = "WHO SHALL COME?";
            Words("Label", -300f, 16f, RecorderSetup.Mustard, 1.1f).Words = "HOW IT DIES";
            RecorderSetup.Wire(club, ("list", list), ("beside", Words("How it dies", -334f, 22f, RecorderSetup.Bone, 1f)), ("goal", goal));
            return club;
        }
    }
}
