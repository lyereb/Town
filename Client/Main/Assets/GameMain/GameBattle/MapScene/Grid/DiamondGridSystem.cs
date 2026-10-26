using System.Collections.Generic;
using UnityEngine;

namespace Dragon.Logic
{
    /// <summary>
    /// 2:1 菱形格子系统。
    /// <para>
    /// 单格在场景中的占地为 2 x 1（水平对角线 x 垂直对角线）。
    /// </para>
    /// <para>
    /// 格子轴约定（场景 X/Y，Y 轴向上）：
    /// - 格子 X 轴正方向：右上；负方向：左下。
    /// - 格子 Y 轴正方向：右下；负方向：左上。
    /// </para>
    /// <para>
    /// 转换公式（格子索引 → 场景中心）：
    /// worldX = (gridX + gridY) * HalfWidth
    /// worldY = (gridX - gridY) * HalfHeight
    /// </para>
    /// </summary>
    public class DiamondGridSystem
    {
        public const float DefaultCellWidth = 2f;
        public const float DefaultCellHeight = 1f;

        /// <summary>菱形水平对角线长度（场景单位）。</summary>
        public float CellWidth { get; private set; } = DefaultCellWidth;

        /// <summary>菱形垂直对角线长度（场景单位）。</summary>
        public float CellHeight { get; private set; } = DefaultCellHeight;

        /// <summary>水平半对角线。</summary>
        public float HalfWidth { get; private set; } = DefaultCellWidth * 0.5f;

        /// <summary>垂直半对角线。</summary>
        public float HalfHeight { get; private set; } = DefaultCellHeight * 0.5f;

        /// <summary>水平对角线与垂直对角线之比。</summary>
        public float DiagonalRatio => CellWidth / CellHeight;

        public float MapMinX { get; private set; }
        public float MapMaxX { get; private set; }
        public float MapMinY { get; private set; }
        public float MapMaxY { get; private set; }

        public int MapMinGridX { get; private set; }
        public int MapMaxGridX { get; private set; }
        public int MapMinGridY { get; private set; }
        public int MapMaxGridY { get; private set; }

        public bool HasMapBounds { get; private set; }

        private readonly Dictionary<Vector2Int, List<Entity>> _cellOccupants = new Dictionary<Vector2Int, List<Entity>>();
        private readonly HashSet<Vector2Int> _staticBlockedCells = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _customPlacementCells = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _homeAreaBlockedCells = new HashSet<Vector2Int>();

        public void Init(MapData mapData = null, float cellWidth = DefaultCellWidth, float cellHeight = DefaultCellHeight)
        {
            CellWidth = Mathf.Max(0.01f, cellWidth);
            CellHeight = Mathf.Max(0.01f, cellHeight);
            HalfWidth = CellWidth * 0.5f;
            HalfHeight = CellHeight * 0.5f;
            HasMapBounds = false;

            if (mapData != null)
            {
                ApplyMapBounds(mapData);
            }

        }

        public void ApplyMapBounds(MapData mapData)
        {
            if (mapData == null)
            {
                HasMapBounds = false;
                return;
            }

            MapMinX = mapData.MapMinX;
            MapMaxX = mapData.MapMaxX;
            MapMinY = mapData.MapMinY;
            MapMaxY = mapData.MapMaxY;

            Vector2[] worldCorners =
            {
                new Vector2(MapMinX, MapMinY),
                new Vector2(MapMaxX, MapMinY),
                new Vector2(MapMinX, MapMaxY),
                new Vector2(MapMaxX, MapMaxY),
            };

            int minGridX = int.MaxValue;
            int maxGridX = int.MinValue;
            int minGridY = int.MaxValue;
            int maxGridY = int.MinValue;

            for (int i = 0; i < worldCorners.Length; i++)
            {
                Vector2Int cell = WorldToCell(worldCorners[i]);
                minGridX = Mathf.Min(minGridX, cell.x);
                maxGridX = Mathf.Max(maxGridX, cell.x);
                minGridY = Mathf.Min(minGridY, cell.y);
                maxGridY = Mathf.Max(maxGridY, cell.y);
            }

            MapMinGridX = minGridX;
            MapMaxGridX = maxGridX;
            MapMinGridY = minGridY;
            MapMaxGridY = maxGridY;
            HasMapBounds = true;
        }

        public bool IsInsideMapCell(int gridX, int gridY)
        {
            if (!HasMapBounds)
            {
                return true;
            }

            return gridX >= MapMinGridX && gridX <= MapMaxGridX
                && gridY >= MapMinGridY && gridY <= MapMaxGridY;
        }

        /// <summary>格子索引中心点转换为场景坐标。</summary>
        public Vector2 GridToWorld(int gridX, int gridY)
        {
            return GridToWorld((float)gridX, (float)gridY);
        }

        /// <summary>格子浮点坐标转换为场景坐标。</summary>
        public Vector2 GridToWorld(float gridX, float gridY)
        {
            return new Vector2(
                (gridX + gridY) * HalfWidth,
                (gridX - gridY) * HalfHeight);
        }

        /// <summary>格子索引中心点转换为场景 Vector3（Z 可指定）。</summary>
        public Vector3 GridToWorld(int gridX, int gridY, float worldZ)
        {
            Vector2 world = GridToWorld(gridX, gridY);
            return new Vector3(world.x, world.y, worldZ);
        }

        /// <summary>场景坐标转换为格子浮点坐标。</summary>
        public Vector2 WorldToGrid(Vector2 world)
        {
            float invHalfWidth = 1f / HalfWidth;
            float invHalfHeight = 1f / HalfHeight;
            return new Vector2(
                (world.x * invHalfWidth + world.y * invHalfHeight) * 0.5f,
                (world.x * invHalfWidth - world.y * invHalfHeight) * 0.5f);
        }

        /// <summary>场景坐标转换为格子浮点坐标。</summary>
        public Vector2 WorldToGrid(Vector3 world)
        {
            return WorldToGrid(new Vector2(world.x, world.y));
        }

        /// <summary>场景坐标转换为所在格子索引（向下取整）。</summary>
        public Vector2Int WorldToCell(Vector2 world)
        {
            Vector2 grid = WorldToGrid(world);
            return new Vector2Int(Mathf.FloorToInt(grid.x), Mathf.FloorToInt(grid.y));
        }

        /// <summary>根据场景坐标拾取最近格子（手动画格用）。</summary>
        public Vector2Int PickCellFromWorld(Vector2 world)
        {
            return WorldToNearestCell(world);
        }

        /// <summary>场景坐标转换为所在格子索引（向下取整）。</summary>
        public Vector2Int WorldToCell(Vector3 world)
        {
            return WorldToCell(new Vector2(world.x, world.y));
        }

        /// <summary>场景坐标转换为最近格子索引（四舍五入）。</summary>
        public Vector2Int WorldToNearestCell(Vector2 world)
        {
            Vector2 grid = WorldToGrid(world);
            return new Vector2Int(Mathf.RoundToInt(grid.x), Mathf.RoundToInt(grid.y));
        }

        /// <summary>获取格子中心场景坐标。</summary>
        public Vector2 GetCellCenter(int gridX, int gridY)
        {
            return GridToWorld(gridX, gridY);
        }

        /// <summary>获取菱形四顶点（顺序：上、右、下、左）。</summary>
        public void GetCellCorners(int gridX, int gridY, Vector2[] corners)
        {
            if (corners == null || corners.Length < 4)
            {
                return;
            }

            Vector2 center = GetCellCenter(gridX, gridY);
            corners[0] = center + new Vector2(0f, HalfHeight);
            corners[1] = center + new Vector2(HalfWidth, 0f);
            corners[2] = center + new Vector2(0f, -HalfHeight);
            corners[3] = center + new Vector2(-HalfWidth, 0f);
        }

        /// <summary>判断场景点是否落在指定格子索引范围内 [gridX, gridX+1) x [gridY, gridY+1)。</summary>
        public bool ContainsWorldPoint(int gridX, int gridY, Vector2 world)
        {
            Vector2 localGrid = WorldToGrid(world) - new Vector2(gridX, gridY);
            return localGrid.x >= 0f && localGrid.x < 1f && localGrid.y >= 0f && localGrid.y < 1f;
        }

        /// <summary>判断场景点是否在 map 表定义的世界边界内。</summary>
        public bool ContainsWorldInMapBounds(Vector2 world)
        {
            if (!HasMapBounds)
            {
                return true;
            }

            return world.x >= MapMinX && world.x <= MapMaxX
                && world.y >= MapMinY && world.y <= MapMaxY;
        }

        /// <summary>格子曼哈顿距离。</summary>
        public int GetManhattanDistance(Vector2Int fromCell, Vector2Int toCell)
        {
            return Mathf.Abs(toCell.x - fromCell.x) + Mathf.Abs(toCell.y - fromCell.y);
        }

        /// <summary>
        /// 深度排序键：值越大表示越靠近屏幕下方（更靠前）。
        /// </summary>
        public int GetDepthSortKey(int gridX, int gridY)
        {
            return gridX + gridY;
        }

        /// <summary>深度排序键（浮点场景坐标版本）。</summary>
        public int GetDepthSortKey(Vector2 world)
        {
            Vector2 grid = WorldToGrid(world);
            return Mathf.RoundToInt(grid.x + grid.y);
        }

        public void ClearOccupancy()
        {
            _cellOccupants.Clear();
        }

        /// <summary>已加载地图数据时，自定义摆放只能落在画出的区域内。</summary>
        public bool RestrictsCustomPlacement { get; private set; }

        public IReadOnlyCollection<Vector2Int> CustomPlacementCells => _customPlacementCells;

        public void LoadWalkability(MapWalkabilityData walkabilityData)
        {
            _staticBlockedCells.Clear();
            _customPlacementCells.Clear();
            RestrictsCustomPlacement = walkabilityData != null;
            if (walkabilityData == null)
            {
                return;
            }

            walkabilityData.RebuildCache();
            IReadOnlyList<Vector2Int> blockedCells = walkabilityData.BlockedCells;
            for (int i = 0; i < blockedCells.Count; i++)
            {
                _staticBlockedCells.Add(blockedCells[i]);
            }

            IReadOnlyList<Vector2Int> placementCells = walkabilityData.CustomPlacementCells;
            for (int i = 0; i < placementCells.Count; i++)
            {
                _customPlacementCells.Add(placementCells[i]);
            }
        }

        public bool IsCustomPlacementCell(Vector2Int cell)
        {
            return _customPlacementCells.Contains(cell);
        }

        public void ClearStaticBlockedCells()
        {
            _staticBlockedCells.Clear();
        }

        public bool IsStaticBlocked(Vector2Int cell)
        {
            return _staticBlockedCells.Contains(cell);
        }

        public void AddHomeAreaBlockedCell(Vector2Int cell)
        {
            _homeAreaBlockedCells.Add(cell);
        }

        public void ClearHomeAreaBlockedCells()
        {
            _homeAreaBlockedCells.Clear();
        }

        public bool IsHomeAreaBlocked(Vector2Int cell)
        {
            return _homeAreaBlockedCells.Contains(cell);
        }

        public IReadOnlyCollection<Vector2Int> StaticBlockedCells => _staticBlockedCells;

        public void CollectRigidbodyBlockedCells(List<Vector2Int> results)
        {
            CollectOccupiedCells(results, static occupant => occupant?.Data != null && occupant.Data.isRigidbody);
        }

        public void CollectCharacterOccupiedCells(List<Vector2Int> results)
        {
            CollectOccupiedCells(results, static occupant => occupant is Character);
        }

        private void CollectOccupiedCells(List<Vector2Int> results, System.Func<Entity, bool> predicate)
        {
            results.Clear();

            foreach (KeyValuePair<Vector2Int, List<Entity>> pair in _cellOccupants)
            {
                List<Entity> occupants = pair.Value;
                for (int i = 0; i < occupants.Count; i++)
                {
                    if (predicate(occupants[i]))
                    {
                        results.Add(pair.Key);
                        break;
                    }
                }
            }
        }

        public void RegisterEntity(Entity entity, bool snapToGrid = true)
        {
            if (entity?.Data == null)
            {
                return;
            }

            UnregisterEntity(entity);
            SyncEntityWorldSize(entity.Data);

            Vector2 world = entity.Data.Position.LogicPosition;
            Vector2Int anchor = GetAnchorFromWorld(world, entity.Data.GridX, entity.Data.GridY);
            entity.Data.SetGridAnchor(anchor.x, anchor.y);

            if (snapToGrid)
            {
                Vector2 center = GetFootprintCenterWorld(anchor, entity.Data.GridX, entity.Data.GridY);
                Vector3 logicPos = entity.Data.Position.LogicPosition;
                entity.Data.Position.SetLogicPosition(center.x, center.y, logicPos.z);
            }

            AddEntityToOccupancy(entity, anchor);
        }

        public void UpdateEntityOccupancy(Entity entity)
        {
            if (entity?.Data == null)
            {
                return;
            }

            UnregisterEntity(entity);
            Vector2 world = entity.Data.Position.LogicPosition;
            Vector2Int anchor = GetAnchorFromWorld(world, entity.Data.GridX, entity.Data.GridY);
            entity.Data.SetGridAnchor(anchor.x, anchor.y);
            AddEntityToOccupancy(entity, anchor);
        }

        public void UnregisterEntity(Entity entity)
        {
            if (entity == null)
            {
                return;
            }

            foreach (KeyValuePair<Vector2Int, List<Entity>> pair in _cellOccupants)
            {
                pair.Value.Remove(entity);
            }
        }

        public bool IsMovementBlocked(Entity mover, Vector2 targetWorld)
        {
            if (mover?.Data == null)
            {
                return false;
            }

            Vector2Int anchor = GetAnchorFromWorld(targetWorld, mover.Data.GridX, mover.Data.GridY);

            foreach (Vector2Int cell in EnumerateFootprint(anchor, mover.Data.GridX, mover.Data.GridY))
            {
                if (!IsInsideMapCell(cell.x, cell.y))
                {
                    return true;
                }

                if (IsStaticBlocked(cell) || IsHomeAreaBlocked(cell))
                {
                    return true;
                }

                if (IsCellBlockedForMover(cell, mover))
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsCellBlockedForMover(Vector2Int cell, Entity mover)
        {
            if (!_cellOccupants.TryGetValue(cell, out List<Entity> occupants))
            {
                return false;
            }

            for (int i = 0; i < occupants.Count; i++)
            {
                Entity occupant = occupants[i];
                if (occupant == null || occupant == mover || occupant.Data == null)
                {
                    continue;
                }

                if (occupant.Data.isRigidbody)
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsOccupiedByCustomBuilding(Vector2Int cell)
        {
            if (!_cellOccupants.TryGetValue(cell, out List<Entity> occupants))
            {
                return false;
            }

            for (int i = 0; i < occupants.Count; i++)
            {
                if (occupants[i] is Building building
                    && building.Data?.Config != null
                    && building.Data.Config.IsCustomBuilding)
                {
                    return true;
                }
            }

            return false;
        }

        public void CollectOccupants(Vector2Int cell, List<Entity> results)
        {
            results.Clear();
            if (!_cellOccupants.TryGetValue(cell, out List<Entity> occupants))
            {
                return;
            }

            for (int i = 0; i < occupants.Count; i++)
            {
                Entity occupant = occupants[i];
                if (occupant != null)
                {
                    results.Add(occupant);
                }
            }
        }

        /// <summary>
        /// 根据 LogicPosition（footprint 几何中心）反算锚点。
        /// </summary>
        public Vector2Int GetAnchorFromWorld(Vector2 world, int gridX, int gridY)
        {
            Vector2 grid = WorldToGrid(world);
            int anchorX = Mathf.RoundToInt(grid.x - (gridX - 1) * 0.5f);
            int anchorY = Mathf.RoundToInt(grid.y - (gridY - 1) * 0.5f);
            return new Vector2Int(anchorX, anchorY);
        }

        public void CollectFootprintCells(Vector2 worldPosition, int gridX, int gridY, List<Vector2Int> results)
        {
            Vector2Int anchor = GetAnchorFromWorld(worldPosition, gridX, gridY);
            foreach (Vector2Int cell in EnumerateFootprint(anchor, gridX, gridY))
            {
                results.Add(cell);
            }
        }

        public Vector2 GetFootprintCenterWorld(Vector2Int anchor, int gridX, int gridY)
        {
            float centerGridX = anchor.x + (gridX - 1) * 0.5f;
            float centerGridY = anchor.y + (gridY - 1) * 0.5f;
            return GridToWorld(centerGridX, centerGridY);
        }

        public static IEnumerable<Vector2Int> EnumerateFootprint(Vector2Int anchor, int gridX, int gridY)
        {
            for (int offsetX = 0; offsetX < gridX; offsetX++)
            {
                for (int offsetY = 0; offsetY < gridY; offsetY++)
                {
                    yield return new Vector2Int(anchor.x + offsetX, anchor.y + offsetY);
                }
            }
        }

        private void SyncEntityWorldSize(EntityData data)
        {
            data.SetGridFootprint(data.GridX, data.GridY, CellWidth, CellHeight);
        }

        private void AddEntityToOccupancy(Entity entity, Vector2Int anchor)
        {
            foreach (Vector2Int cell in EnumerateFootprint(anchor, entity.Data.GridX, entity.Data.GridY))
            {
                if (!_cellOccupants.TryGetValue(cell, out List<Entity> occupants))
                {
                    occupants = new List<Entity>();
                    _cellOccupants[cell] = occupants;
                }

                if (!occupants.Contains(entity))
                {
                    occupants.Add(entity);
                }
            }
        }
    }
}
