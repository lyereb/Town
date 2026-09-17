using Dragon.Logic;
using UnityEngine;

/// <summary>
/// 场景内地图不可走区域编辑与预览。编辑模式下在 Scene 视图手动画格。
/// </summary>
[ExecuteAlways]
public class MapWalkabilityPainter : MonoBehaviour
{
    public const string ComponentName = "MapWalkabilityPainter";

    [SerializeField] private MapWalkabilityData _walkabilityData;
    [SerializeField] private int _mapConfigId = 1;
    [SerializeField] private bool _paintMode;

    private DiamondGridSystem _editorPreviewGrid;
    private int _cachedMapConfigId = -1;

    public MapWalkabilityData WalkabilityData => _walkabilityData;
    public int MapConfigId => _walkabilityData != null && _walkabilityData.MapConfigId > 0
        ? _walkabilityData.MapConfigId
        : _mapConfigId;
    public bool PaintMode
    {
        get => _paintMode;
        set => _paintMode = value;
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
            MapData mapData = MapWalkabilityEditorBridge.TryCreateMapData(mapId);
            _editorPreviewGrid.Init(mapData);
            _cachedMapConfigId = mapId;
        }

        return _editorPreviewGrid;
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
/// 供 Editor 程序集调用，避免 MapWalkabilityPainter 直接依赖 UnityEditor。
/// </summary>
public static class MapWalkabilityEditorBridge
{
    public static MapWalkabilityEditorMapLoader LoadMapConfig { get; set; }

    public static MapData TryCreateMapData(int mapConfigId)
    {
        if (LoadMapConfig == null || mapConfigId <= 0)
        {
            return null;
        }

        return LoadMapConfig(mapConfigId);
    }
}

public delegate MapData MapWalkabilityEditorMapLoader(int mapConfigId);
