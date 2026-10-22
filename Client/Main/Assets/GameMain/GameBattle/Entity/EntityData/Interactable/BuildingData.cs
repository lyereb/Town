using cfg.entity.dragon;

public class BuildingData : InteractableData
{
    public building Config;

    /// <summary>当前等级。新建筑从 1 级开始。</summary>
    public int Level = 1;

    /// <summary>为 true 时，本次建造结束会把等级加 1。</summary>
    public bool IsUpgrading;

    /// <summary>当前是否处于建造中。</summary>
    public bool IsConstructing;

    /// <summary>本次游戏过程中的建造剩余秒数。关游戏后不作为依据，恢复时向服务器重新获取。</summary>
    public float ConstructRemainingTime;

    /// <summary>为 true 时先向服务器要剩余时间，再进入建造中或普通状态。</summary>
    public bool ResolveRemainingFromServer;
}
