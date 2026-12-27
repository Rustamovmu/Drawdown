using UnityEngine;

namespace Drawdown
{
    /// <summary>Sheet metal that keeps the shape of what it has run into. Every car gets a skin of its own with its first dent.</summary>
    public class Dents : MonoBehaviour
    {
        /// <summary>Metres that no part of the skin is ever pushed in beyond, or it would come out on the other side.</summary>
        public const float Deepest = 0.36f;
        const float Crumples = 0.35f, Creases = 7f;     // how uneven a dent is, and how close together its folds are
        const float FromTheSide = 0.6f;                 // and no deeper than so much of that where somebody sits behind the door
        const float Buckles = 0.62f, Hood = 1.35f, HoodWide = 1.05f, HoodHigh = 0.62f; // how far a lid rises for what is pushed in, how long and how wide it is, and how high above the bumper

        [SerializeField] MeshFilter[] skins = new MeshFilter[0];

        Mesh[] own;
        Vector3[][] smooth, shining;                    // the way it left the works

        public void Configure(params MeshFilter[] these) => skins = these;

        /// <summary>Something has pushed it in here.</summary>
        /// <param name="into">Which way, in the world.</param>
        /// <param name="wide">How far round that it can still be seen.</param>
        public void Push(Vector3 at, Vector3 into, float deep, float wide)
        {
            Own();
            for (int s = 0; s < skins.Length; s++)
            {
                if (own[s] == null) continue;
                Transform skin = skins[s].transform;
                Vector3 there = skin.InverseTransformPoint(at), way = skin.InverseTransformVector(into.normalized);
                float metre = way.magnitude, reach = wide * metre, depth = deep * metre, most = Deepest * metre * Mathf.Lerp(1f, FromTheSide, Mathf.Abs(Vector3.Dot(into.normalized, transform.right)));
                way /= metre;
                Vector3 up = skin.InverseTransformDirection(transform.up);
                bool lid = s == 0 && Mathf.Abs(Vector3.Dot(into.normalized, transform.forward)) > 0.7f;
                if (own[s].bounds.SqrDistance(there) > reach * reach) continue;
                Vector3[] points = own[s].vertices, normals = own[s].normals;
                bool touched = false;
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 off = points[i] - there;
                    if (lid && normals.Length == points.Length && Vector3.Dot(shining[s][i], up) > 0.6f)
                    {
                        float behind = Vector3.Dot(off, way) / (Hood * metre), high = Vector3.Dot(off, up) / metre, beside = Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(off, way), up).magnitude / (HoodWide * metre);
                        if (behind > 0f && behind < 1f && beside < 1f && high < HoodHigh)
                        {
                            float rises = depth * Buckles * (1f - beside * beside) * (0.75f + 0.5f * Mathf.PerlinNoise(points[i].x * 2.4f / metre + 13f, points[i].z * 2.4f / metre + 29f));
                            points[i] = smooth[s][i] + Vector3.ClampMagnitude(points[i] + up * (rises * Mathf.Sin(behind * Mathf.PI)) - smooth[s][i], most);
                            normals[i] = (normals[i] - way * (rises * Mathf.Cos(behind * Mathf.PI) * Mathf.PI / (Hood * metre))).normalized;
                            touched = true;
                        }
                    }
                    // What lies behind the place is pushed as well, but not what lies far behind it.
                    float away = Mathf.Sqrt(Vector3.ProjectOnPlane(off, way).sqrMagnitude + Mathf.Pow(Mathf.Max(0f, Vector3.Dot(off, way)) * 0.8f, 2f));
                    if (away >= reach) continue;
                    float near = 1f - away / reach, share = near * near * (3f - 2f * near);
                    float fold = 1f - Crumples * Mathf.PerlinNoise(points[i].x * Creases / metre + 31f, (points[i].y + points[i].z) * Creases / metre + 57f);
                    Vector3 moved = points[i] + way * (depth * share * fold) - smooth[s][i];
                    points[i] = smooth[s][i] + Vector3.ClampMagnitude(moved, most);
                    if (normals.Length == points.Length)
                    {
                        // Where the push grows weaker, the sheet leans over.
                        float steep = -6f * near * (1f - near) / reach * depth;
                        Vector3 aside = Vector3.ProjectOnPlane(off, way).normalized;
                        normals[i] = (normals[i] - aside * (steep * Vector3.Dot(way, normals[i]))).normalized;
                    }
                    touched = true;
                }
                if (!touched) continue;
                own[s].vertices = points;
                if (normals.Length == points.Length) own[s].normals = normals;
            }
        }

        public void Straighten()
        {
            if (own == null) return;
            for (int s = 0; s < skins.Length; s++)
            {
                if (own[s] == null) continue;
                own[s].vertices = smooth[s];
                own[s].normals = shining[s];
            }
        }

        void Own()
        {
            if (own != null) return;
            own = new Mesh[skins.Length];
            smooth = new Vector3[skins.Length][];
            shining = new Vector3[skins.Length][];
            for (int s = 0; s < skins.Length; s++)
            {
                if (skins[s] == null || skins[s].sharedMesh == null || !skins[s].sharedMesh.isReadable) continue;
                own[s] = Instantiate(skins[s].sharedMesh);
                own[s].MarkDynamic();
                smooth[s] = own[s].vertices;
                shining[s] = own[s].normals;
                skins[s].sharedMesh = own[s];
            }
        }

        void OnDestroy()
        {
            if (own == null) return;
            foreach (Mesh one in own) if (one != null) Destroy(one);
        }
    }
}
