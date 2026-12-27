using System.Collections.Generic;
using System.Linq;
using Drawdown.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>What stands for the bodywork of a car when it meets a wall.</summary>
    public class BodyworkTests
    {
        const float Low = 0.4f, High = 0.88f;

        static Vector3[] Seen(string model)
        {
            var car = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Art/Vehicles/{model}.fbx");
            var body = car.GetComponentsInChildren<MeshFilter>().First(m => m.name == "Body");
            Matrix4x4 intoCar = car.transform.worldToLocalMatrix * body.transform.localToWorldMatrix;
            return body.sharedMesh.vertices.Select(intoCar.MultiplyPoint3x4).ToArray();
        }

        static float Reach(Vector3[] points, float degrees) => points.Max(p => Vector3.Dot(p, Quaternion.Euler(0f, degrees, 0f) * Vector3.forward));

        [Test]
        public void ItFollowsWhatOneSeesAllTheWayRound([Values("Saloon", "Estate", "Pickup", "Cruiser")] string model)
        {
            var seen = Seen(model);
            var shell = Bodywork.Around(seen, Low, High).vertices;
            var between = seen.Where(p => p.y > Low && p.y < High).ToArray();
            for (int degrees = 0; degrees < 360; degrees += 9)
                Assert.AreEqual(Reach(between, degrees), Reach(shell, degrees), 0.02f, $"{model}, {degrees} degrees from straight ahead");
            Assert.AreEqual(Low, shell.Min(p => p.y), 0.001f);
            Assert.AreEqual(High, shell.Max(p => p.y), 0.001f);
        }

        /// <summary>A sharp corner digs into a wall, a round one is led along it.</summary>
        [Test]
        public void ItsCornersAreRound([Values("Saloon", "Estate", "Pickup", "Cruiser")] string model)
        {
            var shell = Bodywork.Around(Seen(model), Low, High).vertices;
            var corner = new Vector3(shell.Max(p => p.x), 0f, shell.Max(p => p.z));
            Assert.Greater(Vector3.Dot(corner, new Vector3(1f, 0f, 1f).normalized) - Reach(shell, 45f), 0.08f);
        }

        /// <summary>Mirrors would hold it at every post.</summary>
        [Test]
        public void ItsMirrorsDoNotCount([Values("Saloon", "Estate", "Pickup", "Cruiser")] string model)
        {
            var seen = Seen(model);
            Assert.Greater(Reach(seen, 90f), 1.1f, "it has no mirrors");
            Assert.Less(Reach(Bodywork.Around(seen, Low, High).vertices, 90f), 1.05f);
        }

        [Test]
        public void ItIsClosedAndSimple([Values("Saloon", "Estate", "Pickup", "Cruiser")] string model)
        {
            var shell = Bodywork.Around(Seen(model), Low, High);
            Assert.LessOrEqual(shell.vertexCount, 80);
            var corners = shell.triangles;
            var edges = Enumerable.Range(0, corners.Length).Select(i => (corners[i], corners[i - i % 3 + (i + 1) % 3])).ToArray();
            CollectionAssert.AllItemsAreUnique(edges, "two sides of it are turned against each other");
            foreach (var (a, b) in edges) CollectionAssert.Contains(edges, (b, a), "there is a hole in it");
        }

        static Mesh Shape(string model) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Art/PellLake/Models/{model}.fbx").GetComponentInChildren<MeshCollider>().sharedMesh;

        /// <summary>A sign is as thin as a finger. When it falls flat it is through the ground before anybody has noticed.</summary>
        [Test]
        public void AThinPlateIsThickEnoughToLandOnTheGround([Values("SignBend", "SignStop", "SignHospital", "SignDamRoad")] string model)
        {
            Mesh plate = Shape(model), thick = Bodywork.Thick(plate, 0.16f);
            Assert.Less(plate.bounds.size.z, 0.16f, "it is not thin at all");
            Assert.AreEqual(0.16f, thick.bounds.size.z, 0.001f);
            Assert.Less(Vector3.Distance(plate.bounds.center, thick.bounds.center), 0.001f);
            for (int degrees = 0; degrees < 360; degrees += 15)
            {
                Vector3 way = Quaternion.Euler(0f, 0f, degrees) * Vector3.up;
                Assert.AreEqual(plate.vertices.Max(p => Vector3.Dot(p, way)), thick.vertices.Max(p => Vector3.Dot(p, way)), 0.001f, $"{model} has another outline now, {degrees} degrees from the top");
            }
        }

        [Test]
        public void WhatIsThickEnoughStaysAsItIs([Values("Mailbox", "SignTown", "SignFair", "SignCamp")] string model)
        {
            Mesh it = Shape(model);
            Assert.AreSame(it, Bodywork.Thick(it, 0.16f));
        }

        /// <summary>By how many degrees a line turns at each of its corners, seen from above.</summary>
        static float[] Bends(IReadOnlyList<Vector3> line)
        {
            Vector2 Way(int i) => new Vector2(line[i + 1].x - line[i].x, line[i + 1].z - line[i].z);
            return Enumerable.Range(1, line.Count - 2).Select(i => Vector2.Angle(Way(i - 1), Way(i))).ToArray();
        }

        static Vector3[] Bent(float degrees)
        {
            var joint = new Vector3(3f, 0.3f, 4f);
            return new[] { new Vector3(3f, 0f, 0f), joint, joint + Quaternion.Euler(0f, degrees, 0f) * new Vector3(0f, -0.2f, 4f) };
        }

        /// <summary>From about six degrees on, Unity takes a joint for a corner, and whoever glides along catches on it.</summary>
        [Test]
        public void ASharpBendBecomesSeveralGentleOnes([Values(-40f, -9f, 6f, 9f)] float degrees)
        {
            var line = Bent(degrees);
            var eased = Bodywork.Eased(line, 4f);
            Assert.LessOrEqual(Bends(eased).Max(), 4.01f);
            Assert.AreEqual(line[0], eased[0], "it begins somewhere else");
            Assert.AreEqual(line[2], eased[eased.Count - 1], "it ends somewhere else");
            float away = eased.Max(p => Mathf.Min(Aside(p, line[0], line[1]), Aside(p, line[1], line[2])));
            Assert.Less(away, Mathf.Abs(degrees) < 10f ? 0.03f : 0.1f, "that is not the same line any more");
        }

        static float Aside(Vector3 p, Vector3 from, Vector3 to) => Vector3.Distance(p, from + Vector3.ClampMagnitude(Mathf.Max(0f, Vector3.Dot(p - from, (to - from).normalized)) * (to - from).normalized, Vector3.Distance(from, to)));

        [Test]
        public void AGentleLineStaysAsItIs([Values(0f, 3.5f)] float degrees) => CollectionAssert.AreEqual(Bent(degrees), Bodywork.Eased(Bent(degrees), 4f));

        [Test]
        public void TheGuardRailHasNoCornersOnItsWay()
        {
            var wall = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/PellLake/GuardRailWall.asset").vertices;
            Assert.Greater(wall.Length, 40);
            Assert.Less(Bends(Enumerable.Range(0, wall.Length / 4).Select(i => wall[i * 4]).ToArray()).Max(), 5f); // four corners at every foot of it
        }
    }
}
