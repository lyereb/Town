using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;
using Dragon.Logic;

public class EntitySpawnner
{
    private Transform SpawnPointRoot;
    private BattleSession BattleSession;
    private bool _localPlayerAssigned;

    public void Initialize(Transform spawnPointRoot, BattleSession battleSession)
    {
        SpawnPointRoot = spawnPointRoot;
        BattleSession = battleSession;
    }

    public void OnFinishSpawn()
    {
        SpawnPointRoot.gameObject.SetActive(false);
    }

    public async UniTask<List<Entity>> SpawnAll()
    {
        List<Entity> spawnedEntities = new List<Entity>();
        if (SpawnPointRoot == null)
        {
            Debug.LogError("EntitySpawnner.SpawnAll fail, SpawnPointRoot is null.");
            return spawnedEntities;
        }

        if (BattleSession == null)
        {
            Debug.LogError("EntitySpawnner.SpawnAll fail, BattleSession is null.");
            return spawnedEntities;
        }

        _localPlayerAssigned = false;

        SpawnPoint[] allSpawnPoints = SpawnPointRoot.GetComponentsInChildren<SpawnPoint>(true);
        System.Array.Sort(allSpawnPoints, CompareSpawnPoints);

        for (int i = 0; i < allSpawnPoints.Length; i++)
        {
            SpawnPoint spawnPoint = allSpawnPoints[i];
            Entity entity = CreateEntityBySpawnPoint(spawnPoint);
            if (entity == null)
            {
                continue;
            }

            EntityInitContext initContext = CreateInitContextBySpawnPoint(spawnPoint);
            if (initContext is CharacterInitContext characterContext)
            {
                ApplyMapCharacterContext(characterContext, spawnPoint);
            }

            if (!await entity.Initialize(initContext))
            {
                Debug.LogError(
                    $"EntitySpawnner.SpawnAll initialize fail, point={spawnPoint.name}, configId={spawnPoint.ConfigId}");
                continue;
            }

            spawnedEntities.Add(entity);
            await UniTask.Yield();
        }

        return spawnedEntities;
    }

    private void ApplyMapCharacterContext(CharacterInitContext context, SpawnPoint spawnPoint)
    {
        context.EntityInstanceId = BattleSession.AllocateEntityInstanceId();

        if (spawnPoint.CharacterType == CharacterType.Player)
        {
            if (!_localPlayerAssigned)
            {
                _localPlayerAssigned = true;
                int ownerId = (int)BattleSession.LocalNetworkPlayerId;
                if (ownerId <= 0)
                {
                    ownerId = 1;
                }

                context.OwnerPlayerId = ownerId;
                context.Authority = ControlAuthority.LocalHuman;
                return;
            }

            context.OwnerPlayerId = context.EntityInstanceId;
            context.Authority = ControlAuthority.RemoteHuman;
            return;
        }

        context.OwnerPlayerId = -1;
        context.Authority = spawnPoint.CharacterType == CharacterType.Npc
            ? ControlAuthority.AI
            : ControlAuthority.None;
    }

    private static Entity CreateEntityBySpawnPoint(SpawnPoint spawnPoint)
    {
        switch (spawnPoint.EntityType)
        {
            case EntityType.Character:
                return CreateCharacterByType(spawnPoint.CharacterType);
            case EntityType.Interactable:
                return CreateInteractableByType(spawnPoint.InteractableType);
            default:
                Debug.LogWarning(
                    $"EntitySpawnner: unsupported entityType={spawnPoint.EntityType}, point={spawnPoint.name}");
                return null;
        }
    }

    private static Character CreateCharacterByType(CharacterType characterType)
    {
        switch (characterType)
        {
            case CharacterType.Player:
                return new Player();
            case CharacterType.Npc:
                return new Npc();
            default:
                Debug.LogWarning($"EntitySpawnner: unsupported characterType={characterType}");
                return null;
        }
    }

    public static async UniTask<Entity> SpawnInteractableAsync(
        InteractableType interactableType,
        int configId,
        Vector3 logicPosition)
    {
        Entity entity = CreateInteractableByType(interactableType);
        if (entity == null)
        {
            return null;
        }

        EntityInitContext context = CreateInteractableInitContext(interactableType);
        context.SpawnLogicPosition = logicPosition;
        context.EntityConfigId = configId;
        if (!await entity.Initialize(context))
        {
            Debug.LogError(
                $"EntitySpawnner.SpawnInteractableAsync fail, interactableType={interactableType}, configId={configId}");
            return null;
        }

        return entity;
    }

    public static async UniTask<Building> SpawnBuildingAsync(
        int configId,
        Vector3 logicPosition,
        bool isConstructing,
        float constructRemainingTime,
        bool resolveRemainingFromServer = false)
    {
        Building building = new Building();
        BuildingInitContext context = new BuildingInitContext();
        context.SpawnLogicPosition = logicPosition;
        context.EntityConfigId = configId;
        context.IsConstructing = isConstructing;
        context.ConstructRemainingTime = constructRemainingTime;
        context.ResolveRemainingFromServer = resolveRemainingFromServer;
        if (!await building.Initialize(context))
        {
            building.Uninitialize();
            if (building.Skin != null)
            {
                UnityEngine.Object.Destroy(building.Skin);
            }

            Debug.LogError($"EntitySpawnner.SpawnBuildingAsync fail, configId={configId}");
            return null;
        }

        return building;
    }

    private static Entity CreateInteractableByType(InteractableType interactableType)
    {
        switch (interactableType)
        {
            case InteractableType.Block:
                return new Block();
            case InteractableType.Building:
                return new Building();
            case InteractableType.Foundation:
                return new Foundation();
            default:
                Debug.LogWarning($"EntitySpawnner: unsupported interactableType={interactableType}");
                return new Interactable();
        }
    }

    private static EntityInitContext CreateInitContextBySpawnPoint(SpawnPoint spawnPoint)
    {
        EntityInitContext context;
        switch (spawnPoint.EntityType)
        {
            case EntityType.Character:
                context = CreateCharacterInitContext(spawnPoint.CharacterType, spawnPoint);
                break;
            case EntityType.Interactable:
                context = CreateInteractableInitContext(spawnPoint.InteractableType);
                break;
            default:
                context = new EntityInitContext();
                break;
        }

        context.SpawnLogicPosition = spawnPoint.SpawnLogicPosition;
        context.EntityConfigId = spawnPoint.ConfigId;
        return context;
    }

    private static EntityInitContext CreateInteractableInitContext(InteractableType interactableType)
    {
        switch (interactableType)
        {
            case InteractableType.Block:
                return new BlockInitContext();
            case InteractableType.Building:
                return new BuildingInitContext();
            case InteractableType.Foundation:
                return new FoundationInitContext();
            default:
                return new InteractableInitContext();
        }
    }

    private static CharacterInitContext CreateCharacterInitContext(CharacterType camp, SpawnPoint spawnPoint)
    {
        CharacterInitContext context;
        switch (camp)
        {
            case CharacterType.Player:
                context = new PlayerInitContext();
                break;
            case CharacterType.Npc:
                context = new NpcInitContext();
                break;
            default:
                context = new CharacterInitContext();
                break;
        }

        context.SpawnLogicPosition = spawnPoint.SpawnLogicPosition;
        context.EntityConfigId = spawnPoint.ConfigId;
        return context;
    }

    private static int CompareSpawnPoints(SpawnPoint left, SpawnPoint right)
    {
        int sortCompare = left.SortOrder.CompareTo(right.SortOrder);
        if (sortCompare != 0)
        {
            return sortCompare;
        }

        return string.CompareOrdinal(left.name, right.name);
    }
}
