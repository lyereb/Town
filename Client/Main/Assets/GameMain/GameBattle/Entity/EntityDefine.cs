public enum EntityType
{
    Character,
    Interactable,
}

public enum CharacterType
{
    Player,
    Npc,
}

public enum InteractableType
{
    Block,
    Building,
    Foundation,
}

/// <summary>
/// 实体控制来源，与阵营类型（Player/Npc）正交。
/// </summary>
public enum ControlAuthority
{
    None,
    LocalHuman,
    RemoteHuman,
    AI,
}