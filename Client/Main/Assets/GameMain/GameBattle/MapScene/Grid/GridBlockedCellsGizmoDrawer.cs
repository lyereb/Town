using System.Collections.Generic;
using Dragon.Logic;
using UnityEngine;

/// <summary>
/// 统一绘制格子阻挡 Gizmo：场景静态阻挡 + isRigidbody Entity 阻挡 + Character 占地。
/// 编辑模式下 Character / Interactable 占地来自 SpawnPoint + 配置表 gridX/gridY 预览。
/// </summary>
[ExecuteAlways]
public class GridBlockedCellsGizmoDrawer : MonoBehaviour
{
    public const string ComponentName = "GridBlockedCellsGizmo";

    [SerializeField] private bool _drawStaticBlocked = true;
    [SerializeField] private bool _drawEntityBlocked = true;
    [SerializeField] private bool _drawCharacterOccupied = true;
    [SerializeField] private Color _staticFillColor = new Color(1f, 0.2f, 0.15f, 0.28f);
    [SerializeField] private Color _staticWireColor = new Color(1f, 0.3f, 0.2f, 0.95f);
    [SerializeField] private Color _entityFillColor = new Color(1f, 0.55f, 0.15f, 0.28f);
    [SerializeField] private Color _entityWireColor = new Color(1f, 0.65f, 0.2f, 0.95f);
    [SerializeField] private Color _characterFillColor = new Color(0.2f, 0.75f, 1f, 0.28f);
    [SerializeField] private Color _characterWireColor = new Color(0.25f, 0.85f, 1f, 0.95f);

    private DiamondGridSystem _boundGridSystem;
    private MapWalkabilityPainter _cachedPainter;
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

        MapWalkabilityPainter painter = FindWalkabilityPainter();
        return painter != null ? painter.ResolveGridForEditor() : null;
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

        MapWalkabilityPainter painter = FindWalkabilityPainter();
        if (painter?.WalkabilityData == null)
        {
            return;
        }

        IReadOnlyList<Vector2Int> blockedCells = painter.WalkabilityData.BlockedCells;
        for (int i = 0; i < blockedCells.Count; i++)
        {
            results.Add(blockedCells[i]);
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
