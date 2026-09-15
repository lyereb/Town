using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// NPC（AI 控制角色）并行自动寻路；由 <see cref="AIInputProvider"/> 读取移动方向。
/// </summary>
public class NpcAutoMoveService
{
    private const float WaypointArriveDistanceSqr = 0.04f;
    private const float StuckWaypointProgressThresholdSqr = 0.0001f;
    private const float StuckTimeoutSeconds = 2.0f;
    private const int MaxReplanAttempts = 5;

    private readonly BattleNavGrid _navGrid;
    private readonly Dictionary<Character, MoveSession> _sessions = new Dictionary<Character, MoveSession>();

    private sealed class MoveSession
    {
        public Character Character;
        public readonly List<Vector2> Waypoints = new List<Vector2>();
        public int WaypointIndex;
        public Action OnComplete;
        public Action OnStuck;
        public Vector2 TargetPosition;
        public float LastWaypointDistanceSqr;
        public float StuckElapsed;
        public int ReplanAttempts;
    }

    public NpcAutoMoveService(BattleNavGrid navGrid)
    {
        _navGrid = navGrid;
    }

    public bool IsMoving(Character character)
    {
        return character != null && _sessions.ContainsKey(character);
    }

    public void StartMoveTo(
        Character character,
        Vector2 targetPosition,
        Action onComplete = null,
        Action onStuck = null)
    {
        if (character == null)
        {
            return;
        }

        Stop(character);

        if (_navGrid == null || !_navGrid.IsBuilt)
        {
            Debug.LogWarning("[NpcAutoMoveService] StartMoveTo failed, navigation grid is not built.");
            onStuck?.Invoke();
            return;
        }

        if (character.Data?.Position == null)
        {
            onStuck?.Invoke();
            return;
        }

        Vector3 logicPos = character.Data.Position.LogicPosition;
        Vector2 start = new Vector2(logicPos.x, logicPos.y);
        var waypoints = new List<Vector2>();
        if (!_navGrid.TryFindPath(start, targetPosition, waypoints))
        {
            Debug.LogWarning(
                $"[NpcAutoMoveService] Path not found, playerId={character.OwnerPlayerId}, " +
                $"start={start}, target={targetPosition}");
            onStuck?.Invoke();
            return;
        }

        var session = new MoveSession
        {
            Character = character,
            WaypointIndex = 0,
            OnComplete = onComplete,
            OnStuck = onStuck,
            TargetPosition = targetPosition,
            LastWaypointDistanceSqr = waypoints.Count > 0 ? (waypoints[0] - start).sqrMagnitude : 0f,
        };
        session.Waypoints.AddRange(waypoints);
        _sessions[character] = session;
    }

    public Vector2 GetMoveDirection(Character character)
    {
        if (character == null || !_sessions.TryGetValue(character, out MoveSession session))
        {
            return Vector2.zero;
        }

        if (character.Data?.Position == null)
        {
            Stop(character);
            return Vector2.zero;
        }

        if (session.Waypoints.Count == 0)
        {
            Complete(session);
            return Vector2.zero;
        }

        Vector3 logicPos = character.Data.Position.LogicPosition;
        Vector2 current = new Vector2(logicPos.x, logicPos.y);

        if (!TryGetActiveWaypoint(session, out Vector2 activeWaypoint))
        {
            Stop(character);
            return Vector2.zero;
        }

        if (!UpdateStuckState(session, current, activeWaypoint))
        {
            FailStuck(session);
            return Vector2.zero;
        }

        while (session.WaypointIndex < session.Waypoints.Count)
        {
            Vector2 waypoint = session.Waypoints[session.WaypointIndex];
            Vector2 offset = waypoint - current;
            if (offset.sqrMagnitude > WaypointArriveDistanceSqr)
            {
                return offset.normalized;
            }

            session.WaypointIndex++;
            if (session.WaypointIndex < session.Waypoints.Count)
            {
                ResetStuckProgress(session, current, session.Waypoints[session.WaypointIndex]);
            }
        }

        Complete(session);
        return Vector2.zero;
    }

    public void Stop(Character character)
    {
        if (character == null)
        {
            return;
        }

        _sessions.Remove(character);
    }

    public void StopAll()
    {
        _sessions.Clear();
    }

    public void Clear()
    {
        StopAll();
    }

    private static bool TryGetActiveWaypoint(MoveSession session, out Vector2 waypoint)
    {
        if (session != null
            && session.WaypointIndex >= 0
            && session.WaypointIndex < session.Waypoints.Count)
        {
            waypoint = session.Waypoints[session.WaypointIndex];
            return true;
        }

        waypoint = default;
        return false;
    }

    private static void ResetStuckProgress(MoveSession session, Vector2 current, Vector2 waypoint)
    {
        session.LastWaypointDistanceSqr = (waypoint - current).sqrMagnitude;
        session.StuckElapsed = 0f;
    }

    private bool UpdateStuckState(MoveSession session, Vector2 current, Vector2 waypoint)
    {
        float currentWaypointDistanceSqr = (waypoint - current).sqrMagnitude;
        float waypointProgressSqr = session.LastWaypointDistanceSqr - currentWaypointDistanceSqr;
        if (waypointProgressSqr >= StuckWaypointProgressThresholdSqr)
        {
            session.LastWaypointDistanceSqr = currentWaypointDistanceSqr;
            session.StuckElapsed = 0f;
            return true;
        }

        session.StuckElapsed += Time.deltaTime;
        if (session.StuckElapsed < StuckTimeoutSeconds)
        {
            return true;
        }

        session.StuckElapsed = 0f;
        if (session.ReplanAttempts >= MaxReplanAttempts || !TryReplan(session, current))
        {
            Debug.LogWarning(
                $"[NpcAutoMoveService] Stuck, stop auto move. playerId={session.Character?.OwnerPlayerId}, " +
                $"position={current}, target={session.TargetPosition}");
            return false;
        }

        session.ReplanAttempts++;
        return true;
    }

    private bool TryReplan(MoveSession session, Vector2 start)
    {
        session.Waypoints.Clear();
        if (!_navGrid.TryFindPath(start, session.TargetPosition, session.Waypoints))
        {
            return false;
        }

        session.WaypointIndex = 0;
        if (session.Waypoints.Count > 0)
        {
            ResetStuckProgress(session, start, session.Waypoints[0]);
        }

        return true;
    }

    private void Complete(MoveSession session)
    {
        if (session == null)
        {
            return;
        }

        Character character = session.Character;
        Action onComplete = session.OnComplete;
        if (character != null)
        {
            _sessions.Remove(character);
        }

        onComplete?.Invoke();
    }

    private void FailStuck(MoveSession session)
    {
        if (session == null)
        {
            return;
        }

        Character character = session.Character;
        Action onStuck = session.OnStuck;
        if (character != null)
        {
            _sessions.Remove(character);
        }

        onStuck?.Invoke();
    }
}
