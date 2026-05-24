using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

public class GridCreator : MonoBehaviour
{
    public static GridCreator Instance { get; private set; }

    [SerializeField] private Vector2Int gridSize;
    [SerializeField] private float cellRadius;

    public int2 GridSize => new(gridSize.x, gridSize.y);
    public float CellRadius => cellRadius;
    private NativeMultiHashMap<int, int2> _cellToBeltItem;
    public NativeMultiHashMap<int, int2> CellToBeltItem => _cellToBeltItem;

    public Cell[] Grid { get; private set; }
    public bool[] CoordEnabled { get; private set; }

    public static int WorldPositionToCoord(float2 position, int2 gridSize, float cellRadius)
    {
        float2 localPos = position + cellRadius * new float2(gridSize.x, gridSize.y);
        int2 coord = (int2)math.floor(localPos / (2 * cellRadius));
        return coord.x * gridSize.y + coord.y;
    }

    private void CreateGrid()
    {
        for (int x = 0; x < gridSize.x; x++)
        {
            for (int y = 0; y < gridSize.y; y++)
            {
                int coord = x * gridSize.y + y;
                float2 worldPos = 2 * cellRadius * new float2(x, y) - cellRadius * new float2(gridSize.x, gridSize.y) + new float2(cellRadius, cellRadius);
                var cell = new Cell(coord, worldPos);
                Grid[coord] = cell;
            }
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _cellToBeltItem = new((int)5e4, Allocator.Persistent);
    }

    private void Start()
    {
        Grid = new Cell[gridSize.x * gridSize.y];
        CoordEnabled = new bool[gridSize.x * gridSize.y];
        for (int i = 0; i < CoordEnabled.Length; i++)
        {
            CoordEnabled[i] = true;
        }
        CreateGrid();
    }

    private void OnDestroy()
    {
        _cellToBeltItem.Dispose();
    }
}