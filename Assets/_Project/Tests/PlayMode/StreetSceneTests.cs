using System.Collections;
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

        [UnityTest]
        public IEnumerator PlayerCanWalkUpOntoWrensPorch()
        {
            const float porchFloor = -2.68f;
            motor.GetComponent<PlayerInputReader>().enabled = false;
            var controller = motor.GetComponent<CharacterController>();
            controller.enabled = false;
            motor.transform.position = new Vector3(-4.5f, -3.1f, 47.4f);
            controller.enabled = true;
            Physics.SyncTransforms();

            float highest = float.MinValue;
            for (int i = 0; i < 5 * 60; i++)
            {
                motor.Tick(Vector2.up, false, false, -90f, Step);
                highest = Mathf.Max(highest, motor.transform.position.y);
            }
            Assert.AreEqual(porchFloor, highest, 0.15f, "ended at " + motor.transform.position);
            yield return null;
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
