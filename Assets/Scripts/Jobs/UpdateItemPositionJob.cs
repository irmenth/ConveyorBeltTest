using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

[BurstCompile]
public struct UpdateItemPositionJob : IJobParallelFor
{
    [ReadOnly] public NativeList<float2> waypoints;
    [ReadOnly] public NativeList<int2> directions;
    [ReadOnly] public NativeArray<int> itemHeadIndex;
    [ReadOnly] public NativeArray<float2> itemPositionsRO;
    public NativeArray<int> itemNextWaypointIndex;
    public NativeArray<float2> itemPositions;
    [ReadOnly] public NativeArray<float> itemRadii;
    public float speed;
    public float deltaTime;

    public void Execute(int index)
    {
        int nextWPIndex = itemNextWaypointIndex[index];
        if (nextWPIndex >= waypoints.Length) return;

        float2 waypoint = waypoints[nextWPIndex];
        int2 dir = directions[nextWPIndex];
        float2 velo = speed * (float2)dir;

        int headIndex = itemHeadIndex[index];
        if (headIndex >= 0)
        {
            float disToHead = math.lengthsq(itemPositionsRO[index] - itemPositionsRO[headIndex]);
            float minDist = itemRadii[index] + itemRadii[headIndex];
            if (disToHead < minDist * minDist)
            {
                velo = float2.zero;
            }
        }

        float2 desiredPos = deltaTime * velo + itemPositionsRO[index];
        while (math.dot(waypoint - desiredPos, dir) < 0)
        {
            nextWPIndex = ++itemNextWaypointIndex[index];
            if (nextWPIndex == waypoints.Length)
            {
                desiredPos = waypoint;
                break;
            }

            waypoint = waypoints[nextWPIndex];
            dir = directions[nextWPIndex];
        }

        itemPositions[index] = desiredPos;
    }
}