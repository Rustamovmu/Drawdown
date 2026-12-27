using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>The deer, the foxes and the crows in the real woods round Pell Lake.</summary>
    public class AnimalsInTheStreetTests : PlayedStory
    {
        static readonly Vector2 Woods = new Vector2(-300f, -120f), Elsewhere = new Vector2(150f, -160f);

        Wildlife woods;
        Mouse mouse;

        [UnitySetUp]
        public IEnumerator Woodland()
        {
            woods = Object.FindFirstObjectByType<Wildlife>();
            mouse = InputSystem.AddDevice<Mouse>("Test mouse");
            yield return Begin();
        }

        [TearDown]
        public void Empty()
        {
            Wildlife.Wanted = false;
            InputSystem.RemoveDevice(mouse);
        }

        [UnityTest]
        public IEnumerator NobodyIsThereUnlessTheyAreWanted()
        {
            GoTo(Woods);
            yield return Wait(4f);
            Assert.AreEqual(0, Object.FindObjectsByType<Animal>(FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator ThereIsAlwaysLifeInTheWoodsRoundHerAndItComesAlong()
        {
            Wildlife.Wanted = true;
            foreach (Vector2 at in new[] { Woods, Elsewhere })
            {
                GoTo(at);
                yield return Until(() => woods.Deer.All(Near) && woods.Foxes.All(Near) && woods.Birds.All(b => There(b) && b.State != Crows.Mood.Gone && Flat(b.Middle - wren.transform.position) < 140f), 20f, "the woods stay empty at " + at);
                foreach (Animal one in woods.Deer.Concat(woods.Foxes)) LivesWell(one.transform.position, one.name);
                foreach (Crows flock in woods.Birds) LivesWell(flock.Middle, flock.name);
            }
        }

        static bool There(Component one) => one.gameObject.activeInHierarchy;

        bool Near(Component one) => There(one) && Flat(one.transform.position - wren.transform.position) < 140f;

        void LivesWell(Vector3 at, string who)
        {
            float away = Flat(at - wren.transform.position);
            Assert.Greater(away, 30f, who + " appears right beside her");
            Assert.Less(away, 140f, who);
            Assert.Less(Land.Inshore(at.x, at.z), 0f, who + " stands in the lake at " + at);
            foreach (var plot in Land.PlotsNear(at.x, at.z)) Assert.Greater(plot.Outside(at.x, at.z), 0f, who + " stands in the yard of " + plot.Name);
            Assert.AreEqual(Land.Drawn(at.x, at.z), at.y, 0.6f, who + " does not stand on the ground");
        }

        [UnityTest]
        public IEnumerator ADeerCanBeShotWithTheRiflePistolOrAnythingElseThatShoots()
        {
            yield return AimAt(woods.Deer[0], 10f); // from 22 one bullet in seven goes past it: a pistol strays by up to 0.7 degrees
            var armed = wren.GetComponent<Armed>();
            Assert.AreEqual(Weapon.Kind.Pistol, armed.InHand.Is);
            Assert.IsFalse(armed.Lowered, "she may shoot an animal");
            string into = "nothing";
            armed.Landed += (_, hit) => into = hit.collider.name + " of " + hit.collider.transform.root.name + " at " + hit.point;
            Click();
            yield return Until(() => woods.Deer[0].State == Animal.Mood.Fleeing, 1f, "the shot does not hit it, or it does not mind");
            Assert.Less(Life(woods.Deer[0]), woods.Deer[0].Is.Life, "she has missed, and hit " + into);
            Assert.IsFalse(woods.Deer[0].Dead, "one from a pistol only hurts it");
            var body = woods.Deer[0].GetComponentInChildren<Animator>();
            body.cullingMode = AnimatorCullingMode.AlwaysAnimate; // it may have run out of the picture by now
            woods.Deer[0].Struck(new Blow(Vector3.up, Vector3.forward, 1.6f));
            yield return Wait(1.5f);
            Assert.IsTrue(woods.Deer[0].Dead);
            Assert.IsTrue(body.GetCurrentAnimatorStateInfo(0).IsName("Die"), "it does not fall");
            Assert.Less(LamplighterHead(body).y - woods.Deer[0].transform.position.y, 0.75f, "it lies on the ground");
        }

        static float Life(Animal one) => (float)typeof(Animal).GetField("life", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(one);
        static Vector3 LamplighterHead(Animator body) => body.GetComponentsInChildren<Transform>().First(t => t.name == "Head").position;

        [UnityTest]
        public IEnumerator TheShotDrivesTheOthersAway()
        {
            yield return AimAt(woods.Deer[0], 22f);
            Click();
            yield return Wait(2.5f);
            foreach (Animal one in woods.Deer) Assert.AreEqual(Animal.Mood.Fleeing, one.State, one.name);
            float before = Flat(woods.Deer[1].transform.position - wren.transform.position);
            yield return Wait(2f);
            Assert.Greater(Flat(woods.Deer[1].transform.position - wren.transform.position), before + 8f);
        }

        [UnityTest]
        public IEnumerator TheirFeetAreOnTheGroundAndTheyMove()
        {
            GoTo(Woods);
            woods.Call(0, Ground(Woods + new Vector2(0f, 40f)));
            woods.Call(1, Ground(Woods + new Vector2(30f, 30f)));
            yield return Wait(1f);
            foreach (Animal one in woods.Deer.Append(woods.Foxes[0]))
            {
                var skin = one.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.IsTrue(skin.enabled);
                Assert.AreEqual(one.transform.position.y, skin.bounds.min.y, 0.35f, one.name + " floats");
                float tall = skin.bounds.size.y;
                if (one.Which == Animal.Kind.Deer) Assert.That(tall, Is.InRange(0.8f, 2.4f), one.name); // on a slope the box round it is a little higher than it is
                else Assert.That(tall, Is.InRange(0.3f, 0.75f), one.name);
                Assert.Greater(one.GetComponentsInChildren<Collider>().Length, 1, one.name + " cannot be hit");
                Assert.IsTrue(one.GetComponentsInChildren<Collider>().All(c => c.isTrigger), "nobody stumbles over it");
            }
        }

        // ---- like something that lives ----

        /// <summary>High above her, where nothing else is. What is far away does not take the trouble.</summary>
        Transform Hill(float steep)
        {
            var hill = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            hill.name = "Hill";
            hill.localScale = new Vector3(120f, 1f, 120f);
            hill.SetPositionAndRotation(wren.transform.position + Vector3.up * 58f, Quaternion.Euler(-steep, 0f, 0f));
            Physics.SyncTransforms();
            return hill;
        }

        IEnumerator On(Transform hill, Animal one, float yaw)
        {
            woods.SendAway();
            one.gameObject.SetActive(true);
            one.MayGo = null;
            foreach (Animator moves in one.GetComponentsInChildren<Animator>()) moves.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            one.Lives(hill.position + hill.up * 0.5f, yaw);
            yield return null;
        }

        static Vector3 Nose(Animal one) => one.GetComponentInChildren<AnimalBody>().Nose;

        [UnityTest]
        public IEnumerator OnAHillTheyStandAsTheHillIs([Values(0f, 90f, 215f)] float yaw)
        {
            Transform hill = Hill(18f);
            foreach (Animal one in new[] { woods.Deer[0], woods.Foxes[0] })
            {
                yield return On(hill, one, yaw);
                yield return Wait(1.2f);
                Assert.Less(Vector3.Angle(one.GetComponentInChildren<Animator>().transform.up, hill.up), 6f, one.name + " stands in the hill with one end and in the air with the other");
            }
            Object.Destroy(hill.gameObject);
        }

        [UnityTest]
        public IEnumerator ItLooksRoundAtWhatItHasHeardBeforeItTurns()
        {
            Transform plain = Hill(0f);
            Animal deer = woods.Deer[0];
            yield return On(plain, deer, 0f);
            yield return Wait(0.2f);
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            Vector3 from = deer.transform.position + new Vector3(18f, 1f, 6f);
            WorldSound.Make(new WorldSound(cue, 0, from, 22f));
            Assert.AreEqual(Animal.Mood.Listening, deer.State);
            yield return Wait(0.7f);
            Assert.Less(Vector3.Angle(Flatly(Nose(deer)), Flatly(from - deer.transform.position)), 40f, "it looks somewhere else");
            Object.Destroy(cue);
            Object.Destroy(plain.gameObject);
        }

        static Vector3 Flatly(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up);

        [UnityTest]
        public IEnumerator ABulletThatDoesNotEndItThrowsItsNeckAside()
        {
            Transform plain = Hill(0f);
            Animal deer = woods.Deer[0];
            yield return On(plain, deer, 0f);
            yield return Wait(0.2f);
            deer.Struck(new Blow(deer.transform.position, Vector3.forward, 0.1f, Means.Shot));
            yield return Wait(2f);
            float usual = 0f, thrown = 0f;
            float Aside() => Vector3.Dot(Nose(deer), deer.transform.right);
            for (float t = 0f; t < 1f; t += Step)
            {
                usual = Mathf.Max(usual, Aside());
                yield return null;
            }
            deer.Struck(new Blow(deer.transform.position, deer.transform.right, 0.6f, Means.Shot));
            Assert.IsFalse(deer.Dead);
            for (float t = 0f; t < 0.35f; t += Step)
            {
                thrown = Mathf.Max(thrown, Aside());
                yield return null;
            }
            Assert.Greater(thrown - usual, 0.15f, "it does not even feel it");
            Object.Destroy(plain.gameObject);
        }

        [UnityTest]
        public IEnumerator WhoeverIsHitAtARunFallsOnTheWay()
        {
            Transform plain = Hill(0f);
            foreach (Animal one in new[] { woods.Deer[0], woods.Foxes[0] })
            {
                yield return On(plain, one, 0f);
                one.Struck(new Blow(one.transform.position, Vector3.forward, 0.01f, Means.Shot));
                yield return Wait(1.6f);
                Assert.Greater(one.Speed, 5f, "it does not run");
                one.Struck(new Blow(one.transform.position, one.transform.right, 9f, Means.Shot));
                Assert.IsTrue(one.Dead);
                Vector3 fell = one.transform.position;
                yield return Wait(1.5f);
                float went = Flat(one.transform.position - fell);
                Assert.That(went, Is.InRange(1.2f, 7f), one.name + " stops as if it had run into a wall, or it never stops");
                Vector3 lies = one.transform.position;
                yield return Wait(0.5f);
                Assert.Less(Flat(one.transform.position - lies), 0.05f, "it still slides");
            }
            Object.Destroy(plain.gameObject);
        }

        /// <summary>Nobody can aim at what they cannot see.</summary>
        [UnityTest]
        public IEnumerator UnderTheTreesHerEyesGetUsedToTheDark()
        {
            float Light() => RenderSettings.ambientEquatorColor.linear.grayscale;
            float street = Light();
            GoTo(Woods);
            yield return Wait(0.3f);
            Assert.Less(Light(), street * 1.4f, "all at once");
            yield return Wait(4f);
            Assert.That(Light(), Is.InRange(street * 1.7f, street * 2.4f), "it stays as dark as it was, or it is day in there");
            GoTo(new Vector2(0f, 8f));
            yield return Wait(4f);
            Assert.AreEqual(street, Light(), street * 0.03f, "and on the road it is too bright");
        }

        [UnityTest]
        public IEnumerator AFoxCallsAndTheRecorderHasItAndNobodyComes()
        {
            GoTo(Woods);
            woods.Call(1, Ground(Woods + new Vector2(0f, 32f)));
            yield return Wait(0.5f);
            WorldSound? fox = null;
            var call = Resources.FindObjectsOfTypeAll<SoundCue>().First(c => c.name == "FoxCall");
            WorldSound.Made += Note;
            typeof(AnimalBody).GetField("untilCall", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(woods.Foxes[0].GetComponentInChildren<AnimalBody>(), 0.6f);
            Hold(Key.R);
            yield return Until(() => fox.HasValue, 6f, "it never calls");
            yield return Wait(2f);
            LetGo();
            yield return Wait(0.2f);
            WorldSound.Made -= Note;
            Assert.IsTrue(fox.Value.Echo, "whatever hunts would come for a fox");
            Assert.AreEqual(call, recorder.Current.Loudest);
            void Note(WorldSound sound) { if (sound.Cue == call) fox = sound; }
        }

        [UnityTest]
        public IEnumerator InLowTownThereAreNone()
        {
            Wildlife.Wanted = true;
            GoTo(Woods);
            yield return Until(() => woods.Deer.All(There), 12f, "no deer");
            crossing.SnapTo(Town.LowTown);
            yield return Wait(1f);
            foreach (var skin in woods.GetComponentsInChildren<Renderer>()) Assert.IsFalse(skin.enabled && skin.gameObject.activeInHierarchy, skin.name + " is still to be seen");
        }

        // ---- helpers ----

        static Vector3 Ground(Vector2 at) => new Vector3(at.x, Land.Drawn(at.x, at.y), at.y);
        void GoTo(Vector2 at) => Put(Ground(at) + Vector3.up * 0.1f, 0f);

        IEnumerator AimAt(Animal one, float away)
        {
            Vector2 road = new Vector2(0f, 12f);
            GoTo(road);
            yield return Wait(0.6f);
            Vector3 at = Ground(road + new Vector2(0f, -away));
            woods.Call(0, at);
            wren.transform.rotation = Quaternion.LookRotation(Footpath.Flat(at - wren.transform.position));
            var sees = typeof(Animal).GetField("wren", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            foreach (Animal it in woods.Deer) sees.SetValue(it, null); // they do not see her
            foreach (Animal it in woods.Deer) if (it != one) it.transform.position += Vector3.right * 14f; // nor stand in the way
            yield return Press(Key.X);
            var armed = wren.GetComponent<Armed>();
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
            var orbit = Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineOrbitalFollow>();
            for (int i = 0; i < 60; i++)
            {
                Vector3 trunk = one.GetComponentsInChildren<Collider>().First(c => c.name == "Trunk").bounds.center, from = Camera.main.transform.position;
                Vector3 wants = Quaternion.LookRotation(trunk - from).eulerAngles, has = Camera.main.transform.eulerAngles;
                orbit.HorizontalAxis.Value += Mathf.DeltaAngle(has.y, wants.y) * 0.5f;
                orbit.VerticalAxis.Value += Mathf.DeltaAngle(has.x, wants.x) * 0.5f;
                yield return null;
            }
            Assert.IsTrue(armed.Aiming);
            Assert.AreEqual(1f, armed.Raise, 0.05f);
        }

        void Click() => InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right).WithButton(MouseButton.Left));
    }
}
