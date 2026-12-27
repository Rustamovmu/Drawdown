using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>Goes through the rooms of the town: is there anything in them, does it stand where things stand, and can one still walk past it?</summary>
    public class InsidesTests
    {
        /// <summary>The place, and how much belongs in it: what stands there, what hangs on its walls, and how many different kinds of both.</summary>
        static readonly (string place, int stands, int hangs, int kinds)[] Places =
        {
            ("House A", 40, 7, 26), ("House B", 40, 7, 26), ("House C", 40, 7, 26), ("House D", 40, 7, 26), ("Farmhouse", 40, 7, 26),
            ("Hardware", 26, 6, 14), ("Records", 16, 6, 12), ("Drugstore", 16, 2, 10), ("Launderette", 12, 1, 6), ("Arcade", 8, 1, 4), ("Cinema", 10, 3, 7), ("Water Authority", 24, 5, 14),
            ("Church", 8, 1, 4), ("Hospital", 30, 4, 12), ("Motel", 30, 10, 12), ("Camp lodge", 16, 5, 11), ("Barn", 18, 4, 10),
            ("Cabin 1", 4, 1, 4), ("Cabin 2", 4, 1, 4), ("Cabin 3", 4, 1, 4), ("Cabin 4", 4, 1, 4)
        };
        static readonly string[] PulledUp = { "Chair", "DiningChair", "SchoolChair", "PlasticChair", "Stool", "WoodStool", "WorkStool", "BarStool" }; // these belong under a table

        Pieces pieces;
        PlayerMotor motor;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            motor = Object.FindFirstObjectByType<PlayerMotor>();
            motor.GetComponent<PlayerInputReader>().enabled = false;
            pieces = Object.FindFirstObjectByType<Pieces>();
            foreach (var it in Object.FindObjectsByType<Lamplighter>(FindObjectsSortMode.None)) it.gameObject.SetActive(false);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        [UnityTest]
        public IEnumerator EveryRoomIsSomebodysRoom()
        {
            yield return null;
            var bare = new List<string>();
            foreach (var (place, stands, hangs, kinds) in Places)
            {
                Transform rooms = Rooms(place);
                if (rooms == null) { bare.Add(place + " has nothing in it"); continue; }
                int s = rooms.Find("Stands").childCount, h = rooms.Find("Hangs").childCount, k = rooms.Find("Stands").Cast<Transform>().Concat(rooms.Find("Hangs").Cast<Transform>()).Select(t => t.name).Distinct().Count();
                if (s < stands || h < hangs || k < kinds) bare.Add($"{place}: {s} of {stands} stand, {h} of {hangs} hang, {k} of {kinds} kinds");
            }
            Assert.IsEmpty(bare, string.Join("\n", bare));
        }

        /// <summary>Its lowest points touch something, or its back touches a wall.</summary>
        [UnityTest]
        public IEnumerator NothingFloats()
        {
            WakeEverything();
            yield return null;
            var floats = new List<string>();
            int asked = 0;
            foreach (var (place, _, _, _) in Places)
            {
                Transform rooms = Rooms(place);
                Assert.IsNotNull(rooms, place);
                var touched = Exact(rooms.parent);
                Physics.SyncTransforms();
                foreach (string group in new[] { "Stands", "Hangs", "Above" })
                    foreach (Transform it in rooms.Find(group))
                    {
                        asked++;
                        if (Gap(it, group == "Stands" ? Vector3.down : group == "Hangs" ? -it.forward : Vector3.up) is float gap && gap > 0.03f) floats.Add($"{place}: {it.name} at {Told(rooms, it)} is {(gap > 9f ? "over nothing" : gap.ToString("F2") + " m off")}");
                    }
                foreach (var one in touched) Object.DestroyImmediate(one);
                yield return null;
            }
            Assert.Greater(asked, 400);
            Assert.IsEmpty(floats, floats.Count + "\n" + string.Join("\n", floats.Take(40)));
        }

        [UnityTest]
        public IEnumerator NothingStandsInAWallOrInSomethingElse()
        {
            WakeEverything();
            yield return null;
            Physics.SyncTransforms();
            var through = new List<string>();
            foreach (var (place, _, _, _) in Places)
            {
                Transform rooms = Rooms(place);
                Assert.IsNotNull(rooms, place);
                Transform shell = rooms.parent.GetChild(0);
                foreach (var box in rooms.GetComponentsInChildren<BoxCollider>())
                {
                    Vector3 half = Vector3.Scale(box.size, box.transform.lossyScale) * 0.5f - Vector3.one * 0.05f;
                    if (Mathf.Min(half.x, half.y, half.z) < 0.02f) continue;
                    foreach (var other in Physics.OverlapBox(box.bounds.center + Vector3.up * 0.03f, half, box.transform.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                    {
                        if (other == box || !other.transform.IsChildOf(rooms.parent)) continue;
                        if (PulledUp.Contains(box.name) && !other.transform.IsChildOf(shell) || PulledUp.Contains(other.name)) continue;
                        if (other.GetComponentInParent<Door>() != null) continue; // that has a test of its own
                        if (string.CompareOrdinal(other.name, box.name) < 0 && other.transform.IsChildOf(rooms)) continue; // once is enough
                        through.Add($"{place}: {box.name} at {Told(rooms, box.transform)} is in {(other.transform.IsChildOf(shell) ? "the building" : other.name)}");
                    }
                }
                yield return null;
            }
            Assert.IsEmpty(through, through.Count + "\n" + string.Join("\n", through.Distinct().Take(40)));
        }

        /// <summary>From one door to both sides of every other one, with everything standing where it stands and nobody shutting a door.</summary>
        [UnityTest]
        public IEnumerator OneGetsFromEveryDoorToEveryOther()
        {
            WakeEverything();
            yield return null;
            var path = new NavMeshPath();
            LogAssert.ignoreFailingMessages = true; // it says that only the editor may read these shapes
            NavMesh.RemoveAllNavMeshData();
            var her = NavMesh.GetSettingsByIndex(0);
            her.agentRadius = 0.31f;
            her.agentHeight = 1.7f;
            her.agentClimb = 0.4f;
            her.overrideVoxelSize = true;
            her.voxelSize = 0.07f;
            var shut = new List<string>();
            int asked = 0;
            foreach (var (place, _, _, _) in Places)
            {
                Transform house = Place(place);
                var doors = house.GetComponentsInChildren<Door>(true);
                var middles = doors.Select(d => d.transform.position + d.transform.right * (d.GetComponentInChildren<BoxCollider>(true).size.x * 0.5f)).ToArray();
                foreach (var part in doors.SelectMany(d => d.GetComponentsInChildren<Collider>(true))) part.enabled = false;
                Physics.SyncTransforms();
                var within = new Bounds(house.GetComponentInChildren<Renderer>().bounds.center, Vector3.zero);
                foreach (var part in house.GetChild(0).GetComponentsInChildren<Renderer>()) within.Encapsulate(part.bounds);
                within.Expand(7f);
                var solid = new List<NavMeshBuildSource>();
                NavMeshBuilder.CollectSources(within, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), solid);
                var map = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(her, solid, within, Vector3.zero, Quaternion.identity));
                Vector3? from = null;
                for (int i = 0; i < doors.Length; i++)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        asked++;
                        string which = $"{place}: {Told(doors[i].transform.parent, doors[i].transform)}, side {side}";
                        if (!NavMesh.SamplePosition(middles[i] + doors[i].transform.forward * side * 0.8f + Vector3.up * 0.1f, out NavMeshHit to, 0.5f, NavMesh.AllAreas)) shut.Add("nobody can stand at a door, " + which);
                        else if (from == null) from = to.position;
                        else if (!NavMesh.CalculatePath(from.Value, to.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) shut.Add("no way to a door, " + which);
                    }
                map.Remove();
                yield return null;
            }
            Assert.Greater(asked, 100);
            Assert.IsEmpty(shut, shut.Count + "\n" + string.Join("\n", shut));
        }

        [UnityTest]
        public IEnumerator SmallThingsGoToSleepBeforeTheWindowsDo()
        {
            Transform house = Place("House A"), rooms = Rooms("House A"), inside = house.Find("Inside");
            Assert.IsNotNull(rooms, "there is nothing in House A");
            var middle = new Vector3(house.position.x, house.position.y + 1.6f, house.position.z);
            Look(middle + Vector3.forward * 66f);
            Assert.IsTrue(inside.gameObject.activeSelf, "nobody hung a door in the house she looks at from over there");
            Assert.IsFalse(rooms.gameObject.activeSelf, "she is sixty metres away, and every cup is awake");
            Look(middle + Vector3.forward * 20f);
            Assert.IsTrue(rooms.gameObject.activeSelf, "she looks in at the window, and the room is empty");
            yield return null;
        }

        [UnityTest]
        public IEnumerator NoRoomCostsTooMuch()
        {
            yield return null;
            foreach (var (place, _, _, _) in Places)
            {
                Transform rooms = Rooms(place);
                Assert.IsNotNull(rooms, place);
                long corners = rooms.GetComponentsInChildren<MeshFilter>(true).Sum(m => (long)m.sharedMesh.GetIndexCount(0));
                Assert.Less(corners / 3, 190000, place);
                var casting = rooms.GetComponentsInChildren<Renderer>(true).Where(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off && r.GetComponentInParent<BoxCollider>(true) == null && r.GetComponentInParent<MeshCollider>(true) == null).Select(r => r.transform.root == r.transform ? r.name : r.transform.parent.name);
                Assert.IsEmpty(casting, place + ": a cup needs no shadow of its own");
            }
        }

        Transform Place(string name) => pieces.transform.Find(name) ?? throw new Exception("there is no " + name);
        Transform Rooms(string name) => Place(name).Find("Rooms");

        void Look(Vector3 from)
        {
            Camera.main.transform.position = from;
            pieces.Look(from, true);
        }

        void WakeEverything()
        {
            pieces.enabled = false;
            foreach (Transform place in pieces.transform)
                foreach (Transform part in place) part.gameObject.SetActive(true);
        }

        /// <summary>For as long as the test looks, everything is as it is drawn. Boxes around furniture would say that a cup hangs in them.</summary>
        static List<Component> Exact(Transform place)
        {
            var made = new List<Component>();
            foreach (string group in new[] { "Inside", "Rooms/Stands", "Rooms/Hangs", "Rooms/Above" })
            {
                Transform all = place.Find(group);
                if (all == null) continue;
                foreach (var shape in all.GetComponentsInChildren<MeshFilter>(true))
                    if (shape.GetComponent<MeshCollider>() == null && shape.GetComponentInParent<Door>(true) == null)
                    {
                        var solid = shape.gameObject.AddComponent<MeshCollider>();
                        solid.sharedMesh = shape.sharedMesh;
                        made.Add(solid);
                    }
            }
            return made;
        }

        static float? Gap(Transform it, Vector3 down)
        {
            var shape = it.GetComponentInChildren<MeshFilter>();
            var points = Corners(shape.sharedMesh).Select(v => shape.transform.TransformPoint(v)).ToArray();
            float low = points.Max(p => Vector3.Dot(p, down)), best = 99f;
            var lowest = points.Where(p => Vector3.Dot(p, down) > low - 0.012f).ToArray();
            for (int i = 0; i < lowest.Length; i += Mathf.Max(1, lowest.Length / 24))
                foreach (var hit in Physics.RaycastAll(lowest[i] - down * 0.045f, down, 0.4f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(it) && !(hit.collider is BoxCollider)) best = Mathf.Min(best, Mathf.Abs(hit.distance - 0.045f));
            return best;
        }

        /// <summary>The game itself may not read these shapes, only the editor may.</summary>
        static Vector3[] Corners(Mesh mesh)
        {
#if UNITY_EDITOR
            using var data = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var corners = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
            data[0].GetVertices(corners);
            return corners.ToArray();
#else
            return mesh.vertices;
#endif
        }

        /// <summary>Where it is as the Blender script says it: along the front, towards the back, up.</summary>
        static string Told(Transform rooms, Transform it)
        {
            Vector3 p = rooms.InverseTransformPoint(it.position);
            return $"({-p.x:F2}, {-p.z:F2}, {p.y:F2})";
        }
    }
}
