using System.Collections.Generic;
using Dragon.Logic;
using UnityEngine;

public delegate void MapGridSpawnPreviewCollector(DiamondGridSystem grid, List<Vector2Int> results);

/// <summary>
/// 供 Editor 根据 SpawnPoint 预览 Entity 占地（读表 gridX/gridY）。
/// </summary>
public static class MapGridSpawnPreviewBridge
{
    public static MapGridSpawnPreviewCollector CollectCharacterCellsFromSpawnPoints { get; set; }

    public static MapGridSpawnPreviewCollector CollectInteractableCellsFromSpawnPoints { get; set; }

    public static MapGridSpawnPreviewCollector CollectHomeAreaSpawnPointCells { get; set; }

    public static MapGridSpawnPreviewCollector CollectHomeAreaHandlerCells { get; set; }
}
