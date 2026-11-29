using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(Rigidbody2D))]
public class NPCController : MonoBehaviour
{
    public enum NPCState { Idle, Walk, Run, Follow, PathWalk }
    public enum CampusRoutine { MorningClasses, LunchBreak, AfternoonStudy, FreeRoam }
    public enum RoutineSelectionMode { Sequential, Random }

    [System.Serializable]
    public struct RoutineZoneGroup
    {
        public CampusRoutine routine;
        public BoxCollider2D[] zoneBoxes;
    }

    [Header("Movement Settings")]
    public float walkSpeed = 2f;
    public float runSpeed = 4f;
    public float reachThreshold = 0.35f;
    public float portalReachThreshold = 0.18f;
    public float groundFriction = 12f;
    [Range(0f, 1f)]
    [Tooltip("Chance an NPC picks Run instead of Walk when it decides to move. 0.15 = runs about 15% of the time, walks the rest.")]
    public float runChance = 0.15f;

    [Header("Zone Boundaries & Safety")]
    public float zoneInnerMargin = 0.25f;

    [Header("Campus Zone Colliders")]
    public BoxCollider2D[] defaultMoveZones;
    [Tooltip("Parent objects whose own BoxCollider2D (if any) and every child BoxCollider2D underneath them are automatically pulled in as walkable zones. Lets you organize zones under a single parent instead of listing each box individually above.")]
    public Transform[] defaultMoveZoneParents;
    public RoutineZoneGroup[] routineZones;

    [Header("Campus Life Settings")]
    public CampusRoutine currentRoutine = CampusRoutine.MorningClasses;
    public float routineDuration = 45f;
    [Tooltip("Sequential: every NPC advances through the same MorningClasses -> LunchBreak -> AfternoonStudy -> FreeRoam order (they'll tend to share a routine, and therefore a routine zone group, at the same time). Random: each NPC independently rolls its own next routine, so different NPCs land in different zone groups at any given moment.")]
    public RoutineSelectionMode routineMode = RoutineSelectionMode.Sequential;

    [Header("Smart Brain")]
    public float brainCheckInterval = 5f;

    [Header("NPC Social / Friendship")]
    public float socialCheckInterval = 4f;
    public float socialDetectionRange = 3.5f;
    [Range(0f, 1f)] public float socialDesire = 0.35f;
    [Range(0f, 1f)] public float friendshipChance = 0.12f;
    [Range(0f, 1f)] public float followFriendChance = 0.10f;
    [Range(0f, 1f)] public float friendshipBreakChance = 0.05f;
    public float friendshipBreakCheckInterval = 15f;
    [Range(2, 3)] public int maxFriends = 3;
    [Range(1, 4)] public int minFollowers = 1;
    [Range(1, 4)] public int maxFollowers = 2;
    public float followDistance = 1.4f;
    public float followTargetRefreshTime = 0.8f;
    [SerializeField] private int followerCapacity = 3;

    // CHANGED: obstacleLayers was removed. Walls are now detected as any
    // non-trigger collider (see IsSolidWall), so no Layer setup is needed.
    [Header("Obstacle Detection")]
    [Tooltip("Only non-trigger colliders on these layers count as walls for NPC obstacle/path detection. Put your real walls on a dedicated layer (e.g. 'Wall') and select just that layer. The NPC layer(s) in npcLayerMask are always excluded.")]
    public LayerMask wallLayers = ~0;
    public float obstacleDetectionDistance = 0.7f;
    public float obstacleSensorRadius = 0.18f;
    [Tooltip("Set this to roughly half the width of the NPC's collider.")]
    public float navigationAgentRadius = 0.25f;

    [Header("NPC Separation")]
    [Tooltip("Set this to a layer that ONLY NPCs are on. Social/separation queries then ignore everything else, and wall detection skips that layer. Default (Everything) still works.")]
    public LayerMask npcLayerMask = ~0;
    public float npcSeparationRadius = 0.8f;
    public float npcSeparationWeight = 0.6f;
    public float separationUpdateInterval = 0.15f;

    [Header("A* Navigation")]
    public float navigationGridSize = 0.6f;
    public float navigationSearchRadius = 8f;
    public float astarNodeReachDistance = 0.2f;
    public float astarRepathDelay = 0.35f;
    [Range(1, 15)] public int maxAStarCalculationsPerFrame = 5;

    [Header("Performance")]
    public float visibilityCheckInterval = 0.25f;
    public bool disableAnimatorOffscreen = true;
    public bool disableRendererOffscreen = true;
    public float offscreenPadding = 4f;
    [Range(1, 10)]
    [Tooltip("Off-screen NPCs only run their brain/movement logic once every N frames (staggered per NPC). 1 = every frame. Their physics velocity keeps moving them in between.")]
    public int offscreenUpdateEveryNFrames = 4;
    [Tooltip("Off-screen NPCs farther than this many world units from the camera use the slower 'far' tick below.")]
    public float farNpcDistance = 40f;
    [Range(1, 30)]
    public int farUpdateEveryNFrames = 10;
    private bool isFarFromCamera;
    [Tooltip("Off-screen NPCs run obstacle/separation/direct-path checks this many times less often.")]
    public float offscreenIntervalScale = 3f;

    [Header("Components")]
    public Rigidbody2D rb;
    public Animator anim;
    public SpriteRenderer spriteRenderer;
    public Collider2D mainCollider;

    [Header("After Images")]
    public GameObject afterImagePrefab;
    public float afterImageInterval = 0.05f;
    public bool useRGBAfterImages = true;
    [Tooltip("Global maximum number of after-images active at once. 0 = unlimited.")]
    public int maxGlobalAfterImages = 120;

    [Header("Debug Inspector State")]
    public bool isIdle, isWalking, isRunning, isFollowing, isPathWalking;

    private NPCState currentState;
    private Vector2 direction;
    private Vector2 lastDirection = Vector2.down;
    private Vector2 targetPos;

    private readonly List<Vector2> currentZonePath = new List<Vector2>(16);
    private readonly HashSet<int> portalWaypointIndices = new HashSet<int>();
    private int currentZonePathIndex;

    private readonly List<Transform> pathWaypoints = new List<Transform>(16);
    private int currentWaypointIndex;
    private bool isFollowingPath;

    private readonly List<Vector2> astarPath = new List<Vector2>(32);
    private readonly List<Vector2> astarReverseBuffer = new List<Vector2>(64);
    private int astarPathIndex;
    private bool hasAStarPath;
    private float astarRepathTimer;

    private NPCController currentFriend;
    private Transform friend;
    private readonly List<NPCController> friends = new List<NPCController>(3);
    private readonly List<NPCController> followers = new List<NPCController>(4);
    private float friendshipBreakTimer;
    [SerializeField] private int friendCapacity;

    private bool isPaused;
    private float idleTimer, routineTimer, brainTimer, socialTimer, followTargetTimer;

    private float separationTimer;
    private Vector2 cachedSeparation;
    private float obstacleCheckTimer;
    private bool cachedObstacleAhead;
    private float directCheckTimer;
    private bool cachedDirectPathClear;
    private Vector2 cachedDirectTarget;

    // NEW: stuck detection
    private float stuckCheckTimer = 0.5f;
    private float stuckLastCallTime;
    private Vector2 stuckCheckPos;
    private int stuckStrikes;

    private Camera mainCamera;
    private float visibilityTimer;
    private bool isOnScreen = true;
    private float afterImageTimer;
    private int colorIndex;

    // Avoid repeated Collider2D.bounds calls during the same frame.
    private int navPositionCacheFrame = -1;
    private Vector2 navPositionCache;

    private int gridSide, gridCount;
    private Vector2 gridOrigin;
    private static Vector2[] nodePositions;
    private static float[] gCosts;
    private static float[] hCosts;
    private static int[] parents;
    private static bool[] closed;
    private static bool[] open;
    private static bool[] walkableNodes;
    private static bool[] nodeChecked; // lazy walkability: node is only physics-tested when A* touches it
    private static readonly List<int> openSet = new List<int>(512);   // binary heap of node indices
    private static readonly List<float> openKeys = new List<float>(512); // heap keys (f cost at push time)

    private static readonly List<BoxCollider2D> s_zoneCache = new List<BoxCollider2D>(64);
    private static readonly List<Bounds> s_zoneBoundsCache = new List<Bounds>(64);
    private static bool s_zoneCacheBuilt;
    private static int s_zoneCacheVersion;
    private int ownZonesVersion = -1;
    private static readonly HashSet<Collider2D> s_npcColliders = new HashSet<Collider2D>();
    private static readonly Dictionary<Collider2D, NPCController> s_npcByCollider =
        new Dictionary<Collider2D, NPCController>(128);
    private static readonly Collider2D[] s_socialBuffer = new Collider2D[32];
    private static readonly Collider2D[] s_separationBuffer = new Collider2D[32];
    private static int s_lastAStarFrame = -1;
    private static int s_aStarCalculationsThisFrame;
    private static readonly Dictionary<int, List<int>> s_zoneNeighbors = new Dictionary<int, List<int>>();
    private static PhysicsMaterial2D s_noFrictionMaterial;
    private static int s_activeAfterImages;

    // NEW: buffers/filter for wall detection (non-trigger colliders only)
    private static readonly RaycastHit2D[] s_castBuffer = new RaycastHit2D[32];
    private static readonly Collider2D[] s_overlapBuffer = new Collider2D[32];
    private static ContactFilter2D s_solidFilter = new ContactFilter2D
    {
        useTriggers = false,
        useLayerMask = false
    };

    private static readonly int MoveX = Animator.StringToHash("MoveX");
    private static readonly int MoveY = Animator.StringToHash("MoveY");
    private static readonly int IsMoving = Animator.StringToHash("isMoving");

    private static readonly Color[] rgbColors = {
        new Color(0f,1f,1f,.4f), new Color(1f,0f,1f,.4f), new Color(.4f,.8f,1f,.4f),
        new Color(1f,1f,0f,.4f), new Color(0f,1f,0f,.4f), new Color(1f,0f,0f,.4f),
        new Color(0f,.5f,1f,.4f)
    };

    private void Start() { InitializeComponents(); ConfigureWallFilter(); mainCamera = Camera.main; BuildZoneCacheIfNeeded(); if (routineMode == RoutineSelectionMode.Random) currentRoutine = GetRandomRoutine(); followerCapacity = Random.Range(Mathf.Min(minFollowers, maxFollowers), Mathf.Max(minFollowers, maxFollowers) + 1); friendCapacity = Random.Range(2, Mathf.Min(3, Mathf.Max(2, maxFriends)) + 1); SetupTimers(); AllocateAStarBuffers(); SetupWaypoints(); EvaluateBrain(); }
    // When npcLayerMask is a dedicated NPC layer, wall casts/overlaps skip that layer
    // so a crowd of NPCs can't fill the 32-slot hit buffers ahead of the actual walls.
    private void ConfigureWallFilter()
    {
        // Wall queries only see colliders on wallLayers. If npcLayerMask is a
        // dedicated NPC layer, that layer is removed as well. NOTE: s_solidFilter
        // is static, so all NPCs share the last configured mask - give every NPC
        // the same wallLayers.
        int mask = wallLayers.value;

        if (npcLayerMask.value != ~0 && npcLayerMask.value != 0)
            mask &= ~npcLayerMask.value;

        s_solidFilter.useLayerMask = true;
        s_solidFilter.layerMask = mask;
    }

    private void SetupTimers() { brainTimer = Random.Range(.5f, Mathf.Max(.5f, brainCheckInterval)); socialTimer = Random.Range(.5f, Mathf.Max(.5f, socialCheckInterval)); visibilityTimer = Random.Range(0f, Mathf.Max(.1f, visibilityCheckInterval)); routineTimer = routineDuration; friendshipBreakTimer = Random.Range(5f, Mathf.Max(5f, friendshipBreakCheckInterval)); }
    private void InitializeComponents()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>(); if (anim == null) anim = GetComponent<Animator>(); if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>(); if (mainCollider == null) mainCollider = GetComponent<Collider2D>(); rb.bodyType = RigidbodyType2D.Dynamic; rb.simulated = true; rb.constraints = RigidbodyConstraints2D.FreezeRotation; rb.interpolation = RigidbodyInterpolation2D.Interpolate; if (mainCollider != null)
        {
            if (s_noFrictionMaterial == null)
            {
                s_noFrictionMaterial = new PhysicsMaterial2D("NPC_NoFriction");
                s_noFrictionMaterial.friction = 0f;
                s_noFrictionMaterial.bounciness = 0f;
            }

            mainCollider.sharedMaterial = s_noFrictionMaterial;
            s_npcColliders.Add(mainCollider);
            s_npcByCollider[mainCollider] = this;
        }
    }

    private void Update()
    {
        if (isPaused) return;

        if (isOnScreen)
        {
            _dt = Time.deltaTime + accumulatedDt;
            accumulatedDt = 0f;
        }
        else
        {
            accumulatedDt += Time.deltaTime;

            int n = Mathf.Max(1, isFarFromCamera ? farUpdateEveryNFrames : offscreenUpdateEveryNFrames);
            if (n > 1 && ((Time.frameCount + (GetInstanceID() & 0x7fffffff)) % n) != 0)
                return;

            _dt = accumulatedDt;
            accumulatedDt = 0f;
        }

        _dt = Mathf.Min(_dt, 0.5f);
        UpdateLogic();
    }

    private void UpdateLogic() { UpdateVisibilityTimer(); if (RoutineManager.Instance != null) { if (currentRoutine != RoutineManager.Instance.currentRoutine) SetRoutine(RoutineManager.Instance.currentRoutine, true); } else { routineTimer -= _dt; if (routineTimer <= 0f) ShiftRoutine(); } brainTimer -= _dt; if (brainTimer <= 0f) { brainTimer = Mathf.Max(1f, brainCheckInterval + Random.Range(-1f, 1f)); EvaluateBrain(); } socialTimer -= _dt; if (socialTimer <= 0f) { socialTimer = Mathf.Max(1f, socialCheckInterval + Random.Range(-1f, 1f)); TrySocialInteraction(); } friendshipBreakTimer -= _dt; if (friendshipBreakTimer <= 0f) { friendshipBreakTimer = Mathf.Max(5f, friendshipBreakCheckInterval + Random.Range(-3f, 3f)); TryBreakFriendship(); } switch (currentState) { case NPCState.Idle: HandleIdle(); break; case NPCState.Walk: case NPCState.Run: case NPCState.PathWalk: MoveToTarget(currentState == NPCState.Run ? runSpeed : walkSpeed); break; case NPCState.Follow: HandleFollow(); break; } if (isOnScreen) Animate(); if (isOnScreen && isRunning && rb.linearVelocity.sqrMagnitude > .01f) { afterImageTimer -= _dt; if (afterImageTimer <= 0f) { SpawnAfterImage(); afterImageTimer = afterImageInterval; } } }
    private void HandleIdle() { Vector2 idleVel = rb.linearVelocity; if (idleVel.sqrMagnitude > 0.0001f) rb.linearVelocity = Vector2.Lerp(idleVel, Vector2.zero, groundFriction * _dt); else if (idleVel != Vector2.zero) rb.linearVelocity = Vector2.zero; idleTimer -= _dt; if (idleTimer <= 0f) EvaluateBrain(); }
    private void UpdateVisibilityTimer() { visibilityTimer -= _dt; if (visibilityTimer > 0f) return; visibilityTimer = Mathf.Max(.1f, visibilityCheckInterval); UpdateVisibility(); }
    private float IntervalScale => isOnScreen ? 1f : Mathf.Max(1f, offscreenIntervalScale);

    private Vector2 GetNavPosition()
    {
        if (navPositionCacheFrame == Time.frameCount)
            return navPositionCache;

        navPositionCacheFrame = Time.frameCount;
        navPositionCache = mainCollider != null
            ? (Vector2)mainCollider.bounds.center
            : (Vector2)transform.position;

        return navPositionCache;
    }

    // =====================================================================
    //  NEW: Wall detection (no layers needed)
    //  A "wall" is any NON-trigger collider that isn't this NPC, another NPC,
    //  or the Player. Trigger colliders (walk zones, spotlight triggers) are
    //  ignored automatically.
    // =====================================================================

    private bool IsSolidWall(Collider2D c)
    {
        if (c == null || c.isTrigger) return false;
        if (c.transform == transform) return false;
        if (c.CompareTag("Player")) return false;

        // NPC colliders are registered once instead of using GetComponent()
        // for every physics-query hit.
        if (s_npcColliders.Contains(c)) return false;

        // NEW: respect Project Settings > Physics 2D > Layer Collision Matrix.
        // Physics2D queries (CircleCast/OverlapCircle) don't honor this matrix
        // on their own, so objects on a layer set to ignore the NPC's layer
        // would still be detected as walls without this check.
        if (Physics2D.GetIgnoreLayerCollision(gameObject.layer, c.gameObject.layer))
            return false;

        return true;
    }

    private bool CircleCastHitsWall(Vector2 start, float radius, Vector2 dir, float distance)
    {
        int count = Physics2D.CircleCast(start, radius, dir, s_solidFilter, s_castBuffer, distance);

        for (int i = 0; i < count; i++)
            if (IsSolidWall(s_castBuffer[i].collider))
                return true;

        return false;
    }

    private bool CircleOverlapsWall(Vector2 pos, float radius)
    {
        int count = Physics2D.OverlapCircle(pos, radius, s_solidFilter, s_overlapBuffer);

        for (int i = 0; i < count; i++)
            if (IsSolidWall(s_overlapBuffer[i]))
                return true;

        return false;
    }

    // =====================================================================
    //  NEW: Stuck detection
    //  Call right after ApplyMovement. If the NPC barely moved for a while:
    //  first re-path, then give up and pick a new destination.
    // =====================================================================

    private void UpdateStuckDetection()
    {
        // If this wasn't called recently, the NPC was waiting/idle: restart tracking.
        if (Time.time - stuckLastCallTime > 0.25f)
        {
            stuckCheckTimer = 0.5f;
            stuckCheckPos = GetNavPosition();
            stuckStrikes = 0;
        }

        stuckLastCallTime = Time.time;

        stuckCheckTimer -= _dt;
        if (stuckCheckTimer > 0f) return;
        stuckCheckTimer = 0.5f;

        Vector2 pos = GetNavPosition();
        bool barelyMoved = (pos - stuckCheckPos).sqrMagnitude < 0.05f * 0.05f;
        stuckCheckPos = pos;

        if (!barelyMoved)
        {
            stuckStrikes = 0;
            return;
        }

        stuckStrikes++;

        if (stuckStrikes < 3)
        {
            // First try a fresh path.
            InvalidateAStarPath();
            astarRepathTimer = 0f;
            directCheckTimer = 0f;
        }
        else
        {
            // Still stuck: give up on this target and pick a new one.
            stuckStrikes = 0;
            ChangeState(currentState == NPCState.PathWalk ? NPCState.Walk : currentState);
        }
    }

    // A* runs synchronously and never re-enters itself, so every NPC can share one
    // set of scratch buffers instead of each holding its own copy (~17 KB x 100+ NPCs).
    private void AllocateAStarBuffers()
    {
        EnsureAStarBuffers();
    }

    private void EnsureAStarBuffers()
    {
        float gridSize = Mathf.Max(0.25f, navigationGridSize);
        int radius = Mathf.CeilToInt(Mathf.Max(1f, navigationSearchRadius) / gridSize);
        int side = radius * 2 + 1;

        gridSide = side;
        gridCount = side * side;

        // Shared arrays only ever grow; a smaller grid just uses the first gridCount entries.
        if (nodePositions != null && nodePositions.Length >= gridCount)
            return;

        nodePositions = new Vector2[gridCount];
        gCosts = new float[gridCount];
        hCosts = new float[gridCount];
        parents = new int[gridCount];
        closed = new bool[gridCount];
        open = new bool[gridCount];
        walkableNodes = new bool[gridCount];
        nodeChecked = new bool[gridCount];

        openSet.Clear();
        openKeys.Clear();
        openSet.Capacity = Mathf.Max(openSet.Capacity, gridCount);
        openKeys.Capacity = Mathf.Max(openKeys.Capacity, gridCount);
    }

    private void MoveToTarget(float speed)
    {
        if (targetPos == Vector2.zero)
        {
            if (currentState == NPCState.PathWalk && isFollowingPath && pathWaypoints.Count > 0)
                targetPos = pathWaypoints[currentWaypointIndex].position;
            else
                SetDestinationForRoutine();
        }

        if (targetPos == Vector2.zero)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 current = GetNavPosition();
        Vector2 toTarget = targetPos - current;
        float reach = IsCurrentPortalTarget() ? portalReachThreshold : reachThreshold;

        if (toTarget.sqrMagnitude <= reach * reach)
        {
            FinishCurrentTarget();
            return;
        }

        bool allowDirectMovement = currentZonePath.Count <= 1 || IsCurrentPortalTarget();

        if (allowDirectMovement && CanDirectMoveCached(current, targetPos))
        {
            direction = toTarget.normalized;
            ApplyMovement(direction, speed);
            UpdateStuckDetection(); // NEW
            return;
        }

        if (!hasAStarPath)
        {
            astarRepathTimer -= _dt;
            if (astarRepathTimer <= 0f)
            {
                if (TryBuildAStarPath(current, targetPos))
                    astarRepathTimer = Mathf.Max(0.05f, astarRepathDelay);
                else
                    astarRepathTimer = 0.12f * IntervalScale;
            }

            SlowDown();
            UpdateStuckDetection();
            return;
        }

        if (astarPath == null || astarPath.Count == 0)
        {
            hasAStarPath = false;
            SlowDown();
            return;
        }

        while (astarPathIndex < astarPath.Count)
        {
            Vector2 node = astarPath[astarPathIndex];
            if ((current - node).sqrMagnitude > astarNodeReachDistance * astarNodeReachDistance)
                break;
            astarPathIndex++;
        }

        if (astarPathIndex >= astarPath.Count)
        {
            FinishCurrentTarget();
            return;
        }

        Vector2 pathTarget = astarPath[astarPathIndex];
        Vector2 toNode = pathTarget - current;

        if (toNode.sqrMagnitude <= 0.0001f)
        {
            astarPathIndex++;
            return;
        }

        Vector2 separation = GetCachedSeparation();
        bool portal = IsCurrentPortalTarget();
        float separationWeight = portal ? npcSeparationWeight * 0.12f : npcSeparationWeight;

        Vector2 finalDir = toNode.normalized + separation * separationWeight;
        if (finalDir.sqrMagnitude > 0.0001f)
            finalDir.Normalize();
        else
            finalDir = toNode.normalized;

        direction = finalDir;
        ApplyMovement(finalDir, speed);

        if (CheckCachedObstacle())
        {
            InvalidateAStarPath();
            astarRepathTimer = 0f;
        }

        UpdateStuckDetection(); // NEW
    }

    private void ApplyMovement(Vector2 moveDirection, float speed)
    {
        Vector2 targetVelocity = moveDirection * speed;
        float t = Mathf.Clamp01(groundFriction * _dt);
        rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, targetVelocity, t);
    }

    private void SlowDown()
    {
        float t = Mathf.Clamp01(groundFriction * _dt);
        rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, t);
    }

    private bool IsCurrentPortalTarget()
    {
        return portalWaypointIndices.Contains(currentZonePathIndex);
    }

    private bool CanDirectMoveCached(Vector2 start, Vector2 end)
    {
        directCheckTimer -= _dt;

        bool targetChanged =
            (cachedDirectTarget - end).sqrMagnitude > 0.0025f;

        if (targetChanged || directCheckTimer <= 0f)
        {
            directCheckTimer = 0.12f * IntervalScale;
            cachedDirectTarget = end;
            cachedDirectPathClear = CanDirectMove(start, end);
        }

        return cachedDirectPathClear;
    }

    // CHANGED: uses non-trigger collider detection instead of obstacleLayers
    private bool CanDirectMove(Vector2 start, Vector2 end)
    {
        Vector2 delta = end - start;
        float distance = delta.magnitude;
        if (distance <= 0.05f)
            return true;

        return !CircleCastHitsWall(start, navigationAgentRadius, delta / distance, distance);
    }

    private void FinishCurrentTarget()
    {
        InvalidateAStarPath();
        rb.linearVelocity = Vector2.zero;

        if (currentZonePath.Count > 0 && currentZonePathIndex < currentZonePath.Count - 1)
        {
            currentZonePathIndex++;
            targetPos = currentZonePath[currentZonePathIndex];
            return;
        }

        if (currentState == NPCState.PathWalk && isFollowingPath && pathWaypoints.Count > 0)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % pathWaypoints.Count;
            targetPos = pathWaypoints[currentWaypointIndex].position;
            return;
        }

        if (currentState == NPCState.Follow)
        {
            targetPos = Vector2.zero;
            followTargetTimer = 0f;
            return;
        }

        ChangeState(NPCState.Idle);
    }

    private void InvalidateAStarPath()
    {
        hasAStarPath = false;
        astarPath.Clear();
        astarPathIndex = 0;
    }

    private bool TryBuildAStarPath(Vector2 startPosition, Vector2 destination)
    {
        int frame = Time.frameCount;
        if (s_lastAStarFrame != frame)
        {
            s_lastAStarFrame = frame;
            s_aStarCalculationsThisFrame = 0;
        }

        if (s_aStarCalculationsThisFrame >= Mathf.Max(1, maxAStarCalculationsPerFrame))
            return false;

        s_aStarCalculationsThisFrame++;
        BuildAStarPath(startPosition, destination);
        return hasAStarPath;
    }

    private void BuildAStarPath(Vector2 startPosition, Vector2 destination)
    {
        InvalidateAStarPath();
        EnsureAStarBuffers();

        List<BoxCollider2D> zones = GetAllWalkableZoneBoxes();
        if (zones.Count == 0)
            return;

        float gridSize = Mathf.Max(0.25f, navigationGridSize);
        int radius = (gridSide - 1) / 2;
        gridOrigin = startPosition - new Vector2(radius * gridSize, radius * gridSize);

        for (int i = 0; i < gridCount; i++)
        {
            gCosts[i] = Mathf.Infinity;
            hCosts[i] = 0f;
            parents[i] = -1;
            closed[i] = false;
            open[i] = false;

            int x = i % gridSide;
            int y = i / gridSide;
            nodePositions[i] = gridOrigin + new Vector2(x * gridSize, y * gridSize);
            nodeChecked[i] = false;
        }

        int startIndex = FindNearestWalkableNodeIndex(startPosition);
        int targetIndex = FindNearestWalkableNodeIndex(destination);

        if (startIndex < 0 || targetIndex < 0)
            return;

        if (startIndex == targetIndex)
        {
            astarPath.Add(destination);
            hasAStarPath = true;
            return;
        }

        openSet.Clear();
        openKeys.Clear();
        gCosts[startIndex] = 0f;
        hCosts[startIndex] = Heuristic(nodePositions[startIndex], nodePositions[targetIndex]);
        open[startIndex] = true;
        HeapPush(startIndex, hCosts[startIndex]);

        while (openSet.Count > 0)
        {
            int current = HeapPop();

            // A node can be pushed more than once when a cheaper route to it is
            // found; the later (cheaper) copy is popped first, so skip stale ones.
            if (closed[current])
                continue;

            open[current] = false;
            closed[current] = true;

            if (current == targetIndex)
            {
                ReconstructAStarPath(startIndex, targetIndex);
                return;
            }

            int cx = current % gridSide;
            int cy = current / gridSide;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0)
                        continue;

                    int nx = cx + dx;
                    int ny = cy + dy;

                    if (nx < 0 || nx >= gridSide || ny < 0 || ny >= gridSide)
                        continue;

                    int neighbor = ny * gridSide + nx;

                    if (closed[neighbor])
                        continue;

                    Vector2 neighborPos = nodePositions[neighbor];

                    if (!IsNodeWalkable(neighbor))
                        continue;

                    if (dx != 0 && dy != 0)
                    {
                        int sideA = cy * gridSide + nx;
                        int sideB = ny * gridSide + cx;

                        if (!IsNodeWalkable(sideA) || !IsNodeWalkable(sideB))
                            continue;
                    }

                    float stepCost = (dx != 0 && dy != 0) ? 1.4142f : 1f;
                    float tentative = gCosts[current] + stepCost * gridSize;

                    if (tentative >= gCosts[neighbor])
                        continue;

                    parents[neighbor] = current;
                    gCosts[neighbor] = tentative;
                    hCosts[neighbor] = Heuristic(neighborPos, nodePositions[targetIndex]);

                    open[neighbor] = true;
                    HeapPush(neighbor, gCosts[neighbor] + hCosts[neighbor]);
                }
            }
        }
    }

    private void HeapPush(int node, float key)
    {
        int i = openSet.Count;
        openSet.Add(node);
        openKeys.Add(key);

        while (i > 0)
        {
            int parent = (i - 1) >> 1;
            if (openKeys[parent] <= key)
                break;

            openSet[i] = openSet[parent];
            openKeys[i] = openKeys[parent];
            i = parent;
        }

        openSet[i] = node;
        openKeys[i] = key;
    }

    private int HeapPop()
    {
        int top = openSet[0];
        int last = openSet.Count - 1;
        int node = openSet[last];
        float key = openKeys[last];

        openSet.RemoveAt(last);
        openKeys.RemoveAt(last);

        if (last > 0)
        {
            int i = 0;
            while (true)
            {
                int child = i * 2 + 1;
                if (child >= last)
                    break;

                if (child + 1 < last && openKeys[child + 1] < openKeys[child])
                    child++;

                if (openKeys[child] >= key)
                    break;

                openSet[i] = openSet[child];
                openKeys[i] = openKeys[child];
                i = child;
            }

            openSet[i] = node;
            openKeys[i] = key;
        }

        return top;
    }

    private float Heuristic(Vector2 a, Vector2 b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    // Physics-tests a node the first time A* needs it, then caches the result
    // until the next path build. Before, every path build ran ~700 OverlapCircle
    // queries up front, even for nodes A* never visited.
    private bool IsNodeWalkable(int i)
    {
        if (nodeChecked[i])
            return walkableNodes[i];

        nodeChecked[i] = true;
        Vector2 p = nodePositions[i];
        bool ok = IsWalkablePosition(p) && !IsPositionBlocked(p);
        walkableNodes[i] = ok;
        return ok;
    }

    // Expanding-ring search around the position's grid cell instead of scanning
    // (and physics-testing) every node in the grid.
    private int FindNearestWalkableNodeIndex(Vector2 position)
    {
        float gridSize = Mathf.Max(0.25f, navigationGridSize);
        int cx = Mathf.Clamp(Mathf.RoundToInt((position.x - gridOrigin.x) / gridSize), 0, gridSide - 1);
        int cy = Mathf.Clamp(Mathf.RoundToInt((position.y - gridOrigin.y) / gridSize), 0, gridSide - 1);

        int best = -1;
        float bestDistance = Mathf.Infinity;
        int foundRing = -1;

        for (int ring = 0; ring < gridSide; ring++)
        {
            // Keep looking two rings past the first hit: a diagonal neighbour
            // can be slightly closer than a straight one.
            if (foundRing >= 0 && ring > foundRing + 2)
                break;

            int minX = cx - ring, maxX = cx + ring;
            int minY = cy - ring, maxY = cy + ring;

            for (int y = minY; y <= maxY; y++)
            {
                if (y < 0 || y >= gridSide)
                    continue;

                bool edgeRow = (y == minY || y == maxY);
                int step = edgeRow ? 1 : Mathf.Max(1, maxX - minX);

                for (int x = minX; x <= maxX; x += step)
                {
                    if (x < 0 || x >= gridSide)
                        continue;

                    int i = y * gridSide + x;
                    float d = (nodePositions[i] - position).sqrMagnitude;

                    if (d >= bestDistance || !IsNodeWalkable(i))
                        continue;

                    bestDistance = d;
                    best = i;

                    if (foundRing < 0)
                        foundRing = ring;
                }
            }
        }

        return best;
    }

    private void ReconstructAStarPath(int startIndex, int endIndex)
    {
        astarReverseBuffer.Clear();

        int current = endIndex;
        int guard = 0;

        while (current >= 0 && guard++ < gridCount)
        {
            astarReverseBuffer.Add(nodePositions[current]);

            if (current == startIndex)
                break;

            current = parents[current];
        }

        if (astarReverseBuffer.Count == 0 || current != startIndex)
            return;

        astarReverseBuffer.Reverse();

        astarPath.Clear();

        if (astarReverseBuffer.Count <= 2)
        {
            for (int i = 0; i < astarReverseBuffer.Count; i++)
                astarPath.Add(astarReverseBuffer[i]);
        }
        else
        {
            astarPath.Add(astarReverseBuffer[0]);

            int currentIndex = 0;

            while (currentIndex < astarReverseBuffer.Count - 1)
            {
                int furthestVisible = currentIndex + 1;

                for (int i = currentIndex + 2; i < astarReverseBuffer.Count; i++)
                {
                    if (HasClearPath(
                        astarReverseBuffer[currentIndex],
                        astarReverseBuffer[i]))
                    {
                        furthestVisible = i;
                    }
                    else
                    {
                        break;
                    }
                }

                astarPath.Add(astarReverseBuffer[furthestVisible]);
                currentIndex = furthestVisible;
            }
        }

        astarPathIndex = 0;
        hasAStarPath = astarPath.Count > 0;

        if (hasAStarPath)
        {
            float reachSq = astarNodeReachDistance * astarNodeReachDistance;
            Vector2 currentPos = GetNavPosition();

            while (astarPathIndex < astarPath.Count &&
                   (astarPath[astarPathIndex] - currentPos).sqrMagnitude <= reachSq)
            {
                astarPathIndex++;
            }

            if (astarPathIndex >= astarPath.Count)
                hasAStarPath = false;
        }
    }

    // CHANGED: uses non-trigger collider detection instead of obstacleLayers
    private bool HasClearPath(Vector2 start, Vector2 end)
    {
        Vector2 delta = end - start;
        float distance = delta.magnitude;

        if (distance <= 0.01f)
            return true;

        return !CircleCastHitsWall(start, navigationAgentRadius, delta / distance, distance);
    }

    private List<BoxCollider2D> GetAllWalkableZoneBoxes()
    {
        BuildZoneCacheIfNeeded();

        AddOwnZonesToGlobalCache();

        return s_zoneCache;
    }

    private void BuildZoneCacheIfNeeded()
    {
        if (s_zoneCacheBuilt)
            return;

        s_zoneCache.Clear();

        GameObject[] taggedZones = null;
        try
        {
            taggedZones = GameObject.FindGameObjectsWithTag("NPC_MOVE");
        }
        catch (UnityException)
        {
            taggedZones = null;
        }

        if (taggedZones != null)
        {
            for (int i = 0; i < taggedZones.Length; i++)
            {
                if (taggedZones[i] != null &&
                    taggedZones[i].TryGetComponent(out BoxCollider2D box) &&
                    box != null &&
                    !s_zoneCache.Contains(box))
                {
                    s_zoneCache.Add(box);
                }
            }
        }

        s_zoneCacheBuilt = true;
        RebuildZoneNeighbors();
    }

    private void AddOwnZonesToGlobalCache()
    {
        // Only needs to run once per NPC (per cache rebuild). It used to run on
        // every path build and allocated via GetComponentsInChildren each time.
        if (ownZonesVersion == s_zoneCacheVersion)
            return;

        ownZonesVersion = s_zoneCacheVersion;

        bool changed = false;

        if (defaultMoveZones != null)
        {
            for (int i = 0; i < defaultMoveZones.Length; i++)
            {
                BoxCollider2D box = defaultMoveZones[i];
                if (box != null && !s_zoneCache.Contains(box))
                {
                    s_zoneCache.Add(box);
                    changed = true;
                }
            }
        }

        if (defaultMoveZoneParents != null)
        {
            for (int i = 0; i < defaultMoveZoneParents.Length; i++)
            {
                Transform parent = defaultMoveZoneParents[i];
                if (parent == null)
                    continue;

                // true = include inactive children, and this also picks up
                // a BoxCollider2D on the parent itself, if it has one.
                BoxCollider2D[] childBoxes = parent.GetComponentsInChildren<BoxCollider2D>(true);

                for (int j = 0; j < childBoxes.Length; j++)
                {
                    BoxCollider2D box = childBoxes[j];
                    if (box != null && !s_zoneCache.Contains(box))
                    {
                        s_zoneCache.Add(box);
                        changed = true;
                    }
                }
            }
        }

        if (routineZones != null)
        {
            for (int i = 0; i < routineZones.Length; i++)
            {
                BoxCollider2D[] boxes = routineZones[i].zoneBoxes;
                if (boxes == null)
                    continue;

                for (int j = 0; j < boxes.Length; j++)
                {
                    BoxCollider2D box = boxes[j];
                    if (box != null && !s_zoneCache.Contains(box))
                    {
                        s_zoneCache.Add(box);
                        changed = true;
                    }
                }
            }
        }

        if (changed)
            RebuildZoneNeighbors();
    }

    public static void InvalidateZoneCache()
    {
        s_zoneCache.Clear();
        s_zoneBoundsCache.Clear();
        s_zoneNeighbors.Clear();
        s_zoneIndexById.Clear();
        s_zoneCacheBuilt = false;
        s_zoneCacheVersion++;
    }

    private static readonly Dictionary<int, int> s_zoneIndexById = new Dictionary<int, int>(64);

    private static void RebuildZoneNeighbors()
    {
        s_zoneNeighbors.Clear();
        s_zoneIndexById.Clear();

        s_zoneBoundsCache.Clear();
        s_zoneBoundsCache.Capacity =
            Mathf.Max(s_zoneBoundsCache.Capacity, s_zoneCache.Count);

        for (int i = 0; i < s_zoneCache.Count; i++)
        {
            BoxCollider2D box = s_zoneCache[i];

            if (box == null)
            {
                s_zoneBoundsCache.Add(default);
                continue;
            }

            s_zoneBoundsCache.Add(box.bounds);

            int id = box.GetInstanceID();
            s_zoneIndexById[id] = i;
            s_zoneNeighbors[id] = new List<int>(4);
        }

        for (int i = 0; i < s_zoneCache.Count; i++)
        {
            BoxCollider2D a = s_zoneCache[i];
            if (a == null)
                continue;

            if (!s_zoneNeighbors.TryGetValue(a.GetInstanceID(), out List<int> neighbors))
                continue;

            for (int j = i + 1; j < s_zoneCache.Count; j++)
            {
                BoxCollider2D b = s_zoneCache[j];
                if (b == null)
                    continue;

                if (!BoxesOverlap(a, b))
                    continue;

                neighbors.Add(j);

                if (s_zoneNeighbors.TryGetValue(b.GetInstanceID(), out List<int> reverse))
                    reverse.Add(i);
            }
        }
    }

    private bool IsWalkablePosition(Vector2 position)
    {
        int count = s_zoneBoundsCache.Count;

        for (int i = 0; i < count; i++)
        {
            if (s_zoneCache[i] != null && s_zoneBoundsCache[i].Contains(position))
                return true;
        }

        return false;
    }

    // CHANGED: uses non-trigger collider detection instead of obstacleLayers
    private bool IsPositionBlocked(Vector2 position)
    {
        return CircleOverlapsWall(position, navigationAgentRadius);
    }

    private BoxCollider2D GetZoneBoxAtPosition(Vector2 position, List<BoxCollider2D> allZones)
    {
        for (int i = 0; i < allZones.Count; i++)
        {
            BoxCollider2D zone = allZones[i];

            if (zone != null &&
                i < s_zoneBoundsCache.Count &&
                s_zoneBoundsCache[i].Contains(position))
                return zone;
        }

        BoxCollider2D closest = null;
        float closestDistanceSq = Mathf.Infinity;

        for (int i = 0; i < allZones.Count; i++)
        {
            BoxCollider2D zone = allZones[i];
            if (zone == null)
                continue;

            Bounds bounds =
                i < s_zoneBoundsCache.Count
                    ? s_zoneBoundsCache[i]
                    : zone.bounds;

            float d = ((Vector2)bounds.center - position).sqrMagnitude;

            if (d < closestDistanceSq)
            {
                closestDistanceSq = d;
                closest = zone;
            }
        }

        return closest;
    }

    private List<BoxCollider2D> FindZonePath(
        BoxCollider2D startBox,
        BoxCollider2D targetBox,
        List<BoxCollider2D> allZones)
    {
        zonePathBuffer.Clear();

        if (startBox == null || targetBox == null)
            return null;

        if (!s_zoneIndexById.TryGetValue(startBox.GetInstanceID(), out int startIndex) ||
            !s_zoneIndexById.TryGetValue(targetBox.GetInstanceID(), out int targetIndex))
            return null;

        EnsureZoneSearchBuffers(allZones.Count);

        for (int i = 0; i < allZones.Count; i++)
        {
            zoneParents[i] = -1;
            zoneVisited[i] = false;
        }

        zoneQueue.Clear();
        zoneQueue.Enqueue(startIndex);
        zoneVisited[startIndex] = true;

        while (zoneQueue.Count > 0)
        {
            int current = zoneQueue.Dequeue();

            if (current == targetIndex)
                break;

            BoxCollider2D currentBox = allZones[current];
            if (currentBox == null ||
                !s_zoneNeighbors.TryGetValue(currentBox.GetInstanceID(), out List<int> neighbors))
                continue;

            for (int i = 0; i < neighbors.Count; i++)
            {
                int next = neighbors[i];

                if (next < 0 || next >= allZones.Count || zoneVisited[next])
                    continue;

                if (allZones[next] == null)
                    continue;

                zoneVisited[next] = true;
                zoneParents[next] = current;
                zoneQueue.Enqueue(next);
            }
        }

        if (!zoneVisited[targetIndex])
            return null;

        int node = targetIndex;
        int guard = 0;

        while (node >= 0 && guard++ <= allZones.Count)
        {
            zonePathBuffer.Add(allZones[node]);

            if (node == startIndex)
                break;

            node = zoneParents[node];
        }

        if (zonePathBuffer.Count == 0 ||
            zonePathBuffer[zonePathBuffer.Count - 1] != startBox)
            return null;

        zonePathBuffer.Reverse();
        return zonePathBuffer;
    }

    private void EnsureZoneSearchBuffers(int count)
    {
        if (zoneParents == null || zoneParents.Length < count)
        {
            zoneParents = new int[count];
            zoneVisited = new bool[count];
        }
    }

    private static bool BoxesOverlap(BoxCollider2D boxA, BoxCollider2D boxB)
    {
        if (boxA == null || boxB == null)
            return false;

        Bounds a = boxA.bounds;
        Bounds b = boxB.bounds;

        float overlapX = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
        float overlapY = Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y);

        return overlapX > 0.10f && overlapY > 0.10f;
    }

    private Vector2 GetRandomPointInBox(BoxCollider2D box, float margin)
    {
        if (box == null)
            return transform.position;

        Bounds bounds = box.bounds;

        float minX = bounds.min.x + margin;
        float maxX = bounds.max.x - margin;
        float minY = bounds.min.y + margin;
        float maxY = bounds.max.y - margin;

        if (minX > maxX)
        {
            minX = bounds.center.x;
            maxX = bounds.center.x;
        }

        if (minY > maxY)
        {
            minY = bounds.center.y;
            maxY = bounds.center.y;
        }

        return new Vector2(
            Random.Range(minX, maxX),
            Random.Range(minY, maxY)
        );
    }

    // NEW: like GetRandomPointInBox, but tries to avoid points inside walls.
    private Vector2 GetRandomOpenPointInBox(BoxCollider2D box, float margin)
    {
        Vector2 p = GetRandomPointInBox(box, margin);

        for (int i = 0; i < 12; i++)
        {
            if (!IsPositionBlocked(p))
                return p;

            p = GetRandomPointInBox(box, margin);
        }

        return p;
    }

    private BoxCollider2D GetCurrentActiveZoneBox()
    {
        if (routineZones != null)
        {
            for (int i = 0; i < routineZones.Length; i++)
            {
                if (routineZones[i].routine != currentRoutine)
                    continue;

                BoxCollider2D[] boxes = routineZones[i].zoneBoxes;
                if (boxes == null || boxes.Length == 0)
                    continue;

                int validCount = 0;
                for (int j = 0; j < boxes.Length; j++)
                    if (boxes[j] != null)
                        validCount++;

                if (validCount == 0)
                    continue;

                int selected = Random.Range(0, validCount);

                for (int j = 0; j < boxes.Length; j++)
                {
                    if (boxes[j] == null)
                        continue;

                    if (selected-- == 0)
                        return boxes[j];
                }
            }
        }

        if (defaultMoveZones != null && defaultMoveZones.Length > 0)
        {
            int validCount = 0;

            for (int i = 0; i < defaultMoveZones.Length; i++)
                if (defaultMoveZones[i] != null)
                    validCount++;

            if (validCount > 0)
            {
                int selected = Random.Range(0, validCount);

                for (int i = 0; i < defaultMoveZones.Length; i++)
                {
                    if (defaultMoveZones[i] == null)
                        continue;

                    if (selected-- == 0)
                        return defaultMoveZones[i];
                }
            }
        }

        // NEW: fall back to boxes pulled from defaultMoveZoneParents (self + children)
        // so NPCs configured only with a zone parent still get a FreeRoam target.
        if (defaultMoveZoneParents != null && defaultMoveZoneParents.Length > 0)
        {
            BuildParentZoneCache();

            if (parentZoneCache.Count > 0)
                return parentZoneCache[Random.Range(0, parentZoneCache.Count)];
        }

        return null;
    }

    private static readonly List<BoxCollider2D> s_parentZoneScratch = new List<BoxCollider2D>(16);

    // Cache parent/child zone discovery. The previous code walked the hierarchy
    // every time an NPC needed a new destination.
    private readonly List<BoxCollider2D> parentZoneCache = new List<BoxCollider2D>(16);
    private bool parentZoneCacheBuilt;

    private void BuildParentZoneCache()
    {
        if (parentZoneCacheBuilt)
            return;

        parentZoneCacheBuilt = true;
        parentZoneCache.Clear();

        if (defaultMoveZoneParents == null)
            return;

        for (int i = 0; i < defaultMoveZoneParents.Length; i++)
        {
            Transform parent = defaultMoveZoneParents[i];
            if (parent == null)
                continue;

            BoxCollider2D[] childBoxes =
                parent.GetComponentsInChildren<BoxCollider2D>(true);

            for (int j = 0; j < childBoxes.Length; j++)
            {
                BoxCollider2D box = childBoxes[j];

                if (box != null && !parentZoneCache.Contains(box))
                    parentZoneCache.Add(box);
            }
        }
    }

    private void SetDestinationForRoutine()
    {
        currentZonePath.Clear();
        portalWaypointIndices.Clear();
        currentZonePathIndex = 0;
        InvalidateAStarPath();
        astarRepathTimer = 0f;

        BoxCollider2D destinationBox = GetCurrentActiveZoneBox();
        if (destinationBox == null)
        {
            targetPos = Vector2.zero;
            return;
        }

        List<BoxCollider2D> allZones = GetAllWalkableZoneBoxes();
        Vector2 current = GetNavPosition();
        BoxCollider2D startBox = GetZoneBoxAtPosition(current, allZones);

        // CHANGED: picks a point that isn't inside a wall
        Vector2 finalDestination = GetRandomOpenPointInBox(
            destinationBox,
            Mathf.Max(0f, zoneInnerMargin + 0.3f)
        );

        if (startBox == null || startBox == destinationBox)
        {
            currentZonePath.Add(finalDestination);
            targetPos = finalDestination;
            return;
        }

        List<BoxCollider2D> boxPath = FindZonePath(startBox, destinationBox, allZones);

        if (boxPath == null || boxPath.Count <= 1)
        {
            currentZonePath.Add(finalDestination);
            targetPos = finalDestination;
            return;
        }

        currentZonePath.Add(current);

        for (int i = 0; i < boxPath.Count - 1; i++)
        {
            Vector2? portal = GetOverlappingIntersection(
                boxPath[i],
                boxPath[i + 1]
            );

            if (!portal.HasValue)
                continue;

            Vector2 portalPoint = PushPortalAwayFromExactEdge(
                portal.Value,
                boxPath[i],
                boxPath[i + 1]
            );

            currentZonePath.Add(portalPoint);
            portalWaypointIndices.Add(currentZonePath.Count - 1);
        }

        currentZonePath.Add(finalDestination);

        if (currentZonePath.Count > 0 &&
            (currentZonePath[0] - current).sqrMagnitude < 0.25f * 0.25f)
        {
            currentZonePath.RemoveAt(0);
            ShiftPortalIndices();
        }

        targetPos = currentZonePath.Count > 0
            ? currentZonePath[0]
            : finalDestination;
    }

    private void ShiftPortalIndices()
    {
        if (portalWaypointIndices.Count == 0)
            return;

        portalIndexBuffer.Clear();

        foreach (int index in portalWaypointIndices)
        {
            int newIndex = index - 1;
            if (newIndex >= 0)
                portalIndexBuffer.Add(newIndex);
        }

        portalWaypointIndices.Clear();

        for (int i = 0; i < portalIndexBuffer.Count; i++)
            portalWaypointIndices.Add(portalIndexBuffer[i]);
    }

    private Vector2? GetOverlappingIntersection(BoxCollider2D boxA, BoxCollider2D boxB)
    {
        if (boxA == null || boxB == null)
            return null;

        Bounds a = boxA.bounds;
        Bounds b = boxB.bounds;

        float minX = Mathf.Max(a.min.x, b.min.x);
        float maxX = Mathf.Min(a.max.x, b.max.x);
        float minY = Mathf.Max(a.min.y, b.min.y);
        float maxY = Mathf.Min(a.max.y, b.max.y);

        if (minX > maxX || minY > maxY)
            return null;

        float width = maxX - minX;
        float height = maxY - minY;

        // Randomize the portal inside the overlap instead of using
        // the exact center every time. This greatly reduces stacking.
        float insetX = Mathf.Min(width * 0.25f, Mathf.Max(0.04f, navigationAgentRadius));
        float insetY = Mathf.Min(height * 0.25f, Mathf.Max(0.04f, navigationAgentRadius));

        float safeMinX = minX + insetX;
        float safeMaxX = maxX - insetX;
        float safeMinY = minY + insetY;
        float safeMaxY = maxY - insetY;

        if (safeMinX > safeMaxX)
        {
            safeMinX = minX;
            safeMaxX = maxX;
        }

        if (safeMinY > safeMaxY)
        {
            safeMinY = minY;
            safeMaxY = maxY;
        }

        return new Vector2(
            Random.Range(safeMinX, safeMaxX),
            Random.Range(safeMinY, safeMaxY)
        );
    }

    private Vector2 PushPortalAwayFromExactEdge(
        Vector2 portal,
        BoxCollider2D boxA,
        BoxCollider2D boxB)
    {
        Bounds a = boxA.bounds;
        Bounds b = boxB.bounds;

        float overlapX = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
        float overlapY = Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y);

        Vector2 result = portal;
        float margin = Mathf.Max(navigationAgentRadius * 0.8f, 0.05f);

        if (overlapX < overlapY)
        {
            float centerX = (Mathf.Min(a.max.x, b.max.x) + Mathf.Max(a.min.x, b.min.x)) * 0.5f;
            result.x += result.x <= centerX ? margin : -margin;
        }
        else
        {
            float centerY = (Mathf.Min(a.max.y, b.max.y) + Mathf.Max(a.min.y, b.min.y)) * 0.5f;
            result.y += result.y <= centerY ? margin : -margin;
        }

        // A Bounds variable is already a Bounds object.
        // Do NOT use a.bounds / b.bounds here.
        if (a.Contains(result) || b.Contains(result))
            return result;

        return portal;
    }

    private readonly List<BoxCollider2D> zonePathBuffer = new List<BoxCollider2D>(32);
    private readonly List<int> portalIndexBuffer = new List<int>(16);
    private readonly Queue<int> zoneQueue = new Queue<int>(32);
    private int[] zoneParents = new int[0];
    private bool[] zoneVisited = new bool[0];

    // CHANGED: tries several offsets so the follow target isn't inside a wall
    private Vector2 GetFollowTargetPosition()
    {
        if (friend == null)
            return GetNavPosition();

        Vector2 fallback = friend.position;

        for (int i = 0; i < 8; i++)
        {
            Vector2 offset = Random.insideUnitCircle;
            if (offset.sqrMagnitude < 0.01f)
                offset = Vector2.right;

            offset.Normalize();

            Vector2 candidate = (Vector2)friend.position + offset * followDistance;

            if (i == 0)
                fallback = candidate;

            if (!IsPositionBlocked(candidate))
                return candidate;
        }

        return fallback;
    }

    private void HandleFollow()
    {
        if (currentFriend == null ||
            friend == null ||
            !currentFriend.isActiveAndEnabled)
        {
            StopFollowing();
            return;
        }

        // A friendship can end while the NPC is following.
        if (!IsFriendWith(currentFriend))
        {
            StopFollowing();
            return;
        }

        float distanceSq = (GetNavPosition() - currentFriend.GetNavPosition()).sqrMagnitude;
        float followDistanceSq = followDistance * followDistance;

        if (distanceSq <= followDistanceSq)
        {
            SlowDown();

            followTargetTimer -= _dt;
            if (followTargetTimer <= 0f)
            {
                followTargetTimer = followTargetRefreshTime;
                targetPos = GetFollowTargetPosition();
            }

            return;
        }

        followTargetTimer -= _dt;

        if (followTargetTimer <= 0f || targetPos == Vector2.zero)
        {
            followTargetTimer = followTargetRefreshTime;

            // Only pick a new spot (and throw away the A* path) if the old one
            // is no longer near the friend. Before, every refresh forced a full
            // repath even when the friend had barely moved.
            float keepRadius = followDistance * 1.25f;
            bool keepOldTarget =
                targetPos != Vector2.zero &&
                ((Vector2)friend.position - targetPos).sqrMagnitude <= keepRadius * keepRadius;

            if (!keepOldTarget)
            {
                targetPos = GetFollowTargetPosition();
                InvalidateAStarPath();
                astarRepathTimer = 0f;
            }
        }

        MoveToTarget(walkSpeed);
    }

    private void StopFollowing()
    {
        StopFollowingInternal();
        socialTimer = Random.Range(8f, 15f);

        if (currentState == NPCState.Follow)
            ChangeState(NPCState.Walk);
    }

    private void StopFollowingInternal()
    {
        if (currentFriend != null)
            currentFriend.followers.Remove(this);

        currentFriend = null;
        friend = null;
        targetPos = Vector2.zero;
        InvalidateAStarPath();
    }

    private bool CanAcceptFollower()
    {
        RemoveInvalidFollowers();
        return followers.Count < followerCapacity;
    }

    private void StartFollowing(NPCController npc)
    {
        if (npc == null || npc == this)
            return;

        if (!IsFriendWith(npc))
            return;

        if (!npc.CanAcceptFollower())
            return;

        // Do not start following a stationary NPC. This prevents followers
        // from piling up and waiting around the same spot.
        if (!IsActuallyMoving(npc))
            return;

        // Do not follow a follower, preventing long chains.
        if (npc.currentFriend != null && npc.currentFriend != this)
            return;

        StopFollowingInternal();

        currentFriend = npc;
        friend = npc.transform;

        if (!npc.followers.Contains(this))
            npc.followers.Add(this);

        followTargetTimer = 0f;
        targetPos = Vector2.zero;

        ChangeState(NPCState.Follow);
    }

    private bool IsFriendWith(NPCController npc)
    {
        return npc != null && friends.Contains(npc);
    }

    private bool CanMakeFriendWith(NPCController npc)
    {
        if (npc == null || npc == this || !npc.isActiveAndEnabled || npc.isPaused)
            return false;

        if (IsFriendWith(npc))
            return false;

        RemoveInvalidFriends();
        npc.RemoveInvalidFriends();

        if (friends.Count >= friendCapacity)
            return false;

        if (npc.friends.Count >= npc.friendCapacity)
            return false;

        return true;
    }

    private void EstablishFriendship(NPCController npc)
    {
        if (!CanMakeFriendWith(npc))
            return;

        friends.Add(npc);
        npc.friends.Add(this);
    }

    private void RemoveFriendship(NPCController npc)
    {
        if (npc == null)
            return;

        friends.Remove(npc);
        npc.friends.Remove(this);

        if (currentFriend == npc)
            StopFollowing();
    }

    private void RemoveInvalidFriends()
    {
        for (int i = friends.Count - 1; i >= 0; i--)
        {
            NPCController npc = friends[i];

            if (npc == null || !npc.isActiveAndEnabled)
                friends.RemoveAt(i);
        }
    }

    private bool IsActuallyMoving(NPCController npc)
    {
        if (npc == null || npc.rb == null)
            return false;

        return npc.rb.linearVelocity.sqrMagnitude > 0.04f;
    }

    private void TrySocialInteraction()
    {
        if (currentState == NPCState.Follow)
            return;

        if (Random.value > socialDesire)
            return;

        NPCController nearby = FindNearbyNPC();

        if (nearby == null)
            return;

        // Existing friendship: chance to follow.
        if (IsFriendWith(nearby))
        {
            // Only follow a friend who is actually moving.
            // This prevents several NPCs from gathering around a stationary friend.
            if (IsActuallyMoving(nearby) &&
                Random.value <= followFriendChance &&
                nearby.CanAcceptFollower())
            {
                StartFollowing(nearby);
            }

            return;
        }

        // New friendship is intentionally uncommon.
        if (CanMakeFriendWith(nearby) &&
            Random.value <= friendshipChance)
        {
            EstablishFriendship(nearby);

            // Becoming friends does not guarantee following.
            // The friend must also be moving, which greatly reduces clustering.
            if (IsActuallyMoving(nearby) &&
                Random.value <= followFriendChance &&
                nearby.CanAcceptFollower())
            {
                StartFollowing(nearby);
            }
        }
    }

    private NPCController FindNearbyNPC()
    {
        Vector2 position = GetNavPosition();

        int hitCount = Physics2D.OverlapCircle(
            position,
            socialDetectionRange,
            GetNpcFilter(),
            s_socialBuffer
        );

        NPCController bestFriend = null;
        NPCController bestCandidate = null;

        float bestFriendDistance = Mathf.Infinity;
        float bestCandidateDistance = Mathf.Infinity;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D col = s_socialBuffer[i];

            if (col == null)
                continue;

            if (!s_npcByCollider.TryGetValue(col, out NPCController npc) ||
                npc == null ||
                npc == this ||
                npc.isPaused ||
                !npc.isActiveAndEnabled)
                continue;

            float distanceSq =
                (position - npc.GetNavPosition()).sqrMagnitude;

            if (IsFriendWith(npc))
            {
                // Prefer friends that are actually moving so social checks do not
                // repeatedly select a stationary NPC and create a cluster.
                if (IsActuallyMoving(npc) && distanceSq < bestFriendDistance)
                {
                    bestFriendDistance = distanceSq;
                    bestFriend = npc;
                }

                continue;
            }

            if (distanceSq < bestCandidateDistance)
            {
                bestCandidateDistance = distanceSq;
                bestCandidate = npc;
            }
        }

        return bestFriend != null ? bestFriend : bestCandidate;
    }

    private void TryBreakFriendship()
    {
        RemoveInvalidFriends();

        if (friends.Count == 0)
            return;

        if (Random.value > friendshipBreakChance)
            return;

        int index = Random.Range(0, friends.Count);
        NPCController npc = friends[index];

        RemoveFriendship(npc);

        // If the other NPC is still active, it also forgets this friendship.
        if (npc != null)
            npc.RemoveInvalidFriends();
    }

    private void RemoveInvalidFollowers()
    {
        for (int i = followers.Count - 1; i >= 0; i--)
        {
            NPCController npc = followers[i];

            if (npc == null ||
                !npc.isActiveAndEnabled ||
                npc.currentFriend != this)
            {
                followers.RemoveAt(i);
            }
        }
    }

    private void RemoveAllFriendships()
    {
        for (int i = friends.Count - 1; i >= 0; i--)
        {
            NPCController npc = friends[i];

            if (npc != null)
                npc.friends.Remove(this);
        }

        friends.Clear();
    }

    // CHANGED: uses non-trigger collider detection instead of obstacleLayers
    private bool CheckCachedObstacle()
    {
        if (direction.sqrMagnitude < 0.01f)
        {
            cachedObstacleAhead = false;
            return false;
        }

        obstacleCheckTimer -= _dt;

        if (obstacleCheckTimer <= 0f)
        {
            obstacleCheckTimer = 0.08f * IntervalScale;

            cachedObstacleAhead = CircleCastHitsWall(
                GetNavPosition(),
                obstacleSensorRadius,
                direction,
                obstacleDetectionDistance
            );
        }

        return cachedObstacleAhead;
    }

    // Solid (non-trigger) colliders on the NPC layer mask only. Previously these
    // queries also returned every wall and walk-zone trigger in range, which
    // wasted time and could fill the 32-slot buffer before any NPC was reached.
    private ContactFilter2D GetNpcFilter()
    {
        ContactFilter2D f = default;
        f.useTriggers = false;
        f.useLayerMask = true;
        f.layerMask = npcLayerMask;
        return f;
    }

    private Vector2 GetCachedSeparation()
    {
        separationTimer -= _dt;

        if (separationTimer > 0f)
            return cachedSeparation;

        separationTimer = Mathf.Max(0.05f, separationUpdateInterval) * IntervalScale;

        Vector2 position = GetNavPosition();

        int hitCount = Physics2D.OverlapCircle(
            position,
            npcSeparationRadius,
            GetNpcFilter(),
            s_separationBuffer
        );

        Vector2 separation = Vector2.zero;
        int count = 0;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D col = s_separationBuffer[i];

            if (col == null || col.gameObject == gameObject)
                continue;

            if (!s_npcByCollider.TryGetValue(col, out NPCController npc) ||
                npc == null)
                continue;

            Vector2 away = position - npc.GetNavPosition();
            float distanceSq = away.sqrMagnitude;

            if (distanceSq <= 0.0025f)
                continue;

            float distance = Mathf.Sqrt(distanceSq);
            separation += away / distance / distance;
            count++;
        }

        if (count > 0)
            separation /= count;

        cachedSeparation = separation;
        return cachedSeparation;
    }

    private void EvaluateBrain()
    {
        if (currentState == NPCState.Follow)
            return;

        float decision = Random.value;

        bool canPathWalk =
            isFollowingPath &&
            pathWaypoints.Count > 0 &&
            (currentRoutine == CampusRoutine.FreeRoam ||
             currentRoutine == CampusRoutine.LunchBreak);

        if (canPathWalk && decision < 0.20f)
        {
            ChangeState(NPCState.PathWalk);
            return;
        }

        float socialChance =
            (currentRoutine == CampusRoutine.LunchBreak ||
             currentRoutine == CampusRoutine.FreeRoam)
                ? 0.20f
                : 0.04f;

        if (decision < 0.20f + socialChance)
        {
            TrySocialInteraction();

            if (currentState != NPCState.Follow)
                ChangeState(NPCState.Walk);

            return;
        }

        ChangeState(
            Random.value < runChance
                ? NPCState.Run
                : NPCState.Walk
        );
    }

    public void SetPaused(bool paused)
    {
        if (isPaused == paused)
            return;

        isPaused = paused;

        if (isPaused)
        {
            rb.linearVelocity = Vector2.zero;
            rb.constraints = RigidbodyConstraints2D.FreezePosition | RigidbodyConstraints2D.FreezeRotation;
            if (isOnScreen)
                Animate();
        }
        else
        {
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
    }

    public void SetRoutine(
        CampusRoutine newRoutine,
        bool forceBreakSocial = true)
    {
        currentRoutine = newRoutine;
        routineTimer = routineDuration;

        if (forceBreakSocial)
        {
            // Routine changes stop following, but do NOT erase
            // the actual friendship. Friends can reconnect later.
            StopFollowingInternal();
            if (isPaused) SetPaused(false);
        }

        if (currentRoutine == CampusRoutine.MorningClasses ||
            currentRoutine == CampusRoutine.AfternoonStudy)
        {
            ChangeState(Random.value < runChance ? NPCState.Run : NPCState.Walk);
        }
        else
        {
            ChangeState(NPCState.Walk);
        }
    }

    private void ShiftRoutine()
    {
        CampusRoutine next = routineMode == RoutineSelectionMode.Random
            ? GetRandomRoutine(currentRoutine)
            : (CampusRoutine)(((int)currentRoutine + 1) % 3);

        SetRoutine(next, true);
    }

    // Picks a routine at random. When exclude is passed, that routine is
    // skipped so an NPC doesn't "shift" into the routine it's already in.
    private CampusRoutine GetRandomRoutine(CampusRoutine? exclude = null)
    {
        int count = 3;

        if (!exclude.HasValue || count <= 1)
            return (CampusRoutine)Random.Range(0, count);

        int roll = Random.Range(0, count - 1);
        return roll >= (int)exclude.Value ? (CampusRoutine)(roll + 1) : (CampusRoutine)roll;
    }

    private void ChangeState(NPCState newState)
    {
        currentState = newState;

        isIdle = false;
        isWalking = false;
        isRunning = false;
        isFollowing = false;
        isPathWalking = false;

        targetPos = Vector2.zero;
        currentZonePath.Clear();
        portalWaypointIndices.Clear();
        currentZonePathIndex = 0;

        InvalidateAStarPath();
        astarRepathTimer = 0f;

        // NEW: fresh state, fresh stuck tracking
        stuckStrikes = 0;

        switch (newState)
        {
            case NPCState.Idle:
                isIdle = true;
                idleTimer = Random.Range(2f, 5f);
                rb.linearVelocity = Vector2.zero;
                rb.constraints =
                    //RigidbodyConstraints2D.FreezePosition |
                    RigidbodyConstraints2D.FreezeRotation;
                break;

            case NPCState.Walk:
                isWalking = true;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                SetDestinationForRoutine();
                break;

            case NPCState.Run:
                isRunning = true;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                SetDestinationForRoutine();
                break;

            case NPCState.Follow:
                isFollowing = true;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                targetPos = Vector2.zero;
                followTargetTimer = 0f;
                break;

            case NPCState.PathWalk:
                isPathWalking = true;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;

                if (pathWaypoints.Count > 0)
                    targetPos = pathWaypoints[currentWaypointIndex].position;
                else
                    SetDestinationForRoutine();
                break;
        }
    }

    private void SetupWaypoints()
    {
        pathWaypoints.Clear();

        if (defaultMoveZones == null)
        {
            isFollowingPath = false;
            return;
        }

        for (int i = 0; i < defaultMoveZones.Length; i++)
        {
            BoxCollider2D zone = defaultMoveZones[i];

            if (zone == null)
                continue;

            foreach (Transform child in zone.transform)
                pathWaypoints.Add(child);
        }

        isFollowingPath = pathWaypoints.Count > 0;

        if (isFollowingPath)
            currentWaypointIndex = Random.Range(0, pathWaypoints.Count);
    }

    private float _dt;             // time step for this NPC's logic tick
    private float accumulatedDt;   // time banked while skipping off-screen frames

    private Vector2 lastAnimatedDirection = Vector2.down;
    private bool animatorMoving;

    private void Animate()
    {
        if (anim == null || !anim.enabled)
            return;

        bool moving = rb.linearVelocity.sqrMagnitude > 0.01f;

        if (isPaused)
        {
            rb.linearVelocity = Vector2.zero;
            moving = false;
        }

        if (animatorMoving != moving)
        {
            animatorMoving = moving;
            anim.SetBool(IsMoving, moving);
        }

        if (moving)
        {
            Vector2 dir = direction.sqrMagnitude > 0.001f
                ? direction
                : lastDirection;

            if ((dir - lastAnimatedDirection).sqrMagnitude > 0.0025f)
            {
                anim.SetFloat(MoveX, dir.x);
                anim.SetFloat(MoveY, dir.y);
                lastAnimatedDirection = dir;
            }

            lastDirection = dir;
        }
        else
        {
            if ((lastDirection - lastAnimatedDirection).sqrMagnitude > 0.0025f)
            {
                anim.SetFloat(MoveX, lastDirection.x);
                anim.SetFloat(MoveY, lastDirection.y);
                lastAnimatedDirection = lastDirection;
            }
        }
    }

    private static readonly Dictionary<GameObject, Stack<NPCControllerAfterImageLifetime>> s_afterImagePools =
        new Dictionary<GameObject, Stack<NPCControllerAfterImageLifetime>>(4);

    private static NPCControllerAfterImageLifetime RentAfterImage(GameObject prefab, Vector3 position)
    {
        if (!s_afterImagePools.TryGetValue(prefab, out Stack<NPCControllerAfterImageLifetime> pool))
        {
            pool = new Stack<NPCControllerAfterImageLifetime>(32);
            s_afterImagePools[prefab] = pool;
        }

        // Skip entries destroyed by a scene unload.
        while (pool.Count > 0)
        {
            NPCControllerAfterImageLifetime pooled = pool.Pop();
            if (pooled != null)
            {
                s_activeAfterImages++;
                return pooled;
            }
        }

        GameObject ghost = Instantiate(prefab, position, Quaternion.identity);
        SpriteRenderer ghostRenderer = ghost.GetComponent<SpriteRenderer>();

        if (ghostRenderer == null)
        {
            Destroy(ghost);
            return null;
        }

        NPCControllerAfterImageLifetime lifetime = ghost.GetComponent<NPCControllerAfterImageLifetime>();
        if (lifetime == null)
            lifetime = ghost.AddComponent<NPCControllerAfterImageLifetime>();

        lifetime.Setup(prefab, ghostRenderer);
        s_activeAfterImages++;
        return lifetime;
    }

    internal static void ReturnAfterImage(GameObject prefab, NPCControllerAfterImageLifetime ghost)
    {
        if (prefab == null || ghost == null)
            return;

        if (!s_afterImagePools.TryGetValue(prefab, out Stack<NPCControllerAfterImageLifetime> pool))
        {
            pool = new Stack<NPCControllerAfterImageLifetime>(32);
            s_afterImagePools[prefab] = pool;
        }

        pool.Push(ghost);
    }

    private void SpawnAfterImage()
    {
        // If the NPC's sprite is disabled or faded out (hidden on another floor), DON'T spawn trails!
        if (spriteRenderer == null || !spriteRenderer.enabled || spriteRenderer.color.a <= 0.05f)
            return;

        if (afterImagePrefab == null)
            return;

        if (maxGlobalAfterImages > 0 &&
            s_activeAfterImages >= maxGlobalAfterImages)
            return;

        NPCControllerAfterImageLifetime ghost = RentAfterImage(afterImagePrefab, transform.position);
        if (ghost == null)
            return;

        Transform ghostTransform = ghost.transform;
        ghostTransform.SetPositionAndRotation(transform.position, Quaternion.identity);
        ghostTransform.localScale = transform.localScale;

        SpriteRenderer ghostRenderer = ghost.Renderer;
        ghostRenderer.sprite = spriteRenderer.sprite;
        ghostRenderer.flipX = spriteRenderer.flipX;
        ghostRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
        ghostRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;

        if (useRGBAfterImages)
        {
            ghostRenderer.color = rgbColors[colorIndex];
            colorIndex = (colorIndex + 1) % rgbColors.Length;
        }
        else
        {
            ghostRenderer.color = ghost.DefaultColor;
        }

        ghost.Begin();
    }

    internal static void NotifyAfterImageDestroyed()
    {
        if (s_activeAfterImages > 0)
            s_activeAfterImages--;
    }

    // CHANGED: any solid (non-trigger) wall hit forces a fresh path
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // NPC separation is handled by the throttled steering system.
        // IsSolidWall ignores other NPCs and the Player.
        if (!IsSolidWall(collision.collider))
            return;

        // A genuine obstacle hit - just force a fresh path calculation.
        InvalidateAStarPath();
        astarRepathTimer = 0f;
    }

    private void OnDisable()
    {
        if (mainCollider != null)
        {
            s_npcColliders.Remove(mainCollider);
            s_npcByCollider.Remove(mainCollider);
        }

        navPositionCacheFrame = -1;

        StopFollowingInternal();
        RemoveAllFriendships();

        for (int i = followers.Count - 1; i >= 0; i--)
        {
            NPCController follower = followers[i];

            if (follower != null &&
                follower.currentFriend == this)
            {
                follower.currentFriend = null;
                follower.friend = null;
                follower.targetPos = Vector2.zero;
                follower.InvalidateAStarPath();

                if (follower.currentState == NPCState.Follow)
                    follower.ChangeState(NPCState.Walk);
            }
        }

        followers.Clear();
    }

    private void OnDestroy()
    {
    }

    private void OnValidate()
    {
        minFollowers = Mathf.Clamp(minFollowers, 1, 4);
        maxFollowers = Mathf.Clamp(maxFollowers, minFollowers, 4);
        maxFriends = Mathf.Clamp(maxFriends, 1, 3);

        walkSpeed = Mathf.Max(0f, walkSpeed);
        runSpeed = Mathf.Max(walkSpeed, runSpeed);
        navigationGridSize = Mathf.Max(0.25f, navigationGridSize);
        navigationSearchRadius = Mathf.Max(navigationGridSize, navigationSearchRadius);
        navigationAgentRadius = Mathf.Max(0.01f, navigationAgentRadius);
        reachThreshold = Mathf.Max(0.01f, reachThreshold);
        portalReachThreshold = Mathf.Max(0.01f, portalReachThreshold);
        npcSeparationRadius = Mathf.Max(0.01f, npcSeparationRadius);
        socialDetectionRange = Mathf.Max(0.1f, socialDetectionRange);

        parentZoneCacheBuilt = false;
        ownZonesVersion = -1;

        if (Application.isPlaying && rb != null)
        {
            ConfigureWallFilter();
            AllocateAStarBuffers();
            SetupWaypoints();
        }
    }

    private void UpdateVisibility()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return;

        Vector2 fromCamera = (Vector2)(transform.position - mainCamera.transform.position);
        isFarFromCamera = fromCamera.sqrMagnitude > farNpcDistance * farNpcDistance;

        Vector3 screen = mainCamera.WorldToViewportPoint(transform.position);

        float worldHeight = mainCamera.orthographicSize * 2f;
        float worldWidth = worldHeight * mainCamera.aspect;

        float padY = offscreenPadding / Mathf.Max(0.01f, worldHeight);
        float padX = offscreenPadding / Mathf.Max(0.01f, worldWidth);

        bool visible =
            screen.z > 0f &&
            screen.x >= -padX &&
            screen.x <= 1f + padX &&
            screen.y >= -padY &&
            screen.y <= 1f + padY;

        if (visible == isOnScreen)
            return;

        isOnScreen = visible;

        if (rb != null)
            rb.interpolation = visible ? RigidbodyInterpolation2D.Interpolate : RigidbodyInterpolation2D.None;

        if (spriteRenderer != null && disableRendererOffscreen)
            spriteRenderer.enabled = visible;

        if (anim != null && disableAnimatorOffscreen)
        {
            anim.enabled = visible;

            if (!visible)
            {
                animatorMoving = false;
                anim.SetBool(IsMoving, false);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 position =
            Application.isPlaying
                ? GetNavPosition()
                : transform.position;

        Gizmos.DrawWireSphere(position, socialDetectionRange);
        Gizmos.DrawWireSphere(position, npcSeparationRadius);

        if (Application.isPlaying && direction.sqrMagnitude > 0.01f)
        {
            Gizmos.DrawLine(
                position,
                position + direction * obstacleDetectionDistance
            );
        }

        if (Application.isPlaying &&
            astarPath != null &&
            astarPath.Count > 0)
        {
            Gizmos.color = Color.yellow;

            Vector2 previous = position;

            for (int i = astarPathIndex; i < astarPath.Count; i++)
            {
                Gizmos.DrawWireSphere(astarPath[i], 0.12f);
                Gizmos.DrawLine(previous, astarPath[i]);
                previous = astarPath[i];
            }
        }

        if (Application.isPlaying &&
            currentZonePath != null &&
            currentZonePath.Count > 0)
        {
            for (int i = 0; i < currentZonePath.Count; i++)
            {
                bool portal = portalWaypointIndices.Contains(i);
                Gizmos.color = portal ? Color.cyan : Color.green;

                Gizmos.DrawWireSphere(
                    currentZonePath[i],
                    portal ? 0.30f : 0.18f
                );

                if (i < currentZonePath.Count - 1)
                    Gizmos.DrawLine(
                        currentZonePath[i],
                        currentZonePath[i + 1]
                    );
            }
        }

        if (Application.isPlaying &&
            currentState == NPCState.Follow &&
            friend != null)
        {
            Gizmos.color = Color.magenta;

            Gizmos.DrawLine(position, friend.position);
            Gizmos.DrawWireSphere(friend.position, followDistance);
        }
    }
}


/// <summary>
/// Lifetime component for pooled NPC after-images. Ghosts are switched off and
/// reused instead of being destroyed, so running NPCs no longer allocate garbage.
/// </summary>
public sealed class NPCControllerAfterImageLifetime : MonoBehaviour
{
    private const float Lifetime = 0.25f;

    private GameObject prefabKey;
    private bool inUse;

    public SpriteRenderer Renderer { get; private set; }
    public Color DefaultColor { get; private set; }

    internal void Setup(GameObject prefab, SpriteRenderer spriteRenderer)
    {
        prefabKey = prefab;
        Renderer = spriteRenderer;
        DefaultColor = spriteRenderer.color;
    }

    // Call after the ghost has been positioned and styled.
    public void Begin()
    {
        inUse = true;
        gameObject.SetActive(true);
        CancelInvoke();
        Invoke(nameof(Expire), Lifetime);
    }

    private void Expire()
    {
        inUse = false;
        NPCController.NotifyAfterImageDestroyed();
        gameObject.SetActive(false);
        NPCController.ReturnAfterImage(prefabKey, this);
    }

    private void OnDestroy()
    {
        // Only count ghosts that were still active when destroyed (e.g. scene unload).
        if (inUse)
            NPCController.NotifyAfterImageDestroyed();
    }
}