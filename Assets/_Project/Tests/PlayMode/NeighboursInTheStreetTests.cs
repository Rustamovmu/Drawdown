using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Fact = Drawdown.Story.Fact;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>Whoever lives in the empty houses, the dogs of Old Pell and the birds on the wires, all of them in the real town.</summary>
    public class NeighboursInTheStreetTests
    {
        const float Step = 1f / 30f;

        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editorInput;
        Keyboard keyboard;
        string folder;
        Chapter chapter;
        PlayerMotor wren;
        Director director;
        Tenant tenant;
        TenantPresence itself;
        Pack pack;
        WireBirds birds;
        Torch torch;
        readonly List<string> said = new List<string>();
        readonly List<WorldSound> made = new List<WorldSound>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            background = InputSystem.settings.backgroundBehavior;
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>("Test keyboard");
            Time.captureDeltaTime = Step;
            SavedGame.Folder = folder = Path.Combine(Application.temporaryCachePath, "saved " + Guid.NewGuid());
            Directory.CreateDirectory(folder);
            Chapter.Wanted = Director.Wanted = true;
            Voice.Agreed = false;
            yield return Load();
        }

        IEnumerator Load()
        {
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            chapter = Object.FindFirstObjectByType<Chapter>();
            wren = Object.FindFirstObjectByType<PlayerMotor>();
            director = Object.FindFirstObjectByType<Director>();
            tenant = Object.FindFirstObjectByType<Tenant>();
            itself = Object.FindFirstObjectByType<TenantPresence>();
            pack = Object.FindFirstObjectByType<Pack>();
            birds = Object.FindFirstObjectByType<WireBirds>();
            torch = Object.FindFirstObjectByType<Torch>();
            said.Clear();
            made.Clear();
            chapter.Air.Speaks += (who, _) => said.Add(who + ": " + chapter.Air.Words);
            WorldSound.Made -= made.Add;
            WorldSound.Made += made.Add;
            foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None)) a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            WorldSound.Made -= made.Add;
            Chapter.Wanted = Director.Wanted = false;
            Dread.Level = Dread.Mourning = 0f;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SavedGame.Folder = null;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        // ---- the houses ----

        [UnityTest]
        public IEnumerator EveryEmptyHouseKnowsItsRoomsItsDoorsAndItsLamps()
        {
            yield return Alone();
            var homes = Object.FindObjectsByType<Home>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(6, homes.Length, "four in the street, the farm and the gun club");
            Assert.AreEqual(6, homes.Select(h => h.name).Distinct().Count(), "two of them would be emptied at once");
            foreach (Home home in homes)
            {
                Assert.AreEqual(4, home.Doors.Length, home.name);
                Assert.Greater(home.Lamps.Length, 0, home.name);
                foreach (Light lamp in home.Lamps) Assert.IsTrue(home.Contains(lamp.transform.position + Vector3.down * 0.6f), "a lamp hangs outside " + home.name);
                foreach (Door door in home.Doors) Assert.IsTrue(Around(door.transform.position).Any(home.Contains), "a door does not lead into " + home.name);
                Assert.IsFalse(home.Contains(home.transform.position + home.transform.forward * 12f));
                var dice = new System.Random(3);
                Vector3[] floor = Enumerable.Range(0, 60).Select(_ => home.Somewhere(dice)).ToArray();
                Assert.IsTrue(floor.All(home.Contains), "it could stand outside " + home.name);
                Assert.Greater(floor.Count(p => !home.LitAt(p + Vector3.up)), 12, "there is no dark corner in " + home.name);
            }
        }

        [UnityTest]
        public IEnumerator WhoeverFollowsHerCanWalkThroughEveryDoorway()
        {
            yield return Alone();
            var path = new NavMeshPath();
            var closed = new List<string>();
            int through = 0;
            foreach (Door door in Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Vector3 middle = door.transform.position + door.transform.right * 0.48f, aside = door.transform.forward * 0.8f;
                bool before = NavMesh.SamplePosition(middle + aside, out NavMeshHit one, 0.5f, NavMesh.AllAreas), behind = NavMesh.SamplePosition(middle - aside, out NavMeshHit other, 0.5f, NavMesh.AllAreas);
                float far = 99f;
                if (before && behind && NavMesh.CalculatePath(one.position, other.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                    far = path.corners.Skip(1).Zip(path.corners, Vector3.Distance).Sum();
                if (far < 3f) through++;
                else closed.Add($"{door.name} in {door.GetComponentInParent<Pieces>(true)?.name} at {middle}, this side {before}, that side {behind}, {far:F1} m round");
            }
            CollectionAssert.IsEmpty(closed, string.Join("; ", closed));
            Assert.Greater(through, 50);
        }

        // ---- her torch ----

        [UnityTest]
        public IEnumerator SheHasATorchInBothTowns()
        {
            yield return Alone();
            Put(new Vector3(0.5f, 40f, 24f), 0f);
            Light beam = torch.GetComponentsInChildren<Light>(true).Single(l => l.type == LightType.Spot);
            Assert.IsFalse(beam.enabled, "it is on from the beginning");
            foreach (Town town in new[] { Town.PellLake, Town.LowTown })
            {
                chapter.Crossing.SnapTo(town);
                yield return Wait(0.3f);
                Assert.IsFalse(beam.enabled);
                yield return Press(Key.T);
                yield return Wait(0.4f);
                Assert.IsTrue(torch.On && beam.enabled && beam.intensity > 1f, "it gives no light in " + town);
                Assert.Less(Vector3.Angle(beam.transform.forward, Camera.main.transform.forward), 4f, "it does not shine where she looks");
                yield return Press(Key.T);
                Assert.IsFalse(beam.enabled);
            }
        }

        // ---- the Tenant ----

        [UnityTest]
        public IEnumerator SomebodyLivesInTheHousesAndFreezesInTheLight([Values("House A", "House B", "House C", "House D", "Farmhouse")] string which)
        {
            yield return Alone();
            yield return SomebodyIsHere(which);
            Transform it = itself.Body.transform;
            Home home = Home.Of(wren.transform.position);
            Assert.IsTrue(it.gameObject.activeInHierarchy, "one cannot see it");
            Assert.IsTrue(home.Contains(tenant.transform.position));
            Assert.That(Lowest(itself.Body.Skin) - Under(tenant.transform.position), Is.InRange(-0.1f, 0.1f), "it hangs in the air or stands in the floor");
            Assert.Less(Highest(itself.Body.Skin) - tenant.transform.position.y, 2.66f, "its head is in the ceiling");

            // It comes nearer in the dark, and stands as soon as the light finds it.
            Vector3 was = tenant.transform.position;
            yield return Until(() =>
            {
                Vector3 now = tenant.transform.position, chest = Vector3.up * 1.15f;
                if ((now - was).magnitude < 1f) Assert.IsFalse(Physics.Linecast(was + chest, now + chest, out RaycastHit wall, Solid, QueryTriggerInteraction.Ignore), "it walks through a wall at " + now);
                was = now;
                return tenant.Walked > 0.8f && !tenant.Lit || tenant.Lit && home.Lamps.Any(l => l.isActiveAndEnabled) || tenant.Now == Tenant.Mood.Taking;
            }, 30f, "it does not move");
            if (tenant.Now == Tenant.Mood.Taking)
            {
                Assert.IsFalse(Physics.Linecast(was + Vector3.up * 1.15f, wren.transform.position + Vector3.up * 1.15f, out RaycastHit wall, Solid, QueryTriggerInteraction.Ignore) && wall.collider.gameObject != wren.gameObject, "it has her through the wall");
                yield break; // it has been quick in a small room
            }
            LookAt(tenant.transform.position);
            yield return Press(Key.T);
            for (int i = 0; i < 400 && !tenant.Lit; i++) // near it her torch fails now and then, and a cupboard may stand between them for a while
            {
                if (tenant.Now != Tenant.Mood.Here) yield break; // it has been quicker
                LookAt(tenant.transform.position);
                yield return null;
            }
            Assert.IsTrue(tenant.Lit, "the torch does not find it");
            yield return null;
            Vector3[] still = Pose();
            for (int i = 0; i < 12 && torch.Shines; i++)
            {
                LookAt(tenant.transform.position);
                yield return null;
                if (!tenant.Lit) break;
                Assert.Less(Pose().Zip(still, Vector3.Distance).Max(), 0.004f, "it breathes");
            }
        }

        [UnityTest]
        public IEnumerator ItWalksLikeSomethingThatIsMovedByHand()
        {
            yield return Alone();
            yield return SomebodyIsHere("House B");
            int moved = 0, stood = 0;
            Vector3[] before = Pose();
            for (int i = 0; i < 400 && moved + stood < 60 && tenant.Now == Tenant.Mood.Here; i++)
            {
                yield return null;
                if (tenant.Speed < 1f || tenant.Lit) { before = Pose(); continue; }
                Vector3[] now = Pose();
                if (now.Zip(before, Vector3.Distance).Max() > 0.002f) moved++;
                else stood++;
                before = now;
            }
            Assert.Greater(moved, 2, "it has hardly walked");
            Assert.Greater(stood, moved * 2, "it moves as smoothly as anybody");
        }

        [UnityTest]
        public IEnumerator ABladeInTheLightTearsItAndTheHouseStaysEmpty()
        {
            yield return Alone();
            yield return SomebodyIsHere("House C");
            yield return Until(() => tenant.Now == Tenant.Mood.Here, 5f, "it has gone");
            yield return Press(Key.T);
            for (int i = 0; i < 200 && !tenant.Lit; i++)
            {
                LookAt(tenant.transform.position);
                yield return null;
            }
            Assert.IsTrue(tenant.Lit, "the torch does not find it");
            var part = itself.Body.GetComponentsInChildren<Collider>().First(c => c.name == "Trunk");
            Assert.IsTrue(part.enabled);
            Assert.AreSame(tenant, part.GetComponentInParent<ITakesAHit>(), "a blow would never reach it");
            string home = Home.Of(tenant.transform.position).name;
            tenant.Struck(new Blow(tenant.transform.position + Vector3.up, tenant.transform.position - wren.transform.position, 1.1f, Means.Edge));
            yield return null;
            Assert.IsFalse(itself.Body.gameObject.activeInHierarchy, "it still stands there");
            var scraps = Object.FindFirstObjectByType<Shards>().GetComponentsInChildren<MeshRenderer>();
            Assert.Greater(scraps.Length, 30, "it does not fall to pieces");
            yield return Wait(0.5f);
            Assert.Greater(scraps.Average(s => s.bounds.center.y) - wren.transform.position.y, 0.35f, "paper does not fall like plaster");
            yield return Wait(3f);
            Assert.Less(scraps.Average(s => s.bounds.center.y) - wren.transform.position.y, 0.4f, "it hangs in the air");
            CollectionAssert.Contains(SavedAfterwards().fallen, home, "on the next evening it is back");
            Assert.IsFalse(said.Any(s => s.Contains("CAN'T MAKE IT OUT")), "she talks as if there were a voice to tape");
            tenant.Tick(400f);
            for (int i = 0; i < 40; i++) tenant.Tick(1f);
            Assert.AreEqual(Tenant.Mood.Away, tenant.Now);
        }

        [UnityTest]
        public IEnumerator WhoeverIsTakenByItComesRoundByTheWaterAndKnowsWhy()
        {
            yield return Alone();
            yield return SomebodyIsHere("House D");
            var wake = Object.FindFirstObjectByType<WakeOnTheShore>();
            for (int i = 0; i < 4 && !wake.Happening; i++)
            {
                wren.GetComponent<Wounds>().Restore(2, 0);
                yield return Until(() => wake.Happening || tenant.Now == Tenant.Mood.Away, 40f, "it cannot catch anybody");
                if (!wake.Happening) tenant.Tick(400f);
            }
            yield return Until(() => Letters().Any(l => l == "IT ONLY MOVES IN THE DARK."), 9f, "she has learned nothing");
            yield return Until(() => !wake.Happening, 14f, "she never comes round");
            Assert.AreEqual(Tenant.Mood.Away, tenant.Now);
            Assert.Greater(wren.transform.position.z, 90f, "that is not the shore");
        }

        // ---- the Pack ----

        [UnityTest]
        public IEnumerator TheDogsComeRunAndLeapAndTheirFeetAreOnTheGround()
        {
            yield return Alone();
            Put(new Vector3(0.5f, 40f, 44f), 0f);
            yield return TheyHowl();
            Assert.AreEqual(4, pack.Out.Count);
            var bodies = pack.Out.Select(d => d.GetComponentInChildren<HoundBody>()).ToArray();
            Assert.IsTrue(bodies.All(b => b.gameObject.activeInHierarchy));
            var seen = new HashSet<Hound.Mood>();
            float highest = 0f, lowest = 9f, worst = 0f, furthest = 0f;
            Vector3[] was = pack.Out.Select(d => d.transform.position).ToArray();
            var wounds = wren.GetComponent<Wounds>();
            for (float t = 0f; t < 45f && !(seen.Contains(Hound.Mood.Leaping) && seen.Contains(Hound.Mood.Sprawled) && t > 14f); t += Step)
            {
                if (t % 1f < Step) wounds.Restore(0, 0);
                if (pack.Out.Any(d => d.Now == Hound.Mood.Holding)) wren.GetComponent<Struggle>().Pull();
                yield return null;
                for (int i = 0; i < was.Length && pack.Out.Count == was.Length; i++)
                {
                    furthest = Mathf.Max(furthest, Flat(pack.Out[i].transform.position - was[i]).magnitude);
                    was[i] = pack.Out[i].transform.position;
                }
                foreach (HoundBody one in bodies)
                {
                    Hound dog = one.GetComponentInParent<Hound>(true);
                    seen.Add(dog.Now);
                    if (dog.Now == Hound.Mood.Leaping) highest = Mathf.Max(highest, one.transform.position.y - dog.transform.position.y);
                    if (dog.Now != Hound.Mood.Running && dog.Now != Hound.Mood.Circling || Mathf.RoundToInt(t / Step) % 12 != 0) continue;
                    float low = Lowest(one.Skin) - Under(dog.transform.position);
                    lowest = Mathf.Min(lowest, low);
                    worst = Mathf.Max(worst, low);
                }
            }
            CollectionAssert.IsSubsetOf(new[] { Hound.Mood.Running, Hound.Mood.Circling, Hound.Mood.Crouching, Hound.Mood.Leaping, Hound.Mood.Sprawled }, seen);
            Assert.Less(furthest, 0.7f, "a dog is suddenly somewhere else");
            Assert.Greater(highest, 0.3f, "it slides along the ground when it leaps");
            Assert.Greater(lowest, -0.16f, "a dog wades through the road");
            Assert.Less(worst, 0.24f, "a dog runs through the air");
        }

        [UnityTest]
        public IEnumerator OnTheRoofOfACarSheOnlyHasToWait()
        {
            yield return Alone();
            Collider car = Object.FindObjectsByType<Car>(FindObjectsSortMode.None).OrderBy(c => Vector3.Distance(c.transform.position, new Vector3(0f, 0f, 30f))).First().GetComponentInChildren<Collider>();
            Vector3 roof = car.bounds.center;
            Put(new Vector3(roof.x, 40f, roof.z), 0f);
            float high = wren.transform.position.y - Under(roof + Vector3.right * 3.2f + Vector3.up);
            Assert.Greater(high, 0.9f, "that is not a roof");
            yield return TheyHowl();
            yield return Until(() => pack.CannotReachHer, 25f, "they do not notice that she is up there");
            for (float t = 0f; t < 8f; t += Step)
            {
                yield return null;
                Assert.IsFalse(pack.Out.Any(d => d.HasATurn), "they leap at her up there");
            }
            Assert.AreEqual(0, wren.GetComponent<Wounds>().Level);
            yield return Until(() => pack.Now == Pack.Mood.Leaving || pack.Now == Pack.Mood.Away, 20f, "they wait for ever");
        }

        [UnityTest]
        public IEnumerator ADeadDogLiesThereUntilSheHasGoneAndIsMissingOnTheNextEvening()
        {
            yield return Alone();
            Put(new Vector3(0.5f, 40f, 44f), 0f);
            yield return TheyHowl();
            Hound one = pack.Out[0];
            var part = one.GetComponentsInChildren<Collider>().First(c => c.name == "Trunk");
            Assert.AreSame(one, part.GetComponentInParent<ITakesAHit>(), "a shot would never reach it");
            one.Struck(new Blow(part.bounds.center, Vector3.forward, 4.5f));
            Assert.IsTrue(one.Dead);
            yield return Wait(2.4f);
            Assert.Less(Highest(one.GetComponentInChildren<HoundBody>().Skin) - Under(one.transform.position), 0.75f, "it has died on its feet");
            var skin = one.GetComponentInChildren<HoundBody>().Skin;
            var paint = new MaterialPropertyBlock();
            skin.GetPropertyBlock(paint, Array.FindIndex(skin.sharedMaterials, m => m.name == "Hound_Eyes"));
            Assert.AreEqual(0f, paint.GetFloat("_Glow"), "its eyes still shine");
            Assert.IsFalse(paint.isEmpty);
            Assert.IsTrue(made.Any(s => s.Cue != null && s.Cue.name == "Whistle"), "nobody calls for it");
            CollectionAssert.Contains(SavedAfterwards().fallen, one.name);
            LookAt(one.transform.position);
            yield return Wait(1f);
            pack.LetGo();
            yield return Wait(0.3f);
            Assert.IsTrue(one.gameObject.activeInHierarchy, "it is gone while she looks at it");
            float there = one.transform.position.z;
            Put(new Vector3(0.5f, 40f, there > 20f ? there - 66f : there + 66f), there > 20f ? 180f : 0f); // with her back to it
            yield return Wait(1f);
            Assert.IsFalse(one.gameObject.activeInHierarchy, "it lies there for ever");
        }

        // ---- the birds ----

        [UnityTest]
        public IEnumerator HundredsOfBirdsSitOnTheWires()
        {
            yield return Alone();
            Assert.That(birds.Count, Is.InRange(7, 14));
            Assert.That(birds.Flocks.Sum(f => f.perches.Length), Is.InRange(300, 700));
            var wires = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.sharedMesh != null && m.sharedMesh.name.EndsWith("Lines")).ToArray();
            Assert.GreaterOrEqual(wires.Length, 4);
            foreach (WireBirds.Flock flock in birds.Flocks)
            {
                Vector3 middle = flock.perches[flock.perches.Length / 2];
                Assert.Less(Forest.Thickness(middle.x, middle.z), 0.35f, "in the forest nobody sees them, and every picture costs time");
                foreach (Vector3 perch in flock.perches.Where((_, i) => i % 9 == 0)) Assert.Less(Away(perch, wires), 0.03f, "a bird sits beside the wire at " + perch);
                for (int i = 1; i < flock.perches.Length; i++) for (int k = 0; k < i; k++) Assert.Greater(Vector3.Distance(flock.perches[i], flock.perches[k]), 0.06f, "one bird sits in another");
            }
        }

        [UnityTest]
        public IEnumerator SheMayWalkUnderThemButNotRun()
        {
            yield return Alone();
            pack.enabled = false; // they would come
            int flock = Enumerable.Range(0, birds.Count).OrderBy(i => Flat(birds.Middle(i) - new Vector3(0f, 0f, 30f)).magnitude).First();
            Vector3 middle = birds.Middle(flock);
            Put(new Vector3(0f, 40f, middle.z - 9f), 0f);
            Hold(Key.W);
            yield return Wait(9f);
            Assert.AreEqual(WireBirds.Mood.Sitting, birds.Of(flock), "one cannot even walk there");
            Put(new Vector3(-3f, 40f, middle.z - 12f), 0f);
            Vector3 told = Vector3.zero;
            void Tell(Vector3 at) => told = at;
            WireBirds.Told += Tell;
            Hold(Key.W, Key.LeftShift);
            yield return Until(() => birds.Of(flock) == WireBirds.Mood.Screaming, 7f, "one can run about under them");
            LetGo();
            WireBirds.Told -= Tell;
            Assert.Less(Flat(told - wren.transform.position).magnitude, 3f, "they tell something else");
            Assert.IsTrue(made.Any(s => s.Cue != null && s.Cue.name == "BirdScream" && s.Carry >= 90f && !s.Echo));
            yield return Until(() => said.Any(s => s.Contains("WALK")), 30f, "nobody tells her what that was");
            Assert.IsTrue(chapter.Happened.HasFlag(Fact.HeardTheBirds));
        }

        [UnityTest]
        public IEnumerator TheyAreDeafToEverythingTheyHaveKnownForYears()
        {
            yield return Alone();
            pack.enabled = false;
            int flock = Enumerable.Range(0, birds.Count).OrderBy(i => Flat(birds.Middle(i) - new Vector3(0f, 0f, 30f)).magnitude).First();
            Vector3 under = birds.Middle(flock) + Vector3.down * 7f;
            foreach (string known in new[] { "Engine", "DogBark", "PackBark", "DrownedStep", "GiantStep", "LamplighterStep", "Freewheel" })
            {
                SoundCue cue = Resources.FindObjectsOfTypeAll<SoundCue>().First(c => c.name == known);
                for (int i = 0; i < 4; i++)
                {
                    WorldSound.Make(new WorldSound(cue, 0, under, Mathf.Max(40f, cue.carry)));
                    yield return Wait(0.4f);
                }
                Assert.AreEqual(WireBirds.Mood.Sitting, birds.Of(flock), "they cannot bear " + known);
            }
        }

        // ---- helpers ----

        /// <summary>Its time has come, in the darkest corner she can find.</summary>
        static int Solid => Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer);

        IEnumerator SomebodyIsHere(string which)
        {
            pack.enabled = false;
            Object.FindFirstObjectByType<Echo>().enabled = false;
            Home home = Object.FindObjectsByType<Home>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(h => h.name == which);
            Put(home.transform.position + Vector3.up * 1.9f + home.transform.TransformDirection(new Vector3(0f, 0f, -2f)), 0f);
            yield return Wait(0.5f); // the rooms wake up
            if (NavMesh.SamplePosition(home.transform.TransformPoint(new Vector3(2.4f, 0.5f, -3f)), out NavMeshHit floor, 2f, NavMesh.AllAreas)) Put(floor.position + Vector3.up * 0.4f, 0f);
            yield return Wait(0.2f);
            Assert.AreSame(home, Home.Of(wren.transform.position), "she is not in " + which);
            for (float t = 0f; t < 60f && tenant.Now != Tenant.Mood.Here && tenant.Now != Tenant.Mood.Taking; t += Step)
            {
                if (tenant.Now == Tenant.Mood.Away && director.LeavesHerAlone) tenant.Tick(200f);
                else if (tenant.Now == Tenant.Mood.Near) tenant.Tick(1f);
                yield return null;
            }
            Assert.IsTrue(tenant.Now == Tenant.Mood.Here || tenant.Now == Tenant.Mood.Taking, "nobody ever comes in " + which);
            yield return null;
        }

        IEnumerator TheyHowl()
        {
            yield return Until(() =>
            {
                if (pack.Now == Pack.Mood.Away && director.LeavesHerAlone) pack.Tick(300f);
                return pack.Now != Pack.Mood.Away;
            }, 30f, "they never come");
        }

        /// <summary>What is in the picture, and not what is still being moved on the way there.</summary>
        [DefaultExecutionOrder(5000)]
        class Afterwards : MonoBehaviour
        {
            public Func<Vector3[]> Look;
            public Vector3[] Seen;
            void LateUpdate() => Seen = Look();
        }

        Afterwards eye;

        Vector3[] Pose()
        {
            if (eye == null)
            {
                eye = new GameObject("Afterwards").AddComponent<Afterwards>();
                eye.Look = Bones;
                eye.Seen = Bones();
            }
            return eye.Seen;
        }

        Vector3[] Bones() => new[] { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }.Select(b => itself.Body.GetComponent<Animator>().GetBoneTransform(b).position).ToArray();

        void LookAt(Vector3 at)
        {
            Vector3 way = Flat(at - wren.transform.position);
            wren.GetComponent<PlayerInputReader>().LookAlong(Quaternion.LookRotation(way).eulerAngles.y);
        }

        SavedGame SavedAfterwards()
        {
            chapter.SendMessage("KeepWhatCanBeKept");
            return SavedGame.Load();
        }

        static IEnumerable<Vector3> Around(Vector3 at) => new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }.Select(w => at + w * 0.9f + Vector3.up);

        /// <summary>From this place to the nearest wire.</summary>
        static float Away(Vector3 from, MeshFilter[] wires)
        {
            float best = 9f;
            foreach (MeshFilter one in wires)
            {
                Vector3[] at = one.sharedMesh.vertices; // rings of three, thirteen to a wire
                for (int i = 0; i + 5 < at.Length; i += 3)
                {
                    if (i % 39 == 36) continue;
                    Vector3 a = one.transform.TransformPoint((at[i] + at[i + 1] + at[i + 2]) / 3f), b = one.transform.TransformPoint((at[i + 3] + at[i + 4] + at[i + 5]) / 3f), along = b - a;
                    best = Mathf.Min(best, Vector3.Distance(from, a + along * Mathf.Clamp01(Vector3.Dot(from - a, along) / along.sqrMagnitude)));
                }
            }
            return best;
        }

        /// <summary>The story goes on, but nobody is about, and nothing else has business with her.</summary>
        IEnumerator Alone()
        {
            foreach (var one in Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.None)) if (one.name != "Odell") one.gameObject.SetActive(false);
            Object.FindFirstObjectByType<Lamplighter>().enabled = false;
            Object.FindFirstObjectByType<Dog>().enabled = false;
            chapter.Continue(new SavedGame { happened = Fact.MetOdell | Fact.HeardTheEcho });
            yield return Wait(0.3f);
        }

        static string[] Letters() => Object.FindObjectsByType<HandLettering>(FindObjectsSortMode.None).Select(l => l.Words).ToArray();

        static float Lowest(SkinnedMeshRenderer skin) => Points(skin).Min(p => p.y);
        static float Highest(SkinnedMeshRenderer skin) => Points(skin).Max(p => p.y);

        static Vector3[] Points(SkinnedMeshRenderer skin)
        {
            var mesh = new Mesh();
            skin.BakeMesh(mesh, true);
            Vector3[] all = mesh.vertices.Select(skin.transform.TransformPoint).ToArray();
            Object.Destroy(mesh);
            return all;
        }

        static float Under(Vector3 at)
        {
            Assert.IsTrue(Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out RaycastHit floor, 6f, Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore));
            return floor.point.y;
        }

        void Put(Vector3 at, float yaw)
        {
            Assert.IsTrue(Physics.Raycast(at, Vector3.down, out RaycastHit floor, 90f, Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore));
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.SetPositionAndRotation(floor.point + Vector3.up * 0.05f, Quaternion.Euler(0f, yaw, 0f));
            wren.Rest();
            wren.GetComponent<PlayerInputReader>().LookAlong(yaw);
            body.enabled = true;
            Physics.SyncTransforms();
        }

        static Vector3 Flat(Vector3 way) => new Vector3(way.x, 0f, way.z);

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) yield return null;
        }

        IEnumerator Until(Func<bool> done, float seconds, string otherwise)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                if (done()) yield break;
                yield return null;
            }
            Assert.IsTrue(done(), $"{otherwise}. The Tenant is {tenant.Now} at {tenant.transform.position}, lit {tenant.Lit}, walked {tenant.Walked:F1}; the pack is {pack.Now}; the director is {director.State}; she is at {wren.transform.position}. Said: {string.Join(" / ", said)}");
        }

        void Hold(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        void LetGo() => InputSystem.QueueStateEvent(keyboard, new KeyboardState());

        IEnumerator Press(Key key)
        {
            Hold(key);
            yield return null;
            yield return null;
            LetGo();
            yield return null;
            yield return null;
        }
    }
}
