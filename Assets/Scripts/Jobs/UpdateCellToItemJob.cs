using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

[BurstCompile]
public struct UpdateCellToItem : IJobParallelFor
{
    public NativeMultiHashMap<int, int2>.ParallelWriter cellToBeltItem;
    public int2 gridSize;
    public float cellRadius;
    public int beltIndex;
    [ReadOnly] public NativeArray<float2> itemPosition;
    [ReadOnly] public NativeArray<float> itemRadii;

    public void Execute(int index)
    {
        float2 min = itemPosition[index] - itemRadii[index];
        float2 max = itemPosition[index] + itemRadii[index];
        int minCoord = GridCreator.WorldPositionToCoord(min, gridSize, cellRadius);
        int maxCoord = GridCreator.WorldPositionToCoord(max, gridSize, cellRadius);
        for (int i = minCoord; i <= maxCoord; i++)
        {
            cellToBeltItem.Add(i, new(beltIndex, index));
        }
    }
}