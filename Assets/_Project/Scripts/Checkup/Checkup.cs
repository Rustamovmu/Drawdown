using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Drawdown
{
    /// <summary>
    /// Started with "-checkup", nobody plays. The game goes to the places where most can be seen, writes down how long one picture takes there
    /// on Low, Medium and High, keeps a picture of each, and quits. Everything stays in one folder, and nothing in it says whose computer it is.
    /// </summary>
    public class Checkup : MonoBehaviour
    {
        public const string Report = "Drawdown checkup.txt";
        const string Wish = "-checkup", Drawer = "checkup ";
        static float QuickEnough => Phone.Here ? 1000f / 33f : 1000f / 40f; // milliseconds for one picture: a phone aims at thirty in a second
        const int AsFastAsItCan = 240;
        const int GetsUsedTo = 20, AtLeast = 5; // pictures
        const float WaitsAtMost = 16f;          // times as long as it counts
        const int ProblemsNamed = 8, ProblemLength = 200;

        public readonly struct Place
        {
            public readonly string Name;
            public readonly Vector3 From, To;

            public Place(string name, Vector3 from, Vector3 to)
            {
                Name = name;
                From = from;
                To = to;
            }
        }

        public static readonly Place[] Places =
        {
            new Place("top of the street", new Vector3(0.6f, 1.9f, -0.6f), new Vector3(0f, 0.6f, 12f)),
            new Place("up Main Street", Stands(-1f, -168f), new Vector3(0f, Land.Drawn(0f, -80f) + 3f, -80f)),
            new Place("along the county road", Stands(-58f, -36f), new Vector3(-120f, Land.Drawn(-120f, -48f) + 3f, -48f)),
            new Place("deep in the forest", Stands(-190f, -150f), new Vector3(-204f, Land.Drawn(-204f, -174f) + 2f, -174f)),
            new Place("the shore", new Vector3(5.5f, -3.4f, 84f), new Vector3(2f, -7f, 150f)),
            new Place("back to the town on Friday", new Vector3(60f, -7.4f, 135f), new Vector3(0f, -4f, 60f)),
            new Place("by night down Main Street", Stands(1f, -58f), new Vector3(0f, Land.Drawn(0f, -150f) + 3f, -150f)),
        };

        static Vector3 Stands(float x, float z) => new Vector3(x, Land.Drawn(x, z) + 1.75f, z);

        string folder;
        float seconds;
        Place[] places;
        readonly StringBuilder words = new StringBuilder();
        readonly List<string> problems = new List<string>();

        public bool Finished { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Ask()
        {
            string folder = Application.isEditor ? null : FolderFrom(Phone.Words);
            if (folder == null) return;
            Chapter.Wanted = Director.Wanted = false;
            Application.runInBackground = true; // whoever waits for it may look at something else
            Begin(folder, 1.2f, Places).StartCoroutine(Quit());
        }

        static IEnumerator Quit()
        {
            var checkup = FindFirstObjectByType<Checkup>();
            yield return new WaitUntil(() => checkup.Finished);
            Application.Quit();
        }

        /// <summary>Where to write, if the words the game was started with ask for a checkup. Otherwise null.</summary>
        public static string FolderFrom(string[] words)
        {
            int at = Array.IndexOf(words, Wish);
            if (at < 0) return null;
            return at + 1 < words.Length && !words[at + 1].StartsWith("-") ? words[at + 1] : Path.Combine(Application.persistentDataPath, "Checkup");
        }

        /// <param name="seconds">For so long it counts pictures at each place.</param>
        public static Checkup Begin(string folder, float seconds, Place[] places)
        {
            var checkup = new GameObject("Checkup").AddComponent<Checkup>();
            DontDestroyOnLoad(checkup.gameObject);
            checkup.folder = folder;
            checkup.seconds = seconds;
            checkup.places = places;
            checkup.StartCoroutine(checkup.Round());
            return checkup;
        }

        /// <summary>The best picture that is quick enough at the slowest place, from the milliseconds it takes there.</summary>
        public static Choices.Quality Advice(float low, float medium, float high) =>
            high <= QuickEnough ? Choices.Quality.High : medium <= QuickEnough ? Choices.Quality.Medium : Choices.Quality.Low;

        IEnumerator Round()
        {
            Directory.CreateDirectory(folder);
            Application.logMessageReceived += Hear;
            yield return null;
            yield return null;
            Choices.UseDrawer(Drawer);
            var eye = Camera.main;
            if (eye.TryGetComponent(out Unity.Cinemachine.CinemachineBrain brain)) brain.enabled = false;
            var pieces = FindObjectsByType<Pieces>(FindObjectsSortMode.None);
            var lake = FindFirstObjectByType<Lake>();
            var slowest = new float[3];
            Computer();
            words.AppendLine().AppendLine("Milliseconds for one picture        LOW  MEDIUM    HIGH");
            foreach (var place in places)
            {
                eye.transform.position = place.From;
                eye.transform.LookAt(place.To);
                foreach (var some in pieces) some.Look(place.From, true);
                lake.Stand(place.Name.Contains("Friday") ? Lake.Full : Land.WaterY);
                if (place.Name.StartsWith("by night")) FindFirstObjectByType<NightSky>().Begin();
                words.Append(place.Name.PadRight(32));
                for (int i = 0; i < 3; i++)
                {
                    var picture = (Choices.Quality)i;
                    Choices.Picture = picture;
                    QualitySettings.vSyncCount = 0; // otherwise it waits for the screen
                    Application.targetFrameRate = Phone.Here ? AsFastAsItCan : -1;
                    float started = Time.realtimeSinceStartup;
                    for (int k = 0; k < GetsUsedTo && Time.realtimeSinceStartup - started < seconds * WaitsAtMost; k++) yield return null;
                    started = Time.realtimeSinceStartup;
                    int taken = 0;
                    while (taken < AtLeast || Time.realtimeSinceStartup - started < seconds)
                    {
                        yield return null;
                        taken++;
                    }
                    float took = (Time.realtimeSinceStartup - started) * 1000f / taken;
                    slowest[i] = Mathf.Max(slowest[i], took);
                    words.Append(took.ToString("0.0", CultureInfo.InvariantCulture).PadLeft(8));
                    Keep(eye, place.Name + " " + picture.ToString().ToLowerInvariant());
                }
                words.AppendLine();
                Write(); // now, in case the computer gives up at the next place
            }
            words.AppendLine().AppendLine("Best for this " + (Phone.Here ? "phone: " : "computer: ") + Advice(slowest[0], slowest[1], slowest[2]).ToString().ToUpperInvariant());
            Write();
            Application.logMessageReceived -= Hear;
            Choices.Empty(Drawer);
            Choices.UseDrawer("");
            QualitySettings.vSyncCount = 1;
            Finished = true;
        }

        void OnDestroy() => Application.logMessageReceived -= Hear;

        void Write()
        {
            var sheet = new StringBuilder(words.ToString()).AppendLine().AppendLine("Problems   " + problems.Count);
            foreach (string problem in problems.Take(ProblemsNamed)) sheet.AppendLine("- " + problem);
            File.WriteAllText(Path.Combine(folder, Report), sheet.ToString());
        }

        /// <summary>The first line of whatever goes wrong, without the name of the person whose folders are in it.</summary>
        void Hear(string what, string where, LogType kind)
        {
            if (kind == LogType.Log || kind == LogType.Warning) return;
            string line = what.Split('\n')[0].Trim();
            foreach (string own in new[] { Environment.UserName, Environment.MachineName })
                if (!string.IsNullOrEmpty(own)) line = line.Replace(own, "...");
            problems.Add(line.Length > ProblemLength ? line.Substring(0, ProblemLength) : line);
        }

        void Keep(Camera eye, string name)
        {
            Texture2D seen = See(eye);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), seen.EncodeToJPG(88));
            Destroy(seen);
        }

        /// <summary>What the camera sees, without the words that lie over it.</summary>
        public static Texture2D See(Camera eye)
        {
            // A sheet has hard edges unless one asks for the smooth ones that the screen gets.
            int smooth = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipe ? Mathf.Max(pipe.msaaSampleCount, 1) : 1;
            var sheet = RenderTexture.GetTemporary(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, smooth);
            eye.targetTexture = sheet;
            eye.Render();
            eye.targetTexture = null;
            RenderTexture.active = sheet;
            var seen = new Texture2D(sheet.width, sheet.height, TextureFormat.RGB24, false);
            seen.ReadPixels(new Rect(0, 0, sheet.width, sheet.height), 0, 0);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(sheet);
            return seen;
        }

        void Computer()
        {
            words.AppendLine("DRAWDOWN " + Application.version + "  " + Application.platform);
            words.AppendLine("System     " + SystemInfo.operatingSystem);
            words.AppendLine("Processor  " + SystemInfo.processorType + ", " + SystemInfo.processorCount + " threads, " + SystemInfo.systemMemorySize + " MB");
            words.AppendLine("Graphics   " + SystemInfo.graphicsDeviceName + ", " + SystemInfo.graphicsMemorySize + " MB, " + SystemInfo.graphicsDeviceType + ", " + SystemInfo.graphicsDeviceVersion);
            words.AppendLine("Picture    " + Screen.width + " x " + Screen.height + (Screen.fullScreen ? ", whole screen" : ", window"));
        }
    }
}
