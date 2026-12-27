using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>The nine guns that have to be earned, and the ladder on which she earns them.</summary>
    public class SpecialGunsTests
    {
        const float Step = 1f / 50f;

        class Target : MonoBehaviour, ITakesAHit
        {
            public readonly List<Blow> Blows = new List<Blow>();
            public void Struck(Blow blow) => Blows.Add(blow);
        }

        readonly List<Object> spawned = new List<Object>();
        Armed wren;
        Target target;
        SoundCue report;

        [SetUp]
        public void SetUp()
        {
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(200f, 1f, 200f));
            report = ScriptableObject.CreateInstance<SoundCue>();
            report.clips = new[] { AudioClip.Create("bang", 4410, 1, 44100, false) };
            spawned.Add(report);
            var player = Spawn("Wren");
            player.AddComponent<CharacterController>();
            player.AddComponent<PlayerMotor>().enabled = false;
            var carrier = player.AddComponent<RecorderCarrier>();
            carrier.enabled = false;
            var hand = new GameObject("Hand").transform;
            hand.SetParent(player.transform, false);
            carrier.Configure(Spawn("Recorder").AddComponent<TapeRecorder>(), hand);
            carrier.Recorder.enabled = false;
            var rack = new List<Weapon> { Gun(Weapon.Kind.Rifle), Gun(Weapon.Kind.Pistol), Gun(Weapon.Kind.Bat) };
            foreach (Weapon.Make make in Weapon.Earned) rack.Add(Gun(Weapon.BuiltOn(make), make));
            foreach (Weapon one in rack) one.transform.SetParent(player.transform, false);
            wren = player.AddComponent<Armed>();
            wren.enabled = false;
            var belt = new GameObject("Belt").transform;
            belt.SetParent(player.transform, false);
            wren.Configure(rack.ToArray(), carrier, belt);
            target = Box("Target", new Vector3(0f, 1.3f, 20f), new Vector3(3f, 3f, 0.5f)).AddComponent<Target>();
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
        }

        GameObject Spawn(string name)
        {
            var it = new GameObject(name);
            spawned.Add(it);
            return it;
        }

        GameObject Box(string name, Vector3 at, Vector3 size)
        {
            GameObject it = GameObject.CreatePrimitive(PrimitiveType.Cube);
            it.name = name;
            it.transform.position = at;
            it.transform.localScale = size;
            spawned.Add(it);
            return it;
        }

        Weapon Gun(Weapon.Kind kind, Weapon.Make make = Weapon.Make.Plain)
        {
            var it = Spawn(make == Weapon.Make.Plain ? kind.ToString() : make.ToString()).AddComponent<Weapon>();
            it.Configure(kind, report, make);
            return it;
        }

        void Wait(float seconds, bool holds = false)
        {
            for (float t = 0f; t < seconds - Step * 0.5f; t += Step)
            {
                wren.Holding = holds;
                wren.Point(true, wren.transform.position + Vector3.up * 1.3f, Vector3.forward);
                wren.Tick(Step);
            }
        }

        [Test]
        public void ThereIsOneForEveryLevelButTheLast()
        {
            Assert.AreEqual(9, Weapon.Earned.Length);
            foreach (Weapon.Make make in Weapon.Earned)
            {
                Weapon.Nature its = Weapon.Of(make);
                Assert.LessOrEqual(its.Label.Length, 16, its.Label);
                Assert.IsTrue(its.Label.All(HandAlphabet.CanWrite), its.Label);
                Assert.Greater(its.Power * its.Pellets / Mathf.Max(0.3f, its.Pause), Weapon.Of(Weapon.Kind.Pistol).Power / 0.3f * 0.6f, its.Label + " is worth nothing beside her pistol");
            }
        }

        [Test]
        public void ItIsHersWithEverythingInItAndSheHoldsItAtOnce()
        {
            wren.Own(Weapon.Kind.Pistol, 8);
            Assert.IsTrue(wren.Earn(Weapon.Make.GreaseGun));
            Assert.AreEqual(Weapon.Make.GreaseGun, wren.InHand.Made);
            Assert.AreEqual(30, wren.InHand.Loaded);
            Assert.IsFalse(wren.Earn(Weapon.Make.GreaseGun), "she has it already");
            wren.Change(1);
            Assert.AreEqual(Weapon.Make.Plain, wren.InHand.Made, "from the last one she comes back to the first");
            Assert.AreEqual(Weapon.Kind.Pistol, wren.InHand.Is);
        }

        [Test]
        public void AnAutomaticFiresAsLongAsSheHoldsAndStopsWhenSheLetsGo()
        {
            wren.Earn(Weapon.Make.DrumGun);
            Wait(1f);
            Assert.AreEqual(60, wren.InHand.Loaded, "it fires by itself");
            wren.Holding = true;
            Assert.IsTrue(wren.Trigger());
            Wait(1f, true);
            int gone = 60 - wren.InHand.Loaded;
            Assert.That(gone, Is.InRange(9, 11), "shots in a second");
            Assert.AreEqual(gone, target.Blows.Count);
            Wait(0.02f, false);
            int left = wren.InHand.Loaded;
            Wait(1.5f, false);
            Assert.AreEqual(left, wren.InHand.Loaded, "it goes on after she has let go");
            Wait(1f, true);
            Assert.AreEqual(left, wren.InHand.Loaded, "a finger that already lies there is no new press");
        }

        [Test]
        public void EveryOtherGunFiresOncePerPressHoweverLongSheHolds([Values(Weapon.Make.PumpGun, Weapon.Make.WarPistol, Weapon.Make.BellGun)] Weapon.Make make)
        {
            wren.Earn(make);
            Wait(1f);
            int before = wren.InHand.Loaded;
            wren.Holding = true;
            Assert.IsTrue(wren.Trigger());
            Wait(3f, true);
            Assert.AreEqual(before - 1, wren.InHand.Loaded);
        }

        [Test]
        public void ItNeverRunsDryAndLoadsItself()
        {
            wren.Earn(Weapon.Make.FlareGun);
            for (int i = 0; i < 5; i++)
            {
                Wait(1f);
                Assert.IsTrue(wren.Trigger(), "shot " + i);
                Wait(Weapon.Of(Weapon.Make.FlareGun).Loads + 0.5f);
                Assert.AreEqual(1, wren.InHand.Loaded, "after shot " + i);
            }
            Assert.IsTrue(wren.InHand.Endless);
        }

        [Test]
        public void TheFlareBurnsOnAndTheBellRingsInWhatItHits()
        {
            wren.Earn(Weapon.Make.FlareGun);
            Wait(1f);
            wren.Trigger();
            Assert.AreEqual(Means.Fire, target.Blows[0].With);
            var fire = target.GetComponent<Burning>();
            Assert.IsNotNull(fire, "it does not burn");
            for (int i = 0; i < 400; i++) if (fire != null) fire.Tick(Step);
            Assert.AreEqual(1 + Burning.Times, target.Blows.Count);
            target.Blows.Clear();
            wren.Earn(Weapon.Make.BellGun);
            Wait(1f);
            wren.Trigger();
            Assert.AreEqual(Means.Bell, target.Blows[0].With);
        }

        [Test]
        public void TheSwordCuts()
        {
            wren.Earn(Weapon.Make.Sword);
            Assert.AreEqual(Means.Edge, wren.InHand.With);
            target.transform.position = new Vector3(0f, 1.3f, 1.6f);
            Physics.SyncTransforms();
            Wait(1f);
            Assert.IsTrue(wren.Trigger());
            Wait(0.5f);
            Assert.AreEqual(1, target.Blows.Count);
            Assert.AreEqual(Means.Edge, target.Blows[0].With);
        }

        [Test]
        public void WhatIsKeptOfAnEveningKnowsHerLevelAndHerGuns()
        {
            var kept = new SavedGame { level = 4, weapons = new[] { new SavedGame.Arm { kind = Weapon.Kind.Rifle, make = Weapon.Make.GreaseGun, loaded = 12 } } };
            SavedGame back = SavedGame.Read(kept.Written());
            Assert.AreEqual(4, back.level);
            Assert.AreEqual(Weapon.Make.GreaseGun, back.weapons[0].make);
            SavedGame old = SavedGame.Read("{\"version\":1,\"happened\":3,\"weapons\":[{\"kind\":2,\"loaded\":5,\"spare\":9}]}");
            Assert.AreEqual(0, old.level);
            Assert.AreEqual(Weapon.Make.Plain, old.weapons[0].make);
        }

        // ---- the ladder ----

        [Test]
        public void TenLevelsEachHarderThanTheOneBeforeAndTheLastIsHim()
        {
            Assert.AreEqual(10, HuntLadder.All.Length);
            for (int i = 0; i < 10; i++)
            {
                HuntLadder.Rung one = HuntLadder.All[i];
                Assert.LessOrEqual(one.Name.Length, 24, one.Name);
                Assert.LessOrEqual(one.How.Length, 57, one.How);
                foreach (string words in new[] { one.Name, one.How, one.Where }) Assert.IsTrue(words.All(HandAlphabet.CanWrite), words);
                Assert.IsTrue(PlaceNames.All.Any(p => p.Name == one.Where), one.Where + " is not on the map");
                if (i > 0) Assert.Greater(one.Toll, HuntLadder.All[i - 1].Toll, one.Name + " is easier than the one before");
                Assert.AreEqual(i < 9, one.Reward != Weapon.Make.Plain);
            }
            Assert.AreEqual(GunClub.Guest.Lamplighter, HuntLadder.All[9].Who);
            Assert.AreEqual(Weapon.Make.BellGun, HuntLadder.All[8].Reward, "without it nobody can finish the last one");
            Assert.AreEqual(9, HuntLadder.All.Select(o => o.Reward).Where(r => r != Weapon.Make.Plain).Distinct().Count());
        }
    }
}
