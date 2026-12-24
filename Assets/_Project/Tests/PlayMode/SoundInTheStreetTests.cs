using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>The music and the forest in the real street.</summary>
    public class SoundInTheStreetTests
    {
        PlayerMotor wren;
        Score score;
        Nature nature;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            wren = Object.FindFirstObjectByType<PlayerMotor>();
            score = Object.FindFirstObjectByType<Score>();
            nature = Object.FindFirstObjectByType<Nature>();
            Assert.IsNotNull(score, "no music");
            Assert.IsNotNull(nature, "no forest to hear");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        [UnityTest]
        public IEnumerator TheMusicIsPlayingAndItsPartsStayTogether()
        {
            var parts = score.GetComponentsInChildren<AudioSource>().Where(s => s.name != Score.Part.Echoes.ToString()).ToArray();
            Assert.AreEqual(5, parts.Length);
            Assert.AreEqual(1, parts.Select(p => p.clip.samples).Distinct().Count(), "parts of different length drift apart when they go round");
            float until = Time.realtimeSinceStartup + 2.5f;
            while (Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(parts.All(p => p.isPlaying && p.loop), "a part is missing");
            int first = parts.Min(p => p.timeSamples), last = parts.Max(p => p.timeSamples);
            Assert.Greater(first, 0, "the music stands still");
            Assert.Less(last - first, parts[0].clip.frequency / 50, "the parts are not together");
            Assert.Greater(parts.Max(p => p.volume), 0.2f, "nobody can hear it");
        }

        [UnityTest]
        public IEnumerator TheForestIsLouderThanTheStreetAndQuietIndoors()
        {
            yield return Stand(new Vector3(0f, 0.3f, 4f));
            float street = nature.Wind;
            Assert.Greater(street, 0.05f, "no wind in the street");
            Assert.IsFalse(nature.Indoors);
            yield return Stand(new Vector3(-190f, Land.Drawn(-190f, -150f) + 0.2f, -150f));
            Assert.Greater(nature.Wind, street * 1.3f, "the forest does not rustle");
            Assert.AreEqual(Surface.Leaves, wren.Underfoot);
            var diner = Land.Plot.Named("Diner");
            yield return Stand(new Vector3(diner.Centre.x, diner.Height + 0.6f, diner.Centre.y));
            Assert.IsTrue(nature.Indoors, "the diner has a roof");
            Assert.Less(nature.Wind, street, "the wind blows through the wall");
            foreach (string home in new[] { "Sheriff", "Marsh house", "Kline house" })
            {
                var plot = Land.Plot.Named(home);
                yield return Stand(new Vector3(plot.Centre.x, plot.Height + 0.6f, plot.Centre.y));
                Assert.IsTrue(nature.Indoors, home + " has a roof too");
            }
            var pumps = Land.Plot.Named("Filling station");
            Vector2 canopy = pumps.Centre + pumps.Turned(new Vector2(0f, 5.2f));
            yield return Stand(new Vector3(canopy.x, pumps.Height + 0.6f, canopy.y));
            Assert.IsTrue(Physics.Raycast(wren.transform.position + Vector3.up * 2f, Vector3.up, 4f), "she is not under the canopy");
            Assert.IsFalse(nature.Indoors, "the canopy is not a room");
        }

        IEnumerator Stand(Vector3 at)
        {
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.position = at;
            wren.Rest();
            body.enabled = true;
            Physics.SyncTransforms();
            for (int i = 0; i < 150; i++) yield return null;
        }
    }
}
