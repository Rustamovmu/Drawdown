using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Fact = Drawdown.Story.Fact;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>Coins, machines and crates in the real town, with the real keys.</summary>
    public class MoneyInTheStreetTests : PlayedStory
    {
        Purse purse;
        Armed armed;

        IEnumerator Playing()
        {
            yield return Begin();
            purse = wren.GetComponent<Purse>();
            armed = wren.GetComponent<Armed>();
            yield return Wait(0.5f);
        }

        static Machine Nearest(Vector3 to) => Object.FindObjectsByType<Machine>(FindObjectsSortMode.None).OrderBy(m => (m.transform.position - to).sqrMagnitude).First();

        IEnumerator Before(Component thing, float away = 1.1f)
        {
            Transform it = thing.transform;
            Put(it.position + it.forward * away + Vector3.up * 0.1f, it.eulerAngles.y + 180f);
            yield return Wait(0.6f);
        }

        /// <summary>Every one stands on the ground with its back to a wall, and there is room before it.</summary>
        [UnityTest]
        public IEnumerator SheCanStandBeforeEveryMachineAndEveryCrate()
        {
            yield return Playing();
            var machines = Object.FindObjectsByType<Machine>(FindObjectsSortMode.None);
            var crates = Object.FindObjectsByType<Supplies>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(machines.Length, 7);
            Assert.GreaterOrEqual(crates.Length, 18);
            var wrong = new List<string>();
            foreach (Component one in machines.Cast<Component>().Concat(crates))
            {
                yield return Before(one);
                if (Flat(wren.transform.position - one.transform.position) > 1.9f) wrong.Add(one.name + " at " + one.transform.position + ": she cannot stand there");
                else if (Mathf.Abs(wren.transform.position.y - one.transform.position.y) > 0.4f) wrong.Add(one.name + " at " + one.transform.position + ": it stands " + (one.transform.position.y - wren.transform.position.y).ToString("F2") + " higher than she");
                else if (Prompt() != one.GetComponent<Usable>().Words) wrong.Add(one.name + " at " + one.transform.position + ": it says " + Prompt());
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [UnityTest]
        public IEnumerator SheBuysAShotgunWithTheKeysAndTheEveningKeepsIt()
        {
            yield return Playing();
            chapter.Continue(new SavedGame { happened = Fact.MetOdell, coins = 100 });
            yield return Wait(0.5f);
            Assert.AreEqual(100, purse.Coins);
            yield return Before(Nearest(wren.transform.position));
            Assert.AreEqual("BUY SOMETHING", Prompt());
            yield return Press(Key.E);
            Assert.IsTrue(chapter.Shop.IsOpen);
            Assert.AreEqual(0f, Time.timeScale, "something could creep up on her");
            Menu list = chapter.Shop.List;
            int gun = Enumerable.Range(0, list.Count).First(i => list.WordsOf(i).StartsWith("THE SHOTGUN"));
            for (int i = 0; i < 12 && list.Selected != gun; i++) yield return Press(Key.S);
            StringAssert.Contains("CLOSE", chapter.Shop.Tells);
            yield return Press(Key.E);
            Assert.AreEqual(40, purse.Coins);
            Assert.IsTrue(armed.Rack.First(w => w.Is == Weapon.Kind.Shotgun).Hers);
            Assert.AreEqual("YOU HAVE 40 COINS", chapter.Shop.Has);
            Assert.IsTrue(chapter.Shop.IsOpen, "she may want more");
            yield return Press(Key.Escape);
            Assert.IsFalse(chapter.Shop.IsOpen);
            Assert.IsFalse(chapter.Paused);
            Assert.AreEqual(1f, Time.timeScale);
            chapter.Pause(true);
            yield return Choose("HOME");
            yield return null;
            SavedGame kept = SavedGame.Load();
            Assert.AreEqual(40, kept.coins);
            Assert.IsTrue(kept.weapons.Any(w => w.kind == Weapon.Kind.Shotgun && !w.onlyRounds));
        }

        /// <summary>Three are down, she has bought and found things, and goes to bed. The next evening it is all still hers.</summary>
        [UnityTest]
        public IEnumerator TheEveningKeepsHerLevelHerCoinsAndTheGunsTheyLeftHer()
        {
            yield return Playing();
            var hunt = Object.FindFirstObjectByType<Hunt>();
            chapter.Continue(new SavedGame { happened = Fact.MetOdell });
            yield return Wait(0.5f);
            Assert.AreEqual(0, hunt.Level);
            var earned = HuntLadder.All.Take(3).Select(r => r.Reward).ToArray();
            foreach (Weapon.Make make in earned) armed.Earn(make);
            hunt.Restore(3);
            purse.Gain(73);
            chapter.Pause(true);
            yield return Choose("HOME");
            yield return null;
            SavedGame kept = SavedGame.Load();
            yield return Load(); // the title has a town of its own
            yield return Playing();
            hunt = Object.FindFirstObjectByType<Hunt>();
            Assert.IsFalse(armed.Rack.Any(w => w.Hers && earned.Contains(w.Made)), "she has them before she goes on");
            chapter.Continue(kept);
            yield return Wait(0.5f);
            Assert.AreEqual(3, hunt.Level);
            Assert.AreEqual(73, purse.Coins);
            CollectionAssert.AreEquivalent(earned, armed.Rack.Where(w => w.Hers && w.Made != Weapon.Make.Plain).Select(w => w.Made));
        }

        [UnityTest]
        public IEnumerator NoListOfKeysLiesOverTheMachineWhileSheBuys()
        {
            yield return Playing();
            var keys = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(t => t.name == "Keys" && t.parent.name == "Veil").gameObject;
            chapter.Shop.Open(Object.FindFirstObjectByType<Machine>(FindObjectsInactive.Include));
            yield return Wait(0.5f);
            Assert.IsTrue(chapter.Shop.IsOpen);
            Assert.IsFalse(keys.activeInHierarchy, "how to walk is written over what she can buy");
        }

        [UnityTest]
        public IEnumerator SheIsToldWhenSheHasTooFew()
        {
            yield return Playing();
            yield return Before(Nearest(wren.transform.position));
            yield return Press(Key.E);
            Menu list = chapter.Shop.List;
            int gun = Enumerable.Range(0, list.Count).First(i => list.WordsOf(i).StartsWith("THE SHOTGUN"));
            for (int i = 0; i < 12 && list.Selected != gun; i++) yield return Press(Key.S);
            yield return Press(Key.E);
            StringAssert.Contains("TOO FEW", chapter.Shop.Tells);
            Assert.IsFalse(armed.Rack.First(w => w.Is == Weapon.Kind.Shotgun).Hers);
        }

        [UnityTest]
        public IEnumerator CoinsLieAboutInTheOpenAndWhatSheTookIsGoneTheNextEvening()
        {
            yield return Playing();
            var all = Coins.Everywhere.Where(c => c.Lost).ToArray();
            Assert.GreaterOrEqual(all.Length, 45);
            Assert.AreEqual(all.Length, all.Select(Coins.KeyOf).Distinct().Count(), "two have the same name");
            var hidden = all.Where(c => Physics.Raycast(c.transform.position + Vector3.up * 0.1f, Vector3.up, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || !Physics.Raycast(c.transform.position + Vector3.up * 0.1f, Vector3.down, 0.25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)).ToArray();
            Assert.IsEmpty(hidden, string.Join(", ", hidden.Select(c => c.transform.position.ToString())));

            Coins one = all.OrderBy(c => (c.transform.position - wren.transform.position).sqrMagnitude).First();
            int before = purse.Coins;
            string key = Coins.KeyOf(one);
            Put(one.transform.position + Vector3.up * 0.1f, 0f);
            yield return Wait(0.7f);
            Assert.AreEqual(before + one.Worth, purse.Coins);
            Assert.AreEqual(purse.Coins.ToString(), Object.FindFirstObjectByType<CoinHud>().Words, "the screen does not know");
            chapter.Continue(new SavedGame { happened = Fact.MetOdell, taken = new[] { key } });
            Assert.IsFalse(Coins.Everywhere.Any(c => Coins.KeyOf(c) == key));
        }

        [UnityTest]
        public IEnumerator ACrateFillsHerPocketsForEveryGun()
        {
            yield return Playing();
            armed.Own(Weapon.Kind.Rifle, 1);
            Supplies crate = Object.FindObjectsByType<Supplies>(FindObjectsSortMode.None).OrderBy(m => (m.transform.position - wren.transform.position).sqrMagnitude).First();
            yield return Before(crate);
            yield return Press(Key.E);
            Assert.GreaterOrEqual(armed.Rack.First(w => w.Is == Weapon.Kind.Rifle).Spare, 15);
            yield return Wait(0.3f);
            Assert.AreEqual("ROUNDS FOR EVERY GUN", Prompt());
        }

        [UnityTest]
        public IEnumerator TheMapShowsTheMachinesAndTheCrates()
        {
            yield return Playing();
            yield return Press(Key.M);
            yield return Wait(0.8f);
            int Drawn(string name) => Object.FindObjectsByType<RingDrawn>(FindObjectsSortMode.None).Count(r => r.name.StartsWith(name) && r.transform.root.name == "Map screen" && r.isActiveAndEnabled);
            Assert.GreaterOrEqual(Drawn("Machine"), 5);
            Assert.GreaterOrEqual(Drawn("Crate"), 10);
        }
    }
}
