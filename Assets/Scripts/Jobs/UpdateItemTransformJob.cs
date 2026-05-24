using Unity.Burst;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Jobs;

[BurstCompile]
public struct UpdateItemTransformJob : IJobParallelForTransform
{
    [ReadOnly] public NativeArray<float2> itemPositions;

    public void Execute(int index, TransformAccess transform)
    {
        Vector3 pos = new(itemPositions[index].x, itemPositions[index].y, transform.position.z);
        transform.SetPositionAndRotation(pos, Quaternion.identity);
    }
}