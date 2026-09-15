using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 基于静态阻挡盒的网格 A* 导航。按角色占地尺寸烘焙可走区域。
/// </summary>
public class BattleNavGrid
{
    private const float DefaultCellSize = 0.25f;
    private const float BoundsPadding = 1.5f;
    private const int MaxGridDimension = 512;
    private const int MaxNearestWalkableSearchRadius = 24;

    private float _cellSize = DefaultCellSize;
    private float _originX;
    private float _originY;
    private int _gridWidth;
    private int _gridHeight;
    private bool[] _walkable;

    public bool IsBuilt => _walkable != null && _gridWidth > 0 && _gridHeight > 0;
    public float CellSize => _cellSize;

    public void Build(
        IReadOnlyList<StaticSceneBlocker> blockers,
        MapData mapData,
        float agentHalfWidth,
        float agentHalfHeight)
    {
        if (mapData == null)
        {
            Debug.LogError("[BattleNavGrid] Build failed: MapData is null.");
            _walkable = null;
            _gridWidth = 0;
            _gridHeight = 0;
            return;
        }

        ComputeBounds(blockers, mapData, out float minX, out float maxX, out float minY, out float maxY);

        float worldWidth = Mathf.Max(0.5f, maxX - minX);
        float worldHeight = Mathf.Max(0.5f, maxY - minY);
        _cellSize = DefaultCellSize;
        _gridWidth = Mathf.CeilToInt(worldWidth / _cellSize);
        _gridHeight = Mathf.CeilToInt(worldHeight / _cellSize);

        if (_gridWidth > MaxGridDimension)
        {
            _cellSize = worldWidth / MaxGridDimension;
            _gridWidth = MaxGridDimension;
        }

        if (_gridHeight > MaxGridDimension)
        {
            _cellSize = Mathf.Max(_cellSize, worldHeight / MaxGridDimension);
            _gridHeight = Mathf.CeilToInt(worldHeight / _cellSize);
            _gridWidth = Mathf.CeilToInt(worldWidth / _cellSize);
        }

        _originX = minX;
        _originY = minY;
        _walkable = new bool[_gridWidth * _gridHeight];

        for (int y = 0; y < _gridHeight; y++)
        {
            for (int x = 0; x < _gridWidth; x++)
            {
                Vector2 center = CellToWorldCenter(x, y);
                _walkable[ToIndex(x, y)] = IsWalkableCenter(
                    center, agentHalfWidth, agentHalfHeight, blockers);
            }
        }
    }

    public bool TryFindPath(Vector2 start, Vector2 end, List<Vector2> path)
    {
        path?.Clear();
        if (!IsBuilt || path == null)
        {
            return false;
        }

        if (!TryWorldToNearestWalkableCell(start, out int startX, out int startY)
            || !TryWorldToNearestWalkableCell(end, out int endX, out int endY))
        {
            return false;
        }

        if (startX == endX && startY == endY)
        {
            path.Add(end);
            return true;
        }

        if (!TryFindPathOnGrid(startX, startY, endX, endY, path))
        {
            return false;
        }

        if (path.Count > 0)
        {
            path[path.Count - 1] = end;
        }

        return path.Count > 0;
    }

    private bool TryFindPathOnGrid(int startX, int startY, int endX, int endY, List<Vector2> path)
    {
        int cellCount = _gridWidth * _gridHeight;
        var cameFrom = new int[cellCount];
        var gScore = new float[cellCount];
        var closed = new bool[cellCount];

        for (int i = 0; i < cellCount; i++)
        {
            cameFrom[i] = -1;
            gScore[i] = float.PositiveInfinity;
        }

        int startIndex = ToIndex(startX, startY);
        int endIndex = ToIndex(endX, endY);
        gScore[startIndex] = 0f;

        var open = new List<int>(256) { startIndex };

        while (open.Count > 0)
        {
            int currentIndex = PopLowestFScore(open, gScore, endX, endY);
            if (currentIndex == endIndex)
            {
                ReconstructPath(cameFrom, currentIndex, path);
                return true;
            }

            open.Remove(currentIndex);
            closed[currentIndex] = true;

            int currentX = currentIndex % _gridWidth;
            int currentY = currentIndex / _gridWidth;

            TryVisitNeighbor(currentX + 1, currentY, currentIndex, endX, endY, cameFrom, gScore, closed, open);
            TryVisitNeighbor(currentX - 1, currentY, currentIndex, endX, endY, cameFrom, gScore, closed, open);
            TryVisitNeighbor(currentX, currentY + 1, currentIndex, endX, endY, cameFrom, gScore, closed, open);
            TryVisitNeighbor(currentX, currentY - 1, currentIndex, endX, endY, cameFrom, gScore, closed, open);
        }

        return false;
    }

    private void TryVisitNeighbor(
        int neighborX,
        int neighborY,
        int currentIndex,
        int endX,
        int endY,
        int[] cameFrom,
        float[] gScore,
        bool[] closed,
        List<int> open)
    {
        if (!IsInsideGrid(neighborX, neighborY))
        {
            return;
        }

        int neighborIndex = ToIndex(neighborX, neighborY);
        if (closed[neighborIndex] || !_walkable[neighborIndex])
        {
            return;
        }

        float tentativeGScore = gScore[currentIndex] + _cellSize;
        if (tentativeGScore >= gScore[neighborIndex])
        {
            return;
        }

        cameFrom[neighborIndex] = currentIndex;
        gScore[neighborIndex] = tentativeGScore;
        if (!open.Contains(neighborIndex))
        {
            open.Add(neighborIndex);
        }
    }

    private int PopLowestFScore(List<int> open, float[] gScore, int endX, int endY)
    {
        int bestListIndex = 0;
        float bestScore = float.PositiveInfinity;
        for (int i = 0; i < open.Count; i++)
        {
            int index = open[i];
            int x = index % _gridWidth;
            int y = index / _gridWidth;
            float fScore = gScore[index] + Heuristic(x, y, endX, endY);
            if (fScore < bestScore)
            {
                bestScore = fScore;
                bestListIndex = i;
            }
        }

        return open[bestListIndex];
    }

    private float Heuristic(int x, int y, int endX, int endY)
    {
        return (Mathf.Abs(endX - x) + Mathf.Abs(endY - y)) * _cellSize;
    }

    private void ReconstructPath(int[] cameFrom, int currentIndex, List<Vector2> path)
    {
        var gridPath = new List<(int x, int y)>();
        while (currentIndex >= 0)
        {
            int x = currentIndex % _gridWidth;
            int y = currentIndex / _gridWidth;
            gridPath.Add((x, y));
            currentIndex = cameFrom[currentIndex];
        }

        gridPath.Reverse();
        // 不做 String Pulling：拉直会生成对角捷径，角色直线移动时易顶 room 外墙。

        for (int i = 0; i < gridPath.Count; i++)
        {
            (int x, int y) = gridPath[i];
            path.Add(CellToWorldCenter(x, y));
        }
    }

    private bool TryWorldToNearestWalkableCell(Vector2 worldPosition, out int gridX, out int gridY)
    {
        if (TryWorldToCell(worldPosition, out gridX, out gridY) && IsWalkableCell(gridX, gridY))
        {
            return true;
        }

        if (!TryWorldToCell(worldPosition, out int centerX, out int centerY))
        {
            gridX = 0;
            gridY = 0;
            return false;
        }

        float bestDistanceSqr = float.PositiveInfinity;
        int bestX = -1;
        int bestY = -1;
        for (int radius = 1; radius <= MaxNearestWalkableSearchRadius; radius++)
        {
            for (int y = centerY - radius; y <= centerY + radius; y++)
            {
                for (int x = centerX - radius; x <= centerX + radius; x++)
                {
                    if (!IsInsideGrid(x, y) || !IsWalkableCell(x, y))
                    {
                        continue;
                    }

                    if (x != centerX - radius && x != centerX + radius
                        && y != centerY - radius && y != centerY + radius)
                    {
                        continue;
                    }

                    Vector2 cellCenter = CellToWorldCenter(x, y);
                    float distanceSqr = (cellCenter - worldPosition).sqrMagnitude;
                    if (distanceSqr < bestDistanceSqr)
                    {
                        bestDistanceSqr = distanceSqr;
                        bestX = x;
                        bestY = y;
                    }
                }
            }

            if (bestX >= 0)
            {
                gridX = bestX;
                gridY = bestY;
                return true;
            }
        }

        gridX = 0;
        gridY = 0;
        return false;
    }

    private bool TryWorldToCell(Vector2 worldPosition, out int gridX, out int gridY)
    {
        gridX = Mathf.FloorToInt((worldPosition.x - _originX) / _cellSize);
        gridY = Mathf.FloorToInt((worldPosition.y - _originY) / _cellSize);
        return IsInsideGrid(gridX, gridY);
    }

    private Vector2 CellToWorldCenter(int gridX, int gridY)
    {
        return new Vector2(
            _originX + (gridX + 0.5f) * _cellSize,
            _originY + (gridY + 0.5f) * _cellSize);
    }

    private bool IsInsideGrid(int gridX, int gridY)
    {
        return gridX >= 0 && gridX < _gridWidth && gridY >= 0 && gridY < _gridHeight;
    }

    private bool IsWalkableCell(int gridX, int gridY)
    {
        return IsInsideGrid(gridX, gridY) && _walkable[ToIndex(gridX, gridY)];
    }

    private int ToIndex(int gridX, int gridY)
    {
        return gridY * _gridWidth + gridX;
    }

    private static void ComputeBounds(
        IReadOnlyList<StaticSceneBlocker> blockers,
        MapData mapData,
        out float minX,
        out float maxX,
        out float minY,
        out float maxY)
    {
        // 优先 blocker 外包；无 blocker 时用表边界保底（调用方保证 mapData 非空）
        minX = mapData.MapMinX;
        maxX = mapData.MapMaxX;
        minY = mapData.MapMinY;
        maxY = mapData.MapMaxY;

        if (blockers == null || blockers.Count == 0)
        {
            return;
        }

        float blockerMinX = float.MaxValue;
        float blockerMaxX = float.MinValue;
        float blockerMinY = float.MaxValue;
        float blockerMaxY = float.MinValue;
        bool hasBlocker = false;

        for (int i = 0; i < blockers.Count; i++)
        {
            StaticSceneBlocker blocker = blockers[i];
            if (blocker == null)
            {
                continue;
            }

            blocker.GetBounds(out float bxMin, out float bxMax, out float byMin, out float byMax);
            blockerMinX = Mathf.Min(blockerMinX, bxMin);
            blockerMaxX = Mathf.Max(blockerMaxX, bxMax);
            blockerMinY = Mathf.Min(blockerMinY, byMin);
            blockerMaxY = Mathf.Max(blockerMaxY, byMax);
            hasBlocker = true;
        }

        if (!hasBlocker)
        {
            return;
        }

        minX = blockerMinX - BoundsPadding;
        maxX = blockerMaxX + BoundsPadding;
        minY = blockerMinY - BoundsPadding;
        maxY = blockerMaxY + BoundsPadding;
    }

    private static bool IsWalkableCenter(
        Vector2 center,
        float agentHalfWidth,
        float agentHalfHeight,
        IReadOnlyList<StaticSceneBlocker> blockers)
    {
        float minX = center.x - agentHalfWidth;
        float maxX = center.x + agentHalfWidth;
        float minY = center.y - agentHalfHeight;
        float maxY = center.y + agentHalfHeight;

        if (blockers == null)
        {
            return true;
        }

        for (int i = 0; i < blockers.Count; i++)
        {
            StaticSceneBlocker blocker = blockers[i];
            if (blocker == null)
            {
                continue;
            }

            if (blocker.Overlaps(minX, maxX, minY, maxY))
            {
                return false;
            }
        }

        return true;
    }
}
