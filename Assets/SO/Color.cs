using System.Collections.Generic;
using UnityEngine;

public class TeardownVoxelLaserController : MonoBehaviour
{
    [Header("LayerMask та підлога")]
    public LayerMask shootMask = ~0;
    public LayerMask floorMask;
    public string floorObjectName = "Floor";
    public float maxDistance = 180f;
    public float floorTopY = 0f;

    [Header("Лазер (все ламається стабільно)")]
    public float hitInterval = 0.02f;
    public float baseBurnRadius = 0.42f;
    public float burnRadiusGrowth = 0.03f;
    public float maxBurnRadius = 0.90f;
    public bool burnThroughRay = false;
    public float maxBurnLength = 2.2f;
    [Range(0.05f, 1.0f)] public float heatToBreak = 0.25f;

    [Header("Незруйновні блоки (вимкнено — ламається все)")]
    public bool halfBlocksIndestructible = false;
    [Range(0f, 1f)] public float destructibleRatio = 1f;
    public bool affectIndestructibleVisuals = true;

    [Header("Падіння відділеного фрагмента цілим шматком")]
    public bool collapseWholeChunks = true;
    public float chunkSearchRadius = 3.0f;
    [Range(2, 160)] public int maxChunkSize = 64;
    [Min(1)] public int maxChunksPerHit = 4;
    [Min(0.5f)] public float chunkMass = 4.5f;
    [Min(0f)] public float chunkDrag = 0.15f;
    [Min(0f)] public float chunkAngularDrag = 4.0f;
    [Min(1f)] public float chunkMaxSpeed = 12f;

    [Header("Кольорові уламки (зберігаються)")]
    public bool spawnDebris = true;
    [Range(0.7f, 2.5f)] public float debrisScaleMultiplier = 1.3f;
    [Min(0.10f)] public float minDebrisSize = 0.18f;
    [Min(0)] public int maxDebrisCount = 1000;
    [Min(0f)] public float debrisLifetime = 0f;
    public float debrisMass = 0.85f;
    public float debrisPushForce = 0.45f;
    public float debrisUpwardBoost = 0.22f;
    public float debrisScatter = 0.28f;
    public float debrisDrag = 1.5f;
    public float debrisAngularDrag = 2.6f;
    public float debrisMaxSpeed = 4.5f;
    public Color emberHotColor = new Color(1f, 0.38f, 0.12f);

    [Header("Кольори цілі")]
    public Color hoverColor = Color.yellow;
    public Color hitObjectColor = new Color(1f, 0.25f, 0.15f);

    [Header("Плавний лазер")]
    public GameObject laserObject;
    public Transform laserOrigin;
    public float smoothSpeed = 36f;
    public string fireTriggerName = "Fire";
    public float releaseHideDelay = 0.08f;

    [Header("Кольори лазера")]
    public Color hitLaserColor = Color.red;
    public Color missOrFloorLaserColor = Color.cyan;

    private Animator laserAnimator;
    private LineRenderer laserLine;
    private Renderer[] laserRenderers;
    private MaterialPropertyBlock laserPropBlock;
    private MaterialPropertyBlock voxPropBlock;

    private float nextHitTime;
    private float currentRadius;
    private float hideTimer;
    private bool wasHolding;
    private bool hasSmoothedEnd;
    private Vector3 smoothedEndPos;
    private Color currentLaserColor;
    private int fireTriggerHash;

    private GameObject lastHoveredObj;
    private Renderer lastHoveredRenderer;
    private MaterialPropertyBlock hoverPropBlock;
    private Color lastOriginalColor;
    private bool lastHasColor;

    private Material sharedDebrisMaterial;

    private readonly Collider[] overlapBuffer = new Collider[512];
    private readonly Queue<GameObject> debrisQueue = new Queue<GameObject>();
    private readonly List<Rigidbody> activeDebrisBodies = new List<Rigidbody>(512);
    private readonly List<Rigidbody> activeChunkBodies = new List<Rigidbody>(128);
    private readonly HashSet<TeardownVoxelBlock> processedThisTick = new HashSet<TeardownVoxelBlock>();

    private readonly Dictionary<Vector3Int, TeardownVoxelBlock> gridMap = new Dictionary<Vector3Int, TeardownVoxelBlock>(4096);
    private readonly HashSet<Vector3Int> visitedCoords = new HashSet<Vector3Int>();
    private readonly HashSet<Vector3Int> clusterVisited = new HashSet<Vector3Int>();
    private readonly Queue<Vector3Int> bfsQueue = new Queue<Vector3Int>();
    private readonly List<TeardownVoxelBlock> currentCluster = new List<TeardownVoxelBlock>(160);
    private readonly List<Vector3Int> seedCoords = new List<Vector3Int>(64);

    private Transform trackedMapRoot;
    private bool gridBuilt;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int PlainColorId = Shader.PropertyToID("Color");

    private static readonly Vector3Int[] NeighborOffsets6 =
    {
        new Vector3Int(1, 0, 0),
        new Vector3Int(-1, 0, 0),
        new Vector3Int(0, 1, 0),
        new Vector3Int(0, -1, 0),
        new Vector3Int(0, 0, 1),
        new Vector3Int(0, 0, -1)
    };

    void Awake()
    {
        currentRadius = baseBurnRadius;
        currentLaserColor = missOrFloorLaserColor;
        hoverPropBlock = new MaterialPropertyBlock();
        laserPropBlock = new MaterialPropertyBlock();
        voxPropBlock = new MaterialPropertyBlock();

        if (!string.IsNullOrEmpty(fireTriggerName))
        {
            fireTriggerHash = Animator.StringToHash(fireTriggerName);
        }

        if (laserObject != null)
        {
            laserAnimator = laserObject.GetComponentInChildren<Animator>();
            laserLine = laserObject.GetComponentInChildren<LineRenderer>();
            laserRenderers = laserObject.GetComponentsInChildren<Renderer>(true);

            if (laserLine != null)
            {
                laserLine.positionCount = 2;
                laserLine.useWorldSpace = true;
            }

            laserObject.SetActive(false);
        }

        EnsureDebrisMaterial();
    }

    void FixedUpdate()
    {
        float maxDebrisSq = debrisMaxSpeed * debrisMaxSpeed;
        for (int i = activeDebrisBodies.Count - 1; i >= 0; i--)
        {
            Rigidbody rb = activeDebrisBodies[i];
            if (rb == null)
            {
                activeDebrisBodies.RemoveAt(i);
                continue;
            }
            if (rb.linearVelocity.sqrMagnitude > maxDebrisSq)
            {
                rb.linearVelocity = rb.linearVelocity.normalized * debrisMaxSpeed;
            }
        }

        float maxChunkSq = chunkMaxSpeed * chunkMaxSpeed;
        for (int i = activeChunkBodies.Count - 1; i >= 0; i--)
        {
            Rigidbody rb = activeChunkBodies[i];
            if (rb == null)
            {
                activeChunkBodies.RemoveAt(i);
                continue;
            }
            if (rb.linearVelocity.sqrMagnitude > maxChunkSq)
            {
                rb.linearVelocity = rb.linearVelocity.normalized * chunkMaxSpeed;
            }
        }
    }

    void Update()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        Vector3 startPos = laserOrigin != null ? laserOrigin.position : ray.origin;

        bool hasHit = Physics.Raycast(ray, out RaycastHit hit, maxDistance, shootMask);
        GameObject hitObj = hasHit ? hit.transform.gameObject : null;
        bool isFloor = hasHit && IsFloor(hitObj);

        UpdateHover(hitObj, isFloor);

        if (Input.GetMouseButtonDown(1))
        {
            RestoreLastColor();
        }

        bool isHolding = Input.GetMouseButton(0);
        Vector3 rawEndPos = hasHit ? hit.point : (ray.origin + ray.direction * maxDistance);
        Color targetLaserColor = (hasHit && !isFloor) ? hitLaserColor : missOrFloorLaserColor;

        if (isHolding)
        {
            hideTimer = releaseHideDelay;
            bool startedHold = !wasHolding;
            if (startedHold)
            {
                currentRadius = baseBurnRadius;
            }

            UpdateSmoothLaser(startPos, rawEndPos, targetLaserColor, startedHold);

            if (Time.time >= nextHitTime)
            {
                nextHitTime = Time.time + hitInterval;

                if (hasHit && !isFloor)
                {
                    TeardownVoxelBlock hitVox = hitObj.GetComponentInParent<TeardownVoxelBlock>();
                    if (hitVox != null)
                    {
                        EnsureGridIndexed(hitVox.transform.parent);
                        EnsureDestructibilityAssigned(hitVox);
                    }

                    ApplyHitColor(hitObj);
                    BurnTeardownVoxels(hitObj, hit.point, ray.direction);

                    if (!startedHold && laserAnimator != null && fireTriggerHash != 0)
                    {
                        laserAnimator.SetTrigger(fireTriggerHash);
                    }
                }
            }
        }
        else
        {
            currentRadius = baseBurnRadius;

            if (laserObject != null && laserObject.activeSelf)
            {
                hideTimer -= Time.deltaTime;
                if (hideTimer <= 0f)
                {
                    laserObject.SetActive(false);
                    hasSmoothedEnd = false;
                }
                else
                {
                    UpdateSmoothLaser(startPos, rawEndPos, targetLaserColor, false);
                }
            }
            else
            {
                hasSmoothedEnd = false;
            }
        }

        wasHolding = isHolding;
    }

    private void EnsureGridIndexed(Transform mapRoot)
    {
        if (mapRoot == null) return;
        if (gridBuilt && trackedMapRoot == mapRoot && gridMap.Count > 0) return;

        trackedMapRoot = mapRoot;
        gridMap.Clear();

        int count = mapRoot.childCount;
        for (int i = 0; i < count; i++)
        {
            Transform child = mapRoot.GetChild(i);
            if (child == null || !child.gameObject.activeInHierarchy) continue;

            TeardownVoxelBlock vox = child.GetComponent<TeardownVoxelBlock>();
            if (vox != null && !vox.detached && !gridMap.ContainsKey(vox.gridCoord))
            {
                gridMap.Add(vox.gridCoord, vox);
            }
        }

        gridBuilt = true;
    }

    private void EnsureDestructibilityAssigned(TeardownVoxelBlock vox)
    {
        if (!halfBlocksIndestructible)
        {
            vox.canBreak = true;
            vox.destructibilityInitialized = true;
            return;
        }

        if (vox.destructibilityInitialized) return;

        unchecked
        {
            int h = vox.gridCoord.x * 73856093 ^ vox.gridCoord.y * 19349663 ^ vox.gridCoord.z * 83492791;
            float norm = (h & 0x7fffffff) / (float)0x7fffffff;
            vox.canBreak = norm < destructibleRatio;
        }
        vox.destructibilityInitialized = true;
    }

    private void BurnTeardownVoxels(GameObject hitObj, Vector3 worldHitPoint, Vector3 worldRayDir)
    {
        TeardownVoxelBlock hitBlock = hitObj.GetComponentInParent<TeardownVoxelBlock>();
        if (hitBlock == null || hitBlock.transform.parent == null)
        {
            if (hitObj != null && !IsFloor(hitObj))
            {
                Destroy(hitObj);
            }
            return;
        }

        Transform mapRoot = hitBlock.transform.parent;
        EnsureGridIndexed(mapRoot);

        Vector3 dirNorm = worldRayDir.normalized;
        float length = burnThroughRay ? Mathf.Min(maxDistance, 12f) : Mathf.Max(currentRadius * 1.5f, maxBurnLength);
        Vector3 capsuleEnd = worldHitPoint + dirNorm * length;

        int overlapCount = Physics.OverlapCapsuleNonAlloc(
            worldHitPoint,
            capsuleEnd,
            currentRadius,
            overlapBuffer,
            shootMask,
            QueryTriggerInteraction.Ignore
        );

        processedThisTick.Clear();
        seedCoords.Clear();

        float radiusSq = currentRadius * currentRadius;
        int brokenCount = 0;

        for (int i = 0; i < overlapCount; i++)
        {
            Collider colHit = overlapBuffer[i];
            if (colHit == null || !colHit.gameObject.activeInHierarchy) continue;

            TeardownVoxelBlock vox = colHit.GetComponent<TeardownVoxelBlock>();
            if (vox == null || vox.detached || processedThisTick.Contains(vox)) continue;
            processedThisTick.Add(vox);

            Vector3 voxPos = vox.transform.position;
            Vector3 toVox = voxPos - worldHitPoint;
            float along = Vector3.Dot(toVox, dirNorm);

            if (along < -currentRadius * 0.25f) continue;
            if (!burnThroughRay && along > maxBurnLength) continue;

            Vector3 closestOnRay = worldHitPoint + dirNorm * Mathf.Max(0f, along);
            float distSq = (voxPos - closestOnRay).sqrMagnitude;
            if (distSq > radiusSq) continue;

            EnsureDestructibilityAssigned(vox);
            if (!vox.canBreak) continue;

            seedCoords.Add(vox.gridCoord + new Vector3Int(0, 1, 0));
            seedCoords.Add(vox.gridCoord + new Vector3Int(1, 0, 0));
            seedCoords.Add(vox.gridCoord + new Vector3Int(-1, 0, 0));
            seedCoords.Add(vox.gridCoord + new Vector3Int(0, 0, 1));
            seedCoords.Add(vox.gridCoord + new Vector3Int(0, 0, -1));

            float falloff = 1f - Mathf.Clamp01(Mathf.Sqrt(distSq) / currentRadius);
            vox.heat += 0.9f + falloff * 1.0f;

            if (vox.heat >= heatToBreak)
            {
                Color baseCol = vox.blockColor;
                float size = vox.transform.localScale.x;

                gridMap.Remove(vox.gridCoord);
                Destroy(vox.gameObject);
                brokenCount++;

                if (spawnDebris && (brokenCount % 2 == 0))
                {
                    Color pieceCol = Color.Lerp(baseCol, emberHotColor, falloff * 0.35f);
                    float pieceSize = Mathf.Max(minDebrisSize, size * debrisScaleMultiplier);
                    SpawnDebrisPiece(voxPos, pieceSize, pieceCol, dirNorm, falloff);
                }
            }
            else
            {
                MeshRenderer mr = vox.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    SetBlockColor(mr, Color.Lerp(vox.blockColor, emberHotColor, Mathf.Clamp01(vox.heat) * 0.35f));
                }
            }
        }

        if (brokenCount > 0)
        {
            currentRadius = Mathf.Min(maxBurnRadius, currentRadius + burnRadiusGrowth);

            if (collapseWholeChunks && gridMap.Count > 0)
            {
                DropDetachedWholeChunksFast(worldHitPoint);
            }
        }
    }

    private void DropDetachedWholeChunksFast(Vector3 centerPoint)
    {
        visitedCoords.Clear();
        int chunksDropped = 0;
        float searchRadiusSq = chunkSearchRadius * chunkSearchRadius;

        for (int s = 0; s < seedCoords.Count; s++)
        {
            if (chunksDropped >= maxChunksPerHit) break;

            Vector3Int seed = seedCoords[s];
            if (!gridMap.TryGetValue(seed, out TeardownVoxelBlock startVox)) continue;
            if (startVox == null || startVox.detached || startVox.gridCoord.y <= 0) continue;
            if (visitedCoords.Contains(seed)) continue;
            if ((startVox.transform.position - centerPoint).sqrMagnitude > searchRadiusSq) continue;

            currentCluster.Clear();
            clusterVisited.Clear();
            bfsQueue.Clear();

            bfsQueue.Enqueue(seed);
            clusterVisited.Add(seed);

            bool hasGroundSupport = false;
            bool exceededLimit = false;

            while (bfsQueue.Count > 0)
            {
                Vector3Int cur = bfsQueue.Dequeue();
                if (!gridMap.TryGetValue(cur, out TeardownVoxelBlock curVox) || curVox == null || curVox.detached)
                {
                    continue;
                }

                currentCluster.Add(curVox);
                if (currentCluster.Count > maxChunkSize)
                {
                    exceededLimit = true;
                    break;
                }

                float bottomY = curVox.transform.position.y - curVox.transform.localScale.y * 0.55f;
                if (cur.y <= 0 || bottomY <= floorTopY + 0.04f)
                {
                    hasGroundSupport = true;
                    break;
                }

                for (int n = 0; n < NeighborOffsets6.Length; n++)
                {
                    Vector3Int nxt = cur + NeighborOffsets6[n];
                    if (!clusterVisited.Contains(nxt) && gridMap.ContainsKey(nxt))
                    {
                        clusterVisited.Add(nxt);
                        bfsQueue.Enqueue(nxt);
                    }
                }
            }

            foreach (var c in clusterVisited)
            {
                visitedCoords.Add(c);
            }

            if (!hasGroundSupport && !exceededLimit && currentCluster.Count >= 2)
            {
                CreateWholeFallingChunk(currentCluster);
                chunksDropped++;
            }
        }
    }

    private void CreateWholeFallingChunk(List<TeardownVoxelBlock> cluster)
    {
        if (cluster == null || cluster.Count == 0) return;

        Vector3 center = Vector3.zero;
        int validCount = 0;

        for (int i = 0; i < cluster.Count; i++)
        {
            TeardownVoxelBlock b = cluster[i];
            if (b == null || b.detached) continue;
            center += b.transform.position;
            validCount++;
        }

        if (validCount < 2) return;
        center /= validCount;

        GameObject chunkRoot = new GameObject("TDWholeChunk");
        chunkRoot.transform.position = center;

        Bounds bounds = new Bounds(center, Vector3.zero);
        bool hasBounds = false;

        for (int i = 0; i < cluster.Count; i++)
        {
            TeardownVoxelBlock block = cluster[i];
            if (block == null || block.detached) continue;

            block.detached = true;
            gridMap.Remove(block.gridCoord);

            Renderer r = block.GetComponent<Renderer>();
            if (r != null)
            {
                if (!hasBounds)
                {
                    bounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }

            block.transform.SetParent(chunkRoot.transform, true);

            Collider col = block.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
            }
        }

        BoxCollider chunkCol = chunkRoot.AddComponent<BoxCollider>();
        if (hasBounds)
        {
            chunkCol.center = chunkRoot.transform.InverseTransformPoint(bounds.center);
            chunkCol.size = bounds.size;
        }

        Rigidbody rb = chunkRoot.AddComponent<Rigidbody>();
        rb.mass = Mathf.Max(chunkMass, validCount * 0.16f);
        rb.linearDamping = chunkDrag;
        rb.angularDamping = chunkAngularDrag;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

        rb.AddForce(new Vector3(Random.Range(-0.12f, 0.12f), -0.25f, Random.Range(-0.12f, 0.12f)), ForceMode.Impulse);
        rb.AddTorque(new Vector3(Random.Range(-0.2f, 0.2f), 0f, Random.Range(-0.2f, 0.2f)), ForceMode.Impulse);

        activeChunkBodies.Add(rb);
    }

    private void SpawnDebrisPiece(Vector3 worldPos, float size, Color color, Vector3 rayDir, float intensity)
    {
        if (!spawnDebris) return;

        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
        piece.name = "TDVoxelDebris";
        piece.transform.position = worldPos + Random.insideUnitSphere * (size * 0.15f);
        piece.transform.rotation = Random.rotation;
        piece.transform.localScale = Vector3.one * Mathf.Max(minDebrisSize, size);

        MeshRenderer mr = piece.GetComponent<MeshRenderer>();
        if (mr != null && sharedDebrisMaterial != null)
        {
            mr.sharedMaterial = sharedDebrisMaterial;
            SetBlockColor(mr, color);
        }

        Rigidbody rb = piece.AddComponent<Rigidbody>();
        rb.mass = debrisMass;
        rb.linearDamping = debrisDrag;
        rb.angularDamping = debrisAngularDrag;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

        float push = debrisPushForce * (0.5f + intensity * 0.5f);
        Vector3 impulse = (rayDir * push)
                        + (Vector3.up * debrisUpwardBoost)
                        + (Random.insideUnitSphere * debrisScatter);

        rb.AddForce(impulse, ForceMode.Impulse);
        rb.AddTorque(Random.insideUnitSphere * 1.4f, ForceMode.Impulse);

        activeDebrisBodies.Add(rb);

        if (debrisLifetime > 0f)
        {
            Destroy(piece, debrisLifetime);
        }

        if (maxDebrisCount > 0)
        {
            debrisQueue.Enqueue(piece);
            while (debrisQueue.Count > maxDebrisCount)
            {
                GameObject oldest = debrisQueue.Dequeue();
                if (oldest != null)
                {
                    Destroy(oldest);
                }
            }
        }
    }

    private void SetBlockColor(Renderer r, Color color)
    {
        if (r == null) return;
        voxPropBlock.Clear();
        r.GetPropertyBlock(voxPropBlock);
        Material mat = r.sharedMaterial;
        if (mat != null)
        {
            if (mat.HasProperty(BaseColorId)) voxPropBlock.SetColor(BaseColorId, color);
            if (mat.HasProperty(ColorId)) voxPropBlock.SetColor(ColorId, color);
            if (mat.HasProperty(PlainColorId)) voxPropBlock.SetColor(PlainColorId, color);
        }
        else
        {
            voxPropBlock.SetColor(BaseColorId, color);
            voxPropBlock.SetColor(ColorId, color);
        }
        r.SetPropertyBlock(voxPropBlock);
    }

    private void EnsureDebrisMaterial()
    {
        if (sharedDebrisMaterial != null) return;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        sharedDebrisMaterial = new Material(shader);
        sharedDebrisMaterial.name = "TDSharedDebrisMat";
        if (sharedDebrisMaterial.HasProperty(BaseColorId)) sharedDebrisMaterial.SetColor(BaseColorId, Color.white);
        if (sharedDebrisMaterial.HasProperty(ColorId)) sharedDebrisMaterial.SetColor(ColorId, Color.white);
    }

    private void UpdateSmoothLaser(Vector3 startPos, Vector3 targetEndPos, Color targetColor, bool triggerAnim)
    {
        if (laserObject == null) return;

        if (!laserObject.activeSelf)
        {
            laserObject.SetActive(true);
        }

        if (!hasSmoothedEnd)
        {
            smoothedEndPos = targetEndPos;
            currentLaserColor = targetColor;
            hasSmoothedEnd = true;
        }
        else
        {
            float t = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
            smoothedEndPos = Vector3.Lerp(smoothedEndPos, targetEndPos, t);
            currentLaserColor = Color.Lerp(currentLaserColor, targetColor, t);
        }

        laserObject.transform.position = startPos;
        Vector3 dir = smoothedEndPos - startPos;
        if (dir.sqrMagnitude > 0.0001f)
        {
            laserObject.transform.rotation = Quaternion.LookRotation(dir);
        }

        if (laserLine != null)
        {
            laserLine.SetPosition(0, startPos);
            laserLine.SetPosition(1, smoothedEndPos);
            laserLine.startColor = currentLaserColor;
            laserLine.endColor = currentLaserColor;
        }

        if (laserRenderers != null && laserRenderers.Length > 0)
        {
            for (int i = 0; i < laserRenderers.Length; i++)
            {
                Renderer r = laserRenderers[i];
                if (r == null || r is LineRenderer) continue;

                laserPropBlock.Clear();
                r.GetPropertyBlock(laserPropBlock);
                Material shared = r.sharedMaterial;
                if (shared != null)
                {
                    if (shared.HasProperty(BaseColorId)) laserPropBlock.SetColor(BaseColorId, currentLaserColor);
                    if (shared.HasProperty(ColorId)) laserPropBlock.SetColor(ColorId, currentLaserColor);
                }
                r.SetPropertyBlock(laserPropBlock);
            }
        }

        if (triggerAnim && laserAnimator != null && fireTriggerHash != 0)
        {
            laserAnimator.SetTrigger(fireTriggerHash);
        }
    }

    private void UpdateHover(GameObject hitObj, bool isFloor)
    {
        if (hitObj == null || isFloor)
        {
            if (lastHoveredObj != null)
            {
                RestoreLastColor();
                lastHoveredObj = null;
                lastHoveredRenderer = null;
                lastHasColor = false;
            }
            return;
        }

        if (lastHoveredObj == hitObj) return;

        RestoreLastColor();
        lastHoveredObj = hitObj;
        lastHoveredRenderer = hitObj.GetComponentInChildren<Renderer>();
        lastHasColor = false;

        TeardownVoxelBlock vox = hitObj.GetComponentInParent<TeardownVoxelBlock>();
        if (lastHoveredRenderer != null)
        {
            lastOriginalColor = vox != null ? vox.blockColor : Color.white;
            lastHasColor = true;
            SetRendererColor(lastHoveredRenderer, hoverColor);
        }
    }

    private void ApplyHitColor(GameObject target)
    {
        if (lastHoveredObj != target)
        {
            UpdateHover(target, false);
        }

        if (lastHasColor && lastHoveredRenderer != null)
        {
            SetRendererColor(lastHoveredRenderer, hitObjectColor);
        }
    }

    private void RestoreLastColor()
    {
        if (!lastHasColor || lastHoveredRenderer == null) return;
        SetRendererColor(lastHoveredRenderer, lastOriginalColor);
    }

    private void SetRendererColor(Renderer r, Color color)
    {
        hoverPropBlock.Clear();
        r.GetPropertyBlock(hoverPropBlock);
        Material mat = r.sharedMaterial;
        if (mat != null)
        {
            if (mat.HasProperty(BaseColorId)) hoverPropBlock.SetColor(BaseColorId, color);
            if (mat.HasProperty(ColorId)) hoverPropBlock.SetColor(ColorId, color);
            if (mat.HasProperty(PlainColorId)) hoverPropBlock.SetColor(PlainColorId, color);
        }
        else
        {
            hoverPropBlock.SetColor(BaseColorId, color);
            hoverPropBlock.SetColor(ColorId, color);
        }
        r.SetPropertyBlock(hoverPropBlock);
    }

    private bool IsFloor(GameObject obj)
    {
        if ((floorMask.value & (1 << obj.layer)) != 0) return true;
        if (!string.IsNullOrEmpty(floorObjectName) &&
            obj.name.IndexOf(floorObjectName, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }
}