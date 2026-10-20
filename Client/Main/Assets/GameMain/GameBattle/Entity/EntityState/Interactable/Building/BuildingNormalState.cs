/// <summary>
/// 建筑普通状态
/// </summary>
public class BuildingNormalState : EntityStateBase
{
    protected override int OnStateId()
    {
        return (int)EntityStateCode.BuildingNormal;
    }

    protected override string OnStateName()
    {
        return EntityStateCode.BuildingNormal.ToString();
    }

    protected override void OnEnter(object data)
    {
        if (Host is Building building && building.Data != null)
        {
            building.Data.IsConstructing = false;
            building.Data.ConstructRemainingTime = 0f;
        }
    }

    protected override void OnExit()
    {
    }

    protected override void OnUpdate(float dt)
    {
    }

    protected override void OnTimeOut()
    {
    }
}
