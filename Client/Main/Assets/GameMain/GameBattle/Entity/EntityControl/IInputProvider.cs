using UnityEngine;

public interface IInputProvider
{
    void Init();

    Vector2 GetMoveInput(Entity entity);
    // bool GetLeftRunInput(Entity entity);
    // bool GetRightRunInput(Entity entity);
    // bool GetJumpInput(Entity entity);
    bool GetAttackInput(Entity entity);
}
