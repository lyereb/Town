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
                switch (spawnPoint.InteractableType)
                {
                    case InteractableType.Block:
                        context = new BlockInitContext();
                        break;
                    case InteractableType.Building:
                        context = new BuildingInitContext();
                        break;
                    case InteractableType.Foundation:
                        context = new FoundationInitContext();
                        break;
                    default:
                        context = new InteractableInitContext();
                        break;
                }
                break;
            default:
                context = new EntityInitContext();
                break;
        }

        context.SpawnLogicPosition = spawnPoint.SpawnLogicPosition;
        context.EntityConfigId = spawnPoint.ConfigId;
        return context;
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
