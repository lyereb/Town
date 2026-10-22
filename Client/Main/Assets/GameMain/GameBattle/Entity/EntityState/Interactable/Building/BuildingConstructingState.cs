using UnityEngine;

/// <summary>
/// 建筑建造中状态
/// </summary>
public class BuildingConstructingState : EntityStateBase
{
    private const float SampleInterval = 1f;

    private readonly BuildingConstructTimer _timer = new BuildingConstructTimer();
    private float _nextSampleRealtime;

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
        _nextSampleRealtime = Time.realtimeSinceStartup + SampleInterval;
        if (Host is Building constructingBuilding)
        {
            constructingBuilding.ShowConstructSprite();
        }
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
        if (Host is Building building)
        {
            building.RestoreBuiltSprite();
        }
    }

    protected override void OnUpdate(float dt)
    {
        if (Host is not Building building || building.Data == null)
        {
            return;
        }

        if (Time.realtimeSinceStartup < _nextSampleRealtime)
        {
            return;
        }

        _nextSampleRealtime = Time.realtimeSinceStartup + SampleInterval;
        if (!_timer.Tick())
        {
            building.Data.ConstructRemainingTime = _timer.Remaining;
            return;
        }

        building.Data.ConstructRemainingTime = 0f;
        building.CompleteConstruction();
    }

    protected override void OnTimeOut()
    {
    }
}
