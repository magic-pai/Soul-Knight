using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
[RequireComponent(typeof(Grid))]
public sealed class DungeonMapGenerator : MonoBehaviour
{
    private static readonly Vector2Int[] Directions =
    {
        Vector2Int.up,
        Vector2Int.right,
        Vector2Int.down,
        Vector2Int.left
    };

    [SerializeField] private string mapTilemapName = "terrian1";
    [SerializeField] private TileBase floorTile;
    [SerializeField] private TileBase wallTile;
    [SerializeField] private bool generateOnAwake = true;
    [SerializeField] private bool clearBeforeGenerate = true;
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int randomSeed;
    [SerializeField] private int roomCount = 10;
    [SerializeField] private Vector2Int roomSize = new(16, 16);
    [SerializeField] private int corridorLength = 10;
    [SerializeField] private int corridorWidth = 2;
    [SerializeField] private int roomObstacleMin = 3;
    [SerializeField] private int roomObstacleMax = 7;
    [SerializeField] private Vector2Int obstacleClusterMaxSize = new(3, 2);

    private readonly List<RoomNode> rooms = new();
    private readonly List<Connection> connections = new();
    private readonly HashSet<Vector2Int> occupiedRoomCoordinates = new();

    private Tilemap mapTilemap;
    private GridCollisionSetup collisionSetup;
    private System.Random random;

    private readonly struct RoomNode
    {
        public RoomNode(Vector2Int coordinate, RectInt bounds)
        {
            Coordinate = coordinate;
            Bounds = bounds;
        }

        public Vector2Int Coordinate { get; }
        public RectInt Bounds { get; }
    }

    private readonly struct Connection
    {
        public Connection(RoomNode from, RoomNode to)
        {
            From = from;
            To = to;
        }

        public RoomNode From { get; }
        public RoomNode To { get; }
    }

    private void Awake()
    {
        if (generateOnAwake && Application.isPlaying)
        {
            Generate();
        }
    }

    [ContextMenu("Generate Dungeon")]
    public void Generate()
    {
        mapTilemap = ResolveMapTilemap();
        if (mapTilemap == null || floorTile == null || wallTile == null)
        {
            return;
        }

        random = useRandomSeed
            ? new System.Random(Guid.NewGuid().GetHashCode())
            : new System.Random(randomSeed);

        roomSize.x = Mathf.Max(6, roomSize.x);
        roomSize.y = Mathf.Max(6, roomSize.y);
        corridorLength = Mathf.Max(1, corridorLength);
        corridorWidth = Mathf.Max(1, corridorWidth);
        roomCount = Mathf.Max(1, roomCount);

        if (clearBeforeGenerate)
        {
            mapTilemap.ClearAllTiles();
        }

        BuildLayout();
        PaintRooms();
        PaintRoomObstacles();
        PaintCorridors();
        mapTilemap.CompressBounds();

        collisionSetup = GetComponent<GridCollisionSetup>();
        if (collisionSetup != null)
        {
            collisionSetup.ConfigureColliders();
        }
    }

    private void BuildLayout()
    {
        rooms.Clear();
        connections.Clear();
        occupiedRoomCoordinates.Clear();

        Vector2Int centerCoordinate = Vector2Int.zero;
        RoomNode centerRoom = CreateRoom(centerCoordinate);
        rooms.Add(centerRoom);
        occupiedRoomCoordinates.Add(centerCoordinate);

        int maxAttempts = roomCount * 80;
        int attempts = 0;
        while (rooms.Count < roomCount && attempts < maxAttempts)
        {
            attempts++;
            RoomNode parent = rooms[random.Next(rooms.Count)];
            Vector2Int direction = Directions[random.Next(Directions.Length)];
            Vector2Int coordinate = parent.Coordinate + direction;

            if (occupiedRoomCoordinates.Contains(coordinate))
            {
                continue;
            }

            RoomNode room = CreateRoom(coordinate);
            rooms.Add(room);
            connections.Add(new Connection(parent, room));
            occupiedRoomCoordinates.Add(coordinate);
        }
    }

    private RoomNode CreateRoom(Vector2Int coordinate)
    {
        Vector2Int spacing = new(roomSize.x + corridorLength, roomSize.y + corridorLength);
        Vector2Int centerOrigin = new(-roomSize.x / 2, -roomSize.y / 2);
        Vector2Int origin = centerOrigin + new Vector2Int(coordinate.x * spacing.x, coordinate.y * spacing.y);
        return new RoomNode(coordinate, new RectInt(origin, roomSize));
    }

    private void PaintRooms()
    {
        foreach (RoomNode room in rooms)
        {
            for (int x = room.Bounds.xMin; x < room.Bounds.xMax; x++)
            {
                for (int y = room.Bounds.yMin; y < room.Bounds.yMax; y++)
                {
                    bool isBorder = x == room.Bounds.xMin
                        || x == room.Bounds.xMax - 1
                        || y == room.Bounds.yMin
                        || y == room.Bounds.yMax - 1;

                    SetTile(x, y, isBorder ? wallTile : floorTile);
                }
            }
        }
    }

    private void PaintRoomObstacles()
    {
        int minCount = Mathf.Max(0, Mathf.Min(roomObstacleMin, roomObstacleMax));
        int maxCount = Mathf.Max(minCount, roomObstacleMax);

        foreach (RoomNode room in rooms)
        {
            int obstacleCount = random.Next(minCount, maxCount + 1);
            for (int i = 0; i < obstacleCount; i++)
            {
                PaintObstacleCluster(room);
            }
        }
    }

    private void PaintObstacleCluster(RoomNode room)
    {
        int maxWidth = Mathf.Max(1, obstacleClusterMaxSize.x);
        int maxHeight = Mathf.Max(1, obstacleClusterMaxSize.y);
        int width = random.Next(1, maxWidth + 1);
        int height = random.Next(1, maxHeight + 1);

        int minX = room.Bounds.xMin + 2;
        int maxX = room.Bounds.xMax - width - 2;
        int minY = room.Bounds.yMin + 2;
        int maxY = room.Bounds.yMax - height - 2;

        if (minX > maxX || minY > maxY)
        {
            return;
        }

        int x = random.Next(minX, maxX + 1);
        int y = random.Next(minY, maxY + 1);
        Vector2Int roomCenter = GetRoomCenter(room.Bounds);
        RectInt centerKeepClear = new(roomCenter.x - 2, roomCenter.y - 2, 4, 4);
        RectInt obstacle = new(x, y, width, height);

        if (Overlaps(obstacle, centerKeepClear))
        {
            return;
        }

        for (int tileX = obstacle.xMin; tileX < obstacle.xMax; tileX++)
        {
            for (int tileY = obstacle.yMin; tileY < obstacle.yMax; tileY++)
            {
                SetTile(tileX, tileY, wallTile);
            }
        }
    }

    private void PaintCorridors()
    {
        foreach (Connection connection in connections)
        {
            if (connection.From.Coordinate.x != connection.To.Coordinate.x)
            {
                PaintHorizontalCorridor(connection.From.Bounds, connection.To.Bounds);
                continue;
            }

            PaintVerticalCorridor(connection.From.Bounds, connection.To.Bounds);
        }
    }

    private void PaintHorizontalCorridor(RectInt a, RectInt b)
    {
        RectInt left = a.xMin <= b.xMin ? a : b;
        RectInt right = a.xMin <= b.xMin ? b : a;
        int gap = Mathf.Max(0, right.xMin - left.xMax);
        int y = GetRoomCenter(left).y - corridorWidth / 2;
        RectInt wallArea = new(left.xMax, y - 1, gap, corridorWidth + 2);
        RectInt floorArea = new(left.xMax - 1, y, gap + 2, corridorWidth);

        PaintWallsWhereEmpty(wallArea);
        PaintArea(floorArea, floorTile);
    }

    private void PaintVerticalCorridor(RectInt a, RectInt b)
    {
        RectInt lower = a.yMin <= b.yMin ? a : b;
        RectInt upper = a.yMin <= b.yMin ? b : a;
        int gap = Mathf.Max(0, upper.yMin - lower.yMax);
        int x = GetRoomCenter(lower).x - corridorWidth / 2;
        RectInt wallArea = new(x - 1, lower.yMax, corridorWidth + 2, gap);
        RectInt floorArea = new(x, lower.yMax - 1, corridorWidth, gap + 2);

        PaintWallsWhereEmpty(wallArea);
        PaintArea(floorArea, floorTile);
    }

    private void PaintWallsWhereEmpty(RectInt area)
    {
        for (int x = area.xMin; x < area.xMax; x++)
        {
            for (int y = area.yMin; y < area.yMax; y++)
            {
                Vector3Int cell = new(x, y, 0);
                if (mapTilemap.GetTile(cell) == null)
                {
                    mapTilemap.SetTile(cell, wallTile);
                }
            }
        }
    }

    private void PaintArea(RectInt area, TileBase tile)
    {
        for (int x = area.xMin; x < area.xMax; x++)
        {
            for (int y = area.yMin; y < area.yMax; y++)
            {
                SetTile(x, y, tile);
            }
        }
    }

    private void SetTile(int x, int y, TileBase tile)
    {
        mapTilemap.SetTile(new Vector3Int(x, y, 0), tile);
    }

    private Tilemap ResolveMapTilemap()
    {
        if (mapTilemap != null)
        {
            return mapTilemap;
        }

        if (!string.IsNullOrWhiteSpace(mapTilemapName))
        {
            Transform existing = transform.Find(mapTilemapName);
            if (existing != null && existing.TryGetComponent(out Tilemap namedTilemap))
            {
                return namedTilemap;
            }
        }

        Tilemap childTilemap = GetComponentInChildren<Tilemap>();
        if (childTilemap != null)
        {
            return childTilemap;
        }

        GameObject tilemapObject = new(string.IsNullOrWhiteSpace(mapTilemapName) ? "DungeonTilemap" : mapTilemapName);
        tilemapObject.transform.SetParent(transform, false);
        Tilemap createdTilemap = tilemapObject.AddComponent<Tilemap>();
        tilemapObject.AddComponent<TilemapRenderer>();
        return createdTilemap;
    }

    private static bool Overlaps(RectInt a, RectInt b)
    {
        return a.xMin < b.xMax
            && a.xMax > b.xMin
            && a.yMin < b.yMax
            && a.yMax > b.yMin;
    }

    private static Vector2Int GetRoomCenter(RectInt room)
    {
        return new Vector2Int(room.xMin + room.width / 2, room.yMin + room.height / 2);
    }
}
