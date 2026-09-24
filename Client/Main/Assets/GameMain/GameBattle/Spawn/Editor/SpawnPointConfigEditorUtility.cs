using System;
using cfg.entity.dragon;
using SimpleJSON;
using UnityEditor;
using UnityEngine;

public static class SpawnPointConfigEditorUtility
{
    private const string PlayerConfigPath = "Assets/AddressableAssets/Configs/entity_dragon_tbplayer.json";
    private const string NpcConfigPath = "Assets/AddressableAssets/Configs/entity_dragon_tbnpc.json";
    private const string BuildingConfigPath = "Assets/AddressableAssets/Configs/entity_dragon_tbbuilding.json";
    private const string BlockConfigPath = "Assets/AddressableAssets/Configs/entity_dragon_tbblock.json";
    private const string FoundationConfigPath = "Assets/AddressableAssets/Configs/entity_dragon_tbfoundation.json";

    public static bool TryGetPrefabName(SpawnPoint spawnPoint, out string prefabName)
    {
        prefabName = null;
        if (spawnPoint == null)
        {
            return false;
        }

        if (spawnPoint.EntityType == EntityType.Character)
        {
            switch (spawnPoint.CharacterType)
            {
                case CharacterType.Player:
                    player playerConfig = FindConfig(
                        PlayerConfigPath,
                        spawnPoint.ConfigId,
                        player.Deserializeplayer,
                        config => config.Id);
                    if (playerConfig == null)
                    {
                        return false;
                    }

                    prefabName = playerConfig.PrefabName;
                    return !string.IsNullOrEmpty(prefabName);

                case CharacterType.Npc:
                    npc npcConfig = FindConfig(
                        NpcConfigPath,
                        spawnPoint.ConfigId,
                        npc.Deserializenpc,
                        config => config.Id);
                    if (npcConfig == null)
                    {
                        return false;
                    }

                    prefabName = npcConfig.PrefabName;
                    return !string.IsNullOrEmpty(prefabName);

                default:
                    return false;
            }
        }

        if (spawnPoint.EntityType != EntityType.Interactable)
        {
            return false;
        }

        return TryGetInteractablePrefabName(spawnPoint.InteractableType, spawnPoint.ConfigId, out prefabName);
    }

    public static bool TryGetInteractablePrefabName(
        InteractableType interactableType,
        int configId,
        out string prefabName)
    {
        prefabName = null;
        switch (interactableType)
        {
            case InteractableType.Building:
                building buildingConfig = FindConfig(
                    BuildingConfigPath,
                    configId,
                    building.Deserializebuilding,
                    config => config.Id);
                if (buildingConfig == null)
                {
                    return false;
                }

                prefabName = buildingConfig.PrefabName;
                return !string.IsNullOrEmpty(prefabName);

            case InteractableType.Block:
                block blockConfig = FindConfig(
                    BlockConfigPath,
                    configId,
                    block.Deserializeblock,
                    config => config.Id);
                if (blockConfig == null)
                {
                    return false;
                }

                prefabName = blockConfig.PrefabName;
                return !string.IsNullOrEmpty(prefabName);

            case InteractableType.Foundation:
                foundation foundationConfig = FindConfig(
                    FoundationConfigPath,
                    configId,
                    foundation.Deserializefoundation,
                    config => config.Id);
                if (foundationConfig == null)
                {
                    return false;
                }

                prefabName = foundationConfig.PrefabName;
                return !string.IsNullOrEmpty(prefabName);

            default:
                return false;
        }
    }

    public static bool TryReadFootprint(SpawnPoint spawnPoint, out int gridX, out int gridY)
    {
        gridX = 1;
        gridY = 1;

        if (spawnPoint == null)
        {
            return false;
        }

        if (spawnPoint.EntityType == EntityType.Character)
        {
            switch (spawnPoint.CharacterType)
            {
                case CharacterType.Player:
                    player playerConfig = FindConfig(
                        PlayerConfigPath,
                        spawnPoint.ConfigId,
                        player.Deserializeplayer,
                        config => config.Id);
                    if (playerConfig == null)
                    {
                        return false;
                    }

                    gridX = playerConfig.GridX;
                    gridY = playerConfig.GridY;
                    return true;

                case CharacterType.Npc:
                    npc npcConfig = FindConfig(
                        NpcConfigPath,
                        spawnPoint.ConfigId,
                        npc.Deserializenpc,
                        config => config.Id);
                    if (npcConfig == null)
                    {
                        return false;
                    }

                    gridX = npcConfig.GridX;
                    gridY = npcConfig.GridY;
                    return true;

                default:
                    return false;
            }
        }

        if (spawnPoint.EntityType != EntityType.Interactable)
        {
            return false;
        }

        return TryReadInteractableFootprint(spawnPoint.InteractableType, spawnPoint.ConfigId, out gridX, out gridY);
    }

    public static bool TryReadInteractableFootprint(
        InteractableType interactableType,
        int configId,
        out int gridX,
        out int gridY)
    {
        gridX = 1;
        gridY = 1;

        switch (interactableType)
        {
            case InteractableType.Building:
                building buildingConfig = FindConfig(
                    BuildingConfigPath,
                    configId,
                    building.Deserializebuilding,
                    config => config.Id);
                if (buildingConfig == null)
                {
                    return false;
                }

                gridX = buildingConfig.GridX;
                gridY = buildingConfig.GridY;
                return true;

            case InteractableType.Block:
                block blockConfig = FindConfig(
                    BlockConfigPath,
                    configId,
                    block.Deserializeblock,
                    config => config.Id);
                if (blockConfig == null)
                {
                    return false;
                }

                gridX = blockConfig.GridX;
                gridY = blockConfig.GridY;
                return true;

            case InteractableType.Foundation:
                foundation foundationConfig = FindConfig(
                    FoundationConfigPath,
                    configId,
                    foundation.Deserializefoundation,
                    config => config.Id);
                if (foundationConfig == null)
                {
                    return false;
                }

                gridX = foundationConfig.GridX;
                gridY = foundationConfig.GridY;
                return true;

            default:
                return false;
        }
    }

    public static string DescribeConfigTarget(SpawnPoint spawnPoint)
    {
        if (spawnPoint == null)
        {
            return "SpawnPoint(null)";
        }

        if (spawnPoint.EntityType == EntityType.Character)
        {
            return $"{spawnPoint.CharacterType} id={spawnPoint.ConfigId}";
        }

        return $"{spawnPoint.InteractableType} id={spawnPoint.ConfigId}";
    }

    private static T FindConfig<T>(
        string assetPath,
        int configId,
        Func<JSONNode, T> deserializer,
        Func<T, int> getId)
        where T : class
    {
        TextAsset jsonAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
        if (jsonAsset == null)
        {
            return null;
        }

        JSONNode root = JSON.Parse(jsonAsset.text);
        if (root == null || !root.IsArray)
        {
            return null;
        }

        foreach (JSONNode node in root.Children)
        {
            T config = deserializer(node);
            if (config != null && getId(config) == configId)
            {
                return config;
            }
        }

        return null;
    }
}
