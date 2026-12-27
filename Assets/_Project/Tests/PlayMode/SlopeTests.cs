using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>What goes on four legs is as steep as what it goes on.</summary>
    public class SlopeTests
    {
        GameObject hill, one;

        [SetUp]
        public void SetUp()
        {
            hill = new GameObject("Hill");
            hill.AddComponent<BoxCollider>().size = new Vector3(200f, 1f, 200f);
            one = new GameObject("One");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(hill);
            Object.DestroyImmediate(one);
        }

        Quaternion After(float seconds, Slope slope = null)
        {
            slope ??= new Slope(0.6f, 0.2f);
            Quaternion tilt = Quaternion.identity;
            for (float t = 0f; t < seconds; t += 1f / 30f) tilt = slope.Under(one.transform, Physics.DefaultRaycastLayers, 1f / 30f);
            return one.transform.rotation * tilt;
        }

        [Test]
        public void ItFollowsTheHillWhicheverWayItLooks([Values(0f, 60f, 90f, 180f, 270f)] float yaw)
        {
            hill.transform.rotation = Quaternion.Euler(-20f, 0f, 0f);
            one.transform.SetPositionAndRotation(hill.transform.up * 0.5f, Quaternion.Euler(0f, yaw, 0f));
            Physics.SyncTransforms();
            Assert.Less(Vector3.Angle(After(1.5f) * Vector3.up, hill.transform.up), 2.5f);
        }

        [Test]
        public void OnlyOverAnEdgeItDoesNotHangDown()
        {
            one.transform.position = new Vector3(0f, 0.5f, 99.8f); // its front is over the edge
            Physics.SyncTransforms();
            Assert.Less(Vector3.Angle(After(1.5f) * Vector3.up, Vector3.up), 5f);
        }

        [Test]
        public void ItDoesNotJerk()
        {
            hill.transform.rotation = Quaternion.Euler(-20f, 0f, 0f);
            one.transform.position = hill.transform.up * 0.5f;
            Physics.SyncTransforms();
            Assert.Less(Vector3.Angle(After(0.05f) * Vector3.up, Vector3.up), 12f);
        }
    }
}
