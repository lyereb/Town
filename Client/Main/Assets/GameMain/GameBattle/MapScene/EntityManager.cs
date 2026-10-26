using System.Collections.Generic;
using Dragon.Logic;
using UnityEngine;

public class EntityManager
{
    private readonly List<Entity> _entities = new List<Entity>();
    private readonly Dictionary<Entity, GameObject> _entitySkinMap = new Dictionary<Entity, GameObject>();
    private Transform _entityRoot;

    public IReadOnlyList<Entity> Entities => _entities;

    public void Initialize()
    {
        _entities.Clear();
        _entitySkinMap.Clear();
        InitializeEntityRoot();
    }

    public void AddEntity(Entity entity, Transform skinParent = null)
    {
        if (entity == null)
        {
            return;
        }

        _entities.Add(entity);
        RegisterEntitySkin(entity, skinParent);
        MapSceneManager.Instance?.DiamondGridSystem?.RegisterEntity(entity, snapToGrid: true);
    }

    public bool ContainsEntity(Entity entity)
    {
        return entity != null && _entities.Contains(entity);
    }

    public void RemoveEntity(Entity entity)
    {
        if (entity == null || !_entities.Remove(entity))
        {
            return;
        }

        MapSceneManager.Instance?.DiamondGridSystem?.UnregisterEntity(entity);
        entity.Uninitialize();
        UnregisterAndDestroyEntitySkin(entity);
    }

    public void AddEntities(IEnumerable<Entity> entities, Transform skinParent = null)
    {
        if (entities == null)
        {
            return;
        }

        foreach (Entity entity in entities)
        {
            AddEntity(entity, skinParent);
        }
    }

    public void Clear()
    {
        MapSceneManager.Instance?.DiamondGridSystem?.ClearOccupancy();

        for (int i = 0; i < _entities.Count; i++)
        {
            Entity entity = _entities[i];
            if (entity == null)
            {
                continue;
            }

            entity.Uninitialize();
            UnregisterAndDestroyEntitySkin(entity);
        }

        _entities.Clear();
        _entitySkinMap.Clear();
    }

    public void Update(float dt)
    {
        for (int i = 0; i < _entities.Count; i++)
        {
            Entity entity = _entities[i];
            entity.Update(dt);
            SyncEntitySkinTransform(entity);
        }
    }

    public void LateUpdate(float dt)
    {
        for (int i = 0; i < _entities.Count; i++)
        {
            _entities[i].LateUpdate(dt);
        }
    }

    public void SyncEntitySkinTransform(Entity entity)
    {
        if (entity == null || entity.Data?.Position == null)
        {
            return;
        }

        if (!_entitySkinMap.TryGetValue(entity, out GameObject skin) || skin == null)
        {
            return;
        }

        skin.transform.position = entity.Data.Position.GetRenderPosition();
        YSortRenderer.RefreshOn(skin);
    }

    public bool IsBlockedByRigidbody(Entity mover, float targetX, float targetY)
    {
        DiamondGridSystem gridSystem = MapSceneManager.Instance?.DiamondGridSystem;
        if (gridSystem == null || mover == null)
        {
            return false;
        }

        return gridSystem.IsMovementBlocked(mover, new Vector2(targetX, targetY));
    }

    private void InitializeEntityRoot()
    {
        GameObject entityRootObject = GameObject.Find("EntityRoot");
        if (entityRootObject == null)
        {
            entityRootObject = new GameObject("EntityRoot");
        }

        _entityRoot = entityRootObject.transform;
    }

    private void RegisterEntitySkin(Entity entity, Transform skinParent)
    {
        if (entity == null || entity.Skin == null)
        {
            return;
        }

        Transform parent = skinParent;
        if (parent == null)
        {
            if (_entityRoot == null)
            {
                InitializeEntityRoot();
            }

            parent = _entityRoot;
        }

        entity.Skin.transform.SetParent(parent, false);
        _entitySkinMap[entity] = entity.Skin;
        SyncEntitySkinTransform(entity);
        entity.Skin.SetActive(true);
    }

    private void UnregisterAndDestroyEntitySkin(Entity entity)
    {
        if (entity == null)
        {
            return;
        }

        if (_entitySkinMap.TryGetValue(entity, out GameObject skin))
        {
            if (skin != null)
            {
                Object.Destroy(skin);
            }

            _entitySkinMap.Remove(entity);
            return;
        }

        if (entity.Skin != null)
        {
            Object.Destroy(entity.Skin);
        }
    }
}