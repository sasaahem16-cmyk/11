using System.Collections.Generic;
using UnityEngine;

namespace MarkStone
{
    public sealed class WorldArt
    {
        public readonly LicensedVisuals Licensed=new LicensedVisuals();
        readonly Dictionary<(Color32,bool), Material> paints = new Dictionary<(Color32,bool), Material>();
        readonly HashSet<Mesh> meshes = new HashSet<Mesh>();
        public static Color Hex(int value) => new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);
        public Material Paint(Color tint, bool gloss = false)
        {
            var key = ((Color32)tint, gloss);
            if (paints.TryGetValue(key, out var found)) return found;
            var shader = Shader.Find("MarkStone/Surface") ?? Shader.Find("Standard");
            var mat = new Material(shader) { color = tint, name = "Mark Stone " + ColorUtility.ToHtmlStringRGB(tint) };
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", gloss ? .48f : .15f);
            paints.Add(key, mat);
            return mat;
        }
        public static Transform Group(string name, Transform parent, Vector3 local)
        {
            var tr = new GameObject(name).transform; tr.SetParent(parent, false); tr.localPosition = local; return tr;
        }
        public Transform Shape(string name, PrimitiveType prim, Transform parent, Vector3 pos, Vector3 scale, Color tint, bool solid = false, bool gloss = false)
        {
            var obj = GameObject.CreatePrimitive(prim); obj.name = name;
            var t = obj.transform; t.SetParent(parent, false); t.localPosition = pos; t.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = Paint(tint, gloss);
            if (!solid && obj.TryGetComponent<Collider>(out var col)) { col.enabled = false; Object.Destroy(col); }
            return t;
        }
        public Transform Box(string name, Transform parent, Vector3 pos, Vector3 scale, Color tint, bool solid = false) =>
            Shape(name, PrimitiveType.Cube, parent, pos, scale, tint, solid);
        public Transform Beam(string name, Transform parent, Vector3 a, Vector3 b, float width, Color tint, bool solid = false)
        {
            var t = Box(name, parent, (a + b) * .5f, new Vector3(width, width, (b - a).magnitude), tint, solid);
            t.localRotation = Quaternion.LookRotation(b - a, Mathf.Abs(Vector3.Dot((b - a).normalized, Vector3.up)) > .99f ? Vector3.forward : Vector3.up);
            return t;
        }
        public void Label(string text, Transform parent, Vector3 local, float width, Color tint, float yaw = 180)
        {
            var tr = Group("Sign: " + text, parent, local); tr.localRotation = Quaternion.Euler(0, yaw, 0);
            var m = tr.gameObject.AddComponent<TextMesh>();if(tr.TryGetComponent<MeshRenderer>(out var labelRenderer))labelRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; m.text = text; m.anchor = TextAnchor.MiddleCenter;
            m.fontSize = 64; m.characterSize = width / Mathf.Max(5, text.Length) / 3.7f; m.color = tint;
        }
        public void Surface(string name, Transform parent, float[,] h, Color[,] colors, float spacing, float half, int groundStyle=0)
        {
            int n = h.GetLength(0), w = h.GetLength(1); var vertices = new Vector3[n * w];
            var indices = new int[(n - 1) * (w - 1) * 6]; var uv = new Vector2[n * w]; var shades = new Color[n * w];
            int k = 0;
            for (int z = 0; z < n; z++) for (int x = 0; x < w; x++)
            {
                int i = z * w + x; vertices[i] = new Vector3(x * spacing - half, h[z, x], z * spacing - half);
                uv[i] = new Vector2(x * .2f, z * .2f); shades[i] = colors[z, x];
                if (x == w - 1 || z == n - 1) continue;
                indices[k++] = i; indices[k++] = i + w; indices[k++] = i + 1;
                indices[k++] = i + 1; indices[k++] = i + w; indices[k++] = i + w + 1;
            }
            var t = Group(name, parent, Vector3.zero);
            var mesh = new Mesh { name = "Campaign terrain", vertices = vertices, triangles = indices, uv = uv, colors = shades };
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); meshes.Add(mesh);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var terrainMat = new Material(Shader.Find("MarkStone/Terrain Vertex") ?? Shader.Find("Standard"));
            if(terrainMat.HasProperty("_GroundStyle"))terrainMat.SetFloat("_GroundStyle",groundStyle);
            var terrainRenderer=t.gameObject.AddComponent<MeshRenderer>();terrainRenderer.sharedMaterial=terrainMat;terrainRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            t.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            t.gameObject.AddComponent<OwnedTerrain>().Configure(mesh, terrainMat);
        }
        public void Release()
        {
            foreach (var mat in paints.Values) if (mat) Object.Destroy(mat);
            paints.Clear(); meshes.Clear();Licensed.Release();
        }
    }
    public sealed class OwnedTerrain : MonoBehaviour
    {
        Mesh mesh; Material material;
        public void Configure(Mesh m, Material mat) { mesh = m; material = mat; }
        void OnDestroy() { if (mesh) Destroy(mesh); if (material) Destroy(material); }
    }
}
