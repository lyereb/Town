using UnityEngine;
using Dragon.Logic;
using cfg.entity.dragon;

public class EntityMovementController
{
    // private bool _isRunBoostActive;
    private EntityStateCode _lastMovementState = EntityStateCode.Idle;

    public void Update(Entity entity, IInputProvider inputProvider, float dt)
    {
        if (entity == null || inputProvider == null || dt <= 0f)
        {
            return;
        }

        Vector2 moveInput = inputProvider.GetMoveInput(entity);

        if (entity is not Character character)
        {
            return;
        }

        if (character.IsCurrentState(EntityStateCode.Attack))
        {
            UpdateCharacterState(entity, EntityStateCode.Attack);
            return;
        }

        if (character.IsCurrentState(EntityStateCode.Death))
        {
            return;
        }

        bool hasMoveInput = moveInput.sqrMagnitude > 0f;

        CharacterData characterData = entity.GetData<CharacterData>();
        if (characterData == null)
        {
            return;
        }

        Vector3 currentLogicPos = entity.Data.Position.LogicPosition;

        // if (!hasMoveInput)
        // {
        //     _isRunBoostActive = false;
        // }

        // bool leftRunPressed = inputProvider.GetLeftRunInput(entity);
        // bool rightRunPressed = inputProvider.GetRightRunInput(entity);
        // if (hasMoveInput && (leftRunPressed || rightRunPressed))
        // {
        //     _isRunBoostActive = true;
        // }

        Vector3 moveDirection = new Vector3(moveInput.x, moveInput.y, 0f);
        if (moveDirection.sqrMagnitude > 1f)
        {
            moveDirection.Normalize();
        }

        float moveSpeed = characterData.GetCurrentAttribute(CharacterAttr.MOVE_SPEED);
        Vector3 moveDelta = hasMoveInput && moveSpeed > 0f ? moveDirection * moveSpeed * dt : Vector3.zero;
        // if (_isRunBoostActive)
        // {
        //     moveDelta.x *= GlobalDefine.BattleRunSpeedMultiplierX;
        // }

        EntityStateCode movementState = ResolveMovementState(hasMoveInput);
        UpdateCharacterState(entity, movementState);

        if (hasMoveInput)
        {
            entity.UpdateVisualFacing(new Vector2(moveDirection.x, moveDirection.y));
        }

        float nextX = currentLogicPos.x + moveDelta.x;
        float nextY = currentLogicPos.y + moveDelta.y;
        float nextZ = currentLogicPos.z;
        ResolveBlockByRigidbodies(entity, currentLogicPos, ref nextX, ref nextY);
        entity.Data.Position.SetLogicPosition(nextX, nextY, nextZ);
        MapSceneManager.Instance?.DiamondGridSystem?.UpdateEntityOccupancy(entity);
    }

    public void ClearState()
    {
        // _isRunBoostActive = false;
        _lastMovementState = EntityStateCode.Idle;
    }

    private static EntityStateCode ResolveMovementState(bool hasMoveInput)
    {
        if (!hasMoveInput)
        {
            return EntityStateCode.Idle;
        }

        return EntityStateCode.Move;
        // return isRunBoostActive ? EntityStateCode.Run : EntityStateCode.Move;
    }

    private void UpdateCharacterState(Entity entity, EntityStateCode movementState)
    {
        if (entity is not Character)
        {
            return;
        }

        if (_lastMovementState == movementState)
        {
            return;
        }

        entity.ChangeToState(movementState);
        _lastMovementState = movementState;
    }

    private void ResolveBlockByRigidbodies(Entity entity, Vector3 currentLogicPos, ref float targetX, ref float targetY)
    {
        if (entity == null)
        {
            return;
        }

        EntityManager entityManager = MapSceneManager.Instance.EntityManager;
        if (entityManager == null)
        {
            return;
        }

        if (!entityManager.IsBlockedByRigidbody(entity, targetX, targetY))
        {
            return;
        }

        float xOnlyTarget = targetX;
        float xOnlyY = currentLogicPos.y;
        bool canMoveOnXOnly = !entityManager.IsBlockedByRigidbody(entity, xOnlyTarget, xOnlyY);
        if (canMoveOnXOnly)
        {
            targetY = xOnlyY;
            return;
        }

        float yOnlyX = currentLogicPos.x;
        float yOnlyTarget = targetY;
        bool canMoveOnYOnly = !entityManager.IsBlockedByRigidbody(entity, yOnlyX, yOnlyTarget);
        if (canMoveOnYOnly)
        {
            targetX = yOnlyX;
            return;
        }

        targetX = currentLogicPos.x;
        targetY = currentLogicPos.y;
    }
}
