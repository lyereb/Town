using System;
using System.Collections.Generic;
using Dragon.Logic;
using UnityEditor;
using UnityEngine;

public static class MapGridSpawnPreviewEditorUtility
{
    [InitializeOnLoadMethod]
    private static void RegisterSpawnPreviewBridge()
    {
        MapGridSpawnPreviewBridge.CollectCharacterCellsFromSpawnPoints = CollectCharacterCellsFromSpawnPoints;
        MapGridSpawnPreviewBridge.CollectInteractableCellsFromSpawnPoints = CollectInteractableCellsFromSpawnPoints;
    }

    public static void CollectCharacterCellsFromSpawnPoints(DiamondGridSystem grid, List<Vector2Int> results)
    {
        CollectCellsFromSpawnPoints(
            grid,
            results,
            spawnPoint => spawnPoint.EntityType == EntityType.Character);
    }

    public static void CollectInteractableCellsFromSpawnPoints(DiamondGridSystem grid, List<Vector2Int> results)
    {
        CollectCellsFromSpawnPoints(
            grid,
            results,
            spawnPoint => spawnPoint.EntityType == EntityType.Interactable);
    }

    private static void CollectCellsFromSpawnPoints(
        DiamondGridSystem grid,
        List<Vector2Int> results,
        Func<SpawnPoint, bool> shouldInclude)
    {
        results.Clear();
        if (grid == null)
        {
            return;
        }

        HashSet<Vector2Int> cellSet = new HashSet<Vector2Int>();
        List<Vector2Int> scratch = new List<Vector2Int>();
        Vector3 gridOrigin = MapGridUtility.GetGridWorldOrigin();
        SpawnPoint[] spawnPoints = UnityEngine.Object.FindObjectsOfType<SpawnPoint>(true);

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            SpawnPoint spawnPoint = spawnPoints[i];
            if (spawnPoint == null || !shouldInclude(spawnPoint))
            {
                continue;
            }

            if (!SpawnPointConfigEditorUtility.TryReadFootprint(spawnPoint, out int gridX, out int gridY))
            {
                continue;
            }

            scratch.Clear();
            Vector2 localWorld = spawnPoint.SpawnLogicPosition - new Vector3(gridOrigin.x, gridOrigin.y, 0f);
            grid.CollectFootprintCells(localWorld, gridX, gridY, scratch);
            for (int j = 0; j < scratch.Count; j++)
            {
                cellSet.Add(scratch[j]);
            }
        }

        results.AddRange(cellSet);
    }
}
