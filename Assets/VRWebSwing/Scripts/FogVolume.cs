using UnityEngine;

namespace VRWebSwing
{
    // Turns a Cube into a sliced fog volume: its mesh is replaced by stacked horizontal quads filling the same unit box,
    // so the object's Position/Scale still define the volume (Scale Y = fog thickness). Buildings passing through the
    // slices fade out gradually from the top down, which reads as fog without a depth texture.
    // Use with Art/Fog/FogFloor.mat. No collider: touching the fog must not stop the fall.
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class FogVolume : MonoBehaviour
    {
        [Tooltip("Number of stacked slices. More looks smoother but costs one transparent layer of overdraw each (Quest: keep it low).")]
        [Range(2, 16)] public int layers = 6;
        [Tooltip("Total opacity looking straight down through every slice, 0..1. Each slice gets an equal share.")]
        [Range(0, 1)] public float totalOpacity = 0.97f;
        Mesh mesh;

        void OnEnable() => Build();
#if UNITY_EDITOR
        void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this) Build(); };
#endif
        void OnDisable()
        {
            if (mesh) { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
        }

        void Build()
        {
            if (!mesh) mesh = new Mesh { name = "Fog Slices", hideFlags = HideFlags.DontSave };
            mesh.Clear();
            int n = Mathf.Max(2, layers);
            // Equal per-slice alpha so all slices stacked give totalOpacity.
            float alpha = 1 - Mathf.Pow(1 - Mathf.Clamp(totalOpacity, 0, 0.999f), 1f / n);
            var vertices = new Vector3[n * 4];
            var uvs = new Vector2[n * 4];
            var colors = new Color[n * 4];
            var triangles = new int[n * 6];
            for (int i = 0; i < n; ++i)
            {
                // Bottom slice first: viewed from above, the mesh then draws back to front.
                float t = (i + 0.5f) / n, y = t - 0.5f;
                int v = i * 4;
                vertices[v] = new Vector3(-0.5f, y, -0.5f); vertices[v + 1] = new Vector3(-0.5f, y, 0.5f);
                vertices[v + 2] = new Vector3(0.5f, y, 0.5f); vertices[v + 3] = new Vector3(0.5f, y, -0.5f);
                for (int k = 0; k < 4; ++k) { uvs[v + k] = new Vector2(t, 0); colors[v + k] = new Color(1, 1, 1, alpha); }
                int tri = i * 6;
                triangles[tri] = v; triangles[tri + 1] = v + 1; triangles[tri + 2] = v + 2;
                triangles[tri + 3] = v; triangles[tri + 4] = v + 2; triangles[tri + 5] = v + 3;
            }
            mesh.vertices = vertices; mesh.uv = uvs; mesh.colors = colors; mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one);
            GetComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.7f, 0.7f, 0.75f, 0.8f);
            Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
        }
    }
}
