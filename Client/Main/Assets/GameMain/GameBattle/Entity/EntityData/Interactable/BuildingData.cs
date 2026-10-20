using cfg.entity.dragon;

public class BuildingData : InteractableData
{
    public building Config;

    /// <summary>当前是否处于建造中。</summary>
    public bool IsConstructing;

    /// <summary>本次游戏过程中的建造剩余秒数。关游戏后不作为依据，恢复时向服务器重新获取。</summary>
    public float ConstructRemainingTime;

    /// <summary>为 true 时先向服务器要剩余时间，再进入建造中或普通状态。</summary>
    public bool ResolveRemainingFromServer;
}
