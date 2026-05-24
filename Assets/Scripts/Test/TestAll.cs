using System;
using Unity.Mathematics;
using UnityEngine;

public class TestAll : MonoBehaviour
{
    private Camera _cam;

    private int GetMousePointCoord(out Vector3 point)
    {
        Vector2 mousePos = Input.mousePosition;
        point = _cam.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, _cam.nearClipPlane + 10));
        return GridCreator.WorldPositionToCoord(new(point.x, point.y), GridCreator.Instance.GridSize, GridCreator.Instance.CellRadius);
    }

    private void GetItem1()
    {
        int pointCoord = GetMousePointCoord(out var point);

        for (int i = 0; i < ConveyorBeltDrawer.Instance.Belts.Count; i++)
        {
            var b = ConveyorBeltDrawer.Instance.Belts[i];
            if (pointCoord == b.StartCoord)
            {
                float2 pw = GridCreator.Instance.Grid[pointCoord].WorldPositon;
                ItemPool.Instance.GetItem(ItemType.Item_1, i, new(pw.x, pw.y, point.z), Quaternion.identity);
                return;
            }
        }

        if (GridCreator.Instance.CellToBeltItem.TryGetFirstValue(pointCoord, out int2 v, out var it))
        {
            do
            {
                var belt = ConveyorBeltDrawer.Instance.Belts[v.x];
                float2 max = belt.ItemPositions[v.y] + belt.ItemRadii[v.y];
                float2 min = belt.ItemPositions[v.y] - belt.ItemRadii[v.y];

                if (min.x <= point.x && point.x <= max.x && min.y <= point.y && point.y <= max.y)
                {
                    ItemPool.Instance.GetItemAfter(ItemType.Item_1, v.x, v.y, point.z, Quaternion.identity);
                    return;
                }
            } while (GridCreator.Instance.CellToBeltItem.TryGetNextValue(out v, ref it));
        }
    }

    private void GetItem2()
    {
        int pointCoord = GetMousePointCoord(out var point);

        for (int i = 0; i < ConveyorBeltDrawer.Instance.Belts.Count; i++)
        {
            var b = ConveyorBeltDrawer.Instance.Belts[i];
            if (pointCoord == b.StartCoord)
            {
                float2 pw = GridCreator.Instance.Grid[pointCoord].WorldPositon;
                ItemPool.Instance.GetItem(ItemType.Item_2, i, new(pw.x, pw.y, point.z), Quaternion.identity);
                break;
            }
        }

        if (GridCreator.Instance.CellToBeltItem.TryGetFirstValue(pointCoord, out int2 v, out var it))
        {
            do
            {
                var belt = ConveyorBeltDrawer.Instance.Belts[v.x];
                float2 max = belt.ItemPositions[v.y] + belt.ItemRadii[v.y];
                float2 min = belt.ItemPositions[v.y] - belt.ItemRadii[v.y];

                if (min.x <= point.x && point.x <= max.x && min.y <= point.y && point.y <= max.y)
                {
                    ItemPool.Instance.GetItemAfter(ItemType.Item_2, v.x, v.y, point.z, Quaternion.identity);
                    break;
                }
            } while (GridCreator.Instance.CellToBeltItem.TryGetNextValue(out v, ref it));
        }
    }

    private void ReleaseItem()
    {
        int pointCoord = GetMousePointCoord(out var point);

        if (GridCreator.Instance.CellToBeltItem.TryGetFirstValue(pointCoord, out int2 v, out var it))
        {
            do
            {
                var belt = ConveyorBeltDrawer.Instance.Belts[v.x];
                float2 max = belt.ItemPositions[v.y] + belt.ItemRadii[v.y];
                float2 min = belt.ItemPositions[v.y] - belt.ItemRadii[v.y];

                if (min.x <= point.x && point.x <= max.x && min.y <= point.y && point.y <= max.y)
                {
                    ItemPool.Instance.ReleaseItem(v);
                    break;
                }
            } while (GridCreator.Instance.CellToBeltItem.TryGetNextValue(out v, ref it));
        }
    }

    private void Start()
    {
        _cam = Camera.main;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.G))
            GetItem1();

        if (Input.GetKeyDown(KeyCode.H))
            GetItem2();

        if (Input.GetKeyDown(KeyCode.D))
            ReleaseItem();
    }
}
