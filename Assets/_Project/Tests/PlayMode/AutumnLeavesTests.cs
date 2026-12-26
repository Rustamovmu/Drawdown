using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>Leaves come down from the maples, lie, and fly up again. Fireflies burn by the shore and go out for whatever hunts.</summary>
    public class AutumnLeavesTests : PlayedStory
    {
        Leaves leaves;
        Fireflies flies;

        IEnumerator UnderAMaple()
        {
            yield return Begin();
            leaves = Object.FindFirstObjectByType<Leaves>();
            var maple = Object.FindFirstObjectByType<Forest>().Planted.First(p => Forest.IsMaple(p.kind) && Mathf.Abs(p.at.x) < 24f && p.at.z > -20f && p.at.z < 80f);
            Put(maple.at + new Vector3(-Mathf.Sign(maple.at.x) * 3f, 0.1f, 0f), maple.at.x > 0f ? 90f : -90f);
            yield return Wait(24f); // from the crown to the ground it takes one about eight seconds
        }

        [UnityTest]
        public IEnumerator TheyFallAndLieOnTheGround()
        {
            yield return UnderAMaple();
            var falling = leaves.All.Where(l => l.now == Leaves.Is.Falling).ToArray();
            var lying = leaves.All.Where(l => l.now == Leaves.Is.Lying).ToArray();
            Assert.Greater(falling.Length, 2, "none in the air");
            Assert.Greater(lying.Length, 3, "none has come down yet");
            Assert.LessOrEqual(falling.Length + lying.Length, Leaves.Most);
            foreach (var leaf in lying.Concat(falling))
            {
                var inside = Physics.OverlapSphere(leaf.at + Vector3.up * 0.05f, 0.01f, ~0, QueryTriggerInteraction.Ignore).Where(c => c is BoxCollider && c.bounds.size.y > 1f).Select(c => c.name);
                Assert.IsEmpty(inside, "the wind blew it into a wall at " + leaf.at);
            }
            foreach (var leaf in lying)
            {
                if (leaf.now != Leaves.Is.Lying) continue;
                bool hit = Physics.Raycast(leaf.at + Vector3.up * 0.5f, Vector3.down, out RaycastHit ground, 1.5f, ~0, QueryTriggerInteraction.Ignore);
                float under = hit ? ground.point.y : Land.Drawn(leaf.at.x, leaf.at.z);
                Assert.AreEqual(under, leaf.at.y, 0.08f, "it lies in the air at " + leaf.at + ", over " + (hit ? ground.collider.name : "nothing") + Around(leaf.at));
            }
            Assert.IsTrue(falling.All(l => l.at.y > Land.Drawn(l.at.x, l.at.z) - 0.05f), "it falls through the ground");
        }

        /// <summary>With few pictures a second a leaf sinks a good way between two of them, and still has to find what it lies on.</summary>
        [UnityTest]
        public IEnumerator OnASlowComputerTheyLieOnTheSameThings()
        {
            yield return UnderAMaple();
            Random.InitState(1987);
            Time.captureDeltaTime = 0.25f;
            var was = leaves.All.Select(l => l.now).ToArray();
            int came = 0;
            var wrong = new System.Collections.Generic.List<string>();
            for (int k = 0; k < 900; k++)
            {
                yield return null;
                for (int i = 0; i < was.Length; i++)
                {
                    var leaf = leaves.All[i];
                    if (leaf.now == Leaves.Is.Lying && was[i] != Leaves.Is.Lying)
                    {
                        came++;
                        if (Physics.Raycast(leaf.at + Vector3.up * 0.5f, Vector3.down, out RaycastHit ground, 1.5f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(ground.point.y - leaf.at.y) > 0.08f)
                            wrong.Add(leaf.at + " under " + ground.collider.name + " at " + ground.point.y.ToString("0.00"));
                    }
                    was[i] = leaf.now;
                }
            }
            Debug.Log("[leaves] came down " + came + ", wrong " + wrong.Count);
            Assert.Greater(came, 200);
            Assert.IsEmpty(wrong);
        }

        /// <summary>How far it is from there to the nearest wall on each side.</summary>
        static string Around(Vector3 at)
        {
            string all = ", walls:";
            for (int i = 0; i < 8; i++)
                all += Physics.Raycast(at + Vector3.up * 0.05f, Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward, out RaycastHit wall, 3f, ~0, QueryTriggerInteraction.Ignore) ? " " + wall.distance.ToString("0.00") : " -";
            return all;
        }

        [UnityTest]
        public IEnumerator SheStirsThemUp()
        {
            yield return UnderAMaple();
            var before = leaves.All.Select(l => l.now).ToArray();
            int which = System.Array.FindIndex(leaves.All.ToArray(), l => l.now == Leaves.Is.Lying);
            Vector3 there = leaves.All[which].at;
            Put(there + Vector3.back * 1.5f, 0f);
            yield return Wait(0.3f);
            Hold(UnityEngine.InputSystem.Key.W, UnityEngine.InputSystem.Key.LeftShift);
            bool up = false;
            for (int i = 0; i < 60 && !up; i++)
            {
                yield return null;
                up = leaves.All[which].now == Leaves.Is.Falling;
            }
            LetGo();
            Assert.IsTrue(up, "she runs over it, and it stays where it is");
        }

        [UnityTest]
        public IEnumerator NothingBurnsOrFallsInLowTown()
        {
            yield return UnderAMaple();
            flies = Object.FindFirstObjectByType<Fireflies>();
            crossing.SnapTo(Town.LowTown);
            yield return Until(() => !crossing.Underway && crossing.Here == Town.LowTown, 20f, "she does not get there");
            yield return Wait(1f);
            Assert.AreEqual(0, leaves.All.Count(l => l.now != Leaves.Is.Gone));
            Assert.AreEqual(0, flies.Burning);
        }

        // ---- fireflies ----

        IEnumerator OnTheShore()
        {
            yield return Begin();
            flies = Object.FindFirstObjectByType<Fireflies>();
            foreach (var one in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m is IHunter)) one.gameObject.SetActive(false);
            Vector3 home = flies.Homes.OrderBy(h => Mathf.Abs(h.x)).First();
            Put(new Vector3(home.x, Land.Drawn(home.x, home.z) + 0.1f, home.z), 0f);
            yield return Wait(10f);
        }

        /// <summary>The most that burn at once within a few seconds: they blink.</summary>
        IEnumerator Watch(float seconds, System.Action<int> most)
        {
            int best = 0;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                best = Mathf.Max(best, flies.Burning);
                yield return null;
            }
            most(best);
        }

        [UnityTest]
        public IEnumerator TheyBurnUntilSomethingIsLoud()
        {
            yield return OnTheShore();
            int before = 0, after = 0, later = 0;
            yield return Watch(8f, n => before = n);
            Assert.Greater(before, 8, "none of them burns");
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            WorldSound.Make(new WorldSound(cue, 0, wren.transform.position, 60f));
            yield return Wait(0.6f);
            yield return Watch(2f, n => after = n);
            Assert.AreEqual(0, after, "a shot, and they go on");
            yield return Wait(18f);
            yield return Watch(8f, n => later = n);
            Assert.Greater(later, 5, "they never dare again");
            Object.Destroy(cue);
        }

        class Something : MonoBehaviour, IHunter
        {
            public event System.Action Caught;
            public string[] Lesson => new[] { "", "" };
            public float HoldsFor => 1f;
            public float Threat => 0f;
            public void LetGo() => Caught?.Invoke();
            void OnEnable() => Hunters.Wakes(this);
            void OnDisable() => Hunters.Rests(this);
        }

        [UnityTest]
        public IEnumerator TheyGoOutWhereItWalks()
        {
            yield return OnTheShore();
            var it = new GameObject("Something").AddComponent<Something>();
            it.transform.position = wren.transform.position + Vector3.right * 14f;
            yield return Wait(1.5f);
            int near = 0, far = 0;
            for (float t = 0f; t < 10f; t += Time.deltaTime)
            {
                foreach (var fly in flies.Lights)
                {
                    float away = Vector3.Distance(fly.at, it.transform.position);
                    if (fly.glow < 0.05f) continue;
                    if (away < Fireflies.Fears - 2f) near++;
                    else if (away > Fireflies.Fears + 4f) far++;
                }
                yield return null;
            }
            Object.Destroy(it.gameObject);
            Assert.AreEqual(0, near, "they burn round something that hunts");
            Assert.Greater(far, 0, "all of them are dark, and nobody can tell where it is");
        }
    }
}
