using UnityEngine;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class TeardownVoxelBlock : MonoBehaviour
{
    [HideInInspector] public Vector3Int gridCoord;
    [HideInInspector] public Color blockColor = Color.white;
    [HideInInspector] public float heat;
    [HideInInspector] public bool canBreak = true;
    [HideInInspector] public bool destructibilityInitialized;
    [HideInInspector] public bool detached;
}




public class TeardownVoxelMapGenerator : MonoBehaviour
{
    [Header("Велика карта")]
    [Min(40)] public int mapWidth = 140;
    [Min(40)] public int mapDepth = 140;
    [Min(1)] public int floorThickness = 2;
    [Min(6)] public int wallHeight = 16;

    [Header("Розмір вокселів")]
    [Range(0.15f, 1.0f)] public float voxelSize = 0.25f;
    [Range(0.92f, 1.0f)] public float voxelFillRatio = 0.99f;
    [Min(10000)] public int maxVoxelsPerMap = 220000;

    public LayerMask targetLayerMask = ~0;

    [Header("Яскраві кольори карти")]
    public Color asphaltDark = new Color(0.16f, 0.18f, 0.22f);
    public Color asphaltLight = new Color(0.24f, 0.27f, 0.32f);
    public Color sidewalkColor = new Color(0.70f, 0.68f, 0.64f);
    public Color curbYellow = new Color(0.98f, 0.78f, 0.12f);
    public Color roadStripeWhite = new Color(0.95f, 0.96f, 0.98f);

    public Color brickRed = new Color(0.82f, 0.24f, 0.18f);
    public Color brickDark = new Color(0.55f, 0.16f, 0.14f);
    public Color concreteLight = new Color(0.84f, 0.82f, 0.78f);
    public Color glassCyan = new Color(0.18f, 0.76f, 0.96f);
    public Color steelDark = new Color(0.20f, 0.23f, 0.28f);

    public Color containerBlue = new Color(0.12f, 0.52f, 0.92f);
    public Color containerEmerald = new Color(0.14f, 0.78f, 0.46f);
    public Color crateGold = new Color(0.95f, 0.68f, 0.14f);
    public Color hazardOrange = new Color(1.00f, 0.42f, 0.08f);
    public Color barrelCrimson = new Color(0.92f, 0.14f, 0.22f);
    public Color towerViolet = new Color(0.64f, 0.24f, 0.92f);

    [Header("Генерація")]
    public bool generateOnStart = true;
    public bool clearPreviousOnGenerate = true;

    private Material sharedVoxelMaterial;
    private readonly List<GameObject> spawnedBlocks = new List<GameObject>();
    private readonly Dictionary<Color, MaterialPropertyBlock> propBlocksByColor = new Dictionary<Color, MaterialPropertyBlock>();
    private readonly HashSet<Vector3Int> occupiedCoords = new HashSet<Vector3Int>();

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int PlainColorId = Shader.PropertyToID("Color");

    void Start()
    {
        if (generateOnStart)
        {
            GenerateMap();
        }
    }

    [ContextMenu("Generate Large Colorful Map")]
    public void GenerateMap()
    {
        if (clearPreviousOnGenerate)
        {
            ClearMap();
        }

        occupiedCoords.Clear();
        EnsureSharedMaterial();

        float size = voxelSize;
        int w = Mathf.Max(40, mapWidth);
        int d = Mathf.Max(40, mapDepth);
        int baseY = Mathf.Max(1, floorThickness);
        int hWall = Mathf.Max(6, wallHeight);

        int layer = GetFirstLayerFromMask(targetLayerMask);
        int roadX = w / 2;
        int roadZ = d / 2;
        int roadHalf = Mathf.Max(5, w / 20);

        // 1. Велика дорога, тротуари, жовті бордюри та розмітка
        for (int x = 0; x < w; x++)
        {
            for (int z = 0; z < d; z++)
            {
                if (spawnedBlocks.Count >= maxVoxelsPerMap) break;

                bool onRoadX = Mathf.Abs(x - roadX) <= roadHalf;
                bool onRoadZ = Mathf.Abs(z - roadZ) <= roadHalf;
                bool onRoad = onRoadX || onRoadZ;

                bool onCurb = !onRoad &&
                    (Mathf.Abs(x - roadX) == roadHalf + 1 || Mathf.Abs(z - roadZ) == roadHalf + 1);

                bool yellowCenter = (onRoadX && x == roadX && z % 5 < 3 && !onRoadZ) ||
                                    (onRoadZ && z == roadZ && x % 5 < 3 && !onRoadX);

                bool whiteLane = (onRoadX && Mathf.Abs(x - roadX) == roadHalf - 2 && z % 6 < 2) ||
                                 (onRoadZ && Mathf.Abs(z - roadZ) == roadHalf - 2 && x % 6 < 2);

                Color topCol;
                if (yellowCenter) topCol = curbYellow;
                else if (whiteLane) topCol = roadStripeWhite;
                else if (onRoad) topCol = ((x + z) % 3 == 0) ? asphaltLight : asphaltDark;
                else if (onCurb) topCol = curbYellow;
                else topCol = ((x + z) % 2 == 0) ? sidewalkColor : concreteLight;

                for (int y = 0; y < baseY; y++)
                {
                    if (spawnedBlocks.Count >= maxVoxelsPerMap) break;
                    CreateVoxel(new Vector3Int(x, y, z), (y == baseY - 1) ? topCol : asphaltDark, size, layer);
                }
            }
        }

        // 2. Периметр огорожі з колонами та воротами
        for (int x = 0; x < w; x++)
        {
            for (int z = 0; z < d; z++)
            {
                if (spawnedBlocks.Count >= maxVoxelsPerMap) break;

                bool isBorder = (x == 0 || x == w - 1 || z == 0 || z == d - 1);
                if (!isBorder) continue;

                bool gateX = Mathf.Abs(x - roadX) <= roadHalf + 2 && (z == 0 || z == d - 1);
                bool gateZ = Mathf.Abs(z - roadZ) <= roadHalf + 2 && (x == 0 || x == w - 1);
                if (gateX || gateZ) continue;

                bool pillar = (x % 12 == 0 || z % 12 == 0);
                int segH = pillar ? hWall : Mathf.Max(5, hWall - 4);

                for (int y = 0; y < segH; y++)
                {
                    if (spawnedBlocks.Count >= maxVoxelsPerMap) break;
                    Color c;
                    if (y == segH - 1 || y == 0) c = concreteLight;
                    else if (pillar) c = steelDark;
                    else c = ((x + y + z) % 3 == 0) ? brickDark : brickRed;

                    CreateVoxel(new Vector3Int(x, baseY + y, z), c, size, layer);
                }
            }
        }

        // 3. Будівлі у всіх 4 кварталах великої карти
        int bW = Mathf.Clamp(w / 5, 18, 34);
        int bD = Mathf.Clamp(d / 5, 18, 34);
        int bH = Mathf.Clamp(hWall + 2, 10, 24);

        // Північний захід: цегляна будівля зі склом
        BuildBuilding(Mathf.Max(5, roadX - bW - roadHalf - 5), baseY, Mathf.Max(5, roadZ - bD - roadHalf - 5), bW, bH, bD, brickRed, brickDark, concreteLight, glassCyan, size, layer);

        // Північний схід: яскравий ангар/цех
        BuildBuilding(Mathf.Min(w - bW - 5, roadX + roadHalf + 5), baseY, Mathf.Max(5, roadZ - bD - roadHalf - 5), bW, bH - 2, bD, containerBlue, containerEmerald, hazardOrange, glassCyan, size, layer);

        // Південний схід: фіолетова вежа та кольорові контейнери
        BuildBuilding(Mathf.Min(w - bW - 5, roadX + roadHalf + 5), baseY, Mathf.Min(d - bD - 5, roadZ + roadHalf + 5), bW - 2, bH + 2, bD - 2, towerViolet, steelDark, concreteLight, glassCyan, size, layer);

        // Південний захід: складські блоки, ящики та бочки
        int swX = Mathf.Max(5, roadX - bW - roadHalf - 5);
        int swZ = Mathf.Min(d - 16, roadZ + roadHalf + 5);
        BuildBox(swX, baseY, swZ, 12, 7, 8, containerEmerald, concreteLight, size, layer);
        BuildBox(swX + 2, baseY + 7, swZ + 1, 9, 6, 6, crateGold, hazardOrange, size, layer);
        BuildBox(swX + 14, baseY, swZ, 7, 7, 7, barrelCrimson, hazardOrange, size, layer);
        BuildBox(swX + 14, baseY + 7, swZ + 1, 5, 5, 5, containerBlue, curbYellow, size, layer);
    }

    [ContextMenu("Clear Voxel Map")]
    public void ClearMap()
    {
        for (int i = 0; i < spawnedBlocks.Count; i++)
        {
            if (spawnedBlocks[i] != null)
            {
                if (Application.isPlaying) Destroy(spawnedBlocks[i]);
                else DestroyImmediate(spawnedBlocks[i]);
            }
        }
        spawnedBlocks.Clear();
        occupiedCoords.Clear();
    }

    private void BuildBuilding(int x0, int y0, int z0, int sx, int sy, int sz, Color mainCol, Color altCol, Color trimCol, Color winCol, float size, int layer)
    {
        int midY = sy / 2;

        for (int x = 0; x < sx; x++)
        {
            for (int y = 0; y < sy; y++)
            {
                for (int z = 0; z < sz; z++)
                {
                    if (spawnedBlocks.Count >= maxVoxelsPerMap) return;

                    bool perim = (x == 0 || x == sx - 1 || z == 0 || z == sz - 1);
                    bool corner = (x == 0 || x == sx - 1) && (z == 0 || z == sz - 1);
                    bool roof = (y == sy - 1);
                    bool midSlab = (y == midY) && !perim;

                    if (!perim && !roof && !midSlab) continue;
                    if (z == 0 && y < 3 && Mathf.Abs(x - sx / 2) <= 1) continue;

                    bool winRow = (y > 1 && y < sy - 1 && y != midY && y != midY + 1);
                    bool winColCond = (!corner && ((x > 1 && x < sx - 2 && x % 3 == 1) || (z > 1 && z < sz - 2 && z % 3 == 1)));

                    if (perim && winRow && winColCond)
                    {
                        if ((x + y + z) % 2 == 0)
                        {
                            CreateVoxel(new Vector3Int(x0 + x, y0 + y, z0 + z), winCol, size, layer);
                        }
                        continue;
                    }

                    Color col = corner ? trimCol : ((roof || y == midY) ? trimCol : (((x + y) % 4 == 0) ? altCol : mainCol));
                    CreateVoxel(new Vector3Int(x0 + x, y0 + y, z0 + z), col, size, layer);
                }
            }
        }
    }

    private void BuildBox(int x0, int y0, int z0, int sx, int sy, int sz, Color bodyCol, Color accentCol, float size, int layer)
    {
        for (int x = 0; x < sx; x++)
        {
            for (int y = 0; y < sy; y++)
            {
                for (int z = 0; z < sz; z++)
                {
                    if (spawnedBlocks.Count >= maxVoxelsPerMap) return;

                    bool shell = (x == 0 || x == sx - 1 || y == 0 || y == sy - 1 || z == 0 || z == sz - 1);
                    if (!shell) continue;

                    bool isAccent = (y == 0 || y == sy - 1 || x == sx / 2);
                    Color col = isAccent ? accentCol : (((x + z) % 2 == 0) ? bodyCol : Color.Lerp(bodyCol, Color.white, 0.14f));
                    CreateVoxel(new Vector3Int(x0 + x, y0 + y, z0 + z), col, size, layer);
                }
            }
        }
    }

    private void CreateVoxel(Vector3Int coord, Color color, float size, int layer)
    {
        if (occupiedCoords.Contains(coord)) return;
        occupiedCoords.Add(coord);

        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = $"TDVoxel_{coord.x}_{coord.y}_{coord.z}";
        cube.layer = layer;
        cube.transform.SetParent(transform, false);
        cube.transform.localPosition = new Vector3(
            (coord.x + 0.5f) * size,
            (coord.y + 0.5f) * size,
            (coord.z + 0.5f) * size
        );
        cube.transform.localScale = Vector3.one * (size * voxelFillRatio);

        TeardownVoxelBlock block = cube.AddComponent<TeardownVoxelBlock>();
        block.gridCoord = coord;
        block.blockColor = color;

        MeshRenderer mr = cube.GetComponent<MeshRenderer>();
        if (mr != null && sharedVoxelMaterial != null)
        {
            mr.sharedMaterial = sharedVoxelMaterial;
            ApplyColorToRenderer(mr, color);
        }

        spawnedBlocks.Add(cube);
    }

    private void ApplyColorToRenderer(MeshRenderer mr, Color color)
    {
        if (!propBlocksByColor.TryGetValue(color, out MaterialPropertyBlock mpb))
        {
            mpb = new MaterialPropertyBlock();
            if (sharedVoxelMaterial.HasProperty(BaseColorId)) mpb.SetColor(BaseColorId, color);
            if (sharedVoxelMaterial.HasProperty(ColorId)) mpb.SetColor(ColorId, color);
            if (sharedVoxelMaterial.HasProperty(PlainColorId)) mpb.SetColor(PlainColorId, color);
            propBlocksByColor[color] = mpb;
        }
        mr.SetPropertyBlock(mpb);
    }

    private void EnsureSharedMaterial()
    {
        if (sharedVoxelMaterial != null) return;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        sharedVoxelMaterial = new Material(shader);
        sharedVoxelMaterial.name = "TeardownSharedVoxelMat";
        if (sharedVoxelMaterial.HasProperty(BaseColorId)) sharedVoxelMaterial.SetColor(BaseColorId, Color.white);
        if (sharedVoxelMaterial.HasProperty(ColorId)) sharedVoxelMaterial.SetColor(ColorId, Color.white);
    }

    private static int GetFirstLayerFromMask(LayerMask mask)
    {
        for (int i = 0; i < 32; i++)
        {
            if ((mask.value & (1 << i)) != 0) return i;
        }
        return 0;
    }
}