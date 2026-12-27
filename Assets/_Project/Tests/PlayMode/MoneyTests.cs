using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>Coins, what they can be spent on, and rounds that never run out, on an empty plain.</summary>
    public class MoneyTests
    {
        const float Step = 1f / 50f;

        readonly List<Object> spawned = new List<Object>();
        Armed armed;
        Purse purse;
        Wounds wounds;
        Spoils spoils;

        [SetUp]
        public void SetUp()
        {
            var ground = Spawn("Ground");
            ground.transform.position = Vector3.down * 0.5f;
            ground.AddComponent<BoxCollider>().size = new Vector3(100f, 1f, 100f);
            var wren = Spawn("Wren");
            wren.AddComponent<CharacterController>();
            wren.AddComponent<PlayerMotor>().enabled = false;
            var carrier = wren.AddComponent<RecorderCarrier>();
            carrier.enabled = false;
            carrier.Configure(Spawn("Recorder").AddComponent<TapeRecorder>(), wren.transform);
            carrier.Recorder.enabled = false;
            wounds = wren.AddComponent<Wounds>();
            var rack = new[] { Weapon.Kind.Rifle, Weapon.Kind.Shotgun, Weapon.Kind.Pistol, Weapon.Kind.Bat }.Select(kind =>
            {
                var one = new GameObject(kind.ToString()).AddComponent<Weapon>();
                one.transform.SetParent(wren.transform, false);
                one.Configure(kind, null);
                return one;
            }).ToArray();
            armed = wren.AddComponent<Armed>();
            armed.enabled = false;
            armed.Configure(rack, carrier, wren.transform);
            purse = wren.AddComponent<Purse>();
            purse.enabled = false;
            var sample = Spawn("A few coins").AddComponent<Coins>();
            sample.gameObject.SetActive(false);
            spoils = Spawn("What they leave").AddComponent<Spoils>();
            spoils.Configure(sample);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
        }

        GameObject Spawn(string name)
        {
            var it = new GameObject(name);
            spawned.Add(it);
            return it;
        }

        void Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) purse.Tick(Step);
        }

        Weapon Of(Weapon.Kind kind) => armed.Rack.Single(w => w.Is == kind);
        Ware The(string name) => Wares.For(armed).Single(w => w.Name == name);

        // ---- coins ----

        [Test]
        public void WhateverFallsLeavesCoinsWhereItFell()
        {
            Bounty.Tell(Quarry.Hound, new Vector3(3f, 0.6f, 4f));
            Coins left = Coins.All.Single();
            Assert.AreEqual(Bounty.Of(Quarry.Hound), left.Worth);
            Assert.AreEqual(0f, left.transform.position.y, 0.05f, "they hang in the air");
            Assert.Less(Vector2.Distance(new Vector2(3f, 4f), new Vector2(left.transform.position.x, left.transform.position.z)), 0.8f);
        }

        [Test]
        public void TheHarderItIsTheMoreItLeaves()
        {
            Quarry[] all = { Quarry.WireBird, Quarry.Crow, Quarry.Fox, Quarry.Deer, Quarry.Hound, Quarry.Drowned, Quarry.Man, Quarry.Echo, Quarry.Tenant, Quarry.Stag, Quarry.Giant, Quarry.Lamplighter };
            for (int i = 1; i < all.Length; i++) Assert.Greater(Bounty.Of(all[i]), Bounty.Of(all[i - 1]), all[i].ToString());
        }

        [Test]
        public void SheOnlyHasToWalkOverThem()
        {
            Bounty.Tell(Quarry.Deer, new Vector3(0f, 0f, 6f));
            Wait(0.5f);
            Assert.AreEqual(0, purse.Coins, "from six metres away");
            armed.transform.position = new Vector3(0f, 0f, 5f);
            Wait(0.8f);
            Assert.AreEqual(Bounty.Of(Quarry.Deer), purse.Coins);
            Assert.IsEmpty(Coins.All, "they still lie there");
            Wait(1f);
            Assert.AreEqual(Bounty.Of(Quarry.Deer), purse.Coins, "twice");
        }

        [Test]
        public void NobodyTakesThemThroughACeiling()
        {
            Bounty.Tell(Quarry.Deer, new Vector3(0f, 0f, 1f));
            armed.transform.position = new Vector3(0f, 3.2f, 1f);
            Wait(0.8f);
            Assert.AreEqual(0, purse.Coins);
        }

        [Test]
        public void TheOldestGoWhenThereAreTooMany()
        {
            for (int i = 0; i < Spoils.Most + 5; i++) Bounty.Tell(Quarry.Crow, new Vector3(i % 10, 0f, 20f + i / 10));
            Assert.AreEqual(Spoils.Most, Coins.All.Count);
            Assert.AreEqual((Spoils.Most + 5) * Bounty.Of(Quarry.Crow), Coins.All.Sum(c => c.Worth), "some of it is lost");
        }

        // ---- the machines ----

        [Test]
        public void SheCanBuyWhatSheHasEnoughFor()
        {
            Ware gun = The("THE SHOTGUN");
            purse.Gain(gun.Price - 1);
            Assert.IsFalse(Wares.Buy(gun, purse, armed, wounds), "one coin short");
            Assert.IsFalse(Of(Weapon.Kind.Shotgun).Hers);
            Assert.AreEqual(gun.Price - 1, purse.Coins, "and it takes them all the same");
            purse.Gain(1);
            Assert.IsTrue(Wares.Buy(gun, purse, armed, wounds));
            Assert.AreEqual(0, purse.Coins);
            Assert.IsTrue(Of(Weapon.Kind.Shotgun).Hers);
            Assert.AreEqual(2, Of(Weapon.Kind.Shotgun).Loaded, "it is empty");
        }

        [Test]
        public void NobodySellsHerWhatSheHasAlready()
        {
            Assert.IsTrue(Wares.For(armed).Any(w => w.Name == "THE RIFLE"));
            armed.Own(Weapon.Kind.Rifle, 5);
            Assert.IsFalse(Wares.For(armed).Any(w => w.Name == "THE RIFLE"));
        }

        [Test]
        public void RoundsCanBeBoughtAsOftenAsSheLikes()
        {
            armed.Own(Weapon.Kind.Rifle, 5);
            Ware box = The("20 RIFLE ROUNDS");
            purse.Gain(box.Price * 40);
            for (int i = 0; i < 40; i++) Assert.IsTrue(Wares.Buy(box, purse, armed, wounds));
            Assert.AreEqual(800, Of(Weapon.Kind.Rifle).Spare, "there is a limit");
        }

        [Test]
        public void ABandageIsNotSoldToSomebodyWhoCannotCarryIt()
        {
            Ware one = The("A BANDAGE");
            purse.Gain(one.Price * 10);
            for (int i = 0; i < Wounds.MostBandages; i++) Assert.IsTrue(Wares.Buy(one, purse, armed, wounds));
            int left = purse.Coins;
            Assert.IsFalse(Wares.Buy(one, purse, armed, wounds));
            Assert.AreEqual(left, purse.Coins);
        }

        // ---- rounds ----

        [Test]
        public void ThePistolNeverRunsOut()
        {
            armed.Own(Weapon.Kind.Pistol, 8);
            Weapon pistol = Of(Weapon.Kind.Pistol);
            for (int i = 0; i < 300; i++)
            {
                if (pistol.Loaded == 0)
                {
                    Assert.IsTrue(pistol.NeedsRounds, "after " + i);
                    pistol.Load();
                }
                pistol.Spend();
            }
            pistol.Load();
            Assert.AreEqual(pistol.Can.Holds, pistol.Loaded);
        }

        [Test]
        public void ACrateHasRoundsForEveryGunAndFillsUpAgain()
        {
            var crate = Spawn("Crate").AddComponent<Supplies>();
            crate.transform.position = Vector3.forward;
            armed.Own(Weapon.Kind.Rifle, 5);
            crate.Tick(armed, 0f);
            Assert.AreEqual("TAKE ROUNDS", crate.Offer.Words);
            crate.Offer.Use();
            Assert.GreaterOrEqual(Of(Weapon.Kind.Rifle).Spare, 15);
            Assert.GreaterOrEqual(Of(Weapon.Kind.Shotgun).Spare, 6, "also for the one she will find later");
            Assert.IsFalse(Of(Weapon.Kind.Shotgun).Hers, "but not the gun");
            crate.Tick(armed, 1f);
            Assert.AreEqual("", crate.Offer.Words, "it is empty now");
            crate.Tick(armed, Supplies.FillsAfter);
            Assert.AreEqual("TAKE ROUNDS", crate.Offer.Words, "it stays empty");
        }

        [Test]
        public void ABoxOfRoundsLiesThereAgainAfterAWhileAndAGunDoesNot()
        {
            Found Lying(bool rounds)
            {
                var it = Spawn(rounds ? "Box" : "Gun").AddComponent<Found>();
                it.Configure(Weapon.Kind.Rifle, 5, rounds);
                it.transform.position = Vector3.forward * 30f;
                return it;
            }
            Found box = Lying(true), gun = Lying(false);
            box.Take();
            gun.Take();
            Found.LieAgain(Vector3.zero, Found.FillsAfter * 0.5f);
            Assert.IsFalse(box.gameObject.activeSelf, "at once");
            Found.LieAgain(Vector3.forward * 29f, Found.FillsAfter);
            Assert.IsFalse(box.gameObject.activeSelf, "before her eyes");
            Found.LieAgain(Vector3.zero, 1f);
            Assert.IsTrue(box.gameObject.activeSelf);
            Assert.Contains(box, Found.Everywhere);
            Assert.IsFalse(gun.gameObject.activeSelf);
        }

        // ---- what is kept ----

        [Test]
        public void TheEveningKeepsHerCoinsAndTheRoundsForWhatSheHasNotFoundYet()
        {
            var kept = SavedGame.Read(new SavedGame { coins = 73, weapons = new[] { new SavedGame.Arm { kind = Weapon.Kind.Shotgun, spare = 12, onlyRounds = true } } }.Written());
            Assert.AreEqual(73, kept.coins);
            Assert.IsTrue(kept.weapons[0].onlyRounds);
        }
    }
}
