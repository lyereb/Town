using UnityEngine;
using Dragon.Config;
using Dragon.Logic;
using cfg.entity.dragon;

public class Foundation : Interactable
{
    public new FoundationData Data => GetData<FoundationData>();

    protected override EntityData CreateEntityData(EntityInitContext context)
    {
        FoundationData data = new FoundationData();
        ApplyEntityData(data, context);
        return data;
    }

    protected override void ApplyInteractableData(InteractableData data, InteractableInitContext context)
    {
        base.ApplyInteractableData(data, context);
        if (data is FoundationData foundationData && context is FoundationInitContext foundationContext)
        {
            ApplyFoundationData(foundationData, foundationContext);
        }
    }

    protected virtual void ApplyFoundationData(FoundationData data, FoundationInitContext context)
    {
        foundation config = ConfigManager.Instance.Tables.Tbfoundation.GetOrDefault(context.EntityConfigId);
        if (config == null)
        {
            Debug.LogError($"Foundation.ApplyFoundationData fail, id={context.EntityConfigId}");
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
        foundation config = ConfigManager.Instance.Tables.Tbfoundation.GetOrDefault(context.EntityConfigId);
        if (config == null)
        {
            Debug.LogError($"Foundation.GetSkinPrefabName fail, id={context.EntityConfigId}");
            return null;
        }

        return config.PrefabName;
    }

    protected override InteractableType GetInteractableType()
    {
        return InteractableType.Foundation;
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
