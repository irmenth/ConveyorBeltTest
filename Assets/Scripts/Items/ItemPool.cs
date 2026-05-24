using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

public class ItemPool : MonoBehaviour
{
    public static ItemPool Instance { get; private set; }

    [SerializeField] private ItemBase item_1;
    [SerializeField] private ItemBase item_2;

    private Transform _pool;
    private readonly Queue<int> _item1Free = new();
    private readonly Queue<int> _item2Free = new();
    private readonly Dictionary<ItemType, Queue<int>> _typeToFreeQue = new();
    private readonly Dictionary<ItemType, ItemBase> _typeToPrefab = new();
    private readonly List<ItemBase> _itemPoolList = new();
    private readonly Dictionary<int2, int> _beltItemToID = new();
    public Dictionary<ItemType, int> ItemCount { get; private set; } = new();

    public ItemBase GetItem(ItemType type, int beltIndex, Vector3 position, Quaternion rotation)
    {
        var freeQueue = _typeToFreeQue[type];
        ItemBase item;
        if (freeQueue.Count == 0)
        {
            item = Instantiate(_typeToPrefab[type], position, rotation, _pool);
            item.ID = _itemPoolList.Count;
            item.gameObject.name = type.ToString() + ": " + item.ID.ToString();
            _itemPoolList.Add(item);
        }
        else
        {
            item = _itemPoolList[freeQueue.Dequeue()];
            item.gameObject.SetActive(true);
            item.transform.SetPositionAndRotation(position, rotation);
        }
        var belt = ConveyorBeltDrawer.Instance.Belts[beltIndex];
        _beltItemToID[new(beltIndex, belt.ItemEndPointer)] = item.ID;
        belt.RegisterItem(item);

        ItemCount[type]++;

        return item;
    }

    public ItemBase GetItemAfter(ItemType type, int beltIndex, int afterIndex, float positionZ, Quaternion rotation)
    {
        var belt = ConveyorBeltDrawer.Instance.Belts[beltIndex];
        float2 afterItemPos = belt.ItemPositions[afterIndex];
        float afterItemRadius = belt.ItemRadii[afterIndex];
        var afterNode = belt.IHISourceListRef[afterIndex];
        if (afterNode.Next != null)
        {
            var afterNextNode = afterNode.Next;
            float2 beforeItemPos = belt.ItemPositions[afterNextNode.Value];
            float beforeItemRadius = belt.ItemRadii[afterNextNode.Value];
            float minDist = afterItemRadius + beforeItemRadius + 2 * _typeToPrefab[type].Radius;
            if (math.lengthsq(afterItemPos - beforeItemPos) < minDist * minDist)
            {
                Debug.LogWarning($"Space not enough, get item in belt {beltIndex} after {afterIndex} failed!");
                return null;
            }
        }

        int afterWPCoord = GridCreator.WorldPositionToCoord(afterItemPos, GridCreator.Instance.GridSize, GridCreator.Instance.CellRadius);
        var afterWPCoordNode = belt.WaypointCoords.Find(afterWPCoord);
        if (afterWPCoordNode.Previous == null)
        {
            Debug.LogWarning($"Belt is full, get item in belt {beltIndex} after {afterIndex} failed!");
            return null;
        }

        float2 afterWP = GridCreator.Instance.Grid[afterWPCoord].WorldPositon;
        float2 prevWP = GridCreator.Instance.Grid[afterWPCoordNode.Previous.Value].WorldPositon;
        int2 dir = (int2)math.round(afterWP - prevWP);
        float radiusSum = afterItemRadius + _typeToPrefab[type].Radius;
        float2 flatPos = afterItemPos - radiusSum * (float2)dir;

        if (math.lengthsq(afterItemPos - afterWP) > 1e-9 && math.abs(math.dot(dir, afterItemPos - afterWP)) < 0.1f)
        {
            Debug.Log(1);
            if (afterWPCoordNode.Next == null)
            {
                Debug.LogWarning($"You may never see this, get item in belt {beltIndex} after {afterIndex} failed!");
            }
            float2 nextWP = GridCreator.Instance.Grid[afterWPCoordNode.Next.Value].WorldPositon;
            dir = (int2)math.round(nextWP - afterWP);
            flatPos = afterItemPos - radiusSum * (float2)dir;

            // 用于检测插入位置是否偏离传送带
            int coord = GridCreator.WorldPositionToCoord(flatPos - GridCreator.Instance.CellRadius * (float2)dir, GridCreator.Instance.GridSize, GridCreator.Instance.CellRadius);
            if (belt.WaypointCoords.Find(coord) == null)
            {
                Debug.Log(2);
                dir = (int2)math.round(afterWP - prevWP);
                float mag = math.sqrt(radiusSum * radiusSum - math.lengthsq(afterItemPos - afterWP));
                flatPos = afterWP - mag * (float2)dir;
            }
        }

        Vector3 position = new(flatPos.x, flatPos.y, positionZ);

        var freeQueue = _typeToFreeQue[type];
        ItemBase item;
        if (freeQueue.Count == 0)
        {
            item = Instantiate(_typeToPrefab[type], position, rotation, _pool);
            item.ID = _itemPoolList.Count;
            item.gameObject.name = type.ToString() + ": " + item.ID.ToString();
            _itemPoolList.Add(item);
        }
        else
        {
            item = _itemPoolList[freeQueue.Dequeue()];
            item.gameObject.SetActive(true);
            item.transform.SetPositionAndRotation(position, rotation);
        }
        _beltItemToID[new(beltIndex, belt.ItemEndPointer)] = item.ID;
        belt.RegisterItemAfter(item, afterIndex);

        ItemCount[type]++;

        return item;
    }

    public void ReleaseItem(int2 beltItem)
    {
        var belt = ConveyorBeltDrawer.Instance.Belts[beltItem.x];
        if (beltItem.y >= belt.ItemEndPointer || !_beltItemToID.TryGetValue(beltItem, out int id))
        {
            Debug.LogError("Wrong belt-item index, release failed!");
            return;
        }

        int endItemID = _beltItemToID[new(belt.Index, belt.ItemEndPointer - 1)];
        _beltItemToID[beltItem] = endItemID;

        var itemReleasing = _itemPoolList[id];
        var freeQueue = _typeToFreeQue[itemReleasing.Type];
        itemReleasing.gameObject.SetActive(false);
        freeQueue.Enqueue(id);
        belt.UnRegisterItem(beltItem.y);

        ItemCount[itemReleasing.Type]--;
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

        _typeToFreeQue[ItemType.Item_1] = _item1Free;
        _typeToFreeQue[ItemType.Item_2] = _item2Free;

        _typeToPrefab[ItemType.Item_1] = item_1;
        _typeToPrefab[ItemType.Item_2] = item_2;
    }

    private void Start()
    {
        _pool = new GameObject("Pool").transform;
        ItemCount[ItemType.Item_1] = 0;
        ItemCount[ItemType.Item_2] = 0;
    }
}