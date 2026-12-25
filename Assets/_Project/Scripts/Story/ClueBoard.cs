using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Fact = Drawdown.Story.Fact;

namespace Drawdown
{
    /// <summary>Gus pins up what they know. What hangs there is what Wren has found out, and one card for every voice she has listened to.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ClueBoard : MonoBehaviour
    {
        /// <summary>One card: where it hangs, in metres from the lower left corner of the board, and where it is on the sheet with all of them.</summary>
        [Serializable]
        public class Card
        {
            public string name;
            public float x, y, wide, high, lean, u0, v0, u1, v1;
        }

        [Serializable] public class Cards { public Card[] cards = new Card[0]; }

        const float Lifts = 0.0012f; // one card on top of the other

        static readonly (string card, Fact since)[] Since =
        {
            ("map", 0), ("question", 0), ("crewe", Fact.ToldAda), ("notice", Fact.MetGus), ("early", Fact.MetGus), ("water", Fact.HeardTheWater), ("siren", Fact.CreweLeft),
            ("page", Fact.ShowedGus), ("count", Fact.ShowedGus), ("photograph", Fact.ShowedGus), ("same", Fact.ShowedGus), ("nell", Fact.ShowedGus),
            ("echo", Fact.HeardTheEcho), ("birds", Fact.HeardTheBirds), ("tenant", Fact.MetTheTenant), ("pack", Fact.HeardThePack)
        };

        [SerializeField] Card[] cards = new Card[0];
        [SerializeField] float width = 2.7f;

        readonly HashSet<string> shown = new HashSet<string>();
        Mesh mesh;

        public bool Shows(string card) => shown.Contains(card);
        public Vector3 Where(string card) => transform.TransformPoint(Middle(cards.First(c => c.name == card), 0f));

        /// <summary>How wide this camera has to look to have all of it in the picture, whatever shape the screen has.</summary>
        public float Fits(Camera through, Vector3 from)
        {
            float away = Vector3.Dot(from - transform.position, transform.forward), half = Mathf.Max(0.78f, width * 0.53f / through.aspect);
            return 2f * Mathf.Atan(half / away) * Mathf.Rad2Deg;
        }

        public void Configure(Card[] all, float wide)
        {
            cards = all;
            width = wide;
        }

        /// <summary>Pins up what is known by now.</summary>
        public void Show(Fact happened, IReadOnlyList<string> voices)
        {
            var wanted = new HashSet<string>(voices.Select(v => Lost.Of(v)?.Cue ?? v));
            foreach (var (card, since) in Since) if ((happened & since) == since) wanted.Add(card);
            wanted.IntersectWith(cards.Select(c => c.name));
            if (mesh != null && wanted.SetEquals(shown)) return;
            shown.Clear();
            shown.UnionWith(wanted);
            Hang();
        }

        void Hang()
        {
            var places = new List<Vector3>();
            var parts = new List<Vector2>();
            var corners = new List<int>();
            for (int i = 0; i < cards.Length; i++)
            {
                Card card = cards[i];
                if (!shown.Contains(card.name)) continue;
                Vector3 middle = Middle(card, i * Lifts);
                Quaternion lean = Quaternion.Euler(0f, 0f, -card.lean); // seen from the room, the board's left is on its right
                int first = places.Count;
                foreach (var (across, up) in new[] { (-1f, -1f), (-1f, 1f), (1f, 1f), (1f, -1f) })
                {
                    places.Add(middle + lean * new Vector3(-across * card.wide * 0.5f, up * card.high * 0.5f, 0f));
                    parts.Add(new Vector2(across < 0f ? card.u0 : card.u1, up < 0f ? card.v0 : card.v1));
                }
                corners.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            if (mesh == null) mesh = new Mesh { name = "What is pinned up" };
            mesh.Clear();
            mesh.SetVertices(places);
            mesh.SetUVs(0, parts);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        Vector3 Middle(Card card, float lift) => new Vector3(width * 0.5f - card.x, card.y, lift);

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
