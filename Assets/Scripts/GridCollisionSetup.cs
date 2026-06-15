using UnityEngine;
using UnityEngine.Tilemaps;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(Grid))]
public sealed class GridCollisionSetup : MonoBehaviour
{
    [SerializeField] private string mapTilemapName = "terrian1";
    [SerializeField] private TileBase[] walkableTiles;
    [SerializeField] private TileBase[] obstacleTiles;
    [SerializeField] private Vector2 boundaryPadding = Vector2.zero;
    [SerializeField] private float boundaryEdgeRadius;
    [SerializeField] private int maximumTileChangeCount = 1000;

    private bool isConfiguring;
    private Tilemap cachedMapTilemap;

    public Tilemap MapTilemap => ResolveMapTilemap();

    private void Awake()
    {
        RequestConfigureColliders();
    }

    private void OnEnable()
    {
        RequestConfigureColliders();
    }

    private void OnValidate()
    {
        RequestConfigureColliders();
    }

    private void RequestConfigureColliders()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EditorApplication.delayCall -= ConfigureColliders;
            EditorApplication.delayCall += ConfigureColliders;
            return;
        }
#endif

        ConfigureColliders();
    }

    public void ConfigureColliders()
    {
        if (isConfiguring || this == null)
        {
            return;
        }

        isConfiguring = true;

        try
        {
            ConfigureTileColliderTypes();

            if (TryGetBoundaryBounds(out BoundsInt bounds))
            {
                ConfigureBoundary(bounds);
            }

            ConfigureMapTilemapCollider();
        }
        finally
        {
            isConfiguring = false;
        }
    }

    private bool TryGetBoundaryBounds(out BoundsInt bounds)
    {
        Tilemap mapTilemap = ResolveMapTilemap();
        if (mapTilemap == null)
        {
            bounds = default;
            return false;
        }

        return TryGetOccupiedTilemapBounds(mapTilemap, out bounds);
    }

    private bool TryGetCombinedOccupiedTilemapBounds(out BoundsInt combinedBounds)
    {
        Tilemap[] tilemaps = GetComponentsInChildren<Tilemap>();
        bool hasBounds = false;
        int minX = 0;
        int minY = 0;
        int maxX = 0;
        int maxY = 0;

        foreach (Tilemap tilemap in tilemaps)
        {
            if (!TryGetOccupiedTilemapBounds(tilemap, out BoundsInt bounds))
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

        if (!hasBounds)
        {
            combinedBounds = default;
            return false;
        }

        combinedBounds = new BoundsInt(minX, minY, 0, maxX - minX, maxY - minY, 1);
        return true;
    }

    private static bool TryGetOccupiedTilemapBounds(Tilemap tilemap, out BoundsInt occupiedBounds)
    {
        BoundsInt cellBounds = tilemap.cellBounds;
        bool hasTile = false;
        int minX = 0;
        int minY = 0;
        int maxX = 0;
        int maxY = 0;

        foreach (Vector3Int cell in cellBounds.allPositionsWithin)
        {
            if (!tilemap.HasTile(cell))
            {
                continue;
            }

            if (!hasTile)
            {
                minX = cell.x;
                minY = cell.y;
                maxX = cell.x + 1;
                maxY = cell.y + 1;
                hasTile = true;
                continue;
            }

            minX = Mathf.Min(minX, cell.x);
            minY = Mathf.Min(minY, cell.y);
            maxX = Mathf.Max(maxX, cell.x + 1);
            maxY = Mathf.Max(maxY, cell.y + 1);
        }

        if (!hasTile)
        {
            occupiedBounds = default;
            return false;
        }

        occupiedBounds = new BoundsInt(minX, minY, 0, maxX - minX, maxY - minY, 1);
        return true;
    }

    public bool TryGetNavigationBounds(out BoundsInt bounds)
    {
        Tilemap mapTilemap = ResolveMapTilemap();
        if (mapTilemap == null)
        {
            bounds = default;
            return false;
        }

        return TryGetOccupiedTilemapBounds(mapTilemap, out bounds);
    }

    public bool IsWalkableCell(Vector3Int cell)
    {
        Tilemap mapTilemap = ResolveMapTilemap();
        if (mapTilemap == null)
        {
            return false;
        }

        TileBase tile = mapTilemap.GetTile(cell);
        return tile != null && IsWalkableTile(tile) && !IsObstacleTile(tile);
    }

    public bool IsObstacleCell(Vector3Int cell)
    {
        Tilemap mapTilemap = ResolveMapTilemap();
        return mapTilemap != null && IsObstacleTile(mapTilemap.GetTile(cell));
    }

    private void ConfigureBoundary(BoundsInt bounds)
    {
        EdgeCollider2D edgeCollider = GetComponent<EdgeCollider2D>();
        if (edgeCollider == null)
        {
            edgeCollider = gameObject.AddComponent<EdgeCollider2D>();
        }

        float minX = bounds.xMin - boundaryPadding.x;
        float minY = bounds.yMin - boundaryPadding.y;
        float maxX = bounds.xMax + boundaryPadding.x;
        float maxY = bounds.yMax + boundaryPadding.y;

        edgeCollider.isTrigger = false;
        edgeCollider.edgeRadius = boundaryEdgeRadius;
        edgeCollider.points = new[]
        {
            new Vector2(minX, minY),
            new Vector2(maxX, minY),
            new Vector2(maxX, maxY),
            new Vector2(minX, maxY),
            new Vector2(minX, minY)
        };

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EditorUtility.SetDirty(edgeCollider);
        }
#endif
    }

    private void ConfigureMapTilemapCollider()
    {
        Tilemap tilemap = ResolveMapTilemap();
        if (tilemap == null)
        {
            return;
        }

        TilemapCollider2D tilemapCollider = tilemap.GetComponent<TilemapCollider2D>();
        if (tilemapCollider == null)
        {
            tilemapCollider = tilemap.gameObject.AddComponent<TilemapCollider2D>();
        }

        tilemapCollider.isTrigger = false;
        tilemapCollider.maximumTileChangeCount = (uint)Mathf.Max(1, maximumTileChangeCount);
        tilemapCollider.extrusionFactor = 0f;
        tilemapCollider.useDelaunayMesh = false;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EditorUtility.SetDirty(tilemapCollider);
            EditorUtility.SetDirty(tilemap.gameObject);
            EditorUtility.SetDirty(gameObject);
        }
#endif
    }

    private Tilemap ResolveMapTilemap()
    {
        if (cachedMapTilemap != null)
        {
            return cachedMapTilemap;
        }

        if (!string.IsNullOrWhiteSpace(mapTilemapName))
        {
            Transform mapTilemapTransform = transform.Find(mapTilemapName);
            if (mapTilemapTransform != null)
            {
                cachedMapTilemap = mapTilemapTransform.GetComponent<Tilemap>();
                if (cachedMapTilemap != null)
                {
                    return cachedMapTilemap;
                }
            }
        }

        cachedMapTilemap = GetComponentInChildren<Tilemap>();
        return cachedMapTilemap;
    }

    private void ConfigureTileColliderTypes()
    {
        SetColliderType(walkableTiles, Tile.ColliderType.None);
        SetColliderType(obstacleTiles, Tile.ColliderType.Grid);
    }

    private static void SetColliderType(TileBase[] tiles, Tile.ColliderType colliderType)
    {
        if (tiles == null)
        {
            return;
        }

        foreach (TileBase tileBase in tiles)
        {
            if (tileBase is not Tile tile)
            {
                continue;
            }

            tile.colliderType = colliderType;

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                EditorUtility.SetDirty(tile);
            }
#endif
        }
    }

    private bool IsWalkableTile(TileBase tile)
    {
        if (tile == null)
        {
            return false;
        }

        return walkableTiles == null || walkableTiles.Length == 0 || ContainsTile(walkableTiles, tile);
    }

    private bool IsObstacleTile(TileBase tile)
    {
        return tile != null && obstacleTiles != null && ContainsTile(obstacleTiles, tile);
    }

    private static bool ContainsTile(TileBase[] tiles, TileBase target)
    {
        foreach (TileBase tile in tiles)
        {
            if (tile == target)
            {
                return true;
            }
        }

        return false;
    }
}
