using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Dragon.Config;
using Dragon.Logic;
using UnityEngine;

/// <summary>
/// 把地基换成建造中的建筑。剩余时间以服务器为准，本地只倒计时这一次游戏过程。
/// </summary>
public static class BuildingConstruction
{
    /// <summary>服务器接口接入前，本地临时使用的建造时长（秒）。</summary>
    private const float LocalPlaceholderRemainingTime = 5f;

    private static readonly HashSet<Foundation> PendingFoundations = new HashSet<Foundation>();

    public static async UniTask BuildAsync(Foundation foundation, int buildingConfigId)
    {
        if (foundation == null || buildingConfigId <= 0 || !PendingFoundations.Add(foundation))
        {
            return;
        }

        try
        {
            if (!CanBuild(foundation, buildingConfigId))
            {
                return;
            }

            float remaining = Mathf.Max(0f, await RequestConstructRemainingTime(buildingConfigId));
            EntityManager entityManager = MapSceneManager.Instance?.EntityManager;
            if (entityManager == null || !entityManager.ContainsEntity(foundation))
            {
                Debug.LogWarning("[BuildingConstruction] Foundation is no longer in the scene.");
                return;
            }

            Vector3 logicPosition = foundation.Data.Position.LogicPosition;
            Transform skinParent = foundation.Skin != null ? foundation.Skin.transform.parent : null;
            HomeAreaHandler homeArea = FindHomeArea(foundation);

            Building building = await EntitySpawnner.SpawnBuildingAsync(
                buildingConfigId,
                logicPosition,
                remaining > 0f,
                remaining);
            if (building == null)
            {
                Debug.LogError($"BuildingConstruction.BuildAsync spawn fail, buildingId={buildingConfigId}");
                return;
            }

            if (!entityManager.ContainsEntity(foundation))
            {
                building.Uninitialize();
                if (building.Skin != null)
                {
                    Object.Destroy(building.Skin);
                }

                Debug.LogWarning("[BuildingConstruction] Foundation was removed before the building could be placed.");
                return;
            }

            entityManager.RemoveEntity(foundation);
            entityManager.AddEntity(building, skinParent);
            homeArea?.ReplaceEntity(foundation, building);
        }
        finally
        {
            PendingFoundations.Remove(foundation);
        }
    }

    /// <summary>
    /// 建筑仍处于建造中时，重新向服务器要剩余时间，再用新的剩余时间开始本地倒计时。
    /// </summary>
    public static async UniTask RefreshRemainingAsync(Building building)
    {
        if (building?.Data?.Config == null)
        {
            return;
        }

        float remaining = Mathf.Max(0f, await RequestConstructRemainingTime(building.Data.Config.Id));
        building.Data.ResolveRemainingFromServer = false;
        building.Data.ConstructRemainingTime = remaining;
        if (remaining <= 0f)
        {
            building.CompleteConstruction();
            return;
        }

        building.Data.IsConstructing = true;
        if (building.IsCurrentState(EntityStateCode.BuildingConstructing))
        {
            building.RestartConstructTimer();
            return;
        }

        building.EnterConstructingState();
    }

    /// <summary>
    /// 向服务器查询建造剩余时间。重新进入游戏时也走这里，关游戏期间的时间由服务器计算。
    /// </summary>
    public static UniTask<float> RequestConstructRemainingTime(int buildingConfigId)
    {
        // TODO: 按 buildingConfigId 向服务器查询剩余时间。
        if (buildingConfigId <= 0)
        {
            return UniTask.FromResult(0f);
        }

        return UniTask.FromResult(LocalPlaceholderRemainingTime);
    }

    private static bool CanBuild(Foundation foundation, int buildingConfigId)
    {
        if (foundation.Data?.Config == null || foundation.Data.Position == null)
        {
            Debug.LogWarning("[BuildingConstruction] Foundation data is missing.");
            return false;
        }

        cfg.entity.dragon.building buildingConfig =
            ConfigManager.Instance.Tables.Tbbuilding.GetOrDefault(buildingConfigId);
        if (buildingConfig == null)
        {
            Debug.LogWarning($"[BuildingConstruction] Building config is missing. id={buildingConfigId}");
            return false;
        }

        List<int> buildingList = foundation.Data.Config.BuildingList;
        if (buildingList == null || !buildingList.Contains(buildingConfigId))
        {
            Debug.LogWarning(
                $"[BuildingConstruction] Building is not allowed on foundation. foundationId={foundation.Data.Config.Id}, buildingId={buildingConfigId}");
            return false;
        }

        EntityManager entityManager = MapSceneManager.Instance?.EntityManager;
        if (entityManager == null || !entityManager.ContainsEntity(foundation))
        {
            Debug.LogWarning("[BuildingConstruction] Foundation is not in the scene.");
            return false;
        }

        return true;
    }

    private static HomeAreaHandler FindHomeArea(Foundation foundation)
    {
        IReadOnlyList<HomeAreaHandler> homeAreas = MapSceneManager.Instance?.HomeAreaHandlers;
        if (homeAreas == null)
        {
            return null;
        }

        for (int i = 0; i < homeAreas.Count; i++)
        {
            HomeAreaHandler homeArea = homeAreas[i];
            if (homeArea != null && homeArea.ContainsEntity(foundation))
            {
                return homeArea;
            }
        }

        return null;
    }
}
