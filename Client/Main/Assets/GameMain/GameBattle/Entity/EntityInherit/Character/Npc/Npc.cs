using UnityEngine;
using Dragon.Config;
using Dragon.Logic;
using cfg.entity.dragon;

public class Npc : Character
{
    public new NpcData Data => GetData<NpcData>();

    protected override EntityData CreateEntityData(EntityInitContext context)
    {
        NpcData data = new NpcData();
        ApplyEntityData(data, context);
        return data;
    }

    protected override void ApplyCharacterData(CharacterData data, CharacterInitContext context)
    {
        base.ApplyCharacterData(data, context);
        if (data is NpcData npcData && context is NpcInitContext npcContext)
        {
            ApplyNpcData(npcData, npcContext);
        }
    }

    protected virtual void ApplyNpcData(NpcData data, NpcInitContext context)
    {
        npc config = ConfigManager.Instance.Tables.Tbnpc.GetOrDefault(context.EntityConfigId);
        if (config == null)
        {
            Debug.LogError($"Npc.ApplyNpcData fail, id={context.EntityConfigId}");
            return;
        }

        data.Config = config;
        data.SetGridFootprint(
            config.GridX,
            config.GridY,
            DiamondGridSystem.DefaultCellWidth,
            DiamondGridSystem.DefaultCellHeight);
        data.isRigidbody = config.IsRigidBody;
        data.ApplyAttributesFromConfig(config.Attribute);

        CurrentHP = data.GetCurrentAttribute(CharacterAttr.MAX_HP);
        CurrentSP = data.GetCurrentAttribute(CharacterAttr.MAX_SP);
    }

    protected override void ApplyUserSaveData(CharacterData data, CharacterInitContext context)
    {
        base.ApplyUserSaveData(data, context);
        if (data is NpcData npcData && context is NpcInitContext npcContext)
        {
            ApplyUserSaveData(npcData, npcContext);
        }
    }

    protected virtual void ApplyUserSaveData(NpcData data, NpcInitContext context)
    {
    }

    protected override string GetSkinPrefabName(EntityInitContext context)
    {
        npc config = ConfigManager.Instance.Tables.Tbnpc.GetOrDefault(context.EntityConfigId);
        if (config == null)
        {
            Debug.LogError($"Npc.GetSkinPrefabName fail, id={context.EntityConfigId}");
            return null;
        }

        return config.PrefabName;
    }

    protected override CharacterType GetCharacterType()
    {
        return CharacterType.Npc;
    }
}
