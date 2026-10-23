using Dragon.Logic;
using UnityEngine;

/// <summary>
/// 格子地图编辑器：行走阻挡和自定义摆放区域的绘制。
/// </summary>
[ExecuteAlways]
public class GridMapEditor : MonoBehaviour
{
    public const string ComponentName = "GridMapEditor";
    public const string LegacyComponentName = "MapWalkabilityPainter";

    [SerializeField] private MapWalkabilityData _walkabilityData;
    [SerializeField] private int _mapConfigId = 1;
    [SerializeField] private GridPaintMode _gridPaintMode = GridPaintMode.None;

    private DiamondGridSystem _editorPreviewGrid;
    private int _cachedMapConfigId = -1;

    public MapWalkabilityData WalkabilityData => _walkabilityData;
    public int MapConfigId => _walkabilityData != null && _walkabilityData.MapConfigId > 0
        ? _walkabilityData.MapConfigId
        : _mapConfigId;
    public GridPaintMode GridPaintMode
    {
        get => _gridPaintMode;
        set => _gridPaintMode = value;
    }

    public static GridMapEditor FindUnder(Transform gridRoot)
    {
        if (gridRoot == null)
        {
            return null;
        }

        Transform childTransform = gridRoot.Find(ComponentName);
        if (childTransform == null)
        {
            childTransform = gridRoot.Find(LegacyComponentName);
        }

        if (childTransform != null && childTransform.TryGetComponent(out GridMapEditor editor))
        {
            return editor;
        }

        return gridRoot.GetComponentInChildren<GridMapEditor>(true);
    }

    public DiamondGridSystem ResolveGrid()
    {
        if (Application.isPlaying)
        {
            DiamondGridSystem runtimeGrid = MapSceneManager.Instance?.DiamondGridSystem;
            if (runtimeGrid != null)
            {
                return runtimeGrid;
            }
        }

        return ResolveGridForEditor();
    }

    public DiamondGridSystem ResolveGridForEditor()
    {
        int mapId = MapConfigId;
        if (_editorPreviewGrid == null)
        {
            _editorPreviewGrid = new DiamondGridSystem();
            _cachedMapConfigId = -1;
        }

        if (_cachedMapConfigId != mapId)
        {
            MapData mapData = GridMapEditorBridge.TryCreateMapData(mapId);
            _editorPreviewGrid.Init(mapData);
            _cachedMapConfigId = mapId;
        }

        return _editorPreviewGrid;
    }

    public void InvalidateEditorGridCache()
    {
        _cachedMapConfigId = -1;
    }

    public bool TryPickCellFromWorld(Vector2 world, out Vector2Int cell)
    {
        cell = default;
        DiamondGridSystem grid = ResolveGrid();
        if (grid == null)
        {
            return false;
        }

        Vector2 localWorld = MapGridUtility.ToGridLocalWorld(world, transform);
        cell = grid.PickCellFromWorld(localWorld);
        return grid.IsInsideMapCell(cell.x, cell.y);
    }

    public void ApplyWalkabilityToGrid(DiamondGridSystem gridSystem)
    {
        gridSystem?.LoadWalkability(_walkabilityData);
    }
}

/// <summary>
/// 供 Editor 程序集调用，避免 GridMapEditor 直接依赖 UnityEditor。
/// </summary>
public static class GridMapEditorBridge
{
    public static GridMapEditorMapLoader LoadMapConfig { get; set; }

    public static MapData TryCreateMapData(int mapConfigId)
    {
        if (LoadMapConfig == null || mapConfigId <= 0)
        {
            return null;
        }

        return LoadMapConfig(mapConfigId);
    }
}

public delegate MapData GridMapEditorMapLoader(int mapConfigId);

public enum GridPaintMode
{
    None = 0,
    WalkBlocked = 1,
    CustomPlacement = 2,
}
