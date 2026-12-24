using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>Jumping, rolling, striking and being hurt, as the player sees it: on her own body, with the real keys, in the real street.</summary>
    public class FightingInTheStreetTests
    {
        const float Step = 1f / 60f;
        static readonly Vector3 OnTheRoad = new Vector3(0.5f, 0.3f, 9f);

        PlayerMotor motor;
        Animator body;
        Fists fists;
        Wounds wounds;
        Struggle struggle;
        Armed armed;
        Keyboard keyboard;
        Mouse mouse;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editorInput;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = Step;
            background = InputSystem.settings.backgroundBehavior;
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>("Test keyboard");
            mouse = InputSystem.AddDevice<Mouse>("Test mouse");
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            motor = Object.FindFirstObjectByType<PlayerMotor>();
            motor.GetComponent<PlayerInputReader>().enabled = false;
            Object.FindFirstObjectByType<Dog>().enabled = false;
            body = motor.GetComponentInChildren<Animator>();
            fists = motor.GetComponent<Fists>();
            wounds = motor.GetComponent<Wounds>();
            struggle = motor.GetComponent<Struggle>();
            armed = motor.GetComponent<Armed>();
            Assert.IsNotNull(fists, "she has no fists");
            Assert.IsNotNull(wounds, "nothing can hurt her");
            Assert.IsNotNull(struggle, "she cannot fight free");
            Assert.IsNotNull(motor.GetComponent<Breath>(), "she never gets out of breath");
            foreach (var one in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) one.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Put(OnTheRoad, 0f);
            yield return Move(0.6f, Vector2.zero);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        // ---- her body ----

        [UnityTest]
        public IEnumerator BothShoesLeaveTheGroundWhenSheJumps()
        {
            float ground = motor.transform.position.y, highest = 0f;
            Assert.IsTrue(motor.Jump());
            for (int i = 0; i < 90 && (i < 5 || motor.Airborne); i++)
            {
                yield return Move(Step, Vector2.zero);
                highest = Mathf.Max(highest, Mathf.Min(At(HumanBodyBones.LeftToes).y, At(HumanBodyBones.RightToes).y) - ground);
            }
            Assert.Greater(highest, 0.35f, "her shoes stay on the road while she jumps");
            yield return Move(1f, Vector2.zero);
            float road = Physics.RaycastAll(motor.transform.position + Vector3.up * 0.3f, Vector3.down, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(h => !h.collider.CompareTag("Player")).Max(h => h.point.y);
            Assert.That(Lowest() - road, Is.InRange(-0.03f, 0.07f), "she does not come down on her feet again");
            Assert.Greater(At(HumanBodyBones.Head).y - motor.transform.position.y, 1.2f, "she stays bent");
        }

        [UnityTest]
        public IEnumerator HerFistIsWhereItHitsWhenItHits([Values(Fists.Move.Jab, Fists.Move.Cross, Fists.Move.Hook)] Fists.Move wanted)
        {
            var hit = Dummy(motor.transform.position + motor.transform.forward * 0.85f);
            float reach = 0f, away = 9f;
            void Look(Fists.Move move, Vector3 at, bool _)
            {
                if (move != wanted) return;
                hits = true;
            }
            hits = false;
            fists.Landed += Look;
            for (int i = 0; i < 160 && !hits; i++)
            {
                fists.Punch(0f);
                yield return Move(Step, Vector2.zero);
            }
            fists.Landed -= Look;
            Assert.IsTrue(hits, "she never throws it");
            for (int i = 0; i < 5; i++)
            {
                foreach (var hand in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
                {
                    reach = Mathf.Max(reach, Vector3.Dot(At(hand) - At(HumanBodyBones.Hips), motor.transform.forward));
                    away = Mathf.Min(away, Vector3.Distance(At(hand), hit.ClosestPoint(At(hand))));
                }
                yield return Move(Step, Vector2.zero);
            }
            Assert.Greater(reach, 0.34f, "her arm is not out when the blow lands");
            Assert.Less(away, 0.22f, "her hand is nowhere near what she hits");
        }

        bool hits;

        [UnityTest]
        public IEnumerator HerFootIsOutWhenTheKickLands()
        {
            float reach = 0f, high = 0f;
            Assert.IsTrue(fists.Kick(0f));
            for (int i = 0; i < 30; i++)
            {
                yield return Move(Step, Vector2.zero);
                if (i < 14 || i > 24) continue;
                Vector3 foot = At(HumanBodyBones.RightFoot);
                Vector3 other = At(HumanBodyBones.LeftFoot);
                if (other.y > foot.y) foot = other;
                reach = Mathf.Max(reach, Vector3.Dot(foot - At(HumanBodyBones.Hips), motor.transform.forward));
                high = Mathf.Max(high, foot.y - motor.transform.position.y);
            }
            Assert.Greater(reach, 0.4f, "her leg is not out");
            Assert.Greater(high, 0.4f, "she kicks the road");
        }

        [UnityTest]
        public IEnumerator SheRollsOverHerShoulderAndGetsUp()
        {
            Assert.IsTrue(motor.Dodge(Vector2.up, 0f));
            float lowest = 9f;
            for (int i = 0; i < 40; i++)
            {
                yield return Move(Step, Vector2.zero);
                lowest = Mathf.Min(lowest, At(HumanBodyBones.Head).y - motor.transform.position.y);
            }
            Assert.Less(lowest, 0.55f, "she slides along standing up");
            yield return Move(0.8f, Vector2.zero);
            Assert.Greater(At(HumanBodyBones.Head).y - motor.transform.position.y, 1.2f, "she does not get up");
        }

        [UnityTest]
        public IEnumerator SheIsKnockedOffHerFeetAndGetsUpAgain()
        {
            motor.KnockOver(Vector3.back * 6f);
            yield return Move(0.85f, Vector2.zero);
            Assert.Less(At(HumanBodyBones.Hips).y - motor.transform.position.y, 0.35f, "she is not down");
            Assert.Less(At(HumanBodyBones.Head).y - motor.transform.position.y, 0.6f);
            yield return Move(2f, Vector2.zero);
            Assert.Greater(At(HumanBodyBones.Head).y - motor.transform.position.y, 1.2f, "she stays down");
        }

        [UnityTest]
        public IEnumerator SheKeepsHoldOfWhatSheCarriesWhileSheRolls()
        {
            Weapon bat = armed.Rack.First(w => w.Is == Weapon.Kind.Bat);
            yield return Give(Weapon.Kind.Bat);
            Assert.AreSame(bat, armed.InHand);
            yield return Move(0.8f, Vector2.zero);
            Assert.IsTrue(motor.Dodge(Vector2.up, 0f));
            float furthest = 0f;
            for (int i = 0; i < 34; i++)
            {
                yield return Move(Step, Vector2.zero);
                furthest = Mathf.Max(furthest, Vector3.Distance(bat.Grip.position, Find("Palm").position));
            }
            Assert.Less(furthest, 0.05f, "it does not go with her hand");
        }

        [UnityTest]
        public IEnumerator OneCanSeeThatSheIsHurt()
        {
            yield return Move(1.4f, Vector2.up);
            Assert.IsFalse(body.GetCurrentAnimatorStateInfo(0).IsName("Limping"));
            Assert.IsTrue(wounds.Hurt(2));
            yield return Move(1.5f, Vector2.up);
            Assert.IsTrue(body.GetCurrentAnimatorStateInfo(0).IsName("Limping"), "she walks as if nothing had happened");
            var edge = Object.FindFirstObjectByType<WoundsView>();
            Assert.IsNotNull(edge, "nothing on the screen says so");
            Assert.Greater(edge.Shown, 0.2f);
            wounds.Restore(0, 0);
            yield return Move(3f, Vector2.up);
            Assert.IsFalse(body.GetCurrentAnimatorStateInfo(0).IsName("Limping"));
            Assert.Less(edge.Shown, 0.02f);
        }

        [UnityTest]
        public IEnumerator TheScreenTellsHerWhatToPressWhenSomethingHoldsHer()
        {
            var hud = Object.FindFirstObjectByType<WeaponHud>();
            var holder = new Holds { At = motor.transform.position + motor.transform.forward };
            Assert.IsTrue(struggle.Seize(holder));
            yield return Move(0.6f, Vector2.zero);
            StringAssert.Contains("KICK IT OFF", hud.Words);
            Assert.IsTrue(body.GetCurrentAnimatorStateInfo(0).IsName("Held"), "she stands there as if nothing held her");
            for (int i = 0; i < 6; i++) struggle.Pull();
            yield return Move(0.6f, Vector2.zero);
            Assert.IsTrue(holder.Off);
            StringAssert.DoesNotContain("KICK IT OFF", hud.Words);
            wounds.Take();
            wounds.Hurt(1);
            yield return Move(0.4f, Vector2.zero);
            StringAssert.Contains("BIND", hud.Words);
        }

        class Holds : IHoldsOn
        {
            public Vector3 At { get; set; }
            public bool Off;
            public void ShakenOff() => Off = true;
        }

        // ---- the keys ----

        [UnityTest]
        public IEnumerator TheKeysDoWhatTheySay()
        {
            motor.GetComponent<PlayerInputReader>().enabled = true;
            yield return Wait(0.3f);
            yield return Press(Key.Space);
            Assert.IsTrue(motor.Airborne, "space does not jump");
            yield return Wait(1.4f);
            yield return Press(Key.V);
            Assert.IsTrue(fists.Busy && fists.Now == Fists.Move.Kick, "V does not kick");
            yield return Wait(1.2f);
            yield return Press(Key.LeftCtrl);
            Assert.AreEqual(PlayerMotor.Act.Dodging, motor.Doing, "Ctrl does not roll");
            yield return Wait(1.6f);
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            Assert.IsTrue(fists.Busy && fists.Now == Fists.Move.Jab, "the mouse does not punch");
            yield return Wait(2.2f);
            wounds.Take();
            wounds.Hurt(1);
            yield return Press(Key.H);
            Assert.GreaterOrEqual(wounds.Binding, 0f, "H does not bind it up");
            yield return Wait(2.8f);
            Assert.AreEqual(0, wounds.Level);
            var holder = new Holds { At = motor.transform.position + motor.transform.forward };
            struggle.Seize(holder);
            for (int i = 0; i < 8 && !holder.Off; i++)
            {
                yield return Press(Key.Space);
                yield return Wait(0.08f);
            }
            Assert.IsTrue(holder.Off, "she cannot get free");
            Assert.IsFalse(motor.Airborne, "she jumped instead");
        }

        // ---- what lies about ----

        [UnityTest]
        public IEnumerator AKnifeAndBandagesLieInTheHouses()
        {
            yield return Move(0.2f, Vector2.zero);
            Assert.IsTrue(Found.All.Any(f => f.Is == Weapon.Kind.Knife), "there is no knife anywhere");
            Assert.GreaterOrEqual(Bandage.All.Count, 5);
            Assert.AreEqual(Bandage.All.Count, Bandage.All.Select(Bandage.KeyOf).Distinct().Count());
            foreach (var one in Bandage.All)
            {
                var look = one.GetComponentInChildren<Renderer>();
                Assert.That(look.bounds.size.magnitude, Is.InRange(0.05f, 0.25f), one.name);
                Assert.IsTrue(Physics.Raycast(look.bounds.center, Vector3.down, 0.12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), one.name + " hangs in the air at " + one.transform.position);
            }
            Bandage first = Bandage.All[0];
            Put(first.transform.position, 0f);
            first.Tick(motor.transform);
            Assert.AreEqual("TAKE THE BANDAGE", first.Offer.Words);
            first.Offer.Use();
            Assert.AreEqual(1, wounds.Bandages);
        }

        [UnityTest]
        public IEnumerator TheKnifeSitsInHerHand()
        {
            Weapon knife = armed.Rack.First(w => w.Is == Weapon.Kind.Knife);
            yield return Give(Weapon.Kind.Knife);
            yield return Move(0.8f, Vector2.zero);
            Assert.AreSame(knife, armed.InHand);
            Assert.Less(Vector3.Distance(knife.Grip.position, Find("Palm").position), 0.04f);
            armed.Point(false, Camera.main.transform.position, Camera.main.transform.forward);
            Assert.IsTrue(armed.Trigger());
            float reach = 0f;
            for (int i = 0; i < 20; i++)
            {
                yield return Move(Step, Vector2.zero);
                reach = Mathf.Max(reach, Vector3.Dot(knife.Muzzle.position - At(HumanBodyBones.Hips), motor.transform.forward));
            }
            Assert.Greater(reach, 0.5f, "she does not stab with it");
        }

        // ---- helpers ----

        IEnumerator Give(Weapon.Kind kind)
        {
            var found = new GameObject("Lying there").AddComponent<Found>();
            found.transform.position = motor.transform.position + motor.transform.forward * 0.4f;
            found.Configure(kind, 0);
            yield return Move(0.05f, Vector2.zero);
            Assert.IsTrue(armed.Take());
        }

        Collider Dummy(Vector3 at)
        {
            var it = new GameObject("Dummy").AddComponent<CapsuleCollider>();
            it.radius = 0.22f;
            it.height = 1.8f;
            it.center = Vector3.up * 0.9f;
            it.isTrigger = true;
            it.gameObject.AddComponent<Feels>();
            it.transform.position = at;
            Physics.SyncTransforms();
            return it;
        }

        class Feels : MonoBehaviour, ITakesAHit
        {
            public void Struck(Blow blow) { }
        }

        Vector3 At(HumanBodyBones bone) => body.GetBoneTransform(bone).position;
        float Lowest() => Mathf.Min(At(HumanBodyBones.LeftToes).y, At(HumanBodyBones.RightToes).y);
        Transform Find(string name) => body.GetComponentsInChildren<Transform>().First(t => t.name == name);

        void Put(Vector3 at, float yaw)
        {
            var shell = motor.GetComponent<CharacterController>();
            shell.enabled = false;
            motor.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            motor.Rest();
            shell.enabled = true;
            Physics.SyncTransforms();
        }

        IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) yield return null;
        }

        IEnumerator Move(float seconds, Vector2 way, bool run = false)
        {
            for (float t = 0f; t < seconds - 0.0001f; t += Step)
            {
                motor.Tick(way, run, false, 0f, Step);
                yield return null;
            }
        }
    }
}
