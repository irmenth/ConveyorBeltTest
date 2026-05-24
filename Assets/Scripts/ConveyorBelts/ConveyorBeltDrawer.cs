using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

public class ConveyorBeltDrawer : MonoBehaviour
{
    public static ConveyorBeltDrawer Instance;

    [SerializeField] private GameObject beltHead;
    [SerializeField] private GameObject beltSegment;

    private Camera _cam;
    private Transform _beltContainer;
    private bool _isDrawing;
    public List<ConveyorBelt> Belts { get; private set; } = new();
    private int _drawingIndex;
    private int _lastCoord;
    private float2 _lastCellPos;

    private int MousePositionToCoord()
    {
        Vector2 mousePos = Input.mousePosition;
        Vector3 point = _cam.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, _cam.nearClipPlane + 10));
        return GridCreator.WorldPositionToCoord(new(point.x, point.y), GridCreator.Instance.GridSize, GridCreator.Instance.CellRadius);
    }

    private void QuitDrawing()
    {
        _isDrawing = false;
        _drawingIndex = -1;
    }

    private void DrawBelt()
    {
        if (Input.GetMouseButtonDown(0))
        {
            _isDrawing = true;
            _drawingIndex = -1;

            int startCoord = MousePositionToCoord();

            for (int i = 0; i < Belts.Count; i++)
            {
                var b = Belts[i];
                if (b.EndCoord == startCoord)
                {
                    Debug.Log($"Continue with belt{i}.");
                    _lastCoord = b.EndCoord;
                    _lastCellPos = GridCreator.Instance.Grid[b.EndCoord].WorldPositon;
                    _drawingIndex = i;
                    return;
                }
            }

            if (_drawingIndex < 0 && !GridCreator.Instance.CoordEnabled[startCoord])
            {
                Debug.LogWarning("Cell has been drawn!");
                QuitDrawing();
                return;
            }

            _drawingIndex = Belts.Count;
            GridCreator.Instance.CoordEnabled[startCoord] = false;
            var newBelt = new ConveyorBelt(_drawingIndex, 2f, startCoord);
            Belts.Add(newBelt);

            float2 pw = GridCreator.Instance.Grid[startCoord].WorldPositon;
            Instantiate(beltHead, new(pw.x, pw.y, 20), Quaternion.identity, _beltContainer);

            Belts[_drawingIndex].WaypointCoords.AddLast(startCoord);
            _lastCoord = startCoord;
            _lastCellPos = _lastCellPos = GridCreator.Instance.Grid[startCoord].WorldPositon;

            return;
        }

        if (_isDrawing && Input.GetMouseButtonUp(0))
        {
            Belts[_drawingIndex].EndCoord = _lastCoord;
            QuitDrawing();
            return;
        }

        if (_isDrawing)
        {
            int nextCoord = MousePositionToCoord();
            int subCoord = math.abs(_lastCoord - nextCoord);
            if (_lastCoord != nextCoord && subCoord != 1 && subCoord != GridCreator.Instance.GridSize.y)
            {
                Debug.LogWarning("Belt must be connected!");
                Belts[_drawingIndex].EndCoord = _lastCoord;
                QuitDrawing();
                return;
            }

            if (!GridCreator.Instance.CoordEnabled[nextCoord]) return;
            var belt = Belts[_drawingIndex];
            float2 nextPos = GridCreator.Instance.Grid[nextCoord].WorldPositon;

            GridCreator.Instance.CoordEnabled[nextCoord] = false;
            int2 dir = (int2)math.round(math.normalize(nextPos - _lastCellPos));
            belt.WaypointCoords.AddLast(nextCoord);
            belt.Waypoints.Add(nextPos);
            belt.Directions.Add(dir);

            float2 pw = GridCreator.Instance.Grid[nextCoord].WorldPositon;
            Instantiate(beltSegment, new(pw.x, pw.y, 20), Quaternion.identity, _beltContainer);

            _lastCoord = nextCoord;
            _lastCellPos = nextPos;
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
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        _cam = Camera.main;
        _beltContainer = new GameObject("BeltContainer").transform;
    }

    private void Update()
    {
        DrawBelt();

        GridCreator.Instance.CellToBeltItem.Clear();
        foreach (var b in Belts)
        {
            b.UpdateItemComponents();
        }
    }

    public void OnDestroy()
    {
        foreach (var b in Belts)
        {
            b.Dispose();
        }
    }
}