using System;
using UnityEngine;
using Dragon.Logic;

public class AIInputProvider : IInputProvider
{
    public void Init()
    {

    }

    public Vector2 GetMoveInput(Entity entity)
    {
        if (entity is Character character)
        {
            NpcAutoMoveService autoMoveService = MapSceneManager.Instance?.NpcAutoMoveService;
            if (autoMoveService != null)
            {
                Vector2 autoMove = autoMoveService.GetMoveDirection(character);
                if (autoMove.sqrMagnitude > 0f)
                {
                    return autoMove;
                }
            }
        }

        return Vector2.zero;
    }

    // public bool GetLeftRunInput(Entity entity)
    // {
    //     return false;
    // }

    // public bool GetRightRunInput(Entity entity)
    // {
    //     return false;
    // }

    public bool GetAttackInput(Entity entity)
    {
        return false;
    }
}
