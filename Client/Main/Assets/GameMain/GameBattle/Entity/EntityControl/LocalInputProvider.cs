using System;
using UnityEngine;
using Dragon.GameInput;
using Dragon.Logic;

public class LocalInputProvider : IInputProvider
{
    private const float ManualMoveCancelThresholdSqr = 0.01f;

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

        Character character = entity as Character;

        Vector2 manualMove = _readMoveDirection != null ? _readMoveDirection() : Vector2.zero;
        AutoMoveController autoMoveController = MapSceneManager.Instance?.AutoMoveController;
        if (autoMoveController == null || !autoMoveController.IsActive)
        {
            return manualMove;
        }

        if (manualMove.sqrMagnitude > ManualMoveCancelThresholdSqr)
        {
            autoMoveController.Stop();
            return manualMove;
        }

        if (character != null)
        {
            return autoMoveController.GetMoveDirection(character);
        }

        autoMoveController.Stop();
        return manualMove;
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
