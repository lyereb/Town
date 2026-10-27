using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 把寻路路点转成移动输入，交给现有的角色移动。
/// </summary>
public class CharacterPathMove
{
    private const float ArriveDistance = 0.2f;
    private const float StuckSeconds = 0.6f;

    private readonly List<Vector2> _waypoints = new List<Vector2>();

    private Character _character;
    private int _index;
    private float _bestDistance;
    private float _stuckTime;

    public bool HasPath => _character != null && _index < _waypoints.Count;

    public void MoveTo(Character character, List<Vector2> waypoints)
    {
        Cancel();
        if (character == null || waypoints == null || waypoints.Count == 0)
        {
            return;
        }

        _character = character;
        _waypoints.AddRange(waypoints);
        _index = 0;
        _bestDistance = float.MaxValue;
        _stuckTime = 0f;
    }

    public void Cancel()
    {
        _character = null;
        _waypoints.Clear();
        _index = 0;
        _bestDistance = float.MaxValue;
        _stuckTime = 0f;
    }

    public Vector2 GetMoveInput(Character character)
    {
        if (!HasPath || character != _character || character.Data?.Position == null)
        {
            return Vector2.zero;
        }

        Vector2 current = character.Data.Position.LogicPosition;
        while (_index < _waypoints.Count
            && (_waypoints[_index] - current).sqrMagnitude <= ArriveDistance * ArriveDistance)
        {
            _index++;
            _bestDistance = float.MaxValue;
            _stuckTime = 0f;
        }

        if (_index >= _waypoints.Count)
        {
            Cancel();
            return Vector2.zero;
        }

        Vector2 offset = _waypoints[_index] - current;
        float distance = offset.magnitude;
        if (distance < _bestDistance - 0.01f)
        {
            _bestDistance = distance;
            _stuckTime = 0f;
        }
        else
        {
            _stuckTime += Time.deltaTime;
            if (_stuckTime >= StuckSeconds)
            {
                Cancel();
                return Vector2.zero;
            }
        }

        if (distance < 0.0001f)
        {
            return Vector2.zero;
        }

        return offset / distance;
    }
}
