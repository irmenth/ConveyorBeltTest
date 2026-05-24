using Unity.Mathematics;

public struct Cell
{
    public int Coord { get; private set; }
    public float2 WorldPositon { get; private set; }

    public Cell(int coord, float2 worldPosition)
    {
        Coord = coord;
        WorldPositon = worldPosition;
    }
}