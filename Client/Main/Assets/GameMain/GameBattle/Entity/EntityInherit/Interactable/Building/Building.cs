using UnityEngine;
using Dragon.Config;
using Dragon.Logic;
using cfg.entity.dragon;

public class Building : Interactable
{
    public new BuildingData Data => GetData<BuildingData>();

    protected override EntityData CreateEntityData(EntityInitContext context)
    {
        BuildingData data = new BuildingData();
        ApplyEntityData(data, context);
        return data;
    }

    protected override void ApplyInteractableData(InteractableData data, InteractableInitContext context)
    {
        base.ApplyInteractableData(data, context);
        if (data is BuildingData buildingData && context is BuildingInitContext buildingContext)
        {
            ApplyBuildingData(buildingData, buildingContext);
        }
    }

    protected virtual void ApplyBuildingData(BuildingData data, BuildingInitContext context)
    {
        building config = ConfigManager.Instance.Tables.Tbbuilding.GetOrDefault(context.EntityConfigId);
        if (config == null)
        {
            Debug.LogError($"Building.ApplyBuildingData fail, id={context.EntityConfigId}");
            return;
        }
        data.Config = config;
        data.SetGridFootprint(
            config.GridX,
            config.GridY,
            DiamondGridSystem.DefaultCellWidth,
            DiamondGridSystem.DefaultCellHeight);
        data.isRigidbody = config.IsRigidBody;
    }

    protected override string GetSkinPrefabName(EntityInitContext context)
    {
        building config = ConfigManager.Instance.Tables.Tbbuilding.GetOrDefault(context.EntityConfigId);
        if (config == null)
        {
            Debug.LogError($"Building.GetSkinPrefabName fail, id={context.EntityConfigId}");
            return null;
        }
        return config.PrefabName;
    }

    protected override InteractableType GetInteractableType()
    {
        return InteractableType.Building;
    }

    protected override bool OnInitAfter()
    {
        return true;
    }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
    }

    protected override void OnLateUpdate(float dt)
    {
        base.OnLateUpdate(dt);
    }
}
