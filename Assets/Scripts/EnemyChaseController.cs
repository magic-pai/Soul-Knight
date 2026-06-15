using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public sealed class EnemyChaseController : MonoBehaviour
{
    private static readonly Vector3Int[] NeighborOffsets =
    {
        new(1, 0, 0),
        new(-1, 0, 0),
        new(0, 1, 0),
        new(0, -1, 0),
        new(1, 1, 0),
        new(1, -1, 0),
        new(-1, 1, 0),
        new(-1, -1, 0)
    };

    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float waypointReachDistance = 0.08f;
    [SerializeField] private float stoppingDistance = 0.25f;
    [SerializeField] private float pathRefreshInterval = 0.25f;
    [SerializeField] private string navigationTilemapName = "terrian1";
    [SerializeField] private int maxSearchNodes = 600;
    [SerializeField] private int nearestWalkableSearchRadius = 6;
    [SerializeField] private int contactDamage = 1;
    [SerializeField] private float contactDamagePadding = 0.02f;

    private readonly List<Vector2> path = new();
    private readonly Dictionary<Vector3Int, float> gScore = new();
    private readonly Dictionary<Vector3Int, Vector3Int> cameFrom = new();
    private readonly List<Vector3Int> openSet = new();
    private readonly HashSet<Vector3Int> closedSet = new();

    private Rigidbody2D rigidBody;
    private CircleCollider2D circleCollider;
    private Transform target;
    private PlayerHealth targetHealth;
    private Collider2D targetCollider;
    private Collider2D ignoredTargetCollider;
    private GridCollisionSetup gridSetup;
    private Grid grid;
    private Tilemap navigationTilemap;
    private BoundsInt navigationBounds;
    private int waypointIndex;
    private float nextPathRefreshTime;
    private Vector3Int lastStartCell;
    private Vector3Int lastGoalCell;
    private bool hasPath;

    private void Awake()
    {
        rigidBody = GetComponent<Rigidbody2D>();
        circleCollider = GetComponent<CircleCollider2D>();
        ConfigurePhysics();
    }

    private void OnEnable()
    {
        ResolveReferences();
        RefreshPath(force: true);
    }

    private void FixedUpdate()
    {
        ResolveReferences();

        if (target == null)
        {
            return;
        }

        RefreshPath(force: false);
        MoveTowardTarget();
        TryDamageTargetByOverlap();
    }

    private void OnDisable()
    {
        if (ignoredTargetCollider != null && circleCollider != null)
        {
            Physics2D.IgnoreCollision(circleCollider, ignoredTargetCollider, false);
            ignoredTargetCollider = null;
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDamagePlayer(collision.collider);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    private void ConfigurePhysics()
    {
        rigidBody.gravityScale = 0f;
        rigidBody.freezeRotation = true;
        rigidBody.interpolation = RigidbodyInterpolation2D.Interpolate;
        rigidBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        circleCollider.isTrigger = false;
    }

    private void ResolveReferences()
    {
        if (target == null)
        {
            targetHealth = FindFirstObjectByType<PlayerHealth>();
            if (targetHealth == null)
            {
                PlayerController player = FindFirstObjectByType<PlayerController>();
                targetHealth = player != null ? player.GetComponent<PlayerHealth>() : null;
            }

            target = targetHealth != null ? targetHealth.transform : null;
        }

        if (targetHealth != null && targetCollider == null)
        {
            targetCollider = targetHealth.GetComponent<Collider2D>();
        }

        IgnoreTargetCollision();

        if (grid != null && navigationTilemap != null && gridSetup != null)
        {
            return;
        }

        gridSetup = FindFirstObjectByType<GridCollisionSetup>();
        if (gridSetup != null)
        {
            grid = gridSetup.GetComponent<Grid>();
            navigationTilemap = gridSetup.MapTilemap;
        }

        if (grid == null)
        {
            grid = FindFirstObjectByType<Grid>();
        }

        if (navigationTilemap == null)
        {
            Tilemap[] tilemaps = FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
            foreach (Tilemap tilemap in tilemaps)
            {
                if (tilemap.name == navigationTilemapName)
                {
                    navigationTilemap = tilemap;
                    break;
                }
            }
        }

        if (grid != null)
        {
            navigationBounds = gridSetup != null && gridSetup.TryGetNavigationBounds(out BoundsInt bounds)
                ? bounds
                : CalculateNavigationBounds(grid);
        }
    }

    private void IgnoreTargetCollision()
    {
        if (circleCollider == null || targetCollider == null || ignoredTargetCollider == targetCollider)
        {
            return;
        }

        if (ignoredTargetCollider != null)
        {
            Physics2D.IgnoreCollision(circleCollider, ignoredTargetCollider, false);
        }

        Physics2D.IgnoreCollision(circleCollider, targetCollider, true);
        ignoredTargetCollider = targetCollider;
    }

    private void RefreshPath(bool force)
    {
        if (grid == null || navigationTilemap == null)
        {
            path.Clear();
            hasPath = false;
            return;
        }

        Vector3Int startCell = grid.WorldToCell(rigidBody.position);
        Vector3Int goalCell = grid.WorldToCell(target.position);

        if (!force && Time.time < nextPathRefreshTime && startCell == lastStartCell && goalCell == lastGoalCell)
        {
            return;
        }

        nextPathRefreshTime = Time.time + pathRefreshInterval;
        lastStartCell = startCell;
        lastGoalCell = goalCell;

        if (!TryFindNearestWalkable(startCell, out Vector3Int walkableStart)
            || !TryFindNearestWalkable(goalCell, out Vector3Int walkableGoal)
            || !TryFindPath(walkableStart, walkableGoal, path))
        {
            path.Clear();
            waypointIndex = 0;
            hasPath = false;
            return;
        }

        waypointIndex = path.Count > 1 ? 1 : 0;
        hasPath = true;
    }

    private void MoveTowardTarget()
    {
        Vector2 currentPosition = rigidBody.position;
        Vector2 targetPosition = target.position;

        if (Vector2.Distance(currentPosition, targetPosition) <= stoppingDistance)
        {
            return;
        }

        if (navigationTilemap != null && !hasPath)
        {
            return;
        }

        Vector2 destination = GetMoveDestination(targetPosition);
        Vector2 direction = destination - currentPosition;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        float maxDistance = moveSpeed * Time.fixedDeltaTime;
        Vector2 nextPosition = currentPosition + direction.normalized * Mathf.Min(maxDistance, direction.magnitude);
        rigidBody.MovePosition(nextPosition);
    }

    private Vector2 GetMoveDestination(Vector2 fallbackTarget)
    {
        if (path.Count <= 1 || waypointIndex >= path.Count)
        {
            return fallbackTarget;
        }

        Vector2 currentPosition = rigidBody.position;
        while (waypointIndex < path.Count - 1
            && Vector2.Distance(currentPosition, path[waypointIndex]) <= waypointReachDistance)
        {
            waypointIndex++;
        }

        return path[waypointIndex];
    }

    private bool TryFindPath(Vector3Int start, Vector3Int goal, List<Vector2> result)
    {
        result.Clear();
        openSet.Clear();
        closedSet.Clear();
        gScore.Clear();
        cameFrom.Clear();

        openSet.Add(start);
        gScore[start] = 0f;

        int searchedNodes = 0;
        while (openSet.Count > 0 && searchedNodes < maxSearchNodes)
        {
            searchedNodes++;
            Vector3Int current = PopBestOpenCell(goal);

            if (current == goal)
            {
                BuildWorldPath(current, result);
                return true;
            }

            closedSet.Add(current);

            foreach (Vector3Int offset in NeighborOffsets)
            {
                Vector3Int neighbor = current + offset;
                if (closedSet.Contains(neighbor) || !CanMoveBetween(current, neighbor, offset))
                {
                    continue;
                }

                float tentativeScore = gScore[current] + MovementCost(offset);
                if (gScore.TryGetValue(neighbor, out float previousScore) && tentativeScore >= previousScore)
                {
                    continue;
                }

                cameFrom[neighbor] = current;
                gScore[neighbor] = tentativeScore;

                if (!openSet.Contains(neighbor))
                {
                    openSet.Add(neighbor);
                }
            }
        }

        return false;
    }

    private Vector3Int PopBestOpenCell(Vector3Int goal)
    {
        int bestIndex = 0;
        float bestScore = float.PositiveInfinity;

        for (int i = 0; i < openSet.Count; i++)
        {
            Vector3Int cell = openSet[i];
            float score = gScore[cell] + Heuristic(cell, goal);
            if (score < bestScore)
            {
                bestScore = score;
                bestIndex = i;
            }
        }

        Vector3Int bestCell = openSet[bestIndex];
        openSet.RemoveAt(bestIndex);
        return bestCell;
    }

    private void BuildWorldPath(Vector3Int goal, List<Vector2> result)
    {
        List<Vector3Int> cells = new() { goal };
        Vector3Int current = goal;

        while (cameFrom.TryGetValue(current, out Vector3Int previous))
        {
            current = previous;
            cells.Add(current);
        }

        cells.Reverse();

        foreach (Vector3Int cell in cells)
        {
            result.Add(grid.GetCellCenterWorld(cell));
        }
    }

    private bool CanMoveBetween(Vector3Int current, Vector3Int next, Vector3Int offset)
    {
        if (!IsWalkable(next))
        {
            return false;
        }

        if (offset.x == 0 || offset.y == 0)
        {
            return true;
        }

        Vector3Int horizontal = current + new Vector3Int(offset.x, 0, 0);
        Vector3Int vertical = current + new Vector3Int(0, offset.y, 0);
        return IsWalkable(horizontal) && IsWalkable(vertical);
    }

    private bool IsWalkable(Vector3Int cell)
    {
        if (!navigationBounds.Contains(cell))
        {
            return false;
        }

        if (gridSetup != null)
        {
            return gridSetup.IsWalkableCell(cell);
        }

        if (navigationTilemap == null)
        {
            return false;
        }

        TileBase tile = navigationTilemap.GetTile(cell);
        return tile != null && !HasTileCollider(tile);
    }

    private bool TryFindNearestWalkable(Vector3Int origin, out Vector3Int nearest)
    {
        if (IsWalkable(origin))
        {
            nearest = origin;
            return true;
        }

        for (int radius = 1; radius <= nearestWalkableSearchRadius; radius++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    if (Mathf.Abs(x) != radius && Mathf.Abs(y) != radius)
                    {
                        continue;
                    }

                    Vector3Int candidate = origin + new Vector3Int(x, y, 0);
                    if (IsWalkable(candidate))
                    {
                        nearest = candidate;
                        return true;
                    }
                }
            }
        }

        nearest = origin;
        return false;
    }

    private BoundsInt CalculateNavigationBounds(Grid rootGrid)
    {
        Tilemap[] tilemaps = rootGrid.GetComponentsInChildren<Tilemap>();
        bool hasBounds = false;
        int minX = 0;
        int minY = 0;
        int maxX = 0;
        int maxY = 0;

        foreach (Tilemap tilemap in tilemaps)
        {
            BoundsInt bounds = tilemap.cellBounds;
            if (bounds.size.x <= 0 || bounds.size.y <= 0)
            {
                continue;
            }

            if (!hasBounds)
            {
                minX = bounds.xMin;
                minY = bounds.yMin;
                maxX = bounds.xMax;
                maxY = bounds.yMax;
                hasBounds = true;
                continue;
            }

            minX = Mathf.Min(minX, bounds.xMin);
            minY = Mathf.Min(minY, bounds.yMin);
            maxX = Mathf.Max(maxX, bounds.xMax);
            maxY = Mathf.Max(maxY, bounds.yMax);
        }

        return hasBounds
            ? new BoundsInt(minX, minY, 0, maxX - minX, maxY - minY, 1)
            : new BoundsInt(-50, -50, 0, 100, 100, 1);
    }

    private void TryDamagePlayer(Collider2D other)
    {
        PlayerHealth health = other.GetComponent<PlayerHealth>();
        if (health != null)
        {
            health.TryTakeContactDamage(contactDamage);
        }
    }

    private void TryDamageTargetByOverlap()
    {
        if (targetHealth == null || targetCollider == null || circleCollider == null)
        {
            return;
        }

        ColliderDistance2D distance = circleCollider.Distance(targetCollider);
        if (distance.isOverlapped || distance.distance <= contactDamagePadding)
        {
            targetHealth.TryTakeContactDamage(contactDamage);
        }
    }

    private static float MovementCost(Vector3Int offset)
    {
        return offset.x != 0 && offset.y != 0 ? 1.4142135f : 1f;
    }

    private static bool HasTileCollider(TileBase tile)
    {
        return tile is Tile unityTile && unityTile.colliderType != Tile.ColliderType.None;
    }

    private static float Heuristic(Vector3Int a, Vector3Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        int min = Mathf.Min(dx, dy);
        int max = Mathf.Max(dx, dy);
        return max + (1.4142135f - 1f) * min;
    }
}
