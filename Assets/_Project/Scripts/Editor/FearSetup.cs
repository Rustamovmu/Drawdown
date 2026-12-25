using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>The town's stone by the water, the voices of those who stayed in Old Pell, and whoever decides when Wren has to be afraid.</summary>
    static class FearSetup
    {
        const string StoneName = "The town's stone";
        const float MurmurAt = 420f;                                        // hertz: what is left of a voice under water
        const float FirstRow = -0.012f, RowApart = 0.060f, LetterTall = 0.039f, RowWide = 0.62f, Off = 0.004f;
        const int RowsBelowEachOther = 8;
        static readonly float[] Columns = { -0.44f, 0.27f };                // metres from the middle of the face
        // As story_props.py has cut it.
        static readonly Vector3 Face = new Vector3(-0.02f, 0.56f, 0.20f);
        const float Leans = 33f;

        /// <summary>At the top of the boat ramp, with its face to the town.</summary>
        public static void Stone(Transform parent, float x, float z)
        {
            Physics.SyncTransforms();
            if (!Physics.Raycast(new Vector3(x, 12f, z), Vector3.down, out RaycastHit ground, 40f)) throw new System.InvalidOperationException("There is no ground for the stone");
            GameObject it = ChapterSetup.Model("Memorial", parent, Town.PellLake);
            it.name = StoneName;
            Object.DestroyImmediate(it.GetComponent<BoxCollider>());
            var shape = it.GetComponentInChildren<MeshFilter>();
            var solid = shape.gameObject.AddComponent<MeshCollider>();
            solid.sharedMesh = shape.sharedMesh;
            it.transform.SetPositionAndRotation(ground.point + Vector3.up * 0.015f, Quaternion.Euler(0f, 136f, 0f));
            it.AddComponent<Usable>();

            var chalk = PellLakeArt.MaterialAt("Assets/_Project/Art/Story/Chalk.mat", Shader.Find("Drawdown/Lifelike"));
            chalk.SetColor("_Tint", new Color(0.86f, 0.85f, 0.80f));
            chalk.SetFloat("_Smoothness", 0.02f);
            chalk.SetFloat("_World", (float)Town.PellLake);
            EditorUtility.SetDirty(chalk);
            var lean = Quaternion.Euler(-Leans, 0f, 0f);
            Vector3 outwards = lean * Vector3.forward, up = lean * Vector3.up;
            var rows = new ChalkWriting[Columns.Length * RowsBelowEachOther];
            for (int i = 0; i < rows.Length; i++)
            {
                var row = new GameObject("Name " + (i + 1)).AddComponent<ChalkWriting>();
                row.transform.SetParent(it.transform, false);
                row.transform.localRotation = Quaternion.LookRotation(-outwards, up); // it is read from the front
                float hand = Mathf.Sin(i * 12.9f);                                    // nobody writes sixteen names quite straight
                row.transform.localPosition = Face + outwards * Off - up * (FirstRow + RowApart * (i % RowsBelowEachOther) + 0.004f * hand) + Vector3.left * (Columns[i / RowsBelowEachOther] + 0.012f * Mathf.Sin(i * 7.7f));
                row.transform.localRotation *= Quaternion.Euler(0f, 0f, 1.1f * hand);
                rows[i] = row;
                row.Size(RowWide, LetterTall);
                row.GetComponent<MeshRenderer>().sharedMaterial = chalk;
            }
            RecorderSetup.Wire(it.AddComponent<Memorial>(), ("hand", it.GetComponent<Usable>()), ("rows", rows),
                ("chalk", RecorderSetup.Source("Her chalk", it.transform, 1.5f, 14f, 0.8f)), ("strokes", new[] { RecorderSetup.Sound("Fear/Chalk1"), RecorderSetup.Sound("Fear/Chalk2") }));
        }

        /// <summary>Where those who follow her can walk in today's town. Low Town has a map of its own, so this one belongs to Pell Lake.</summary>
        public static void Streets(Transform parent, GameObject wren)
        {
            wren.SetActive(false); // she is not a wall
            var maps = new List<Behaviour>();
            var taken = new HashSet<string>();
            foreach (Bounds ground in Grounds())
            {
                bool town = ground.Contains(Middle.center);
                string name = town ? "Streets" : Land.Plots.OrderBy(p => (p.Centre - new Vector2(ground.center.x, ground.center.z)).sqrMagnitude).First().Name;
                string file = name.Replace(" ", "");
                while (!taken.Add(file)) file += "_2";
                var map = LamplighterSetup.DrawMap(parent, ground, "Assets/_Project/Scenes/" + file + "_NavMesh.asset", Footpath.Streets, 1 << Townsperson.Layer, true);
                map.name = "Where one can walk " + (town ? "in town" : "by the " + name);
                maps.Add(map);
            }
            wren.SetActive(true);
            parent.GetComponent<BelongsTo>().minds = maps.ToArray();
        }

        static readonly Bounds Middle = new Bounds(new Vector3(4f, 0f, -110f), new Vector3(196f, 44f, 470f));
        const float Yard = 12f;

        /// <summary>The town, and out in the country a yard round every building with a door in it. Two that touch are one.</summary>
        static List<Bounds> Grounds()
        {
            var club = Land.Plot.Named("Gun club"); // out there everything can be called, and has to find its way round the benches
            var all = new List<Bounds> { Middle, new Bounds(new Vector3(club.Centre.x, club.Height, club.Centre.y), new Vector3(club.Half.x * 2f, 44f, club.Half.y * 2f)) };
            foreach (Door door in Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(d => d.transform.position.x).ThenBy(d => d.transform.position.z))
            {
                var yard = new Bounds(door.transform.position, new Vector3(Yard, 5f, Yard) * 2f);
                int other;
                while ((other = all.FindIndex(yard.Intersects)) >= 0)
                {
                    yard.Encapsulate(all[other]);
                    all.RemoveAt(other);
                }
                all.Add(yard);
            }
            return all;
        }

        /// <summary>Apart from the bodies, because the mud takes those. Low Town has its houses on the same spots, so they are only here.</summary>
        public static void Voices(Transform parent, GameObject wren)
        {
            var roll = new GameObject("Those who stayed").AddComponent<Roll>();
            RecorderSetup.Wire(roll, ("recorder", Object.FindFirstObjectByType<TapeRecorder>()));
            RecorderSetup.Wire(Object.FindFirstObjectByType<Memorial>(), ("roll", roll));
            RecorderSetup.Wire(Object.FindFirstObjectByType<TapeHud>(), ("roll", roll));
            var mortals = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m is IMortal).ToArray();
            var minds = new List<Behaviour>();
            foreach (Lost one in Lost.All)
            {
                var body = mortals.Single(m => m.name == one.Key);
                var murmur = RecorderSetup.Source("The voice of " + one.Key, parent, 2.5f, 24f, 0.9f);
                murmur.transform.position = body.transform.position;
                murmur.pitch = 0.95f;
                murmur.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = MurmurAt;
                var last = murmur.gameObject.AddComponent<LastWords>();
                minds.Add(last);
                RecorderSetup.Wire(last, ("mortal", body), ("wren", wren.transform), ("roll", roll), ("words", RecorderSetup.Cue(one.Cue, "A VOICE", 14f, "Lost/" + one.Cue)), ("murmur", murmur));
            }
            parent.GetComponent<BelongsTo>().minds = minds.ToArray();
        }

        public static void Add(GameObject wren)
        {
            var root = new GameObject("Fear").transform;
            var crossing = Object.FindFirstObjectByType<Crossing>();
            var eyes = Camera.main.transform;

            var stalker = new GameObject("Steps behind her").AddComponent<Stalker>();
            stalker.transform.SetParent(root, false);
            var hers = (SoundCue)new SerializedObject(wren.GetComponentInChildren<Footsteps>()).FindProperty("steps").objectReferenceValue;
            var its = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/_Project/Audio/Recordings/DrownedStep.asset");
            RecorderSetup.Wire(stalker, ("wren", wren.transform), ("eyes", eyes), ("hers", hers), ("its", its), ("feet", RecorderSetup.Source("Feet", stalker.transform, 2.5f, 26f, 0.55f)));

            var director = new GameObject("The director").AddComponent<Director>();
            director.transform.SetParent(root, false);
            RecorderSetup.Wire(director, ("wren", wren.transform), ("eyes", eyes), ("stalker", stalker), ("crossing", crossing),
                ("visitors", Object.FindObjectsByType<Drowned>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(d => !d.gameObject.activeSelf).OrderBy(d => d.name).ToArray()));

            var radio = new GameObject("The radio at her belt").AddComponent<Static>();
            radio.transform.SetParent(root, false);
            RecorderSetup.Wire(radio, ("wren", wren.transform), ("hiss", ChapterSetup.Everywhere(radio.transform, "Hiss", "Fear/Static", 0f)), ("whispers", ChapterSetup.Everywhere(radio.transform, "Whispers", "Fear/Whispers", 0f)));
        }
    }
}
