using UnityEngine;

/// <summary>
/// 建筑建造中状态
/// </summary>
public class BuildingConstructingState : EntityStateBase
{
    private readonly BuildingConstructTimer _timer = new BuildingConstructTimer();

    protected override int OnStateId()
    {
        return (int)EntityStateCode.BuildingConstructing;
    }

    protected override string OnStateName()
    {
        return EntityStateCode.BuildingConstructing.ToString();
    }

    protected override void OnEnter(object data)
    {
        float remaining = 0f;
        if (Host is Building building && building.Data != null)
        {
            building.Data.IsConstructing = true;
            remaining = building.Data.ConstructRemainingTime;
        }

        Restart(remaining);
    }

    public void Restart(float remaining)
    {
        _timer.Start(remaining);
        if (Host is Building building && building.Data != null)
        {
            building.Data.IsConstructing = true;
            building.Data.ConstructRemainingTime = _timer.Remaining;
        }
    }

    protected override void OnExit()
    {
        _timer.Stop();
    }

    protected override void OnUpdate(float dt)
    {
        if (Host is not Building building || building.Data == null)
        {
            return;
        }

        if (!_timer.Tick(dt))
        {
            building.Data.ConstructRemainingTime = _timer.Remaining;
            return;
        }

        building.Data.ConstructRemainingTime = 0f;
        building.EnterNormalState();
    }

    protected override void OnTimeOut()
    {
    }
}
