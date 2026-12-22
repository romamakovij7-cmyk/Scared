using UnityEngine;

/// <summary>
/// Creates narrow, soft-edged underwater light shafts as world-space ribbon meshes.
/// Attach to the camera. Assign the water surface transform and a material using
/// Custom/UnderwaterSoftGodRayURP. This never creates a screen overlay and never
/// changes or replaces the pool water renderer/material.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class UnderwaterSoftGodRays : MonoBehaviour
{
    [Header("Water surface")]
    [Tooltip("Transform at the water surface. Its local Y axis should point upward.")]
    public Transform waterSurface;
    [Tooltip("Pool width and length in the water surface local X/Z axes.")]
    public Vector2 poolSize = new Vector2(12f, 12f);
    [Min(0.5f)] public float rayDepth = 4f;

    [Header("Light shafts")]
    public Material rayMaterial;
    [Range(3, 12)] public int rayCount = 7;
    [Range(0.08f, 0.65f)] public float topWidth = 0.22f;
    [Range(0.25f, 1.5f)] public float bottomWidth = 0.85f;
    [Range(0.05f, 0.6f)] public float intensity = 0.22f;
    [Range(0f, 0.8f)] public float drift = 0.16f;
    public bool onlyWhenCameraIsUnderwater = true;

    Camera targetCamera;
    Transform generatedRoot;
    Material runtimeMaterial;
    bool built;

    void OnEnable()
    {
        targetCamera = GetComponent<Camera>();
        Rebuild();
    }

    void OnDisable() => Cleanup();

    void OnValidate()
    {
        if (!isActiveAndEnabled) return;
        targetCamera = GetComponent<Camera>();
        Rebuild();
    }

    void LateUpdate()
    {
        if (!built) Rebuild();
        UpdateVisibility();
    }

    [ContextMenu("Rebuild Light Shafts")]
    public void Rebuild()
    {
        Cleanup();
        if (waterSurface == null || rayMaterial == null || targetCamera == null) return;

        generatedRoot = new GameObject("Generated Soft Underwater Rays").transform;
        generatedRoot.SetParent(waterSurface, false);
        generatedRoot.localPosition = Vector3.zero;
        generatedRoot.localRotation = Quaternion.identity;
        generatedRoot.localScale = Vector3.one;

        runtimeMaterial = new Material(rayMaterial);
        runtimeMaterial.name = "Runtime Soft Underwater Ray Material";
        if (runtimeMaterial.HasProperty("_Intensity"))
            runtimeMaterial.SetFloat("_Intensity", intensity);

        System.Random random = new System.Random(8421);
        for (int i = 0; i < rayCount; i++)
        {
            float x = Mathf.Lerp(-poolSize.x * 0.42f, poolSize.x * 0.42f, (float)random.NextDouble());
            float z = Mathf.Lerp(-poolSize.y * 0.42f, poolSize.y * 0.42f, (float)random.NextDouble());
            float angle = Mathf.Lerp(-22f, 22f, (float)random.NextDouble());
            float widthFactor = Mathf.Lerp(0.72f, 1.25f, (float)random.NextDouble());
            CreateRibbon(i, new Vector3(x, 0f, z), angle, widthFactor, false);
            CreateRibbon(i, new Vector3(x, 0f, z), angle + 90f, widthFactor, true);
        }

        built = true;
        UpdateVisibility();
    }

    void CreateRibbon(int index, Vector3 localOrigin, float angle, float widthFactor, bool crossed)
    {
        GameObject go = new GameObject("Soft Light Shaft " + index + (crossed ? " Cross" : ""));
        go.transform.SetParent(generatedRoot, false);
        go.transform.localPosition = localOrigin;
        go.transform.localRotation = Quaternion.Euler(0f, angle, 0f);

        // Slightly curved ribbon with narrow source at the surface and a wider,
        // diffuse footprint deeper in the pool.
        float wTop = topWidth * widthFactor;
        float wBottom = bottomWidth * widthFactor;
        float zBend = drift * (crossed ? -1f : 1f) * widthFactor;

        Vector3[] vertices = new Vector3[8];
        Vector2[] uv = new Vector2[8];
        for (int row = 0; row < 4; row++)
        {
            float t = row / 3f;
            float width = Mathf.Lerp(wTop, wBottom, t) * 0.5f;
            float y = -rayDepth * t;
            float bend = Mathf.Sin(t * 1.4f) * zBend;
            vertices[row * 2] = new Vector3(-width, y, bend);
            vertices[row * 2 + 1] = new Vector3(width, y, bend);
            uv[row * 2] = new Vector2(0f, t);
            uv[row * 2 + 1] = new Vector2(1f, t);
        }

        int[] triangles = new int[18];
        int ti = 0;
        for (int row = 0; row < 3; row++)
        {
            int a = row * 2;
            triangles[ti++] = a;
            triangles[ti++] = a + 2;
            triangles[ti++] = a + 1;
            triangles[ti++] = a + 1;
            triangles[ti++] = a + 2;
            triangles[ti++] = a + 3;
        }

        Mesh mesh = new Mesh();
        mesh.name = "Soft Curved Light Ribbon";
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();

        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = runtimeMaterial;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
    }

    void UpdateVisibility()
    {
        if (generatedRoot == null || targetCamera == null || waterSurface == null) return;

        // Use the actual water plane orientation, not world Y.
        Vector3 cameraLocal = waterSurface.InverseTransformPoint(targetCamera.transform.position);
        bool isUnderwater = cameraLocal.y < 0f;
        generatedRoot.gameObject.SetActive(!onlyWhenCameraIsUnderwater || isUnderwater);
    }

    void Cleanup()
    {
        built = false;
        if (generatedRoot != null)
        {
            if (Application.isPlaying) Destroy(generatedRoot.gameObject);
            else DestroyImmediate(generatedRoot.gameObject);
        }
        generatedRoot = null;

        if (runtimeMaterial != null)
        {
            if (Application.isPlaying) Destroy(runtimeMaterial);
            else DestroyImmediate(runtimeMaterial);
        }
        runtimeMaterial = null;
    }
}
