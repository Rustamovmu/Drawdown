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
    /// <summary>Goes through every new door, climbs through windows, and asks whether those who hunt her can follow.</summary>
    public class PlacesTests
    {
        const float Step = 1f / 60f;

        PlayerMotor motor;
        Pieces pieces;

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
        public IEnumerator EveryNewDoorOpensAndLetsHerThrough()
        {
            WakeEverything();
            yield return null;
            var stuck = new List<string>();
            int tried = 0;
            foreach (Door door in Object.FindObjectsByType<Door>(FindObjectsSortMode.None))
            {
                if (door.Locked) continue;
                tried++;
                var wood = door.GetComponentInChildren<BoxCollider>();
                Transform hinge = door.transform;
                Vector3 middle = hinge.position + hinge.right * (wood.size.x * 0.5f);
                if (door.Shut) door.GetComponentInChildren<Usable>().Use();
                for (int i = 0; i < 80; i++) door.Tick(Step);
                Physics.SyncTransforms();
                // It swings away from where she comes.
                float swings = Mathf.Sign(Vector3.Dot(wood.bounds.center - middle, hinge.forward));
                Vector3 from = middle - hinge.forward * swings * 1.15f;
                if (!Physics.Raycast(from + Vector3.up * 1.2f, Vector3.down, out RaycastHit floor, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { stuck.Add(Name(door) + " has nothing in front of it"); continue; }
                Put(floor.point + Vector3.up * 0.06f);
                Vector3 way = hinge.forward * swings;
                float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, past = -9f;
                for (int i = 0; i < 170 && past < 0.8f; i++)
                {
                    motor.Tick(Vector2.up, false, false, yaw, Step);
                    past = Vector3.Dot(motor.transform.position - middle, way);
                }
                if (past < 0.55f) stuck.Add($"{Name(door)} stopped her {past:F2} m past it: {InTheWay(way)}");
                yield return null;
            }
            Assert.Greater(tried, 45);
            Assert.IsEmpty(stuck, string.Join("\n", stuck));
        }

        [UnityTest]
        public IEnumerator SheCanClimbInThroughTheWindows()
        {
            WakeEverything();
            yield return null;
            int through = 0, tried = 0;
            var ways = new HashSet<string>();
            var notes = new List<string>();
            foreach (Pane pane in Object.FindObjectsByType<Pane>(FindObjectsSortMode.None))
            {
                var glass = pane.GetComponentInChildren<BoxCollider>();
                Vector3 size = Vector3.Scale(glass.size, glass.transform.lossyScale);
                bool done = false, counted = false;
                foreach (float side in new[] { -1f, 1f })
                foreach (float aside in new[] { 0f, -0.25f, 0.25f }) // where there is a bar in the middle, she takes one half
                {
                    if (done) break;
                    Vector3 way = pane.transform.forward * side, from = pane.transform.position - way * 0.95f + pane.transform.right * (aside * size.x);
                    if (!Physics.Raycast(from, Vector3.down, out RaycastHit ground, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    float sill = pane.transform.position.y - size.y * 0.5f - ground.point.y;
                    if (size.x < 0.8f || size.y < 0.6f || sill < 0.45f || sill > 1.7f) continue;
                    if (!counted) tried++;
                    counted = true;
                    if (glass.enabled) pane.Struck(new Blow(pane.transform.position, way, 9f));
                    Physics.SyncTransforms();
                    Put(ground.point + Vector3.up * 0.05f);
                    float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
                    for (int i = 0; i < 40; i++) motor.Tick(Vector2.up, false, false, yaw, Step);
                    bool climbs = motor.Jump() && motor.Doing == PlayerMotor.Act.Climbing;
                    for (int i = 0; i < 150; i++) motor.Tick(Vector2.zero, false, false, yaw, Step);
                    float past = Vector3.Dot(motor.transform.position - pane.transform.position, way);
                    done = past > 0.2f;
                    if (done)
                    {
                        through++;
                        ways.Add(pane.transform.parent.parent.name);
                    }
                    else if (aside > 0f) notes.Add($"{Name(pane)} sill {sill:F2} {size.x:F1} x {size.y:F1} climbs {climbs} past {past:F2}: {InTheWay(way)}");
                }
                yield return null;
            }
            Debug.Log($"[places] through {through} of {tried} windows\n" + string.Join("\n", notes));
            Assert.Greater(tried, 40);
            Assert.Greater(through, tried * 0.6f, string.Join("\n", notes)); // leaded church windows let nobody in, and some have furniture behind them
            foreach (string place in new[] { "Hospital", "Hardware", "House A", "House B", "Motel", "Water Authority" }) CollectionAssert.Contains(ways, place, "no window of it lets her in");
        }

        [UnityTest]
        public IEnumerator WhatHuntsHerFindsTheWayIn()
        {
            WakeEverything();
            yield return null;
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(0f, Land.StreetY(-12f), -12f), out NavMeshHit from, 3f, NavMesh.AllAreas), "there is no map at the top of the street");
            foreach (var (plotName, x, y, up) in new[] { ("Cinema", 0f, 7f, 0.2f), ("Hospital", 0f, 1.5f, 0.4f), ("Hardware", 0f, -5.6f, 0.2f), ("Drugstore", 0f, -5.4f, 0.2f), ("Arcade", 0f, 5f, 0.2f), ("Water Authority", 0f, 0f, 0.2f), ("Church", 0f, 0f, 0.6f), ("House A", -2f, 0f, 0.6f), ("House D", -2f, 0f, 0.6f) })
            {
                var plot = Land.Plot.Named(plotName);
                Vector3 there = new Vector3(plot.Centre.x, plot.Height + up, plot.Centre.y) + Quaternion.Euler(0f, plot.Yaw, 0f) * new Vector3(-x, 0f, -y);
                Assert.IsTrue(NavMesh.SamplePosition(there, out NavMeshHit to, 1.5f, NavMesh.AllAreas), plotName + " has no map inside, at " + there);
                NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, "there is no way into " + plotName);
            }
        }

        [UnityTest]
        public IEnumerator OnlyWhatIsNearIsAwake()
        {
            Transform Inside(string place) => pieces.transform.Find(place).Find("Inside");
            Put(new Vector3(0f, Land.StreetY(-12f) + 0.2f, -12f));
            for (int i = 0; i < 200; i++) yield return null;
            Assert.IsFalse(Inside("Hospital").gameObject.activeSelf, "the hospital is awake while she is at home");
            Assert.IsFalse(Inside("Camp lodge").gameObject.activeSelf);
            var plot = Land.Plot.Named("Hospital");
            Put(new Vector3(plot.Centre.x, plot.Height + 0.4f, plot.Centre.y + 22f));
            for (int i = 0; i < 260 && !Inside("Hospital").gameObject.activeSelf; i++) yield return null;
            Assert.IsTrue(Inside("Hospital").gameObject.activeSelf, "she stands before an empty hospital");
        }

        /// <summary>What she runs into in front of her, at her knees and at her chest.</summary>
        string InTheWay(Vector3 way)
        {
            string found = "";
            foreach (float up in new[] { 0.15f, 0.4f, 0.9f, 1.4f })
                if (Physics.SphereCast(motor.transform.position + Vector3.up * up - way * 0.1f, 0.1f, way, out RaycastHit hit, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    found += $" {up}:{hit.collider.name} {hit.distance:F2}";
            return found;
        }

        [UnityTest]
        public IEnumerator WhatSheCanFindSleepsWithWhatItLiesOnAndNothingHangsInTheAir()
        {
            yield return null;
            foreach (Transform one in Finds()) Assert.IsTrue(Rests(one), $"{one.name} at {one.position} is awake, and what it lies on sleeps");
            WakeEverything();
            yield return null;
            Physics.SyncTransforms();
            var all = Finds();
            Assert.Greater(all.Count, 40);
            foreach (Transform one in all) Assert.IsTrue(Rests(one), $"{one.name} at {one.position} hangs in the air");
        }

        /// <summary>Somewhere beside it she can stand, or at least sneak, and nothing is between her and it.</summary>
        [UnityTest]
        public IEnumerator HerHandGetsToEverythingThatLiesAbout()
        {
            WakeEverything();
            yield return null;
            Physics.SyncTransforms();
            var armed = motor.GetComponent<Armed>();
            var body = motor.GetComponent<CharacterController>();
            body.enabled = false;
            bool Gets(Transform one, float tall)
            {
                for (float away = 0.5f; away < 1.35f; away += 0.1f)
                    for (int turn = 0; turn < 360; turn += 15)
                    {
                        Vector3 from = one.position + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * away + Vector3.up * 0.5f;
                        if (!Physics.Raycast(from, Vector3.down, out RaycastHit floor, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.8f) continue;
                        Vector3 feet = floor.point + Vector3.up * 0.03f;
                        if (Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * (tall - 0.28f), 0.28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                        motor.transform.position = feet;
                        if (!armed.Hidden(one.position)) return true;
                    }
                return false;
            }
            var never = Finds().Where(one => !Gets(one, 1.65f) && !Gets(one, 1f)).Select(one => $"{one.name} in {one.parent.parent.name} at {one.position}").ToList();
            Assert.IsEmpty(never, "nobody can ever take\n" + string.Join("\n", never));
        }

        [UnityTest]
        public IEnumerator NoInvisibleWallGoesThroughAHouse()
        {
            WakeEverything();
            yield return null;
            Physics.SyncTransforms();
            var walls = Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(c => c.name == "Invisible wall").ToList();
            Assert.Greater(walls.Count, 4);
            var through = pieces.GetComponentsInChildren<Renderer>().Where(r => walls.Any(w => w.bounds.Intersects(r.bounds))).Select(r => $"{r.name} at {r.bounds.center}").ToList();
            Assert.IsEmpty(through, string.Join("\n", through));
        }

        /// <summary>She runs about in the rooms on both sides and in the hall of valves, jumping, and never leaves them.</summary>
        [UnityTest]
        public IEnumerator NobodyFallsOutOfTheGalleriesUnderTheDam()
        {
            WakeEverything();
            yield return null;
            Physics.SyncTransforms();
            const float floor = Land.DamCrest - 12.2f, middle = (Land.DamSouth + Land.DamNorth) * 0.5f;
            var random = new System.Random(5);
            foreach (float along in new[] { -36f, -21f, 0f, 23f, 36f })
            {
                Put(new Vector3(Land.DamX + 1.8f, floor + 0.1f, middle + along));
                for (int k = 0; k < 40; k++)
                {
                    // Mostly away from the lake: there is nothing behind those walls.
                    float yaw = k % 2 == 0 ? 60f + (float)random.NextDouble() * 60f : (float)random.NextDouble() * 360f;
                    if (random.NextDouble() < 0.4) motor.Jump();
                    for (int i = 0; i < 50; i++) motor.Tick(Vector2.up, k % 3 > 0, false, yaw, Step);
                    Assert.That(motor.transform.position.y - floor, Is.InRange(-1f, 2.4f), "out of the dam at " + motor.transform.position);
                }
                yield return null;
            }
        }

        /// <summary>It is concrete all round down there. Nowhere is a gap through which the wood outside can be seen.</summary>
        [UnityTest]
        public IEnumerator NobodyLooksOutOfTheRoomsUnderTheDam()
        {
            WakeEverything();
            Put(new Vector3(0f, 60f, 0f));
            yield return null;
            Physics.SyncTransforms();
            const float eyes = Land.DamCrest - 12.2f + 1.5f, middle = (Land.DamSouth + Land.DamNorth) * 0.5f;
            const int looks = 6000;
            Transform dam = pieces.transform.Find("Under the dam");
            var outside = new List<string>();
            foreach (var (deep, along) in new[] { (1.8f, -36f), (1.8f, -14f), (1.8f, -6f), (3f, 0f), (1.8f, 6f), (1.8f, 14f), (1.8f, 36f), (4f, -21f), (4f, 23f) })
            {
                Vector3 from = new(Land.DamX + deep, eyes, middle + along);
                int gone = 0;
                Vector3 last = default;
                for (int i = 0; i < looks; i++)
                {
                    float up = 1f - 2f * (i + 0.5f) / looks;
                    Vector3 way = Quaternion.Euler(0f, i * 137.50776f, 0f) * new Vector3(0f, up, Mathf.Sqrt(1f - up * up));
                    if (Physics.Raycast(from, way, out RaycastHit hit, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.transform.IsChildOf(dam)) continue;
                    gone++;
                    last = way;
                }
                if (gone > 0) outside.Add($"{gone} of {looks} looks from {from} go out, the last one along {last}");
            }
            Assert.IsEmpty(outside, string.Join("\n", outside));
        }

        /// <summary>It is too low to stand up there. That is why nobody has found what is hidden behind the hay.</summary>
        [UnityTest]
        public IEnumerator SheCanSneakUpToTheLoftOfTheBarn()
        {
            WakeEverything();
            yield return null;
            Physics.SyncTransforms();
            Transform barn = pieces.transform.Find("Barn").Find("FarmBarn"), shells = Finds().First(f => f.name.StartsWith("Box") && Vector3.Distance(f.position, barn.position) < 12f);
            Put(barn.TransformPoint(new Vector3(5.65f, 0.15f, 3.4f)));
            IEnumerator Sneaks(Func<Vector3> way, float seconds, Func<bool> there)
            {
                for (float t = 0f; t < seconds && !there(); t += Step)
                {
                    Vector3 to = way();
                    motor.Tick(Vector2.up, false, true, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Step);
                    if ((int)(t / Step) % 60 == 0) yield return null;
                }
            }
            yield return Sneaks(() => -barn.forward, 9f, () => barn.InverseTransformPoint(motor.transform.position).z < -2f);
            Assert.Greater(motor.transform.position.y - barn.position.y, 2.6f, $"she is still on the stair at {barn.InverseTransformPoint(motor.transform.position)}: {InTheWay(-barn.forward)}");
            Vector3 Far() => Vector3.ProjectOnPlane(shells.position - motor.transform.position, Vector3.up);
            yield return Sneaks(Far, 9f, () => Far().magnitude < 1.2f);
            Assert.Less(Far().magnitude, 1.6f, "the hay is in her way: " + InTheWay(Far().normalized));
            Assert.IsFalse(motor.GetComponent<Armed>().Hidden(shells.position));
        }

        static List<Transform> Finds() => Found.All.Select(f => f.transform).Concat(Bandage.All.Select(b => b.transform)).ToList();

        static bool Rests(Transform one)
        {
            var bounds = one.GetComponentInChildren<Renderer>().bounds;
            return Physics.OverlapBox(bounds.center - Vector3.up * 0.03f, bounds.extents + Vector3.up * 0.03f, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(c => !c.transform.IsChildOf(one));
        }

        void WakeEverything()
        {
            pieces.enabled = false;
            foreach (Transform one in pieces.GetComponentsInChildren<Transform>(true)) if (one.name == "Inside" || one.name == "Lamps") one.gameObject.SetActive(true);
            foreach (Transform one in pieces.transform) foreach (Transform part in one) part.gameObject.SetActive(true);
        }

        static string Name(Component it) => $"{it.transform.parent.parent.name} {it.name} at {it.transform.position}";

        void Put(Vector3 position)
        {
            var body = motor.GetComponent<CharacterController>();
            body.enabled = false;
            motor.transform.position = position;
            motor.Rest();
            body.enabled = true;
            Physics.SyncTransforms();
        }
    }
}
