using UnityEngine;

public class EntityInitContext
{
    public Vector3 SpawnLogicPosition;
    public int EntityConfigId;
}

public class CharacterInitContext : EntityInitContext
{
    public int EntityInstanceId;
    /// <summary>所属网络玩家 ID，-1 表示无主人（AI / 中立）。一个网络玩家最多拥有一个角色。</summary>
    public int OwnerPlayerId = -1;
    public ControlAuthority Authority = ControlAuthority.None;
}

public class PlayerInitContext : CharacterInitContext
{
    public object PlayerSaveData;
}

public class NpcInitContext : CharacterInitContext
{
}

public class InteractableInitContext : EntityInitContext
{

}

public class BlockInitContext : InteractableInitContext
{

}

public class BuildingInitContext : InteractableInitContext
{
    public bool IsConstructing;
    public float ConstructRemainingTime;
    public bool ResolveRemainingFromServer;
}

public class FoundationInitContext : InteractableInitContext
{

}