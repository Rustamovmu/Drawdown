using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>A phone draws about thirty lamps, and there are more than a hundred along Main Street.</summary>
    public class LampsTests
    {
        const int Most = 10;

        Lamps lamps;
        readonly List<Light> all = new List<Light>();

        [SetUp]
        public void SetUp()
        {
            // A street with a lamp every six metres on both sides, and none like the other.
            for (int i = 0; i < 30; i++)
            {
                var lamp = new GameObject("Lamp " + i).AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.transform.position = new Vector3(i % 2 == 0 ? -5f : 5.4f, 4f, i / 2 * 6f + (i % 2) * 2.1f);
                lamp.range = 9f;
                lamp.intensity = 2f + i * 0.1f;
                all.Add(lamp);
            }
            lamps = new GameObject("Lamps").AddComponent<Lamps>();
            lamps.Look(all.ToArray());
            Lamps.Most = Most;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(lamps.gameObject);
            foreach (var lamp in all) Object.DestroyImmediate(lamp.gameObject);
            all.Clear();
            Lamps.Most = 0;
        }

        static bool Burns(Light lamp) => lamp.enabled && lamp.intensity > 0f;

        [Test]
        public void OnlyTheNearestBurn()
        {
            lamps.Dim(Vector3.zero);
            Assert.That(all.Count(Burns), Is.InRange(Most - 1, Most));
            float furthest = all.Where(Burns).Max(l => l.transform.position.magnitude), nearestOut = all.Where(l => !Burns(l)).Min(l => l.transform.position.magnitude);
            Assert.LessOrEqual(furthest, nearestOut);
            Assert.AreEqual(2f, all[0].intensity, 1e-4f, "the lamp over her head is dimmer than it should be");
            lamps.Undo();
        }

        [Test]
        public void AfterwardsEveryLampIsAsItWas()
        {
            all[3].enabled = false;
            float[] before = all.Select(l => l.intensity).ToArray();
            bool[] on = all.Select(l => l.enabled).ToArray();
            lamps.Dim(new Vector3(0f, 1.7f, 30f));
            Assert.Less(all.Count(Burns), 29);
            lamps.Undo();
            CollectionAssert.AreEqual(before, all.Select(l => l.intensity));
            CollectionAssert.AreEqual(on, all.Select(l => l.enabled));
        }

        /// <summary>She walks the whole street. No lamp may jump from one picture to the next.</summary>
        [Test]
        public void NoneGoesOnOrOffWhereSheSeesIt()
        {
            float[] before = null;
            for (float z = -10f; z < 90f; z += 0.1f) // she runs
            {
                lamps.Dim(new Vector3(0.3f, 1.7f, z));
                float[] now = all.Select((l, i) => Burns(l) ? l.intensity / (2f + i * 0.1f) : 0f).ToArray();
                lamps.Undo();
                for (int i = 0; before != null && i < now.Length; i++) Assert.Less(Mathf.Abs(now[i] - before[i]), 0.08f, all[i].name + " jumps at " + z);
                before = now;
            }
        }

        [Test]
        public void ALampThatIsOutTakesNobodysPlace()
        {
            for (int i = 0; i < 6; i++) all[i].intensity = 0f;
            for (int i = 6; i < 10; i++) all[i].enabled = false;
            lamps.Dim(Vector3.zero);
            Assert.That(all.Count(Burns), Is.InRange(Most - 1, Most));
            lamps.Undo();
        }

        [Test]
        public void AComputerHasThemAll()
        {
            Lamps.Most = 0;
            lamps.Dim(Vector3.zero);
            Assert.AreEqual(30, all.Count(Burns));
            Assert.AreEqual(2.9f, all[9].intensity, 1e-4f);
            lamps.Undo();
        }
    }
}
