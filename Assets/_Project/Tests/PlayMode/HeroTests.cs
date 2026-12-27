using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Fact = Drawdown.Story.Fact;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>Before it begins the player says who they want to be. What one sees and what one is called changes, and nothing else.</summary>
    public class HeroTests : PlayedStory
    {
        const string Asks = "PLAY AS  ";

        SkinnedMeshRenderer[] Worn => wren.GetComponentInChildren<WrenBody>().GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();

        [UnityTest]
        public IEnumerator TheTitleAsksWhoOneWantsToBe()
        {
            Assert.AreEqual(Kid.Wren, Hero.Now, "until somebody has chosen, it is her story");
            CollectionAssert.Contains(Rows(), Asks + "WREN");
            CollectionAssert.AreEquivalent(new[] { "Wren", "Satchel" }, Worn.Select(r => r.sharedMesh.name));
            yield return Choose(Asks + "WREN");
            CollectionAssert.AreEqual(new[] { "WREN", "JAY", "GO BACK" }, Rows());
            yield return Choose("JAY");
            Assert.AreEqual(Kid.Jay, Hero.Now);
            CollectionAssert.AreEquivalent(new[] { "Jay", "Satchel" }, Worn.Select(r => r.sharedMesh.name), "one still sees her");
            Assert.IsTrue(Worn.All(r => AssetNames(r).All(n => !n.StartsWith("Wren"))), "he has something of hers on");
            yield return Choose("GO BACK");
            CollectionAssert.Contains(Rows(), Asks + "JAY");
            Assert.AreEqual(Asks + "JAY", chapter.Menu.WordsOf(chapter.Menu.Selected), "one has to look for the place again");
        }

        [UnityTest]
        public IEnumerator BothCarryTheSameBag()
        {
            Material Bag() => Worn.Single(r => r.sharedMesh.name == "Satchel").sharedMaterial;
            Material hers = Bag();
            Hero.Now = Kid.Jay;
            yield return null;
            Assert.AreSame(hers, Bag(), "his bag has another paint, " + Bag().shader.name);
            Hero.Now = Kid.Wren;
        }

        static string[] AssetNames(Renderer one) => one.sharedMaterials.Select(m => m.name).ToArray();

        /// <summary>One wants to see whom one chooses.</summary>
        [UnityTest]
        public IEnumerator WhoeverIsChosenStandsBeforeThePlayer([Values(Kid.Wren, Kid.Jay)] Kid kid)
        {
            Transform eye = Camera.main.transform;
            Assert.Greater(Vector3.Distance(eye.position, wren.transform.position), 20f, "the title looks at the lake");
            yield return Choose(Asks + "WREN");
            yield return Choose(kid.ToString().ToUpper());
            yield return Wait(1.5f);
            Camera sees = Camera.main;
            Transform head = Head(wren.transform);
            foreach (Vector3 point in new[] { head.position + Vector3.up * 0.18f, wren.transform.position + Vector3.up * 0.05f })
            {
                Vector3 at = sees.WorldToViewportPoint(point);
                Assert.That(at.x, Is.InRange(0.5f, 0.85f), "beside the list");
                Assert.That(at.y, Is.InRange(0.02f, 0.98f), "from head to foot");
                Assert.That(at.z, Is.InRange(1.5f, 5f));
            }
            Assert.Greater(Vector3.Dot(head.parent.root.forward, Vector3.ProjectOnPlane(sees.transform.position - head.position, Vector3.up).normalized), 0.5f, "from behind");
            Vector3 way = head.position - sees.transform.position;
            Assert.IsFalse(Physics.Raycast(sees.transform.position, way, way.magnitude - 0.4f, ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore), "something stands in the way");
            Assert.Less(GameObject.Find("Black").GetComponent<CanvasGroup>().alpha, 0.05f);
            yield return Choose("GO BACK");
            yield return Wait(1.5f);
            Assert.Greater(Vector3.Distance(eye.position, wren.transform.position), 20f, "it does not go back to the lake");
            Assert.AreEqual(Camera.main.fieldOfView, 42f, 1f);
        }

        [UnityTest]
        public IEnumerator EscapeLeadsBackToo()
        {
            yield return Choose(Asks + "WREN");
            yield return Press(Key.Escape);
            Assert.AreEqual("START", chapter.Menu.WordsOf(0));
        }

        [UnityTest]
        public IEnumerator TheComputerKeepsIt()
        {
            yield return Choose(Asks + "WREN");
            yield return Choose("JAY");
            yield return Choose("GO BACK");
            yield return Begin();
            Assert.AreEqual(Kid.Jay, Hero.Now);
            yield return Load();
            Assert.AreEqual(Kid.Jay, Hero.Now, "after a break it is her again");
            CollectionAssert.AreEquivalent(new[] { "Jay", "Satchel" }, Worn.Select(r => r.sharedMesh.name));
            chapter.Continue(new SavedGame { happened = Fact.MetOdell });
            yield return Wait(0.3f);
            CollectionAssert.AreEquivalent(new[] { "Jay", "Satchel" }, Worn.Select(r => r.sharedMesh.name), "whoever goes on is somebody else");
        }

        /// <summary>He goes about on her bones, so whatever she can do he can do.</summary>
        [UnityTest]
        public IEnumerator HeMovesAsSheDoes()
        {
            Choices.Who = Kid.Jay;
            yield return Begin();
            var body = wren.GetComponentInChildren<WrenBody>();
            var bones = body.GetComponentsInChildren<Transform>().ToList();
            foreach (SkinnedMeshRenderer one in Worn)
            {
                Assert.IsTrue(one.bones.All(b => b != null && bones.Contains(b)), one.name + " hangs on somebody else's bones");
                Assert.AreEqual(one.sharedMesh.bindposes.Length, one.bones.Length);
            }
            SkinnedMeshRenderer skin = Worn.Single(r => r.sharedMesh.name == "Jay");
            var worn = new Mesh();
            for (int i = 0; i < 20; i++)
            {
                yield return Wait(0.1f);
                skin.BakeMesh(worn, true);
                Bounds size = worn.bounds;
                Assert.That(size.size.y, Is.InRange(1.3f, 1.8f), "he is pulled out of shape");
                Assert.Less(size.size.x, 1.3f);
                Assert.Less(size.size.z, 1.3f);
            }
            Object.Destroy(worn);
            float shut = 0f;
            for (float t = 0f; t < 7f; t += Step)
            {
                shut = Mathf.Max(shut, Enumerable.Range(0, skin.sharedMesh.blendShapeCount).Max(i => skin.GetBlendShapeWeight(i)));
                yield return null;
            }
            Assert.Greater(shut, 80f, "he never blinks");
        }

        [UnityTest]
        public IEnumerator EverybodyCallsHimByHisName()
        {
            Choices.Who = Kid.Jay;
            yield return Begin();
            yield return Until(() => said.Count >= 2, 20f, "nobody calls");
            StringAssert.StartsWith("ODELL: JAY? JAY, PICK UP.", said[0]);
            StringAssert.StartsWith("JAY: ", said[1]);
            var heard = Object.FindFirstObjectByType<SpeechHud>();
            heard.Show(Object.FindFirstObjectByType<Townsperson>(), "STILL CARRYING THAT TAPE MACHINE, WREN?");
            Assert.AreEqual("STILL CARRYING THAT TAPE MACHINE, JAY?", heard.Words);
        }

        /// <summary>When two talk, the picture goes from one to the other, whoever the player is.</summary>
        [UnityTest]
        public IEnumerator ThePictureFindsHimWhenHeSpeaks()
        {
            Choices.Who = Kid.Jay;
            yield return Begin();
            yield return Until(() => said.Any(s => s.StartsWith("ODELL")), 20f, "nobody calls");
            yield return Until(() => chapter.Air.Speaker == "", 90f, "the call never ends");
            var odell = Person("Odell");
            Put(odell.transform.position + new Vector3(-1.6f, 0.1f, 0.2f), 90f);
            yield return Until(() => Prompt() == "TALK TO ODELL", 25f, "he cannot be talked to");
            yield return Press(Key.E);
            yield return Until(() => chapter.Talking, 1f, "he does not talk");
            var sees = Object.FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None).Single(c => c.name == "Over their shoulders");
            int his = 0;
            for (int i = 0; i < 30 * 60 && chapter.Talking; i++)
            {
                if (chapter.Face.Speaker == "JAY")
                {
                    his++;
                    Vector3 way = Vector3.ProjectOnPlane(wren.transform.position - sees.transform.position, Vector3.up).normalized;
                    Assert.Greater(Vector3.Dot(sees.transform.forward, way), 0.8f, "he speaks, and one looks at somebody else");
                }
                if (chapter.Face.Choosing) chapter.Face.Pick(0);
                else if (i % 9 == 0) chapter.Face.Next();
                yield return null;
            }
            Assert.Greater(his, 10, "he never says a word");
        }
    }
}
