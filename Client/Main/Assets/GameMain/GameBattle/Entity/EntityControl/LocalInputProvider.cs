using System;
using UnityEngine;
using Dragon.GameInput;
using Dragon.Logic;

public class LocalInputProvider : IInputProvider
{
    private Func<Vector2> _readMoveDirection;
    private Func<bool> _readAttackPressed;

    public void Init()
    {
        _readMoveDirection = InputManager.Instance.BattleInput.ReadMoveDirection;
        _readAttackPressed = InputManager.Instance.BattleInput.ReadAttackPressed;
    }

    public Vector2 GetMoveInput(Entity entity)
    {
        if (!IsLocalControlledEntity(entity))
        {
            return Vector2.zero;
        }

        return _readMoveDirection != null ? _readMoveDirection() : Vector2.zero;
    }

    public bool GetAttackInput(Entity entity)
    {
        if (!IsLocalControlledEntity(entity))
        {
            return false;
        }

        return _readAttackPressed != null && _readAttackPressed();
    }

    private static bool IsLocalControlledEntity(Entity entity)
    {
        BattleSession battleSession = MapSceneManager.Instance?.BattleSession;
        return battleSession != null && entity == battleSession.LocalControlledEntity;
    }
}
