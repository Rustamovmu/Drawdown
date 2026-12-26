using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>A forest is only good as long as the game stays quick in it. These are the numbers that decided that, on the day they were measured.</summary>
    public class ForestSpeedTests
    {
        Forest forest;
        Camera camera;
        RenderTexture target;

        [OneTimeSetUp]
        public void Open()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/PellLake_Street.unity");
            forest = Object.FindFirstObjectByType<Forest>();
            camera = new GameObject("Counting").AddComponent<Camera>();
            camera.farClipPlane = 400f;
            camera.fieldOfView = 50f;
            camera.targetTexture = target = new RenderTexture(192, 108, 24);
        }

        [OneTimeTearDown]
        public void Close()
        {
            Object.DestroyImmediate(camera.gameObject);
            target.Release();
        }

        [TestCase(-190f, -150f, -204f, -174f)]
        [TestCase(0f, -262f, 6f, -316f)]
        [TestCase(292f, 0f, 289f, 30f)]
        public void ItsShadowsCostLittle(float x, float z, float toX, float toZ)
        {
            Look(x, z, toX, toZ);
            Assert.Greater(forest.Shaded, 0, "no tree casts a shadow");
            Assert.Less(forest.Shaded, 150000, "for each ring of the shadow map");
        }

        [TestCase(-190f, -150f, -204f, -174f)]
        public void WhatOneSeesOfItCostsNoMoreThanItIsWorth(float x, float z, float toX, float toZ)
        {
            Look(x, z, toX, toZ);
            Assert.That(forest.Seen, Is.InRange(50000, 900000));
        }

        [TestCase(-190f, -150f, -204f, -174f)]
        [TestCase(0f, -262f, 6f, -316f)]
        public void OnAWeakComputerItIsHalfTheWork(float x, float z, float toX, float toZ)
        {
            Look(x, z, toX, toZ);
            long seen = forest.Seen, shaded = forest.Shaded;
            int trees = forest.Drawn;
            Forest.Nearness = 0.5f;
            try
            {
                Look(x, z, toX, toZ);
                Assert.Less(forest.Seen, seen * 0.5f);
                Assert.Less(forest.Shaded, shaded * 0.75f);
                Assert.AreEqual(trees, forest.Drawn, "the forest has become thinner");
            }
            finally { Forest.Nearness = 1f; }
            Look(x, z, toX, toZ);
            Assert.AreEqual(seen, forest.Seen, "it does not come back");
        }

        void Look(float x, float z, float toX, float toZ)
        {
            camera.transform.position = new Vector3(x, Land.Drawn(x, z) + 1.75f, z);
            camera.transform.LookAt(new Vector3(toX, Land.Drawn(toX, toZ) + 2f, toZ));
            camera.Render();
            Debug.Log($"[count] at {x} {z}: seen {forest.Seen / 1000}k, shaded {forest.Shaded / 1000}k");
        }
    }
}
