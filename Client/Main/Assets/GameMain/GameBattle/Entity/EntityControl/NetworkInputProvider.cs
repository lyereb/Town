using UnityEngine;

public class NetworkInputProvider : IInputProvider
{
    private bool _attackPressed;

    public void Init()
    {
        _attackPressed = false;
    }

    public void SetRemoteAttack(bool attackPressed)
    {
        _attackPressed = attackPressed;
    }

    public Vector2 GetMoveInput(Entity entity)
    {
        return Vector2.zero;
    }

    public bool GetAttackInput(Entity entity)
    {
        return _attackPressed;
    }
}
