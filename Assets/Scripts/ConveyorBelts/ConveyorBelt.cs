using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Jobs;

public class ConveyorBelt
{
    private const int WAYPOINT_CAPACITY = (int)5e3f;
    private const int ITEM_CAPACITY = (int)8e3f;

    public int Index { get; private set; }
    public float MoveSpeed { get; private set; }
    public int StartCoord { get; private set; }
    public int EndCoord { get; set; }
    public LinkedList<int> WaypointCoords { get; private set; } = new();
    private NativeList<float2> _waypoints;
    public NativeList<float2> Waypoints => _waypoints;
    private NativeList<int2> _directions;
    public NativeList<int2> Directions => _directions;

    private NativeArray<float2> _itemPositions;
    public NativeArray<float2> ItemPositions => _itemPositions;
    private NativeArray<float> _itemRadii;
    public NativeArray<float> ItemRadii => _itemRadii;
    public LinkedList<int> IHISourceList { get; private set; } = new();
    public List<LinkedListNode<int>> IHISourceListRef { get; private set; } = new();
    private NativeArray<int> _itemHeadIndex;
    public NativeArray<int> ItemHeadIndex => _itemHeadIndex;
    private NativeArray<int> _itemNextWaypointIndex;
    public NativeArray<int> ItemNextWaypointIndex => _itemNextWaypointIndex;
    private TransformAccessArray _itemTrans;
    public TransformAccessArray ItemTrans => _itemTrans;
    public int ItemEndPointer { get; private set; }

    public ConveyorBelt(int index, float moveSpeed, int startCoord)
    {
        Index = index;
        MoveSpeed = moveSpeed;
        StartCoord = startCoord;
        EndCoord = startCoord;
        _waypoints = new(WAYPOINT_CAPACITY, Allocator.Persistent);
        _directions = new(WAYPOINT_CAPACITY, Allocator.Persistent);

        _itemPositions = new(ITEM_CAPACITY, Allocator.Persistent);
        _itemRadii = new(ITEM_CAPACITY, Allocator.Persistent);
        _itemHeadIndex = new(ITEM_CAPACITY, Allocator.Persistent);
        _itemNextWaypointIndex = new(ITEM_CAPACITY, Allocator.Persistent);
        _itemTrans = new(ITEM_CAPACITY);
    }

    private void CopyFormItemHeadSource()
    {
        foreach (var cur in IHISourceListRef)
        {
            if (cur.Previous == null)
                _itemHeadIndex[cur.Value] = -1;
            else
                _itemHeadIndex[cur.Value] = cur.Previous.Value;
        }
    }

    public void RegisterItem(ItemBase item)
    {
        if (ItemEndPointer >= ITEM_CAPACITY)
        {
            Debug.LogError("Reach max capacity, register failed!");
            return;
        }

        _itemPositions[ItemEndPointer] = new(item.transform.position.x, item.transform.position.y);
        _itemRadii[ItemEndPointer] = item.Radius;
        _itemNextWaypointIndex[ItemEndPointer] = 0;
        _itemTrans.Add(item.transform);

        IHISourceListRef.Add(IHISourceList.AddLast(ItemEndPointer));
        CopyFormItemHeadSource();

        ItemEndPointer++;
    }

    public void RegisterItemAfter(ItemBase item, int after)
    {
        if (ItemEndPointer >= ITEM_CAPACITY)
        {
            Debug.LogError($"Reach max capacity, register after {after} failed!");
            return;
        }

        _itemPositions[ItemEndPointer] = new(item.transform.position.x, item.transform.position.y);
        _itemRadii[ItemEndPointer] = item.Radius;
        _itemNextWaypointIndex[ItemEndPointer] = _itemNextWaypointIndex[after];
        _itemTrans.Add(item.transform);

        IHISourceListRef.Add(IHISourceList.AddAfter(IHISourceListRef[after], ItemEndPointer));
        CopyFormItemHeadSource();

        ItemEndPointer++;
    }

    public void UnRegisterItem(int index)
    {
        if (ItemEndPointer <= 0)
        {
            Debug.LogError("No item in regedit, unregister failed!");
            return;
        }
        if (index >= ItemEndPointer)
        {
            Debug.LogError("Wrong item index, unregister failed!");
            return;
        }

        ItemEndPointer--;
        _itemPositions[index] = _itemPositions[ItemEndPointer];
        _itemRadii[index] = _itemRadii[ItemEndPointer];
        _itemNextWaypointIndex[index] = _itemNextWaypointIndex[ItemEndPointer];
        _itemTrans.RemoveAtSwapBack(index);

        IHISourceListRef[^1].Value = index;
        IHISourceList.Remove(IHISourceListRef[index]);
        IHISourceListRef.RemoveAtSwapBack(index);
        CopyFormItemHeadSource();
    }

    public void UpdateItemComponents()
    {
        if (ItemEndPointer <= 0) return;

        var updateCellToItemJob = new UpdateCellToItem
        {
            cellToBeltItem = GridCreator.Instance.CellToBeltItem.AsParallelWriter(),
            gridSize = GridCreator.Instance.GridSize,
            cellRadius = GridCreator.Instance.CellRadius,
            beltIndex = Index,
            itemPosition = _itemPositions,
            itemRadii = _itemRadii
        };
        updateCellToItemJob.Schedule(ItemEndPointer, 64).Complete();

        NativeArray<float2> itemPositionsRO = new(_itemPositions, Allocator.TempJob);
        var updateItemPositionJob = new UpdateItemPositionJob
        {
            waypoints = _waypoints,
            directions = _directions,
            itemHeadIndex = _itemHeadIndex,
            itemPositionsRO = itemPositionsRO,
            itemNextWaypointIndex = _itemNextWaypointIndex,
            itemPositions = _itemPositions,
            itemRadii = _itemRadii,
            speed = MoveSpeed,
            deltaTime = Time.deltaTime
        };
        updateItemPositionJob.Schedule(ItemEndPointer, 64).Complete();
        itemPositionsRO.Dispose();

        var updateItemTransJob = new UpdateItemTransformJob
        {
            itemPositions = _itemPositions
        };
        updateItemTransJob.Schedule(_itemTrans).Complete();
    }

    public void Dispose()
    {
        _waypoints.Dispose();
        _directions.Dispose();

        _itemPositions.Dispose();
        _itemRadii.Dispose();
        _itemHeadIndex.Dispose();
        _itemNextWaypointIndex.Dispose();
        _itemTrans.Dispose();
    }
}
