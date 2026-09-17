using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MapWalkability", menuName = "Game/Map Walkability Data")]
public class MapWalkabilityData : ScriptableObject
{
    [SerializeField] private int _mapConfigId;
    [SerializeField] private List<Vector2Int> _blockedCells = new List<Vector2Int>();

    private HashSet<Vector2Int> _blockedSet;

    public int MapConfigId => _mapConfigId;

    public IReadOnlyList<Vector2Int> BlockedCells => _blockedCells;

    public void SetMapConfigId(int mapConfigId)
    {
        _mapConfigId = mapConfigId;
    }

    public void RebuildCache()
    {
        if (_blockedSet == null)
        {
            _blockedSet = new HashSet<Vector2Int>();
        }
        else
        {
            _blockedSet.Clear();
        }

        for (int i = 0; i < _blockedCells.Count; i++)
        {
            _blockedSet.Add(_blockedCells[i]);
        }
    }

    public bool IsBlocked(Vector2Int cell)
    {
        if (_blockedSet == null)
        {
            RebuildCache();
        }

        return _blockedSet.Contains(cell);
    }

    public bool IsBlocked(int gridX, int gridY)
    {
        return IsBlocked(new Vector2Int(gridX, gridY));
    }

    public void SetBlocked(Vector2Int cell, bool blocked)
    {
        if (blocked)
        {
            if (_blockedSet == null)
            {
                RebuildCache();
            }

            if (_blockedSet.Add(cell))
            {
                _blockedCells.Add(cell);
            }

            return;
        }

        if (_blockedSet == null)
        {
            RebuildCache();
        }

        if (_blockedSet.Remove(cell))
        {
            for (int i = _blockedCells.Count - 1; i >= 0; i--)
            {
                if (_blockedCells[i] == cell)
                {
                    _blockedCells.RemoveAt(i);
                    break;
                }
            }
        }
    }

    public void ClearBlockedCells()
    {
        _blockedCells.Clear();
        _blockedSet?.Clear();
    }
}
