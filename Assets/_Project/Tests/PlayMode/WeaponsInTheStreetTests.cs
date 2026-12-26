using System;
using System.Collections;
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
    /// <summary>The weapons that lie about in Pell Lake, taken and used with the real keys.</summary>
    public class WeaponsInTheStreetTests
    {
        const float Step = 1f / 50f;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editorInput;
        Keyboard keyboard;
        Mouse mouse;
        PlayerMotor wren;
        Armed armed;
        WeaponHud hud;
        MouseState hand;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            background = InputSystem.settings.backgroundBehavior;
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>("Test keyboard");
            mouse = InputSystem.AddDevice<Mouse>("Test mouse");
            hand = default;
            Time.captureDeltaTime = Step;
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            wren = Object.FindFirstObjectByType<PlayerMotor>();
            armed = wren.GetComponent<Armed>();
            hud = Object.FindFirstObjectByType<WeaponHud>();
            Object.FindFirstObjectByType<Dog>().enabled = false;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            Fingers.Always = false;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) yield return null;
        }

        IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        void Mouse(bool left, bool right)
        {
            hand = hand.WithButton(MouseButton.Left, left).WithButton(MouseButton.Right, right);
            InputSystem.QueueStateEvent(mouse, hand);
        }

        void Put(Vector3 at, float yaw)
        {
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            wren.Rest();
            body.enabled = true;
            Physics.SyncTransforms();
        }

        /// <summary>Beside a thing, on the floor, where nothing else stands.</summary>
        bool Beside(Vector3 at, out Vector3 spot, float tall = 1.68f)
        {
            for (float away = 0.75f; away < 1.5f; away += 0.15f)
                for (int turn = 0; turn < 360; turn += 15)
                {
                    Vector3 from = at + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * away + Vector3.up * 0.25f;
                    if (Physics.CheckSphere(from, 0.1f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (!Physics.Raycast(from, Vector3.down, out RaycastHit floor, 2.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.8f) continue;
                    spot = floor.point + Vector3.up * 0.03f;
                    if (Physics.CheckCapsule(spot + Vector3.up * 0.42f, spot + Vector3.up * (tall - 0.28f), 0.28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    return true;
                }
            spot = default;
            return false;
        }

        Found At(Weapon.Kind kind, float x, float z, float within) => Found.All.First(f => f.Is == kind && !f.OnlyRounds && Vector2.Distance(new Vector2(f.transform.position.x, f.transform.position.z), new Vector2(x, z)) < within);

        IEnumerator TakeIt(Weapon.Kind kind, float x, float z, float within)
        {
            Found it = At(kind, x, z, within);
            Assert.IsTrue(Beside(it.transform.position, out Vector3 spot), "nowhere to stand");
            Put(spot, Quaternion.LookRotation(Vector3.ProjectOnPlane(it.transform.position - spot, Vector3.up)).eulerAngles.y);
            yield return Wait(0.3f);
            Assert.AreEqual(it, armed.Near);
            yield return Press(Key.E);
            Assert.AreEqual(kind, armed.InHand.Is);
            yield return Wait(0.6f);
        }

        /// <summary>Whoever plays with fingers only walks past them.</summary>
        [UnityTest]
        public IEnumerator EveryBoxAndBandageInTheTownIsTakenInPassingWithFingers()
        {
            Fingers.Always = true;
            // The houses far away from her sleep, and what lies in them too.
            var pieces = Object.FindFirstObjectByType<Pieces>();
            pieces.enabled = false;
            foreach (Transform one in pieces.GetComponentsInChildren<Transform>(true)) if (one.name == "Inside" || one.name == "Lamps") one.gameObject.SetActive(true);
            foreach (Transform one in pieces.transform) foreach (Transform part in one) part.gameObject.SetActive(true);
            yield return null;
            Physics.SyncTransforms();
            Component[] small = Found.Everywhere.Where(f => f.OnlyRounds).Cast<Component>().Concat(Bandage.Everywhere).ToArray();
            Assert.GreaterOrEqual(small.Length, 12);
            string left = "";
            foreach (Component one in small)
            {
                Vector3 at = one.transform.position;
                wren.GetComponent<Wounds>().Restore(0, 0);
                bool stands = Beside(at, out Vector3 spot), sneaks = !stands && Beside(at, out spot, 1f);
                if (sneaks) yield return Press(Key.C);
                if (stands || sneaks) Put(spot, 0f);
                yield return Wait(0.3f);
                if (sneaks) yield return Press(Key.C);
                if (one is Found box ? Found.Everywhere.Contains(box) : Bandage.Everywhere.Contains((Bandage)one)) left += $"\n{one.name} {at}{(stands || sneaks ? "" : ", nowhere to stand")}, first comes {(wren.GetComponent<Handy>().Near is { } first ? first.Words : "nothing")}";
            }
            Assert.IsTrue(left == "", "still there:" + left);
        }

        [UnityTest]
        public IEnumerator WeaponsLieInTheHousesAndOnTheGroundWhereSheCanReachThem()
        {
            foreach (Weapon.Kind kind in Enum.GetValues(typeof(Weapon.Kind))) Assert.IsTrue(Found.All.Any(f => f.Is == kind && !f.OnlyRounds), "no " + kind);
            Assert.Greater(Found.All.Count, 14);
            string wrong = "";
            foreach (Found one in Found.All.ToArray())
            {
                string name = one.name + " at " + one.transform.position;
                foreach (var pieces in Object.FindObjectsByType<Pieces>(FindObjectsSortMode.None)) pieces.Look(one.transform.position, true); // as if she were there: from the other end of the valley the house around it is asleep
                Physics.SyncTransforms();
                Assert.AreEqual(Town.PellLake, one.GetComponentInParent<BelongsTo>().town, name);
                Bounds bounds = one.GetComponentInChildren<Renderer>().bounds;
                bool rests = Physics.CheckBox(bounds.center - Vector3.up * 0.015f, bounds.extents + Vector3.up * 0.015f, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (!rests) wrong += name + " hangs in the air. ";
                float under = Physics.Raycast(bounds.center + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point.y : -99f;
                if (one.Is != Weapon.Kind.Hatchet && under > bounds.max.y + 0.01f) wrong += name + " is buried. ";
                if (!Beside(one.transform.position, out Vector3 spot))
                {
                    wrong += name + " has nowhere to stand beside it. ";
                    continue;
                }
                Put(spot, 0f);
                yield return null;
                yield return null;
                if (armed.Near == null) wrong += name + " is out of reach from " + spot + ". ";
            }
            Assert.AreEqual("", wrong);
        }

        [UnityTest]
        public IEnumerator SheTakesHoltsRifleAndHoldsItLikeARifle()
        {
            Found rifle = At(Weapon.Kind.Rifle, -116f, -72f, 9f);
            Assert.IsTrue(Beside(rifle.transform.position, out Vector3 spot));
            Put(spot, Quaternion.LookRotation(Vector3.ProjectOnPlane(rifle.transform.position - spot, Vector3.up)).eulerAngles.y);
            yield return Wait(0.4f);
            Assert.AreEqual("TAKE THE RIFLE", hud.Words);
            yield return Press(Key.E);
            Assert.AreEqual(Weapon.Kind.Rifle, armed.InHand.Is);
            Assert.IsFalse(rifle.gameObject.activeSelf);

            Put(new Vector3(0f, 0.3f, 8f), 0f);
            yield return Wait(1f);
            yield return HoldsIt("carrying");
            Mouse(false, true);
            yield return Wait(0.9f);
            Assert.IsTrue(armed.Aiming, "the right mouse button does nothing");
            Assert.AreEqual(1f, armed.Raise, 0.01f);
            yield return HoldsIt("aiming");
            Transform barrel = armed.InHand.Muzzle;
            Assert.Less(Vector3.Angle(barrel.forward, armed.Mark - barrel.position), 3f, "it points past the mark");
            Transform cam = Camera.main.transform;
            Vector3 head = wren.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head).position;
            Assert.Greater(Camera.main.WorldToViewportPoint(armed.Mark).x, Camera.main.WorldToViewportPoint(head).x + 0.06f, "her own head is in the way");
            Assert.Less(Vector3.Distance(cam.position, head), 2f, "the camera stays far away");

            int before = armed.InHand.Loaded;
            Mouse(true, true);
            yield return Wait(0.1f);
            Mouse(false, true);
            yield return null;
            Assert.AreEqual(before - 1, armed.InHand.Loaded, "the left mouse button does nothing");
            Mouse(false, false);
            yield return Wait(1f);
            Assert.AreEqual(0f, armed.Raise, 0.01f);
        }

        IEnumerator HoldsIt(string doing)
        {
            var body = wren.GetComponentInChildren<Animator>();
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                Weapon it = armed.InHand;
                Assert.Less(Vector3.Distance(Palm(body, HumanBodyBones.RightHand), it.Grip.position), 0.05f, "her right hand is off the grip while " + doing);
                Assert.Less(Vector3.Distance(Palm(body, HumanBodyBones.LeftHand), it.Support.position), 0.06f, "her left hand is off the stock while " + doing);
            }
        }

        static Vector3 Palm(Animator body, HumanBodyBones wrist)
        {
            Transform hand = body.GetBoneTransform(wrist);
            return hand.GetComponentsInChildren<Transform>().First(t => t.name.Contains("alm")).position;
        }

        [UnityTest]
        public IEnumerator SheCanWalkSidewaysAndBackwardsWhileSheAims()
        {
            yield return TakeIt(Weapon.Kind.Pistol, 8.1f, 35.2f, 1f);
            Put(new Vector3(0f, 0.3f, 8f), 0f);
            Mouse(false, true);
            yield return Wait(0.8f);
            foreach (Key key in new[] { Key.A, Key.D, Key.S })
            {
                Vector3 from = wren.transform.position;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return Wait(0.8f);
                Vector3 went = wren.transform.position - from;
                Vector3 look = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up);
                Assert.Greater(went.magnitude, 0.7f, key + " does not move her");
                Assert.Less(Vector3.Angle(wren.transform.forward, look), 12f, key + " turns her away from what she aims at");
                Assert.Greater(Vector3.Angle(went, look), 60f, key + " walks her forwards");
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        }

        [UnityTest]
        public IEnumerator AShotIsHeardAllOverTownAndLeavesAMark()
        {
            yield return TakeIt(Weapon.Kind.Pistol, 8.1f, 35.2f, 1f);
            var people = Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.None);
            WorldSound heard = default;
            int shots = 0;
            void Hear(WorldSound sound) { if (sound.Cue == armed.InHand.Report && !sound.Echo) { heard = sound; shots++; } }
            WorldSound.Made += Hear;
            var house = new Vector3(-13f, 0f, 10f);
            Put(new Vector3(-4.6f, 0.4f, 10f), -90f);
            var orbit = Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineOrbitalFollow>();
            orbit.HorizontalAxis.Value = -90f;
            Mouse(false, true);
            yield return Wait(1f);
            Mouse(true, true);
            yield return Wait(0.08f);
            WorldSound.Made -= Hear;
            Assert.AreEqual(1, shots);
            Assert.Greater(heard.Carry, 100f);
            Assert.AreEqual(1, wren.GetComponent<WeaponView>().Holes, "no mark on " + house);
            Mouse(false, false);
            yield return Wait(1.2f);
            Assert.IsTrue(people.Any(p => p.Afraid), "nobody minds a shot");
        }

        [UnityTest]
        public IEnumerator TheTallOneReelsWhenItIsShot()
        {
            yield return TakeIt(Weapon.Kind.Shotgun, 64f, -31.8f, 1f);
            var it = Object.FindFirstObjectByType<Lamplighter>();
            var body = it.GetComponentInChildren<LamplighterBody>();
            Vector3 spot = it.transform.position + it.transform.forward * 7f;
            Assert.IsTrue(Physics.Raycast(spot + Vector3.up * 2f, Vector3.down, out RaycastHit mud, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));
            float yaw = Quaternion.LookRotation(-it.transform.forward).eulerAngles.y;
            Put(mud.point + Vector3.up * 0.05f, yaw);
            var orbit = Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineOrbitalFollow>();
            orbit.HorizontalAxis.Value = Mathf.DeltaAngle(0f, yaw);
            orbit.VerticalAxis.Value = 4f;
            Mouse(false, true);
            for (int i = 0; i < 60; i++)
            {
                // It walks, so the camera has to follow it.
                Transform cam = Camera.main.transform;
                Vector3 way = it.transform.position + Vector3.up * 1.7f - cam.position;
                orbit.HorizontalAxis.Value += Mathf.DeltaAngle(cam.eulerAngles.y, Quaternion.LookRotation(way).eulerAngles.y) * 0.5f;
                orbit.VerticalAxis.Value += Mathf.DeltaAngle(cam.eulerAngles.x, Quaternion.LookRotation(way).eulerAngles.x) * 0.5f;
                yield return null;
            }
            Assert.IsTrue(armed.Trigger(), "she cannot shoot at it");
            yield return Wait(0.2f);
            Assert.AreEqual(Lamplighter.Mood.Reeling, it.State, "the shot goes through it");
            Assert.Greater(body.Bent, 0.6f, "it stands as if nothing had happened");
            Assert.Less(body.Burning, 0.3f, "its lamp does not mind");
        }

        [UnityTest]
        public IEnumerator TheRecorderHangsFromHerBeltWhileHerHandsAreFull()
        {
            var recorder = Object.FindFirstObjectByType<TapeRecorder>();
            yield return TakeIt(Weapon.Kind.Pistol, 8.1f, 35.2f, 1f);
            var body = wren.GetComponentInChildren<Animator>();
            Vector3 hips = body.GetBoneTransform(HumanBodyBones.Hips).position;
            Assert.Less(Vector3.Distance(recorder.transform.position, hips), 0.45f, "she still holds it");
            yield return Press(Key.X);
            yield return Wait(0.8f);
            Assert.IsNull(armed.InHand, "X does not put it away");
            Assert.Greater(Vector3.Distance(recorder.transform.position, body.GetBoneTransform(HumanBodyBones.Hips).position), 0.2f);
            Assert.Less(Vector3.Distance(recorder.transform.position, Palm(body, HumanBodyBones.RightHand)), 0.25f, "she does not take the recorder again");
        }
    }
}
