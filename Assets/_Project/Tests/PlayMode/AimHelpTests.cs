using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>What helps a thumb to aim, on an empty plain.</summary>
    public class AimHelpTests
    {
        const float Step = 1f / 50f;

        class Beast : MonoBehaviour, ITakesAHit, IUnmarked
        {
            public int Hits;
            public bool Unmarked { get; set; }
            public void Struck(Blow blow) => Hits++;
        }

        class Holds : Beast, IHoldsOn
        {
            public Vector3 At => transform.position;
            public void ShakenOff() { }
        }

        class Neighbour : MonoBehaviour, ISpared { }

        readonly List<Object> spawned = new List<Object>();
        AimHelp help;
        Armed wren;
        float yaw, pitch; // where the picture looks: to the right, and up

        [SetUp]
        public void SetUp()
        {
            AimHelp.Wanted = true;
            help = new AimHelp();
            yaw = pitch = 0f;
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(200f, 1f, 200f));
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.clips = new[] { AudioClip.Create("take", 4410, 1, 44100, false) };
            spawned.Add(cue);

            var player = Spawn("Wren");
            player.AddComponent<CharacterController>();
            player.AddComponent<PlayerMotor>().enabled = false;
            var carrier = player.AddComponent<RecorderCarrier>();
            carrier.enabled = false;
            var hand = new GameObject("Hand").transform;
            hand.SetParent(player.transform, false);
            carrier.Configure(Spawn("Recorder").AddComponent<TapeRecorder>(), hand);
            carrier.Recorder.enabled = false;
            var rack = new List<Weapon>();
            foreach (Weapon.Kind kind in new[] { Weapon.Kind.Pistol, Weapon.Kind.Knife })
            {
                var weapon = Spawn(kind.ToString()).AddComponent<Weapon>();
                weapon.Configure(kind, cue);
                weapon.transform.SetParent(player.transform, false);
                rack.Add(weapon);
            }
            wren = player.AddComponent<Armed>();
            wren.enabled = false; // the tests move time along themselves
            wren.Configure(rack.ToArray(), carrier, hand);
            wren.Own(Weapon.Kind.Pistol, 8);
            wren.PutAwayOrDraw();
            Physics.SyncTransforms();
            Play(1f);
        }

        [TearDown]
        public void TearDown()
        {
            AimHelp.Wanted = true;
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
        }

        // ---- a shot ----

        [Test]
        public void AShotThatIsNearlyRightHits()
        {
            var beast = Stands<Beast>(5.5f, 12f);
            Play(0.5f, shoots: true);
            Assert.AreEqual(1, beast.Hits, "a thumb is not as exact as that");
            Assert.IsTrue(wren.OnTarget, "and the sight does not show what was hit");
        }

        [Test]
        public void AlsoWhatIsFurtherBesideIt()
        {
            var beast = Stands<Beast>(7.5f, 11f);
            Play(0.6f, shoots: true);
            Assert.AreEqual(1, beast.Hits);
        }

        [Test]
        public void AlsoTheNextOneWhenItIsUpAlready()
        {
            var first = Stands<Beast>(-3f, 9f);
            Play(0.6f, shoots: true);
            Assert.AreEqual(1, first.Hits);
            Object.DestroyImmediate(first.gameObject);
            var second = Stands<Beast>(yaw + 6f, 9f);
            Play(Step, shoots: true);
            Assert.AreEqual(1, second.Hits, "this one has to turn first");
        }

        /// <summary>No gun shoots quite straight. What the sight has found must not depend on luck.</summary>
        [Test]
        public void ItDoesNotStopAtTheVeryEdge([Values(5.5f, 1.55f)] float right, [NUnit.Framework.Range(1, 8)] int luck)
        {
            var beast = Stands<Beast>(right, 12f);
            Random.InitState(luck);
            Play(0.5f, shoots: true);
            Assert.AreEqual(1, beast.Hits, "past it by a hair");
            Play(1f);
            Random.InitState(luck + 100);
            Play(0.5f, shoots: true);
            Assert.AreEqual(2, beast.Hits, "and the next one too");
        }

        [Test]
        public void ItComesOverQuicklyWhenSheShoots()
        {
            Stands<Beast>(5.5f, 12f);
            Play(0.16f, shoots: true);
            Assert.IsTrue(wren.OnTarget, "the shot is long gone, still " + yaw + " degrees");
        }

        [TestCase(14f, 12f, TestName = "WhatIsFarBesideItIsLeftAlone")]
        [TestCase(5f, 34f, TestName = "FarAwayItHasToBeCloserToIt")]
        [TestCase(1.5f, 60f, TestName = "WhatIsVeryFarAwayIsLeftAlone")]
        public void NoHelpFor(float right, float away)
        {
            var beast = Stands<Beast>(right, away);
            Play(0.5f, shoots: true);
            Assert.AreEqual(0, beast.Hits);
            NothingMoved();
        }

        // ---- only aiming ----

        [Test]
        public void WhoeverOnlyAimsIsDrawnThereGently()
        {
            Stands<Beast>(5f, 12f);
            Play(0.1f, aims: true);
            Assert.IsFalse(wren.OnTarget, "it jumps there by itself");
            Play(1f, aims: true);
            Assert.IsTrue(wren.OnTarget, "nothing draws it there, " + yaw);
        }

        [Test]
        public void WithTheGunDownNothingMovesThePicture()
        {
            Stands<Beast>(4f, 12f);
            Play(1f);
            NothingMoved();
        }

        [Test]
        public void ItStaysWithWhatWalksAcross()
        {
            var beast = Stands<Beast>(0f, 12f);
            Play(0.8f, aims: true);
            Assert.IsTrue(wren.OnTarget);
            for (int i = 0; i < 60; i++)
            {
                beast.transform.position += Vector3.right * (3f * Step);
                Play(Step, aims: true);
            }
            Assert.IsTrue(wren.OnTarget, "it has walked out of the sight");
        }

        [Test]
        public void AThumbThatMovesAwayIsStronger()
        {
            Stands<Beast>(2f, 12f);
            Play(0.5f, aims: true);
            float before = yaw;
            Play(0.4f, new Vector2(-30f, 0f), aims: true);
            Assert.AreEqual(before - 12f, yaw, 0.4f, "it holds on to it");
        }

        [Test]
        public void WhoeverHasItInTheSightChoosesWhere()
        {
            Stands<Beast>(0f, 7f, thick: 0.8f, high: 3.6f);
            yaw = 3f;
            pitch = 8f;
            Play(1f, aims: true);
            Assert.IsTrue(wren.OnTarget);
            Assert.AreEqual(3f, yaw, 0.01f);
            Assert.AreEqual(8f, pitch, 0.01f, "nobody can aim at its head");
        }

        // ---- at what ----

        [Test]
        public void NothingIsKnownOfWhatStandsBehindAWall()
        {
            Stands<Beast>(4f, 12f);
            Box(new Vector3(0f, 1.5f, 6f), new Vector3(9f, 5f, 0.2f));
            Play(0.5f, shoots: true);
            NothingMoved();
        }

        [Test]
        public void NobodyIsDrawnToAPerson()
        {
            Stands<Neighbour>(4f, 9f);
            Play(0.5f, shoots: true);
            NothingMoved();
        }

        [Test]
        public void NorToWhatStandsBehindOne()
        {
            Stands<Beast>(4f, 12f);
            Stands<Neighbour>(4f, 8f, thick: 0.5f, high: 1.9f);
            Play(0.5f, shoots: true);
            NothingMoved();
        }

        /// <summary>The dead need no bullet, and what is not known yet must not be given away.</summary>
        [Test]
        public void WhatHasNoMarkOnItIsLeftAlone()
        {
            var beast = Stands<Beast>(4f, 12f);
            beast.Unmarked = true;
            Play(0.5f, shoots: true);
            NothingMoved();
            beast.Unmarked = false;
            yaw = 3f;
            pitch = -3f;
            Play(0.3f, aims: true);
            Assert.IsTrue(wren.OnTarget, "the test needs it in the sight");
            beast.Unmarked = true;
            Play(0.1f, aims: true);
            Assert.IsFalse(wren.OnTarget, "the sight tells what it is");
        }

        [Test]
        public void WhatWouldTakeHoldOfHerComesFirst()
        {
            var deer = Stands<Beast>(-3.5f, 10f);
            var hound = Stands<Holds>(5f, 10f);
            Play(0.5f, shoots: true);
            Assert.AreEqual(1, hound.Hits);
            Assert.AreEqual(0, deer.Hits);
        }

        [Test]
        public void ABladeDoesNotTurnThePicture()
        {
            wren.Own(Weapon.Kind.Knife, 0);
            wren.Change(1);
            Assert.AreEqual(Weapon.Kind.Knife, wren.InHand.Is);
            Play(1f);
            Stands<Beast>(5f, 3f);
            Play(0.5f, shoots: true);
            NothingMoved();
        }

        [Test]
        public void WhoeverDoesNotWantItAimsAlone()
        {
            AimHelp.Wanted = false;
            var beast = Stands<Beast>(5.5f, 12f);
            Play(0.5f, shoots: true);
            Assert.AreEqual(0, beast.Hits);
            NothingMoved();
        }

        // ---- helpers ----

        void NothingMoved()
        {
            Assert.AreEqual(0f, yaw, 0.01f, "to the side");
            Assert.AreEqual(0f, pitch, 0.01f, "up or down");
        }

        Quaternion Picture => Quaternion.Euler(-pitch, yaw, 0f);

        /// <summary>Over her right shoulder, and round her with the picture, as the real one.</summary>
        Vector3 Eye => wren.transform.position + Vector3.up * 1.35f + Picture * new Vector3(0.44f, 0.16f, -1.35f);

        /// <summary>As the game does it, picture by picture.</summary>
        /// <param name="thumb">Degrees a second, to the right and up.</param>
        void Play(float seconds, Vector2 thumb = default, bool aims = false, bool shoots = false)
        {
            for (float t = 0f; t < seconds - Step * 0.5f; t += Step)
            {
                bool now = shoots && t == 0f;
                Physics.SyncTransforms();
                Vector2 by = thumb * Step;
                by += help.Pull(wren, Eye, Picture * Vector3.forward, by, now, Step);
                yaw += by.x;
                pitch += by.y;
                wren.Point(aims, Eye, help.Way ?? Picture * Vector3.forward);
                if (now) wren.Trigger();
                wren.Tick(Step);
            }
        }

        /// <summary>So many degrees to the right of the middle of the picture as it is at the start, and so far from her.</summary>
        T Stands<T>(float right, float away, float thick = 0.35f, float high = 1.2f) where T : MonoBehaviour
        {
            var it = Spawn(typeof(T).Name);
            it.layer = Townsperson.Layer;
            it.transform.position = wren.transform.position + Quaternion.Euler(0f, right, 0f) * Vector3.forward * away + Vector3.right * 0.44f + Vector3.up * (high * 0.5f + 0.3f);
            var body = it.AddComponent<CapsuleCollider>();
            body.radius = thick;
            body.height = high;
            body.isTrigger = typeof(T) != typeof(Neighbour); // nobody walks through a person
            Physics.SyncTransforms();
            return it.AddComponent<T>();
        }

        GameObject Box(Vector3 centre, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spawned.Add(box);
            box.transform.position = centre;
            box.transform.localScale = size;
            Physics.SyncTransforms();
            return box;
        }

        GameObject Spawn(string name)
        {
            var thing = new GameObject(name);
            spawned.Add(thing);
            return thing;
        }
    }
}
