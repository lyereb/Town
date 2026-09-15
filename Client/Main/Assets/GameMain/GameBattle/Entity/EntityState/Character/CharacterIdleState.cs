/// <summary>
/// 待机状态
/// </summary>
public class CharacterIdleState : EntityStateBase
{
    protected override int OnStateId()
    {
        return (int)EntityStateCode.Idle;
    }

    protected override string OnStateName()
    {
        return EntityStateCode.Idle.ToString();
    }

    protected override void OnEnter(object data)
    {
        Host.RefreshStateAnimation();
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
