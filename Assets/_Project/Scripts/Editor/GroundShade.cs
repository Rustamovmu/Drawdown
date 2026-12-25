using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown.EditorTools
{
    /// <summary>A patch of soft shade on the ground under something, so that it stands there instead of floating.</summary>
    static class GroundShade
    {
        const string MeshPath = "Assets/_Project/Art/PellLake/Shade.asset";

        public static void Under(Transform thing, Vector2 size, float dark, Town town)
        {
            var patch = new GameObject("Shade", typeof(MeshFilter), typeof(MeshRenderer));
            patch.transform.SetParent(thing, false);
            patch.transform.localPosition = Vector3.up * 0.012f;
            patch.transform.localScale = new Vector3(size.x, 1f, size.y);
            patch.GetComponent<MeshFilter>().sharedMesh = Patch();
            var part = patch.GetComponent<MeshRenderer>();
            var material = PellLakeArt.LoadOrCreate("Shade " + Mathf.RoundToInt(dark * 100f) + (town == Town.Both ? " in both towns" : town == Town.LowTown ? " in Low Town" : ""), Shader.Find("Drawdown/Shade"));
            material.SetColor("_Tint", new Color(0.015f, 0.014f, 0.018f, dark));
            material.SetFloat("_World", (float)town);
            EditorUtility.SetDirty(material);
            part.sharedMaterial = material;
            part.shadowCastingMode = ShadowCastingMode.Off;
            part.receiveShadows = false;
        }

        static Mesh Patch()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (mesh != null) return mesh;
            mesh = new Mesh { name = "Shade" };
            mesh.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh, MeshPath);
            return mesh;
        }
    }
}
