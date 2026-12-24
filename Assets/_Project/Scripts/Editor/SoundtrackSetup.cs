using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>The music and the sound of the country round the street. Cut in ArtSource/Sound/country_sounds.py.</summary>
    static class SoundtrackSetup
    {
        static readonly string[] Calls = { "Owl1", "Owl2", "Owl3", "Owl4", "Twig1", "Twig2", "Twig3", "Twig1", "Twig2" };

        public static void Add(Transform parent, GameObject wren)
        {
            var crossing = UnityEngine.Object.FindFirstObjectByType<Crossing>();
            var it = UnityEngine.Object.FindFirstObjectByType<Lamplighter>();

            var score = new GameObject("Score").AddComponent<Score>();
            score.transform.SetParent(parent, false);
            var parts = Enum.GetNames(typeof(Score.Part)).Select(name => Everywhere(name, score.transform, "Music/" + name, 10)).ToArray();
            score.Configure(parts, crossing, it);

            var nature = new GameObject("Nature").AddComponent<Nature>();
            nature.transform.SetParent(parent, false);
            var beds = Enum.GetNames(typeof(Nature.Bed)).Select(name => Everywhere(name, nature.transform, "Nature/" + name, 60)).ToArray();
            foreach (var bed in beds) bed.playOnAwake = true;
            var walls = beds.Select(bed => bed.gameObject.AddComponent<AudioLowPassFilter>()).ToArray();
            var call = RecorderSetup.Source("Somewhere in the trees", nature.transform, 9f, 90f, 0.8f);
            RecorderSetup.Wire(nature, ("call", call), ("wren", wren.transform), ("crossing", crossing), ("it", it));
            Fill(nature, "beds", beds);
            Fill(nature, "walls", walls);
            Fill(nature, "calls", Calls.Select(name => Clip("Nature/" + name)).ToArray());
            Fill(nature, "loons", Enumerable.Range(1, 3).Select(i => Clip("Nature/Loon" + i)).ToArray());
        }

        static AudioSource Everywhere(string name, Transform parent, string clip, int priority)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.clip = Clip(clip);
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.priority = priority;
            source.volume = 0f;
            return source;
        }

        static void Fill(UnityEngine.Object on, string field, UnityEngine.Object[] with)
        {
            var data = new SerializedObject(on);
            var list = data.FindProperty(field);
            list.arraySize = with.Length;
            for (int i = 0; i < with.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = with[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Long pieces stay packed in memory: unpacked, the music alone would take 90 MB.</summary>
        static AudioClip Clip(string name)
        {
            string path = "Assets/_Project/Audio/" + name + ".ogg";
            var importer = (AudioImporter)AssetImporter.GetAtPath(path) ?? throw new System.IO.FileNotFoundException(path);
            var how = importer.defaultSampleSettings;
            if (how.loadType != AudioClipLoadType.CompressedInMemory || how.compressionFormat != AudioCompressionFormat.Vorbis)
            {
                how.loadType = AudioClipLoadType.CompressedInMemory;
                how.compressionFormat = AudioCompressionFormat.Vorbis;
                how.quality = 0.7f;
                how.preloadAudioData = true;
                importer.defaultSampleSettings = how;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
