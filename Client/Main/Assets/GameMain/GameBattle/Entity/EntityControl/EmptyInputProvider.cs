using UnityEngine;

public class EmptyInputProvider : IInputProvider
{
    public void Init()
    {
    }

    public Vector2 GetMoveInput(Entity entity)
    {
        return Vector2.zero;
    }

    public bool GetAttackInput(Entity entity)
    {
        return false;
    }
}
