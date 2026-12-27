using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>Checks the generated Pell Lake street by playing it.</summary>
    public class StreetSceneTests
    {
        const float Step = 1f / 60f;
        const float LakebedHeight = -10.29f;
        PlayerMotor motor;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            motor = Object.FindFirstObjectByType<PlayerMotor>();
            Assert.IsNotNull(motor, "no player in the street scene");
            Object.FindFirstObjectByType<Lamplighter>().gameObject.SetActive(false); // these runs are about the ground
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + System.Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        [UnityTest]
        public IEnumerator PlayerCanRunFromTheStreetDownToTheLakebed()
        {
            motor.GetComponent<PlayerInputReader>().enabled = false;
            for (int i = 0; i < 35 * 60 && motor.transform.position.z < 120f; i++)
                motor.Tick(Vector2.up, true, false, 0f, Step);

            Vector3 end = motor.transform.position;
            Assert.GreaterOrEqual(end.z, 120f, "got stuck at " + end);
            Assert.AreEqual(LakebedHeight, end.y, 0.2f, "not standing on the lakebed");
            yield return null;
        }

#if UNITY_EDITOR
        /// <summary>A model brings a plain white paint of its own along. Whatever still wears that has been forgotten.</summary>
        [UnityTest]
        public IEnumerator NothingWearsThePlainPaintItsModelCameWith()
        {
            yield return null;
            var forgotten = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(r => r.sharedMaterials.Any(m => m != null && UnityEditor.AssetDatabase.GetAssetPath(m).EndsWith(".fbx")))
                .Select(r => r.name + " under " + r.transform.root.name).Distinct().Take(20);
            CollectionAssert.IsEmpty(forgotten);
        }
#endif

        [UnityTest]
        public IEnumerator PlayerCanWalkUpOntoWrensPorch()
        {
            const float porchFloor = -2.68f;
            Teleport(new Vector3(-4.5f, -3.1f, 47.4f));

            float highest = float.MinValue;
            for (int i = 0; i < 5 * 60; i++)
            {
                motor.Tick(Vector2.up, false, false, -90f, Step);
                highest = Mathf.Max(highest, motor.transform.position.y);
            }
            Assert.AreEqual(porchFloor, highest, 0.15f, "ended at " + motor.transform.position);
            yield return null;
        }

        // x and z of the pavement outside the gate, how far in the door is, and the height of the top step above the road.
        [UnityTest]
        public IEnumerator PlayerCanWalkUpToTheFrontDoorOf(
            [ValueSource(nameof(FrontDoors))] FrontDoor door)
        {
            Teleport(new Vector3(4.6f * door.Side, SlopeHeight(door.GateZ) + 0.25f, door.GateZ));
            for (int i = 0; i < 8 * 60; i++) motor.Tick(Vector2.up, false, false, 90f * door.Side, Step);

            Vector3 end = motor.transform.position;
            Assert.Less(door.WallX - Mathf.Abs(end.x), 0.75f, "stopped short at " + end);
            Assert.AreEqual(SlopeHeight(door.HouseZ) + door.StepHeight, end.y, 0.12f, "not on the top step, at " + end);
            yield return null;
        }

        public class FrontDoor
        {
            public string Name;
            public float Side, GateZ, WallX, HouseZ, StepHeight;
            public override string ToString() => Name;
        }

        static readonly FrontDoor[] FrontDoors =
        {
            new FrontDoor { Name = "Ada", Side = -1f, GateZ = 8.95f, WallX = 9.5f, HouseZ = 10f, StepHeight = 0.64f },
            new FrontDoor { Name = "Farrow", Side = 1f, GateZ = 17.9f, WallX = 9.8f, HouseZ = 16f, StepHeight = 0.74f },
            new FrontDoor { Name = "Archive", Side = -1f, GateZ = 31.45f, WallX = 8.7f, HouseZ = 29f, StepHeight = 0.69f },
            new FrontDoor { Name = "Empty house", Side = 1f, GateZ = 35.6f, WallX = 10f, HouseZ = 36f, StepHeight = 0.69f },
            new FrontDoor { Name = "Radio station", Side = 1f, GateZ = 53.6f, WallX = 9.45f, HouseZ = 58f, StepHeight = 0.75f },
        };

        [UnityTest]
        public IEnumerator PlayerCanWalkOutAlongTheJettyAndHearsWood()
        {
            Teleport(new Vector3(9f, LakebedHeight + 4.6f, 86f));
            float quietest = float.MaxValue;
            for (int i = 0; i < 25 * 60 && motor.transform.position.z < 108f; i++)
            {
                motor.Tick(Vector2.up, false, false, 0f, Step);
                if (i > 60) quietest = Mathf.Min(quietest, motor.NoiseRadius);
            }

            Vector3 end = motor.transform.position;
            Assert.GreaterOrEqual(end.z, 108f, "got stuck at " + end);
            Assert.AreEqual(LakebedHeight + 4.38f, end.y, 0.12f, "fell off the jetty");
            Assert.Greater(quietest, 4.5f, "sounded like road somewhere along the boards");
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayerCanReachTheChapelDoor()
        {
            Teleport(new Vector3(1.5f, LakebedHeight + 0.1f, 125f));
            foreach (var goal in new[] { new Vector2(1.5f, 188f), new Vector2(-13.5f, 189f), new Vector2(-14f, 192f) })
            {
                for (int i = 0; i < 30 * 60; i++)
                {
                    Vector2 way = goal - new Vector2(motor.transform.position.x, motor.transform.position.z);
                    if (way.magnitude < 0.6f) break;
                    motor.Tick(Vector2.up, true, false, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, Step);
                }
                Vector3 at = motor.transform.position;
                Assert.Less(Vector2.Distance(goal, new Vector2(at.x, at.z)), 0.7f, "got stuck at " + at + " heading for " + goal);
            }
            yield return null;
        }

        static float SlopeHeight(float z) => -z * Mathf.Tan(4f * Mathf.Deg2Rad);

        void Teleport(Vector3 position)
        {
            motor.GetComponent<PlayerInputReader>().enabled = false;
            var controller = motor.GetComponent<CharacterController>();
            controller.enabled = false;
            motor.transform.position = position;
            motor.Rest();
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator PlayerCannotRunOffTheEdgeOfTheStreet()
        {
            motor.GetComponent<PlayerInputReader>().enabled = false;
            foreach (float yaw in new[] { -90f, 180f, 90f })
            {
                for (int i = 0; i < 20 * 60; i++) motor.Tick(Vector2.up, true, false, yaw, Step);
                Assert.Greater(motor.transform.position.y, -12f, "fell out of the world heading " + yaw);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator CameraSitsBehindThePlayer()
        {
            for (int i = 0; i < 10; i++) yield return null;
            Transform view = Camera.main.transform;
            Vector3 toPlayer = motor.transform.position + Vector3.up * 1.35f - view.position;
            Assert.Less(toPlayer.magnitude, 4.5f, "camera is not following");
            Assert.Greater(Vector3.Dot(view.forward, toPlayer.normalized), 0.95f, "camera is not looking at the player");
            Assert.Less(view.position.z, motor.transform.position.z, "camera is in front of the player");
        }
    }
}
