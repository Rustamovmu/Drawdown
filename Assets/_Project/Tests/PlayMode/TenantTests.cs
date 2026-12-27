using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using Mood = Drawdown.Tenant.Mood;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>Somebody lives in the house. It only moves where no light falls.</summary>
    public class TenantTests
    {
        const float Step = 1f / 20f;

        readonly List<Object> spawned = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        readonly List<IMortal> died = new List<IMortal>();
        Transform wren, eyes;
        Torch torch;
        Light beam;
        Home home;
        Tenant tenant;
        Door door;
        SoundCue boards;
        int caught, torn;
        NavMeshDataInstance map;

        [SetUp]
        public void SetUp()
        {
            var plain = Spawn("Plain");
            plain.AddComponent<BoxCollider>().size = new Vector3(400f, 1f, 400f);
            plain.transform.position = Vector3.down * 0.5f;
            wren = Spawn("Wren").transform;
            wren.position = new Vector3(0f, 0f, -3.5f);
            eyes = Spawn("Eyes").transform;
            eyes.rotation = Quaternion.LookRotation(Vector3.back); // out through the front, away from the rooms
            boards = ScriptableObject.CreateInstance<SoundCue>();
            boards.label = "BOARDS";
            boards.clips = new AudioClip[2];
            boards.carry = 6f;
            spawned.Add(boards);

            // Two rooms with a wall between them, and a door in it.
            Wall(new Vector3(-3f, 1.3f, 0f), new Vector3(5f, 2.6f, 0.15f));
            Wall(new Vector3(3.5f, 1.3f, 0f), new Vector3(4f, 2.6f, 0.15f));
            door = Hang(new Vector3(-0.5f, 0f, 0f));
            var house = Spawn("House");
            home = house.AddComponent<Home>();
            home.Configure(new Vector3(0f, 1.3f, 0f), new Vector3(11f, 3f, 12f), new[] { door }, new Light[0]);

            beam = Spawn("Beam").AddComponent<Light>();
            beam.type = LightType.Spot;
            torch = wren.gameObject.AddComponent<Torch>();
            torch.Configure(beam, eyes);
            tenant = Spawn("Tenant").AddComponent<Tenant>();
            tenant.Configure(wren, eyes, boards, null, null, 5);
            tenant.enabled = false; // the tests move time along themselves
            heard.Clear();
            died.Clear();
            caught = torn = 0;
            tenant.Caught += () => caught++;
            tenant.Torn += _ => torn++;
            WorldSound.Made += heard.Add;
            Mortals.Died += died.Add;
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            WorldSound.Made -= heard.Add;
            Mortals.Died -= died.Add;
            map.Remove();
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
        }

        // ---- the torch ----

        [Test]
        public void TheTorchShinesWhereSheLooksAndNotThroughWalls()
        {
            eyes.rotation = Quaternion.LookRotation(Vector3.forward);
            Assert.IsFalse(torch.Falls(new Vector3(0f, 1.2f, -1f)), "it is not on yet");
            torch.Toggle();
            torch.Tick(1f);
            Assert.IsTrue(torch.Falls(new Vector3(0f, 1.2f, -1f)));
            Assert.IsFalse(torch.Falls(new Vector3(0f, 1.2f, -8f)), "behind her");
            Assert.IsTrue(torch.Falls(new Vector3(-0.68f, 1.2f, -1f)), "the test needs its beam to go that way");
            Assert.IsFalse(torch.Falls(new Vector3(-1.5f, 1.2f, 2f)), "the same way, but behind the wall");
            torch.Fail(0.5f);
            Assert.IsFalse(torch.Falls(new Vector3(0f, 1.2f, -1f)));
            torch.Tick(0.6f);
            Assert.IsTrue(torch.Falls(new Vector3(0f, 1.2f, -1f)), "it never comes back");
        }

        [Test]
        public void ALampLightsItsRoomAndNotTheNextOne()
        {
            Lamp(new Vector3(0f, 2.2f, 3f));
            Assert.IsTrue(home.LitAt(new Vector3(1f, 1.2f, 3f)));
            Assert.IsTrue(home.LitAt(new Vector3(1.2f, 1.2f, -0.9f)), "the test needs it to reach that far");
            Assert.IsFalse(home.LitAt(new Vector3(-1.5f, 1.2f, -0.8f)), "through the wall");
            home.Lamps[0].intensity = 0f;
            Assert.IsFalse(home.LitAt(new Vector3(1f, 1.2f, 3f)), "the bulb is out");
        }

        // ---- somebody lives here ----

        [Test]
        public void OutOfDoorsThereIsNobody()
        {
            wren.position = new Vector3(30f, 0f, 0f);
            Go(200f, () => tenant.Now != Mood.Away); // not only at the end: it could have been and gone
            Assert.AreEqual(Mood.Away, tenant.Now);
            Assert.IsEmpty(heard);
        }

        [Test]
        public void ADoorSheHasShutIsOpenAgain()
        {
            var handle = door.GetComponentInChildren<Usable>();
            handle.Use();
            DoorSwings();
            handle.Use();
            DoorSwings();
            Assert.IsTrue(door.Shut && door.SheShut);
            Go(40f, () => !door.Shut);
            Assert.IsFalse(door.Shut, "it stays shut");
            Assert.IsFalse(door.SheShut);
        }

        [Test]
        public void ItComesInTheDarkFromWhereSheDoesNotLook()
        {
            Map(doorAway: true);
            UntilItIsThere();
            Assert.IsTrue(home.Contains(tenant.transform.position));
            Assert.Greater(Vector3.Distance(tenant.transform.position, wren.position), 3f);
            Go(40f, () => caught > 0);
            Assert.AreEqual(1, caught);
            Assert.IsTrue(tenant.Lesson.Length == 2 && tenant.Lesson.All(l => l.All(HandAlphabet.CanWrite)));
        }

        [Test]
        public void InTheLightItIsAsStillAsTheWall()
        {
            UntilItIsThere();
            Lamp(tenant.transform.position + new Vector3(0.4f, 2.2f, 0.4f));
            Vector3 at = tenant.transform.position;
            Go(9f);
            Assert.AreEqual(at, tenant.transform.position);
            Assert.AreEqual(0, caught);
            home.Lamps[0].intensity = 0f;
            Go(2f);
            Assert.AreNotEqual(at, tenant.transform.position, "it does not notice that the light is gone");
        }

        /// <summary>A lamp that hangs over it and that she does not see from where she is would hold it for ever, and she would only wait.</summary>
        [Test]
        public void UnderALampThatSheDoesNotSeeItTriesFromAnotherSide()
        {
            Map(doorAway: true);
            UntilItIsThere();
            Lamp(tenant.transform.position + new Vector3(0.4f, 2.2f, 0.4f));
            home.Lamps[0].range = 3.4f;
            Vector3 at = tenant.transform.position;
            Go(8f);
            Assert.AreEqual(at, tenant.transform.position, "it is lit and moves");
            Go(8f);
            Assert.AreNotEqual(Mood.Here, tenant.Now, "it stands under that lamp for ever");
            Go(240f, () => caught > 0);
            Assert.AreEqual(1, caught);
        }

        /// <summary>What she looks at does not vanish.</summary>
        [Test]
        public void UnderALampThatSheLooksAtItStaysWhereItIs()
        {
            Map(doorAway: true);
            UntilItIsThere();
            Lamp(tenant.transform.position + new Vector3(0.4f, 2.2f, 0.4f));
            Vector3 at = tenant.transform.position;
            wren.position = new Vector3(at.x - 1.5f, 0f, at.z - Mathf.Sign(at.z) * 0.2f);
            eyes.position = wren.position + Vector3.up * 1.5f;
            eyes.rotation = Quaternion.LookRotation(at + Vector3.up * 1.2f - eyes.position);
            Physics.SyncTransforms();
            Go(30f);
            Assert.AreEqual(Mood.Here, tenant.Now);
            Assert.AreEqual(at, tenant.transform.position);
        }

        [Test]
        public void HerTorchHoldsItAndSometimesFails()
        {
            UntilItIsThere();
            Place(new Vector3(1.5f, 0f, -0.6f)); // beside the wall, in her room
            wren.position = new Vector3(1.5f, 0f, -4.6f);
            torch.Toggle();
            int still = 0, moved = 0;
            Go(25f, () =>
            {
                eyes.rotation = Quaternion.LookRotation(Footpath.Flat(tenant.transform.position - wren.position));
                Vector3 before = tenant.transform.position;
                bool lit = torch.Falls(before + Vector3.up * 1.2f);
                torch.Tick(Step);
                tenant.Tick(0.0001f);
                if (tenant.transform.position != before) Assert.IsFalse(lit, "it moves in the light");
                if (lit) still++;
                else moved++;
                return caught > 0;
            });
            Assert.Greater(still, 60);
            Assert.Greater(moved, 5, "her torch never fails");
        }

        [Test]
        public void ItNeverLeavesTheHouse()
        {
            UntilItIsThere();
            wren.position = new Vector3(0f, 0f, -20f);
            Go(30f, () =>
            {
                Assert.IsTrue(tenant.Now == Mood.Away || home.Contains(tenant.transform.position), "it is out in the street");
                return tenant.Now == Mood.Away;
            });
            Assert.AreEqual(Mood.Away, tenant.Now);
            Assert.AreEqual(float.MaxValue, Hunters.Nearest(wren.position));
        }

        [Test]
        public void WhereTheOnlyWayToHerIsRoundTheHouseItDoesNotTakeIt()
        {
            UntilItIsThere();
            Wall(new Vector3(0f, 1.3f, 0f), new Vector3(11f, 2.6f, 0.3f)); // the doorway has been walled up
            Physics.SyncTransforms();
            Map();
            Place(new Vector3(4f, 0f, 3f));
            var path = new NavMeshPath();
            NavMesh.CalculatePath(tenant.transform.position, wren.position, NavMesh.AllAreas, path);
            Assert.IsTrue(path.status == NavMeshPathStatus.PathComplete && path.corners.Any(c => !home.Contains(c)), "the test needs a way round outside");
            float walked = tenant.Walked;
            Go(12f, () =>
            {
                Assert.IsTrue(tenant.Now == Mood.Away || tenant.Now == Mood.Near || home.Contains(tenant.transform.position), "it is out in the street");
                return tenant.Now != Mood.Here;
            });
            Assert.Greater(tenant.Walked, walked, "it has not even tried");
        }

        [Test]
        public void WhereNoWayLeadsToHerItDoesNotWalkOnTheSpotForEver()
        {
            UntilItIsThere();
            // Her room has no door at all.
            Wall(new Vector3(0f, 1.3f, 0f), new Vector3(12f, 2.6f, 0.3f));
            Wall(new Vector3(0f, 1.3f, -7f), new Vector3(12f, 2.6f, 0.3f));
            Wall(new Vector3(-6f, 1.3f, -3.5f), new Vector3(0.3f, 2.6f, 7.3f));
            Wall(new Vector3(6f, 1.3f, -3.5f), new Vector3(0.3f, 2.6f, 7.3f));
            Physics.SyncTransforms();
            Map();
            Place(new Vector3(1.5f, 0f, 2f));
            var path = new NavMeshPath();
            NavMesh.CalculatePath(tenant.transform.position, wren.position, NavMesh.AllAreas, path);
            Assert.AreNotEqual(NavMeshPathStatus.PathComplete, path.status, "the test needs a room without a way in");
            Go(9f, () => tenant.Now != Mood.Here);
            Assert.AreNotEqual(Mood.Here, tenant.Now, "it walks against the wall for ever, at " + tenant.transform.position);
        }

        [Test]
        public void ItDoesNotReachThroughAWall()
        {
            UntilItIsThere();
            Map(); // the way to her is round through the doorway
            wren.position = new Vector3(3.5f, 0f, -0.4f);
            Place(new Vector3(3.5f, 0f, 0.4f));
            Go(2.2f, () =>
            {
                Assert.AreNotEqual(Mood.Taking, tenant.Now, "it has her by the wall");
                return false;
            });
        }

        [Test]
        public void WhereNobodyHasDrawnAMapItStopsAtTheWall()
        {
            UntilItIsThere();
            wren.position = new Vector3(3.5f, 0f, -3.5f);
            Place(new Vector3(3.5f, 0f, 2f));
            Vector3 before = tenant.transform.position;
            float walked = tenant.Walked;
            Go(6f, () =>
            {
                if (tenant.Now != Mood.Here) return true;
                Assert.IsTrue(before.z < 0f || tenant.transform.position.z > 0f, "it walks through the wall");
                before = tenant.transform.position;
                return false;
            });
            Assert.Greater(tenant.Walked, walked + 1f, "it has not even tried");
        }

        [Test]
        public void ThrownAgainstAWallItStaysOnItsSide()
        {
            UntilItIsThere();
            wren.position = new Vector3(3.5f, 0f, 1.3f);
            Place(new Vector3(3.5f, 0f, 0.5f));
            tenant.ShakenOff();
            Go(2f, () =>
            {
                Assert.Greater(tenant.transform.position.z, 0f, "it flies through the wall");
                return false;
            });
        }

        [Test]
        public void ThrownBackAtTheLastWallItStaysInTheHouse()
        {
            UntilItIsThere();
            Place(new Vector3(0f, 0f, 5.6f));
            tenant.ShakenOff();
            Go(2f, () =>
            {
                Assert.IsTrue(home.Contains(tenant.transform.position), "it is out in the street");
                return false;
            });
        }

        [Test]
        public void SomebodyElseDecidesWhenItMayCome()
        {
            var stalker = Spawn("Stalker").AddComponent<Stalker>();
            stalker.enabled = false;
            var director = Spawn("Director").AddComponent<Director>();
            director.enabled = false;
            director.Configure(wren, eyes, new Drowned[0], stalker, null, 3);
            tenant.Configure(wren, eyes, boards, director, null, 5);
            Go(120f, () => tenant.Now != Mood.Away);
            Assert.AreEqual(Mood.Away, tenant.Now, "nobody has warned her yet");
            director.Watching = director.Bold = true;
            Go(60f, () => tenant.Now == Mood.Here);
            Assert.AreEqual(Mood.Here, tenant.Now);
        }

        [Test]
        public void WhereItCannotGetToHerItTriesFromAnotherRoom()
        {
            Object.DestroyImmediate(door.gameObject);
            home.Configure(new Vector3(0f, 1.3f, 0f), new Vector3(11f, 3f, 12f), new[] { door = Hang(new Vector3(-0.5f, 0f, 0f), true) }, new Light[0]);
            for (int i = 0; i < 6; i++)
            {
                Go(200f, () => tenant.Now == Mood.Here || tenant.Now == Mood.Taking);
                if (tenant.transform.position.z > 0f) break;
                tenant.LetGo(); // this time it was in her room from the beginning
                tenant.Tick(200f);
            }
            Assert.Greater(tenant.transform.position.z, 0f, "the test needs it behind the locked door");
            Go(240f, () => caught > 0 || tenant.Now == Mood.Taking);
            Assert.IsTrue(caught > 0 || tenant.Now == Mood.Taking, "it stands before a locked door for ever");
            Assert.IsTrue(door.Shut);
        }

        [Test]
        public void AWordOverTheRadioDoesNotSendItAwayButAnotherMatterDoes()
        {
            Director director = Decides();
            tenant.Configure(wren, eyes, boards, director, null, 5);
            Go(60f, () => tenant.Now == Mood.Near);
            director.Watching = false; // Odell has something to say about it
            Go(60f, () => tenant.Now == Mood.Here);
            Assert.AreEqual(Mood.Here, tenant.Now);
            Go(1f);
            Assert.AreEqual(Mood.Here, tenant.Now);
            director.Busy = true;
            Go(20f, () => tenant.Now == Mood.Away);
            Assert.AreEqual(Mood.Away, tenant.Now);
        }

        Director Decides()
        {
            var stalker = Spawn("Stalker").AddComponent<Stalker>();
            stalker.enabled = false;
            var director = Spawn("Director").AddComponent<Director>();
            director.enabled = false;
            director.Configure(wren, eyes, new Drowned[0], stalker, null, 3);
            director.Watching = director.Bold = true;
            return director;
        }

        // ---- ending it ----

        /// <summary>It stands in the dark so that she does not see it. The sight of a gun must not find it for her.</summary>
        [Test]
        public void OnlyTheLightShowsWhereItStands()
        {
            Assert.IsTrue(tenant.Unmarked, "it is not even there");
            UntilItIsThere();
            Assert.IsTrue(tenant.Unmarked);
            Lamp(tenant.transform.position + new Vector3(0.4f, 2.2f, 0.4f));
            Go(0.5f);
            Assert.IsFalse(tenant.Unmarked, "in the light everybody sees it");
        }

        [Test]
        public void InTheDarkABlowGoesThroughIt()
        {
            UntilItIsThere();
            for (int i = 0; i < 6; i++) tenant.Struck(new Blow(tenant.transform.position, Vector3.forward, 4.5f, Means.Edge));
            Assert.AreEqual(Mood.Here, tenant.Now);
            Assert.AreEqual(0, torn);
        }

        [Test]
        public void InTheLightABladeTearsItAndTheHouseIsEmptyForGood()
        {
            UntilItIsThere();
            Lamp(tenant.transform.position + new Vector3(0.4f, 2.2f, 0.4f));
            tenant.Struck(new Blow(tenant.transform.position, Vector3.forward, 1.1f, Means.Edge));
            Assert.AreEqual(1, torn);
            Assert.AreEqual(Mood.Away, tenant.Now);
            CollectionAssert.AreEqual(new IMortal[] { home }, died);
            Assert.IsTrue(home.Dead);
            home.Lamps[0].intensity = 0f;
            Go(2000f);
            Assert.AreEqual(Mood.Away, tenant.Now, "it is back");
        }

        [Test]
        public void BulletsMakeHolesAndItTakesManyOfThem()
        {
            UntilItIsThere();
            Lamp(tenant.transform.position + new Vector3(0.4f, 2.2f, 0.4f));
            tenant.Struck(new Blow(tenant.transform.position, Vector3.forward, 1.6f));
            tenant.Struck(new Blow(tenant.transform.position, Vector3.forward, 1.6f));
            Assert.AreEqual(0, torn);
            for (int i = 0; i < 4; i++) tenant.Struck(new Blow(tenant.transform.position, Vector3.forward, 1.6f));
            Assert.AreEqual(1, torn);
        }

        [Test]
        public void AnotherEveningsHouseStaysEmpty()
        {
            home.Gone();
            Go(200f, () => tenant.Now != Mood.Away);
            Assert.AreEqual(Mood.Away, tenant.Now);
        }

        // ---- helpers ----

        void UntilItIsThere()
        {
            Go(90f, () => tenant.Now == Mood.Here);
            Assert.AreEqual(Mood.Here, tenant.Now, "nobody lives here");
        }

        /// <param name="doorAway">As in the game, where a shut door is a matter of time and not a wall.</param>
        void Map(bool doorAway = false)
        {
            door.gameObject.SetActive(!doorAway);
            var within = new Bounds(Vector3.zero, new Vector3(40f, 10f, 40f));
            var solid = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(within, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), solid);
            NavMeshBuildSettings thin = NavMesh.GetSettingsByIndex(0);
            thin.agentRadius = 0.3f;
            map = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(thin, solid, within, Vector3.zero, Quaternion.identity));
            door.gameObject.SetActive(true);
        }

        void Place(Vector3 at)
        {
            tenant.transform.position = at;
            Physics.SyncTransforms();
        }

        void Go(float seconds, System.Func<bool> until = null)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                door.Tick(Step);
                tenant.Tick(Step);
                Physics.SyncTransforms();
                if (until != null && until()) return;
            }
        }

        void DoorSwings()
        {
            for (int i = 0; i < 60; i++) door.Tick(Step);
        }

        void Lamp(Vector3 at)
        {
            var lamp = Spawn("Lamp").AddComponent<Light>();
            lamp.transform.position = at;
            lamp.type = LightType.Point;
            lamp.range = 7f;
            lamp.intensity = 5f;
            home.Configure(new Vector3(0f, 1.3f, 0f), new Vector3(11f, 3f, 12f), new[] { door }, new[] { lamp });
        }

        void Wall(Vector3 at, Vector3 size)
        {
            var wall = Spawn("Wall");
            wall.transform.position = at;
            wall.AddComponent<BoxCollider>().size = size;
        }

        Door Hang(Vector3 at, bool locked = false)
        {
            var hinge = Spawn("Door");
            hinge.transform.position = at;
            var leaf = new GameObject("Leaf").transform;
            leaf.SetParent(hinge.transform, false);
            var wood = leaf.gameObject.AddComponent<BoxCollider>();
            wood.center = new Vector3(0.5f, 1f, 0f);
            wood.size = new Vector3(1f, 2f, 0.06f);
            var handle = new GameObject("Handle").AddComponent<Usable>();
            handle.transform.SetParent(hinge.transform, false);
            var it = hinge.AddComponent<Door>();
            it.Configure(leaf, wood, handle, 100f, locked, false);
            return it;
        }

        GameObject Spawn(string name)
        {
            var thing = new GameObject(name);
            spawned.Add(thing);
            return thing;
        }
    }
}
