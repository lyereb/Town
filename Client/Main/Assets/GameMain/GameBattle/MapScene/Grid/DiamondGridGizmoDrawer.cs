using Dragon.Logic;
using UnityEngine;

/// <summary>
/// 在 Scene 视图绘制 2:1 菱形格子，便于对齐场景物件。
/// 绘制范围来自 map 表边界（经 <see cref="MapData"/> / <see cref="DiamondGridSystem"/>）。
/// </summary>
[ExecuteAlways]
public class DiamondGridGizmoDrawer : MonoBehaviour
{
    public const string ComponentName = "DiamondGridGizmo";

    private const int FallbackDrawRadius = 12;

    private int _minGridX = -FallbackDrawRadius;
    private int _maxGridX = FallbackDrawRadius;
    private int _minGridY = -FallbackDrawRadius;
    private int _maxGridY = FallbackDrawRadius;
    [SerializeField] private Color _gridColor = new Color(0.2f, 0.85f, 1f, 0.55f);
    [SerializeField] private Color _axisColor = new Color(1f, 0.75f, 0.2f, 0.9f);
    [SerializeField] private Color _mapBoundsColor = new Color(1f, 0.45f, 0.2f, 0.9f);
    [SerializeField] private float _axisLength = 4f;

    private static DiamondGridSystem _editorPreviewGrid;

    private DiamondGridSystem _boundGridSystem;
    private MapWalkabilityPainter _cachedPainter;
    private readonly Vector2[] _corners = new Vector2[4];

    public void Bind(DiamondGridSystem gridSystem, MapData mapData = null)
    {
        _boundGridSystem = gridSystem;
        if (gridSystem != null && gridSystem.HasMapBounds)
        {
            ConfigureDrawRangeFromGrid(gridSystem);
        }
        else if (gridSystem != null && mapData != null)
        {
            gridSystem.ApplyMapBounds(mapData);
            ConfigureDrawRangeFromGrid(gridSystem);
        }
    }

    public void Unbind()
    {
        _boundGridSystem = null;
    }

    private void ConfigureDrawRangeFromGrid(DiamondGridSystem grid)
    {
        _minGridX = grid.MapMinGridX;
        _maxGridX = grid.MapMaxGridX;
        _minGridY = grid.MapMinGridY;
        _maxGridY = grid.MapMaxGridY;
    }

    private void OnDrawGizmos()
    {
        DiamondGridSystem grid = ResolveGrid();
        if (grid == null)
        {
            return;
        }

        DrawGrid(grid);
        DrawAxes(grid);
        DrawMapBounds(grid);
    }

    private void DrawGrid(DiamondGridSystem grid)
    {
        Gizmos.color = _gridColor;
        Vector3 origin = MapGridUtility.GetGridWorldOrigin(transform);

        for (int gridX = _minGridX; gridX <= _maxGridX; gridX++)
        {
            for (int gridY = _minGridY; gridY <= _maxGridY; gridY++)
            {
                if (!ShouldDrawCell(grid, gridX, gridY))
                {
                    continue;
                }

                grid.GetCellCorners(gridX, gridY, _corners);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 from = origin + (Vector3)_corners[i];
                    Vector3 to = origin + (Vector3)_corners[(i + 1) % 4];
                    Gizmos.DrawLine(from, to);
                }
            }
        }
    }

    /// <summary>
    /// 有地图边界时，只绘制格心落在 mapBound 矩形内的格子（避免轴对齐边界换算成 ±45 格索引后画出过大菱形包络）。
    /// </summary>
    private static bool ShouldDrawCell(DiamondGridSystem grid, int gridX, int gridY)
    {
        if (!grid.HasMapBounds)
        {
            return true;
        }

        Vector2 center = grid.GetCellCenter(gridX, gridY);
        return center.x >= grid.MapMinX && center.x <= grid.MapMaxX
            && center.y >= grid.MapMinY && center.y <= grid.MapMaxY;
    }

    private void DrawAxes(DiamondGridSystem grid)
    {
        Gizmos.color = _axisColor;
        Vector3 origin = MapGridUtility.GetGridWorldOrigin(transform);

        Vector3 xPositive = origin + (Vector3)grid.GridToWorld(_axisLength, 0f);
        Vector3 xNegative = origin + (Vector3)grid.GridToWorld(-_axisLength, 0f);
        Vector3 yPositive = origin + (Vector3)grid.GridToWorld(0f, _axisLength);
        Vector3 yNegative = origin + (Vector3)grid.GridToWorld(0f, -_axisLength);

        Gizmos.DrawLine(origin, xPositive);
        Gizmos.DrawLine(origin, xNegative);
        Gizmos.DrawLine(origin, yPositive);
        Gizmos.DrawLine(origin, yNegative);
    }

    private void DrawMapBounds(DiamondGridSystem grid)
    {
        if (!grid.HasMapBounds)
        {
            return;
        }

        Gizmos.color = _mapBoundsColor;
        Vector3 bottomLeft = new Vector3(grid.MapMinX, grid.MapMinY, 0f);
        Vector3 bottomRight = new Vector3(grid.MapMaxX, grid.MapMinY, 0f);
        Vector3 topLeft = new Vector3(grid.MapMinX, grid.MapMaxY, 0f);
        Vector3 topRight = new Vector3(grid.MapMaxX, grid.MapMaxY, 0f);

        Gizmos.DrawLine(bottomLeft, bottomRight);
        Gizmos.DrawLine(bottomRight, topRight);
        Gizmos.DrawLine(topRight, topLeft);
        Gizmos.DrawLine(topLeft, bottomLeft);
    }

    private DiamondGridSystem ResolveGrid()
    {
        if (Application.isPlaying)
        {
            if (_boundGridSystem != null)
            {
                return _boundGridSystem;
            }

            DiamondGridSystem runtimeGrid = MapSceneManager.Instance?.DiamondGridSystem;
            if (runtimeGrid != null)
            {
                SyncDrawRange(runtimeGrid);
                return runtimeGrid;
            }
        }

        MapWalkabilityPainter painter = FindWalkabilityPainter();
        if (painter != null)
        {
            DiamondGridSystem editorGrid = painter.ResolveGridForEditor();
            if (editorGrid != null)
            {
                SyncDrawRange(editorGrid);
                return editorGrid;
            }
        }

        if (_editorPreviewGrid == null)
        {
            _editorPreviewGrid = new DiamondGridSystem();
            _editorPreviewGrid.Init();
        }

        return _editorPreviewGrid;
    }

    private void SyncDrawRange(DiamondGridSystem grid)
    {
        if (grid != null && grid.HasMapBounds)
        {
            ConfigureDrawRangeFromGrid(grid);
        }
    }

    private MapWalkabilityPainter FindWalkabilityPainter()
    {
        if (_cachedPainter != null)
        {
            return _cachedPainter;
        }

        Transform gridRoot = MapGridUtility.FindMapGridRoot(transform);
        if (gridRoot != null)
        {
            Transform painterTransform = gridRoot.Find(MapWalkabilityPainter.ComponentName);
            if (painterTransform != null)
            {
                _cachedPainter = painterTransform.GetComponent<MapWalkabilityPainter>();
                if (_cachedPainter != null)
                {
                    return _cachedPainter;
                }
            }

            _cachedPainter = gridRoot.GetComponentInChildren<MapWalkabilityPainter>(true);
            if (_cachedPainter != null)
            {
                return _cachedPainter;
            }
        }

        _cachedPainter = FindObjectOfType<MapWalkabilityPainter>();
        return _cachedPainter;
    }
}
