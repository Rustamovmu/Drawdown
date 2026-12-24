using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>Wren's handwriting again, this time with chalk and on something solid.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ChalkWriting : MonoBehaviour
    {
        const float Pen = 0.62f, Rough = 0.34f;
        const int Passes = 3; // nobody gets chalk to hold on stone with one stroke

        [SerializeField] Vector2 size = new Vector2(0.5f, 0.05f);

        string words = "";
        int letters = int.MaxValue;
        Mesh mesh;

        public string Words
        {
            get => words;
            set
            {
                if (words == value) return;
                words = value;
                Draw();
            }
        }

        /// <summary>How many of them are there already.</summary>
        public int Letters
        {
            get => letters;
            set
            {
                if (letters == value) return;
                bool changes = Mathf.Min(letters, words.Length) != Mathf.Min(value, words.Length);
                letters = value;
                if (changes) Draw();
            }
        }

        /// <summary>What is covered, in metres, seen from the middle of the row.</summary>
        public Bounds Bounds => mesh == null ? new Bounds() : mesh.bounds;

        public void Size(float metresWide, float metresTall) => size = new Vector2(metresWide, metresTall);

        void OnDestroy()
        {
            if (mesh != null) DestroyImmediate(mesh);
        }

        void Draw()
        {
            if (mesh == null)
            {
                mesh = new Mesh { name = "Chalk", hideFlags = HideFlags.DontSave };
                GetComponent<MeshFilter>().sharedMesh = mesh;
            }
            float unit = size.y / HandAlphabet.LetterHeight;
            var box = new Rect(-size * 0.5f, size);
            using var strokes = new VertexHelper();
            for (int i = 0; i < Passes; i++)
            {
                Vector2 beside = i == 0 ? Vector2.zero : new Vector2(i == 1 ? Rough : -Rough, i == 1 ? -Rough * 0.6f : Rough * 0.7f) * unit;
                HandLettering.Put(strokes, words, new Rect(box.position + beside, box.size), 0f, Pen, Color.white, letters, i * 31);
            }
            strokes.FillMesh(mesh);
            mesh.RecalculateBounds();
        }
    }
}
