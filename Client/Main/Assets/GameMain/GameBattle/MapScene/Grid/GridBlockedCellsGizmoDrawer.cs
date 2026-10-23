using System.Collections.Generic;
using Dragon.Logic;
using UnityEngine;

/// <summary>
/// 统一绘制格子阻挡 Gizmo：场景静态阻挡 + isRigidbody Entity 阻挡 + Character 占地。
/// 编辑模式下 Character / Interactable 占地来自 SpawnPoint、HomeAreaSpawnPoint + 配置表 gridX/gridY 预览。
/// </summary>
[ExecuteAlways]
public class GridBlockedCellsGizmoDrawer : MonoBehaviour
{
    public const string ComponentName = "GridBlockedCellsGizmo";

    [SerializeField] private bool _drawStaticBlocked = true;
    [SerializeField] private bool _drawCustomPlacement = true;
    [SerializeField] private bool _drawEntityBlocked = true;
    [SerializeField] private bool _drawCharacterOccupied = true;
    [SerializeField] private Color _staticFillColor = new Color(1f, 0.2f, 0.15f, 0.28f);
    [SerializeField] private Color _staticWireColor = new Color(1f, 0.3f, 0.2f, 0.95f);
    [SerializeField] private Color _customPlacementFillColor = new Color(0.04f, 0.16f, 0.72f, 0.5f);
    [SerializeField] private Color _customPlacementWireColor = new Color(0.02f, 0.12f, 0.55f, 1f);
    [SerializeField] private Color _entityFillColor = new Color(1f, 0.55f, 0.15f, 0.28f);
    [SerializeField] private Color _entityWireColor = new Color(1f, 0.65f, 0.2f, 0.95f);
    [SerializeField] private Color _characterFillColor = new Color(0.2f, 0.75f, 1f, 0.28f);
    [SerializeField] private Color _characterWireColor = new Color(0.25f, 0.85f, 1f, 0.95f);
    [SerializeField] private Color _homeAreaOtherFillColor = new Color(1f, 0.15f, 0.85f, 0.4f);
    [SerializeField] private Color _homeAreaOtherWireColor = new Color(1f, 0.2f, 0.95f, 1f);
    [SerializeField] private Color _homeAreaHandlerFillColor = new Color(1f, 0.92f, 0.15f, 0.28f);
    [SerializeField] private Color _homeAreaHandlerWireColor = new Color(1f, 0.85f, 0.05f, 0.95f);

    private DiamondGridSystem _boundGridSystem;
    private GridMapEditor _cachedEditor;
    private readonly Vector2[] _cellCorners = new Vector2[4];
    private readonly List<Vector2Int> _scratchCells = new List<Vector2Int>();

    public void Bind(DiamondGridSystem gridSystem)
    {
        _boundGridSystem = gridSystem;
    }

    public void Unbind()
    {
        _boundGridSystem = null;
    }

    private void OnDrawGizmos()
    {
        DiamondGridSystem grid = ResolveGrid();
        if (grid == null)
        {
            return;
        }

        Vector3 origin = MapGridUtility.GetGridWorldOrigin(transform);

        if (_drawCustomPlacement)
        {
            CollectCustomPlacementCells(grid, _scratchCells);
            for (int i = 0; i < _scratchCells.Count; i++)
            {
                GridBlockedCellGizmoRenderUtility.DrawBlockedCell(
                    origin,
                    grid,
                    _scratchCells[i],
                    _customPlacementFillColor,
                    _customPlacementWireColor,
                    _cellCorners);
            }
        }

        if (_drawStaticBlocked)
        {
            CollectStaticBlockedCells(grid, _scratchCells);
            for (int i = 0; i < _scratchCells.Count; i++)
            {
                GridBlockedCellGizmoRenderUtility.DrawBlockedCell(
                    origin,
                    grid,
                    _scratchCells[i],
                    _staticFillColor,
                    _staticWireColor,
                    _cellCorners);
            }
        }

        if (_drawEntityBlocked)
        {
            CollectEntityBlockedCells(grid, _scratchCells);
            for (int i = 0; i < _scratchCells.Count; i++)
            {
                GridBlockedCellGizmoRenderUtility.DrawBlockedCell(
                    origin,
                    grid,
                    _scratchCells[i],
                    _entityFillColor,
                    _entityWireColor,
                    _cellCorners);
            }
        }

        if (_drawCharacterOccupied)
        {
            CollectCharacterOccupiedCells(grid, _scratchCells);
            for (int i = 0; i < _scratchCells.Count; i++)
            {
                GridBlockedCellGizmoRenderUtility.DrawBlockedCell(
                    origin,
                    grid,
                    _scratchCells[i],
                    _characterFillColor,
                    _characterWireColor,
                    _cellCorners);
            }
        }

        if (!Application.isPlaying)
        {
            DrawHomeAreaHandlerCells(origin, grid);
            DrawHomeAreaBlockedCells(origin, grid);
            DrawSceneObjBlockedCells(origin, grid);
            DrawHomeAreaSpawnPointCells(origin, grid);
        }
    }

    private void DrawHomeAreaHandlerCells(Vector3 origin, DiamondGridSystem grid)
    {
        MapGridSpawnPreviewBridge.CollectHomeAreaHandlerCells?.Invoke(grid, _scratchCells);
        for (int i = 0; i < _scratchCells.Count; i++)
        {
            GridBlockedCellGizmoRenderUtility.DrawBlockedCell(
                origin,
                grid,
                _scratchCells[i],
                _homeAreaHandlerFillColor,
                _homeAreaHandlerWireColor,
                _cellCorners);
        }
    }

    private void DrawHomeAreaBlockedCells(Vector3 origin, DiamondGridSystem grid)
    {
        _scratchCells.Clear();
        HomeAreaHandler[] handlers = FindObjectsOfType<HomeAreaHandler>(true);
        for (int i = 0; i < handlers.Length; i++)
        {
            handlers[i].CollectWorldBlockedCells(grid, _scratchCells);
        }

        for (int i = 0; i < _scratchCells.Count; i++)
        {
            GridBlockedCellGizmoRenderUtility.DrawBlockedCell(
                origin,
                grid,
                _scratchCells[i],
                _staticFillColor,
                _staticWireColor,
                _cellCorners);
        }
    }

    private void DrawSceneObjBlockedCells(Vector3 origin, DiamondGridSystem grid)
    {
        _scratchCells.Clear();
        SceneObj[] sceneObjects = FindObjectsOfType<SceneObj>(true);
        for (int i = 0; i < sceneObjects.Length; i++)
        {
            sceneObjects[i].CollectBlockedWorldCells(grid, _scratchCells);
        }

        for (int i = 0; i < _scratchCells.Count; i++)
        {
            GridBlockedCellGizmoRenderUtility.DrawBlockedCell(
                origin,
                grid,
                _scratchCells[i],
                _staticFillColor,
                _staticWireColor,
                _cellCorners);
        }
    }

    private void DrawHomeAreaSpawnPointCells(Vector3 origin, DiamondGridSystem grid)
    {
        MapGridSpawnPreviewBridge.CollectHomeAreaSpawnPointCells?.Invoke(grid, _scratchCells);
        for (int i = 0; i < _scratchCells.Count; i++)
        {
            GridBlockedCellGizmoRenderUtility.DrawBlockedCell(
                origin,
                grid,
                _scratchCells[i],
                _homeAreaOtherFillColor,
                _homeAreaOtherWireColor,
                _cellCorners);
        }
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
                return runtimeGrid;
            }
        }

        GridMapEditor editor = FindGridMapEditor();
        return editor != null ? editor.ResolveGridForEditor() : null;
    }

    private void CollectStaticBlockedCells(DiamondGridSystem grid, List<Vector2Int> results)
    {
        results.Clear();

        IReadOnlyCollection<Vector2Int> staticCells = grid.StaticBlockedCells;
        if (staticCells != null && staticCells.Count > 0)
        {
            foreach (Vector2Int cell in staticCells)
            {
                results.Add(cell);
            }

            return;
        }

        GridMapEditor editor = FindGridMapEditor();
        if (editor?.WalkabilityData == null)
        {
            return;
        }

        IReadOnlyList<Vector2Int> blockedCells = editor.WalkabilityData.BlockedCells;
        for (int i = 0; i < blockedCells.Count; i++)
        {
            results.Add(blockedCells[i]);
        }
    }

    private void CollectCustomPlacementCells(DiamondGridSystem grid, List<Vector2Int> results)
    {
        results.Clear();

        IReadOnlyCollection<Vector2Int> placementCells = grid.CustomPlacementCells;
        if (placementCells != null && placementCells.Count > 0)
        {
            foreach (Vector2Int cell in placementCells)
            {
                results.Add(cell);
            }

            return;
        }

        GridMapEditor editor = FindGridMapEditor();
        if (editor?.WalkabilityData == null)
        {
            return;
        }

        IReadOnlyList<Vector2Int> cells = editor.WalkabilityData.CustomPlacementCells;
        for (int i = 0; i < cells.Count; i++)
        {
            results.Add(cells[i]);
        }
    }

    private void CollectEntityBlockedCells(DiamondGridSystem grid, List<Vector2Int> results)
    {
        results.Clear();

        if (Application.isPlaying)
        {
            grid.CollectRigidbodyBlockedCells(results);
            return;
        }

        MapGridSpawnPreviewBridge.CollectInteractableCellsFromSpawnPoints?.Invoke(grid, results);
    }

    private void CollectCharacterOccupiedCells(DiamondGridSystem grid, List<Vector2Int> results)
    {
        results.Clear();

        if (Application.isPlaying)
        {
            grid.CollectCharacterOccupiedCells(results);
            if (results.Count > 0)
            {
                return;
            }
        }

        MapGridSpawnPreviewBridge.CollectCharacterCellsFromSpawnPoints?.Invoke(grid, results);
    }

    private GridMapEditor FindGridMapEditor()
    {
        if (_cachedEditor != null)
        {
            return _cachedEditor;
        }

        Transform gridRoot = MapGridUtility.FindMapGridRoot(transform);
        _cachedEditor = GridMapEditor.FindUnder(gridRoot);
        if (_cachedEditor != null)
        {
            return _cachedEditor;
        }

        _cachedEditor = FindObjectOfType<GridMapEditor>();
        return _cachedEditor;
    }
}
