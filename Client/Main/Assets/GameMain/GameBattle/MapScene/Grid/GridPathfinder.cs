using System.Collections.Generic;
using UnityEngine;

namespace Dragon.Logic
{
    /// <summary>
    /// 在菱形格子上寻路。阻挡与走路相同：地图阻挡、家园/场景物体阻挡、刚体占地、地图边界。
    /// </summary>
    public static class GridPathfinder
    {
        public const int ApproachDistance = 1;
        private const int MaxVisited = 4096;

        private static readonly Vector2Int[] NeighborOffsets =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1),
            new Vector2Int(1, 1),
            new Vector2Int(1, -1),
            new Vector2Int(-1, 1),
            new Vector2Int(-1, -1),
        };

        private static readonly List<Vector2Int> Open = new List<Vector2Int>();
        private static readonly List<Vector2Int> Goals = new List<Vector2Int>();
        private static readonly HashSet<Vector2Int> GoalSet = new HashSet<Vector2Int>();
        private static readonly HashSet<Vector2Int> Closed = new HashSet<Vector2Int>();
        private static readonly Dictionary<Vector2Int, float> GScore = new Dictionary<Vector2Int, float>();
        private static readonly Dictionary<Vector2Int, float> FScore = new Dictionary<Vector2Int, float>();
        private static readonly Dictionary<Vector2Int, Vector2Int> Parent = new Dictionary<Vector2Int, Vector2Int>();
        private static readonly List<Vector2Int> Reconstruct = new List<Vector2Int>();

        /// <summary>
        /// 寻一条路，终点是离 <paramref name="target"/> 占地正好 1 格、并且角色站得下的位置。
        /// 已经在 1 格内时返回 false，不给出路点。
        /// </summary>
        public static bool TryFindApproachPath(
            DiamondGridSystem grid,
            Entity mover,
            Entity target,
            List<Vector2> waypoints)
        {
            waypoints?.Clear();
            if (grid == null || mover?.Data == null || target?.Data == null || waypoints == null)
            {
                return false;
            }

            int moverGridX = Mathf.Max(1, mover.Data.GridX);
            int moverGridY = Mathf.Max(1, mover.Data.GridY);
            Vector2Int start = grid.GetAnchorFromWorld(mover.Data.Position.LogicPosition, moverGridX, moverGridY);
            Vector2Int targetAnchor = new Vector2Int(target.Data.GridAnchorX, target.Data.GridAnchorY);
            int targetGridX = Mathf.Max(1, target.Data.GridX);
            int targetGridY = Mathf.Max(1, target.Data.GridY);
            if (FootprintDistance(start, moverGridX, moverGridY, targetAnchor, targetGridX, targetGridY) == ApproachDistance)
            {
                return false;
            }

            CollectApproachAnchors(grid, mover, start, moverGridX, moverGridY, targetAnchor, targetGridX, targetGridY);
            if (Goals.Count == 0)
            {
                return false;
            }

            Open.Clear();
            Closed.Clear();
            GScore.Clear();
            FScore.Clear();
            Parent.Clear();
            GScore[start] = 0f;
            FScore[start] = Heuristic(grid, start, moverGridX, moverGridY);
            Open.Add(start);

            int visited = 0;
            while (Open.Count > 0 && visited < MaxVisited)
            {
                int openIndex = PopLowestF();
                Vector2Int current = Open[openIndex];
                Open.RemoveAt(openIndex);
                if (!Closed.Add(current))
                {
                    continue;
                }

                visited++;
                if (current != start && GoalSet.Contains(current))
                {
                    WriteWaypoints(grid, current, moverGridX, moverGridY, waypoints);
                    return waypoints.Count > 0;
                }

                for (int i = 0; i < NeighborOffsets.Length; i++)
                {
                    Vector2Int offset = NeighborOffsets[i];
                    Vector2Int next = current + offset;
                    if (Closed.Contains(next) || CutsCorner(grid, mover, current, offset, moverGridX, moverGridY))
                    {
                        continue;
                    }

                    if (IsAnchorBlocked(grid, mover, next, moverGridX, moverGridY))
                    {
                        continue;
                    }

                    float step = WorldDistance(grid, current, next, moverGridX, moverGridY);
                    float tentative = GScore[current] + step;
                    if (GScore.TryGetValue(next, out float known) && tentative >= known)
                    {
                        continue;
                    }

                    Parent[next] = current;
                    GScore[next] = tentative;
                    FScore[next] = tentative + Heuristic(grid, next, moverGridX, moverGridY);
                    Open.Add(next);
                }
            }

            return false;
        }

        private static void CollectApproachAnchors(
            DiamondGridSystem grid,
            Entity mover,
            Vector2Int start,
            int moverGridX,
            int moverGridY,
            Vector2Int targetAnchor,
            int targetGridX,
            int targetGridY)
        {
            Goals.Clear();
            GoalSet.Clear();
            int minX = targetAnchor.x - moverGridX;
            int maxX = targetAnchor.x + targetGridX;
            int minY = targetAnchor.y - moverGridY;
            int maxY = targetAnchor.y + targetGridY;
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    Vector2Int anchor = new Vector2Int(x, y);
                    if (anchor == start)
                    {
                        continue;
                    }

                    if (FootprintDistance(anchor, moverGridX, moverGridY, targetAnchor, targetGridX, targetGridY) != ApproachDistance)
                    {
                        continue;
                    }

                    if (IsAnchorBlocked(grid, mover, anchor, moverGridX, moverGridY))
                    {
                        continue;
                    }

                    if (GoalSet.Add(anchor))
                    {
                        Goals.Add(anchor);
                    }
                }
            }
        }

        private static bool CutsCorner(
            DiamondGridSystem grid,
            Entity mover,
            Vector2Int current,
            Vector2Int offset,
            int moverGridX,
            int moverGridY)
        {
            if (offset.x == 0 || offset.y == 0)
            {
                return false;
            }

            return IsAnchorBlocked(grid, mover, current + new Vector2Int(offset.x, 0), moverGridX, moverGridY)
                || IsAnchorBlocked(grid, mover, current + new Vector2Int(0, offset.y), moverGridX, moverGridY);
        }

        private static bool IsAnchorBlocked(
            DiamondGridSystem grid,
            Entity mover,
            Vector2Int anchor,
            int moverGridX,
            int moverGridY)
        {
            Vector2 center = grid.GetFootprintCenterWorld(anchor, moverGridX, moverGridY);
            return grid.IsMovementBlocked(mover, center);
        }

        private static float Heuristic(DiamondGridSystem grid, Vector2Int anchor, int moverGridX, int moverGridY)
        {
            float best = float.MaxValue;
            for (int i = 0; i < Goals.Count; i++)
            {
                float distance = WorldDistance(grid, anchor, Goals[i], moverGridX, moverGridY);
                if (distance < best)
                {
                    best = distance;
                }
            }

            return best;
        }

        private static float WorldDistance(
            DiamondGridSystem grid,
            Vector2Int from,
            Vector2Int to,
            int moverGridX,
            int moverGridY)
        {
            Vector2 fromCenter = grid.GetFootprintCenterWorld(from, moverGridX, moverGridY);
            Vector2 toCenter = grid.GetFootprintCenterWorld(to, moverGridX, moverGridY);
            return Vector2.Distance(fromCenter, toCenter);
        }

        private static int PopLowestF()
        {
            int bestIndex = 0;
            float bestScore = FScore.TryGetValue(Open[0], out float first) ? first : float.MaxValue;
            for (int i = 1; i < Open.Count; i++)
            {
                float score = FScore.TryGetValue(Open[i], out float value) ? value : float.MaxValue;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        private static void WriteWaypoints(
            DiamondGridSystem grid,
            Vector2Int goal,
            int moverGridX,
            int moverGridY,
            List<Vector2> waypoints)
        {
            Reconstruct.Clear();
            Vector2Int node = goal;
            while (Parent.ContainsKey(node))
            {
                Reconstruct.Add(node);
                node = Parent[node];
            }

            for (int i = Reconstruct.Count - 1; i >= 0; i--)
            {
                waypoints.Add(grid.GetFootprintCenterWorld(Reconstruct[i], moverGridX, moverGridY));
            }
        }

        private static int FootprintDistance(
            Vector2Int leftAnchor,
            int leftGridX,
            int leftGridY,
            Vector2Int rightAnchor,
            int rightGridX,
            int rightGridY)
        {
            int minDistance = int.MaxValue;
            for (int leftX = 0; leftX < leftGridX; leftX++)
            {
                for (int leftY = 0; leftY < leftGridY; leftY++)
                {
                    int cellX = leftAnchor.x + leftX;
                    int cellY = leftAnchor.y + leftY;
                    for (int rightX = 0; rightX < rightGridX; rightX++)
                    {
                        int deltaX = Mathf.Abs(cellX - (rightAnchor.x + rightX));
                        for (int rightY = 0; rightY < rightGridY; rightY++)
                        {
                            int distance = Mathf.Max(deltaX, Mathf.Abs(cellY - (rightAnchor.y + rightY)));
                            if (distance < minDistance)
                            {
                                minDistance = distance;
                            }

                            if (minDistance == 0)
                            {
                                return 0;
                            }
                        }
                    }
                }
            }

            return minDistance;
        }
    }
}
