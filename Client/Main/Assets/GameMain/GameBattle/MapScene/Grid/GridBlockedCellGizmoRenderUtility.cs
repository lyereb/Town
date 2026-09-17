using Dragon.Logic;
using UnityEngine;

public static class GridBlockedCellGizmoRenderUtility
{
    private static Mesh _diamondMesh;
    private static float _cachedHalfWidth = -1f;
    private static float _cachedHalfHeight = -1f;

    public static void DrawBlockedCell(
        Vector3 origin,
        DiamondGridSystem grid,
        Vector2Int cell,
        Color fillColor,
        Color wireColor,
        Vector2[] cornerBuffer)
    {
        if (grid == null || cornerBuffer == null || cornerBuffer.Length < 4)
        {
            return;
        }

        grid.GetCellCorners(cell.x, cell.y, cornerBuffer);

        Vector3 top = origin + (Vector3)cornerBuffer[0];
        Vector3 right = origin + (Vector3)cornerBuffer[1];
        Vector3 bottom = origin + (Vector3)cornerBuffer[2];
        Vector3 left = origin + (Vector3)cornerBuffer[3];
        Vector3 center = origin + (Vector3)grid.GetCellCenter(cell.x, cell.y);

        DrawFilledDiamond(center, grid.HalfWidth, grid.HalfHeight, fillColor);
        DrawWireDiamond(top, right, bottom, left, wireColor);
    }

    public static void DrawFilledDiamond(Vector3 center, float halfWidth, float halfHeight, Color fillColor)
    {
        EnsureDiamondMesh(halfWidth, halfHeight);
        Gizmos.color = fillColor;
        Gizmos.DrawMesh(_diamondMesh, center, Quaternion.identity, Vector3.one);
    }

    public static void DrawWireDiamond(Vector3 top, Vector3 right, Vector3 bottom, Vector3 left, Color wireColor)
    {
        Gizmos.color = wireColor;
        Gizmos.DrawLine(top, right);
        Gizmos.DrawLine(right, bottom);
        Gizmos.DrawLine(bottom, left);
        Gizmos.DrawLine(left, top);
    }

    private static void EnsureDiamondMesh(float halfWidth, float halfHeight)
    {
        if (_diamondMesh != null
            && Mathf.Approximately(_cachedHalfWidth, halfWidth)
            && Mathf.Approximately(_cachedHalfHeight, halfHeight))
        {
            return;
        }

        _cachedHalfWidth = halfWidth;
        _cachedHalfHeight = halfHeight;
        _diamondMesh = new Mesh
        {
            name = "GridBlockedDiamondGizmoMesh",
            vertices = new[]
            {
                new Vector3(0f, halfHeight, 0f),
                new Vector3(halfWidth, 0f, 0f),
                new Vector3(0f, -halfHeight, 0f),
                new Vector3(-halfWidth, 0f, 0f),
            },
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
        };
        _diamondMesh.RecalculateNormals();
        _diamondMesh.RecalculateBounds();
    }
}
