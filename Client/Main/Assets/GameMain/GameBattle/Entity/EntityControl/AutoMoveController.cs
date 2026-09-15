using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 本机角色沿导航网格路径自动移动。手动输入会取消自动移动。
/// </summary>
public class AutoMoveController
{
    private const float WaypointArriveDistanceSqr = 0.04f;
    private const float StuckWaypointProgressThresholdSqr = 0.0004f;
    private const float StuckTimeoutSeconds = 0.5f;
    private const int MaxReplanAttempts = 2;

    private readonly BattleNavGrid _navGrid;
    private readonly List<Vector2> _waypoints = new List<Vector2>();

    private Character _character;
    private int _waypointIndex;
    private bool _isActive;
    private Action _onComplete;
    private Vector2 _targetPosition;
    private float _lastWaypointDistanceSqr;
    private float _stuckElapsed;
    private int _replanAttempts;

    public bool IsActive => _isActive;

    public AutoMoveController(BattleNavGrid navGrid)
    {
        _navGrid = navGrid;
    }

    public void StartMoveTo(Character character, Vector2 targetPosition, Action onComplete = null)
    {
        if (character == null)
        {
            return;
        }

        Stop();

        if (_navGrid == null || !_navGrid.IsBuilt)
        {
            Debug.LogWarning("AutoMoveController.StartMoveTo fail, navigation grid is not built.");
            return;
        }

        if (character.Data?.Position == null)
        {
            return;
        }

        Vector3 logicPos = character.Data.Position.LogicPosition;
        Vector2 start = new Vector2(logicPos.x, logicPos.y);
        _waypoints.Clear();
        if (!_navGrid.TryFindPath(start, targetPosition, _waypoints))
        {
            Debug.LogWarning($"AutoMoveController path not found, start={start}, target={targetPosition}");
            return;
        }

        _character = character;
        _waypointIndex = 0;
        _onComplete = onComplete;
        _targetPosition = targetPosition;
        ResetStuckProgress(start, _waypoints[0]);
        _replanAttempts = 0;
        _isActive = true;
    }

    public void Stop()
    {
        _onComplete = null;
        _isActive = false;
        _character = null;
        _waypointIndex = 0;
        _waypoints.Clear();
        _stuckElapsed = 0f;
        _replanAttempts = 0;
    }

    public void Clear()
    {
        Stop();
    }

    public Vector2 GetMoveDirection(Character character)
    {
        if (!_isActive || character == null || character != _character)
        {
            return Vector2.zero;
        }

        if (character.Data?.Position == null)
        {
            Stop();
            return Vector2.zero;
        }

        if (_waypoints.Count == 0)
        {
            Stop();
            return Vector2.zero;
        }

        Vector3 logicPos = character.Data.Position.LogicPosition;
        Vector2 current = new Vector2(logicPos.x, logicPos.y);

        if (!TryGetActiveWaypoint(out Vector2 activeWaypoint))
        {
            Stop();
            return Vector2.zero;
        }

        if (!UpdateStuckState(current, activeWaypoint))
        {
            Stop();
            return Vector2.zero;
        }

        while (_waypointIndex < _waypoints.Count)
        {
            Vector2 waypoint = _waypoints[_waypointIndex];
            Vector2 offset = waypoint - current;
            if (offset.sqrMagnitude > WaypointArriveDistanceSqr)
            {
                return offset.normalized;
            }

            _waypointIndex++;
            if (_waypointIndex < _waypoints.Count)
            {
                ResetStuckProgress(current, _waypoints[_waypointIndex]);
            }
        }

        Complete();
        return Vector2.zero;
    }

    private bool TryGetActiveWaypoint(out Vector2 waypoint)
    {
        if (_waypointIndex >= 0 && _waypointIndex < _waypoints.Count)
        {
            waypoint = _waypoints[_waypointIndex];
            return true;
        }

        waypoint = default;
        return false;
    }

    private void ResetStuckProgress(Vector2 current, Vector2 waypoint)
    {
        _lastWaypointDistanceSqr = (waypoint - current).sqrMagnitude;
        _stuckElapsed = 0f;
    }

    private bool UpdateStuckState(Vector2 current, Vector2 waypoint)
    {
        float currentWaypointDistanceSqr = (waypoint - current).sqrMagnitude;
        float waypointProgressSqr = _lastWaypointDistanceSqr - currentWaypointDistanceSqr;
        if (waypointProgressSqr >= StuckWaypointProgressThresholdSqr)
        {
            _lastWaypointDistanceSqr = currentWaypointDistanceSqr;
            _stuckElapsed = 0f;
            return true;
        }

        _stuckElapsed += Time.deltaTime;
        if (_stuckElapsed < StuckTimeoutSeconds)
        {
            return true;
        }

        _stuckElapsed = 0f;
        if (_replanAttempts >= MaxReplanAttempts || !TryReplan(current))
        {
            Debug.LogWarning(
                $"AutoMoveController stuck, stop auto move. position={current}, target={_targetPosition}");
            return false;
        }

        _replanAttempts++;
        return true;
    }

    private bool TryReplan(Vector2 start)
    {
        _waypoints.Clear();
        if (!_navGrid.TryFindPath(start, _targetPosition, _waypoints))
        {
            return false;
        }

        _waypointIndex = 0;
        if (_waypoints.Count > 0)
        {
            ResetStuckProgress(start, _waypoints[0]);
        }

        return true;
    }

    private void Complete()
    {
        if (!_isActive)
        {
            return;
        }

        Action onComplete = _onComplete;
        Stop();
        onComplete?.Invoke();
    }
}
