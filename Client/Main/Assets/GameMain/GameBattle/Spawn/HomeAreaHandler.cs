using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Dragon.Logic;
using UnityEngine;

/// <summary>
/// 挂在家园预制体上，生成并持有内部 HomeAreaSpawnPoint 对应的实体。
/// 预制体放在场景节点 HomeAreaRoot 下。
/// </summary>
public class HomeAreaHandler : MonoBehaviour
{
    public const string SceneRootName = "HomeAreaRoot";
    public const int MinLevel = 1;
    public const int MaxLevel = 10;

    [SerializeField] private int _gridX = 1;
    [SerializeField] private int _gridY = 1;
    [SerializeField] private bool _paintBlockedCells;
    [SerializeField] private List<Vector2Int> _blockedLocalCells = new List<Vector2Int>();

    private readonly List<Entity> _entities = new List<Entity>();

    public IReadOnlyList<Entity> Entities => _entities;

    public int GridX => _gridX;

    public int GridY => _gridY;

    public bool PaintBlockedCells
    {
        get => _paintBlockedCells;
        set => _paintBlockedCells = value;
    }

    public IReadOnlyList<Vector2Int> BlockedLocalCells => _blockedLocalCells;

    public Vector3 FootprintLogicPosition
    {
        get
        {
            Vector3 renderPos = transform.position;
            return new Vector3(renderPos.x, renderPos.y, 0f);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        _gridX = Mathf.Max(1, _gridX);
        _gridY = Mathf.Max(1, _gridY);
        PruneBlockedLocalCells();
    }
#endif

    public bool IsLocalCellBlocked(Vector2Int localCell)
    {
        return _blockedLocalCells.Contains(localCell);
    }

    public void SetLocalCellBlocked(Vector2Int localCell, bool blocked)
    {
        if (localCell.x < 0 || localCell.y < 0 || localCell.x >= _gridX || localCell.y >= _gridY)
        {
            return;
        }

        bool alreadyBlocked = _blockedLocalCells.Contains(localCell);
        if (blocked == alreadyBlocked)
        {
            return;
        }

        if (blocked)
        {
            _blockedLocalCells.Add(localCell);
            return;
        }

        _blockedLocalCells.Remove(localCell);
    }

    public void ClearBlockedLocalCells()
    {
        _blockedLocalCells.Clear();
    }

    public bool TryGetLocalCell(DiamondGridSystem grid, Vector2 world, out Vector2Int localCell)
    {
        localCell = default;
        if (grid == null)
        {
            return false;
        }

        Vector3 origin = MapGridUtility.GetGridWorldOrigin();
        Vector2 localWorld = world - new Vector2(origin.x, origin.y);
        Vector2Int worldCell = grid.PickCellFromWorld(localWorld);
        if (!grid.IsInsideMapCell(worldCell.x, worldCell.y))
        {
            return false;
        }

        Vector2 footprintLocal = FootprintLogicPosition - origin;
        Vector2Int anchor = grid.GetAnchorFromWorld(footprintLocal, _gridX, _gridY);
        localCell = worldCell - anchor;
        return localCell.x >= 0 && localCell.y >= 0 && localCell.x < _gridX && localCell.y < _gridY;
    }

    public void CollectWorldBlockedCells(DiamondGridSystem grid, List<Vector2Int> results)
    {
        if (grid == null || results == null)
        {
            return;
        }

        Vector3 origin = MapGridUtility.GetGridWorldOrigin();
        Vector2 footprintLocal = FootprintLogicPosition - origin;
        Vector2Int anchor = grid.GetAnchorFromWorld(footprintLocal, _gridX, _gridY);
        for (int i = 0; i < _blockedLocalCells.Count; i++)
        {
            Vector2Int localCell = _blockedLocalCells[i];
            if (localCell.x < 0 || localCell.y < 0 || localCell.x >= _gridX || localCell.y >= _gridY)
            {
                continue;
            }

            results.Add(anchor + localCell);
        }
    }

    public void ApplyBlockedCells(DiamondGridSystem grid)
    {
        if (grid == null)
        {
            return;
        }

        List<Vector2Int> worldCells = new List<Vector2Int>();
        CollectWorldBlockedCells(grid, worldCells);
        for (int i = 0; i < worldCells.Count; i++)
        {
            grid.AddHomeAreaBlockedCell(worldCells[i]);
        }
    }

    private void PruneBlockedLocalCells()
    {
        for (int i = _blockedLocalCells.Count - 1; i >= 0; i--)
        {
            Vector2Int localCell = _blockedLocalCells[i];
            if (localCell.x < 0 || localCell.y < 0 || localCell.x >= _gridX || localCell.y >= _gridY)
            {
                _blockedLocalCells.RemoveAt(i);
            }
        }
    }

    public int Level { get; private set; } = MinLevel;

    public bool Upgrade()
    {
        return SetLevel(Level + 1);
    }

    public bool SetLevel(int level)
    {
        int clampedLevel = Mathf.Clamp(level, MinLevel, MaxLevel);
        if (clampedLevel == Level)
        {
            return false;
        }

        Level = clampedLevel;
        SyncHomeAreaState();
        return true;
    }

    public async UniTask SpawnAsync()
    {
        _entities.Clear();

        HomeAreaSpawnPoint[] spawnPoints = GetComponentsInChildren<HomeAreaSpawnPoint>(true);
        System.Array.Sort(spawnPoints, CompareSpawnPoints);

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            HomeAreaSpawnPoint spawnPoint = spawnPoints[i];
            Entity entity = await EntitySpawnner.SpawnInteractableAsync(
                spawnPoint.InteractableType,
                spawnPoint.ConfigId,
                spawnPoint.SpawnLogicPosition);
            if (entity == null)
            {
                Debug.LogError(
                    $"HomeAreaHandler.SpawnAsync fail, point={spawnPoint.name}, configId={spawnPoint.ConfigId}");
                continue;
            }

            _entities.Add(entity);
            await UniTask.Yield();
        }

        HideSpawnPoints(spawnPoints);
        SyncHomeAreaState();
    }

    /// <summary>
    /// 按当前 Level 同步家园表现与实体。
    /// </summary>
    private void SyncHomeAreaState()
    {
        // TODO: 按 Level 显隐预制体里的装饰物。
        // TODO: 按 Level 或用户数据替换 HomeAreaSpawnPoint 对应的 Entity。
    }

    public bool ContainsEntity(Entity entity)
    {
        return entity != null && _entities.Contains(entity);
    }

    public void ReplaceEntity(Entity previous, Entity next)
    {
        int index = previous != null ? _entities.IndexOf(previous) : -1;
        if (index >= 0)
        {
            if (next == null)
            {
                _entities.RemoveAt(index);
                return;
            }

            _entities[index] = next;
            return;
        }

        if (next != null)
        {
            _entities.Add(next);
        }
    }

    public void Clear()
    {
        _entities.Clear();
    }

    private void HideSpawnPoints(HomeAreaSpawnPoint[] spawnPoints)
    {
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            HomeAreaSpawnPoint spawnPoint = spawnPoints[i];
            if (spawnPoint == null || spawnPoint.gameObject == gameObject)
            {
                continue;
            }

            spawnPoint.gameObject.SetActive(false);
        }
    }

    private static int CompareSpawnPoints(HomeAreaSpawnPoint left, HomeAreaSpawnPoint right)
    {
        int sortCompare = left.SortOrder.CompareTo(right.SortOrder);
        if (sortCompare != 0)
        {
            return sortCompare;
        }

        return string.CompareOrdinal(left.name, right.name);
    }
}
