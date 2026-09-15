/// <summary>
/// 攻击状态
/// </summary>
public class CharacterAttackState : EntityStateBase
{
    protected override int OnStateId()
    {
        return (int)EntityStateCode.Attack;
    }

    protected override string OnStateName()
    {
        return EntityStateCode.Attack.ToString();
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
