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
    [SerializeField] private string decorationTilemapName = "decoration";
    [SerializeField] private Vector2 boundaryPadding = Vector2.zero;
    [SerializeField] private float boundaryEdgeRadius;
    [SerializeField] private int maximumTileChangeCount = 1000;

    private bool isConfiguring;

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
            if (TryGetCombinedTilemapBounds(out BoundsInt bounds))
            {
                ConfigureBoundary(bounds);
            }

            ConfigureDecorationTilemap();
        }
        finally
        {
            isConfiguring = false;
        }
    }

    private bool TryGetCombinedTilemapBounds(out BoundsInt combinedBounds)
    {
        Tilemap[] tilemaps = GetComponentsInChildren<Tilemap>();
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

        if (!hasBounds)
        {
            combinedBounds = default;
            return false;
        }

        combinedBounds = new BoundsInt(minX, minY, 0, maxX - minX, maxY - minY, 1);
        return true;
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

    private void ConfigureDecorationTilemap()
    {
        Transform decoration = transform.Find(decorationTilemapName);
        if (decoration == null)
        {
            return;
        }

        Tilemap tilemap = decoration.GetComponent<Tilemap>();
        if (tilemap == null)
        {
            return;
        }

        TilemapCollider2D tilemapCollider = decoration.GetComponent<TilemapCollider2D>();
        if (tilemapCollider == null)
        {
            tilemapCollider = decoration.gameObject.AddComponent<TilemapCollider2D>();
        }

        tilemapCollider.isTrigger = false;
        tilemapCollider.maximumTileChangeCount = (uint)Mathf.Max(1, maximumTileChangeCount);
        tilemapCollider.extrusionFactor = 0f;
        tilemapCollider.useDelaunayMesh = false;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EditorUtility.SetDirty(tilemapCollider);
            EditorUtility.SetDirty(decoration.gameObject);
            EditorUtility.SetDirty(gameObject);
        }
#endif
    }
}
