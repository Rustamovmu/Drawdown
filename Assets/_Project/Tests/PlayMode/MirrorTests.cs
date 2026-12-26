using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>Still water shows what stands behind it: the dam, the jetty, the drowned roofs, a lantern.</summary>
    public class MirrorTests : PlayedStory
    {
        const float Up = 5f, Out = 32f, Beside = 7f;

        Mirror mirror;
        Lake lake;
        GameObject ball;
        Material red;
        RenderTexture screen;

        static Camera Eye => Camera.main;

        IEnumerator Stand(float x, float z, float yaw, float level, int fine = 1)
        {
            yield return Begin();
            mirror = Object.FindFirstObjectByType<Mirror>();
            lake = Object.FindFirstObjectByType<Lake>();
            lake.Stand(level);
            Put(new Vector3(x, Land.Drawn(x, z) + 0.1f, z), yaw);
            screen = new RenderTexture(640 * fine, 360 * fine, 24);
            Eye.targetTexture = screen;
            yield return Wait(1f);
        }

        /// <summary>A red ball that shines by itself but gives no light, over the water in front of her.</summary>
        void HangABall(float level)
        {
            ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(ball.GetComponent<Collider>());
            red = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            red.SetColor("_BaseColor", new Color(3f, 0f, 0f));
            var part = ball.GetComponent<MeshRenderer>();
            part.sharedMaterial = red;
            part.shadowCastingMode = ShadowCastingMode.Off;
            ball.transform.localScale = Vector3.one * 5f;
            Vector3 at = Eye.transform.position + Flattened(Eye.transform.forward) * Out - Eye.transform.right * Beside; // beside her, not behind her
            ball.transform.position = new Vector3(at.x, level + Up, at.z);
        }

        [TearDown]
        public void TakeItDown()
        {
            if (Eye != null) Eye.targetTexture = null;
            if (ball != null) Object.Destroy(ball);
            if (red != null) Object.Destroy(red);
            if (screen != null) Object.Destroy(screen);
        }

        /// <summary>How much of the colour in a part of a picture is red.</summary>
        static float Red(RenderTexture picture, Rect part)
        {
            var was = RenderTexture.active;
            RenderTexture.active = picture;
            var spots = new Rect(Mathf.Floor(part.x * picture.width), Mathf.Floor(part.y * picture.height), Mathf.Max(1f, Mathf.Floor(part.width * picture.width)), Mathf.Max(1f, Mathf.Floor(part.height * picture.height)));
            var copy = new Texture2D((int)spots.width, (int)spots.height, TextureFormat.RGBAFloat, false);
            copy.ReadPixels(spots, 0, 0);
            RenderTexture.active = was;
            float red = 0f, all = 1e-5f;
            foreach (Color c in copy.GetPixels())
            {
                red += c.r - (c.g + c.b) * 0.5f;
                all += c.r + c.g + c.b;
            }
            Object.Destroy(copy);
            return red / all;
        }

        static Rect Around(Vector3 spot) => new Rect(spot.x - 0.01f, spot.y - 0.01f, 0.02f, 0.02f);

        [UnityTest]
        public IEnumerator ShowsWhatStandsBehindTheWater()
        {
            yield return Stand(3f, 93f, 0f, Lake.Full);
            HangABall(Lake.Full);
            yield return Wait(0.2f);
            Assert.IsTrue(mirror.Shows, "the lake is a blind mirror");
            Vector3 there = mirror.Lens.WorldToViewportPoint(ball.transform.position);
            Assert.Greater(Red(mirror.Picture, Around(there)), 0.8f, "the ball is not where the mirror should see it");
            Assert.Less(Red(mirror.Picture, Around(new Vector3(1f - there.x, there.y - 0.3f))), 0.5f, "everything in the mirror is red");
        }

        [UnityTest]
        public IEnumerator TheWaterOnTheScreenShowsIt()
        {
            yield return Stand(3f, 93f, 0f, Lake.Full);
            HangABall(Lake.Full);
            // Where the look goes down to the water and up again to the ball.
            Vector3 eye = Eye.transform.position, drowned = ball.transform.position;
            drowned.y = 2f * Lake.Full - drowned.y;
            Vector3 onTheWater = Vector3.Lerp(eye, drowned, (eye.y - Lake.Full) / (eye.y - drowned.y));
            Rect there = Around(Eye.WorldToViewportPoint(onTheWater));
            // Waves tear what they mirror, so one moment says little. A whole second does.
            const int looks = 8;
            float with = 0f, without = 0f;
            for (int i = 0; i < looks; i++)
            {
                yield return Wait(0.13f);
                with += Red(screen, there) / looks;
            }
            ball.SetActive(false);
            for (int i = 0; i < looks; i++)
            {
                yield return Wait(0.13f);
                without += Red(screen, there) / looks;
            }
            Debug.Log($"[wren] red in the water: {with:F2} with the ball, {without:F2} without");
            Assert.Greater(with, without + 0.12f, "nothing red in the water");
        }

        [UnityTest]
        public IEnumerator ThePoolsOnTheLakebedShowItToo()
        {
            yield return Stand(-4f, 150f, 0f, Land.WaterY);
            HangABall(Land.LakebedY);
            yield return Wait(0.2f);
            Assert.IsTrue(mirror.Shows, "it sleeps, with pools all round her");
            Vector3 seen = Eye.WorldToViewportPoint(ball.transform.position);
            var ground = new Rect(seen.x - 0.06f, 0.36f, 0.12f, 0.16f);
            Assert.Greater(seen.y, 0.65f, "the ball itself hangs in the picture of the ground");
            float with = Red(screen, ground);
            ball.SetActive(false);
            yield return Wait(0.2f);
            Assert.Greater(with, Red(screen, ground) + 0.05f, "nothing red in the pools");
        }

        [UnityTest]
        public IEnumerator LeavesOutWhatIsTinyAndFarAway()
        {
            // A lamp as big as a football, once close to her and once far out.
            GameObject Football(Vector3 at)
            {
                var it = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(it.GetComponent<Collider>());
                it.GetComponent<MeshRenderer>().sharedMaterial = red;
                it.transform.localScale = Vector3.one * 0.5f;
                it.transform.position = at;
                return it;
            }
            red = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            red.SetColor("_BaseColor", new Color(3f, 0f, 0f));
            GameObject near = Football(new Vector3(-1f, Lake.Full + 1f, 101f)), far = Football(new Vector3(-4f, Lake.Full + 3f, 158f));
            yield return Stand(3f, 93f, 0f, Lake.Full, 3);
            mirror.enabled = false; // it counts what there is when it wakes up
            mirror.enabled = true;
            yield return Wait(0.2f);
            float Shown(GameObject one)
            {
                Vector3 there = mirror.Lens.WorldToViewportPoint(one.transform.position);
                return Red(mirror.Picture, new Rect(there.x - 0.001f, there.y - 0.001f, 0.003f, 0.003f));
            }
            Assert.Greater(Shown(near), 0.6f, "the one beside her is missing");
            Assert.Less(Shown(far), 0.4f, "it draws what nobody can make out");
            Assert.IsFalse(far.GetComponent<MeshRenderer>().forceRenderingOff, "now nobody sees it at all");
            Object.Destroy(near);
            Object.Destroy(far);
            yield return Wait(0.5f);
            Assert.IsTrue(mirror.Shows, "it trips over things that are gone");
        }

        [UnityTest]
        public IEnumerator LeavesOutHousesFarInland()
        {
            GameObject House(Vector3 at)
            {
                var it = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(it.GetComponent<Collider>());
                it.GetComponent<MeshRenderer>().sharedMaterial = red;
                it.transform.localScale = new Vector3(12f, 36f, 12f);
                it.transform.position = at;
                return it;
            }
            red = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            red.SetColor("_BaseColor", new Color(3f, 0f, 0f));
            GameObject inland = House(new Vector3(30f, 10f, 322f)), drowned = House(new Vector3(-25f, 10f, 235f));
            Assert.Less(Land.Inshore(30f, 322f), 0f);
            Assert.Greater(Land.Inshore(-25f, 235f), 0f);
            yield return Stand(3f, 93f, 0f, Lake.Full, 3);
            mirror.enabled = false; // it counts what there is when it wakes up
            mirror.enabled = true;
            yield return Wait(0.2f);
            float Shown(GameObject one)
            {
                Vector3 there = mirror.Lens.WorldToViewportPoint(one.transform.position + Vector3.up * 8f);
                return Red(mirror.Picture, new Rect(there.x - 0.001f, there.y - 0.001f, 0.003f, 0.003f));
            }
            Assert.Greater(Shown(drowned), 0.6f, "the one that stands in the lake is missing");
            Assert.Less(Shown(inland), 0.4f, "it draws a house that nobody can make out");
            Object.Destroy(inland);
            Object.Destroy(drowned);
        }

        static Color[] Dots(RenderTexture picture)
        {
            var was = RenderTexture.active;
            RenderTexture.active = picture;
            var copy = new Texture2D(picture.width, picture.height, TextureFormat.RGBAFloat, false);
            copy.ReadPixels(new Rect(0, 0, picture.width, picture.height), 0, 0);
            RenderTexture.active = was;
            var dots = copy.GetPixels();
            Object.Destroy(copy);
            return dots;
        }

        static float Light(Color[] dots)
        {
            float all = 0f;
            foreach (Color c in dots) all += c.g;
            return all / dots.Length;
        }

        static float Apart(Color[] a, Color[] b)
        {
            float all = 0f;
            for (int i = 0; i < a.Length; i++) all += Mathf.Abs(a[i].g - b[i].g);
            return all / a.Length / Light(a);
        }

        [UnityTest]
        public IEnumerator ALampThrowsNetsOnTheBottomOfShallowWater()
        {
            yield return Stand(3f, 96f, 0f, Lake.Full);
            var lamp = new GameObject("Lamp over the water").AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = 30f;
            // Straight down on half a metre of water, where nothing is mirrored.
            float x = -6f, z = 91f;
            while (Land.Drawn(x, z) > Lake.Full - 0.55f) z += 0.1f;
            lamp.transform.position = new Vector3(x, Lake.Full + 2.6f, z);
            var eye = new GameObject("Looks down").AddComponent<Camera>();
            eye.transform.SetPositionAndRotation(new Vector3(x, Lake.Full + 2f, z), Quaternion.Euler(90f, 0f, 0f));
            eye.fieldOfView = 40f;
            var seen = new RenderTexture(256, 256, 24, RenderTextureFormat.DefaultHDR);
            eye.targetTexture = seen;
            var water = GameObject.Find("The water").GetComponent<MeshRenderer>().sharedMaterial;
            float usual = water.GetFloat("_Nets");
            water.SetFloat("_Nets", 0f);
            yield return Wait(0.2f);
            Time.timeScale = 0f; // a gust may be passing, and then the waves alone change more than the nets do
            yield return null;
            yield return null;
            var plain = Dots(seen);
            yield return null;
            var same = Dots(seen);
            water.SetFloat("_Nets", usual);
            yield return null;
            var nets = Dots(seen);
            Time.timeScale = 1f;
            Object.Destroy(lamp.gameObject);
            Object.Destroy(eye.gameObject);
            Object.Destroy(seen);
            Assert.Less(Apart(plain, same), 0.005f, "something else moves in the picture");
            Assert.Greater(Apart(same, nets), 0.06f, "the bottom looks as if the water stood still");
            Assert.AreEqual(1f, Light(nets) / Light(same), 0.12f, "the nets make light out of nothing");
        }

        [UnityTest]
        public IEnumerator SleepsAwayFromTheLake()
        {
            yield return Stand(0f, 5f, 0f, Lake.Full);
            Assert.IsFalse(mirror.Shows, "it costs time where nobody can see it");
            Assert.IsTrue(mirror.Lens == null || !mirror.Lens.enabled);
        }

        [UnityTest]
        public IEnumerator SleepsWhenSheTurnsHerBackOnTheWater()
        {
            yield return Stand(3f, 82f, 0f, Lake.Full);
            Assert.IsTrue(mirror.Shows);
            var orbit = Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineOrbitalFollow>();
            orbit.HorizontalAxis.Value = 180f;
            yield return Wait(1f);
            Assert.Less(Eye.transform.forward.z, -0.7f, "she still looks at the lake");
            Assert.IsFalse(mirror.Shows, "it works behind her back");
            Assert.IsFalse(mirror.Lens.enabled);
        }

        [UnityTest]
        public IEnumerator SinksWithTheLake()
        {
            yield return Stand(3f, 93f, 0f, Lake.Full);
            Assert.AreEqual(2f * Lake.Full - Eye.transform.position.y, mirror.Lens.transform.position.y, 0.02f);
            lake.Stand(Lake.LetOut);
            yield return Wait(0.1f);
            Assert.AreEqual(2f * Lake.LetOut - Eye.transform.position.y, mirror.Lens.transform.position.y, 0.02f, "the mirror hangs where the water was");
        }

        [UnityTest]
        public IEnumerator ThereIsNoLakeInLowTown()
        {
            yield return Stand(3f, 93f, 0f, Lake.Full);
            crossing.SnapTo(Town.LowTown);
            yield return Wait(0.2f);
            Assert.IsFalse(mirror.Shows, "it draws a lake that is not there");
        }

        [UnityTest]
        public IEnumerator IsCoarserInAWorsePicture()
        {
            yield return Stand(3f, 93f, 0f, Lake.Full);
            int fine = mirror.Picture.width;
            Choices.Picture = Choices.Quality.Low;
            yield return Wait(0.2f);
            Assert.Less(mirror.Picture.width, fine * 0.8f);
            Choices.Picture = Choices.Quality.High;
            yield return Wait(0.2f);
            Assert.AreEqual(fine, mirror.Picture.width);
        }
    }
}
