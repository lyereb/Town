using UnityEngine;

public class EntityData
{
    public PositionData Position;
    /// <summary>占用格子数（格子 X 方向）。</summary>
    public int GridX = 1;
    /// <summary>占用格子数（格子 Y 方向）。</summary>
    public int GridY = 1;
    /// <summary>占地锚点格子 X（左下角/起始格）。</summary>
    public int GridAnchorX;
    /// <summary>占地锚点格子 Y（左下角/起始格）。</summary>
    public int GridAnchorY;
    /// <summary>场景世界宽度，由 GridX 同步。</summary>
    public float WidthSize;
    /// <summary>场景世界深度，由 GridY 同步。</summary>
    public float DepthSize;
    public bool isRigidbody;

    public void SetGridFootprint(int gridX, int gridY, float cellWidth, float cellHeight)
    {
        GridX = Mathf.Max(1, gridX);
        GridY = Mathf.Max(1, gridY);
        WidthSize = GridX * cellWidth;
        DepthSize = GridY * cellHeight;
    }

    public void SetGridAnchor(int gridAnchorX, int gridAnchorY)
    {
        GridAnchorX = gridAnchorX;
        GridAnchorY = gridAnchorY;
    }

    public EntityData()
    {
        Position = new PositionData();
    }
}
