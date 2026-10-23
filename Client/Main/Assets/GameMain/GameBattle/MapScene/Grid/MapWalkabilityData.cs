using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MapWalkability", menuName = "Game/Map Walkability Data")]
public class MapWalkabilityData : ScriptableObject
{
    [SerializeField] private int _mapConfigId;
    [SerializeField] private List<Vector2Int> _blockedCells = new List<Vector2Int>();
    [SerializeField] private List<Vector2Int> _customPlacementCells = new List<Vector2Int>();

    private HashSet<Vector2Int> _blockedSet;
    private HashSet<Vector2Int> _customPlacementSet;

    public int MapConfigId => _mapConfigId;

    public IReadOnlyList<Vector2Int> BlockedCells => _blockedCells;

    public IReadOnlyList<Vector2Int> CustomPlacementCells => _customPlacementCells;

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

        if (_customPlacementSet == null)
        {
            _customPlacementSet = new HashSet<Vector2Int>();
        }
        else
        {
            _customPlacementSet.Clear();
        }

        for (int i = 0; i < _customPlacementCells.Count; i++)
        {
            _customPlacementSet.Add(_customPlacementCells[i]);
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

    public bool IsCustomPlacementCell(Vector2Int cell)
    {
        if (_customPlacementSet == null)
        {
            RebuildCache();
        }

        return _customPlacementSet.Contains(cell);
    }

    public void SetCustomPlacementCell(Vector2Int cell, bool allowed)
    {
        if (allowed)
        {
            if (_customPlacementSet == null)
            {
                RebuildCache();
            }

            if (_customPlacementSet.Add(cell))
            {
                _customPlacementCells.Add(cell);
            }

            return;
        }

        if (_customPlacementSet == null)
        {
            RebuildCache();
        }

        if (_customPlacementSet.Remove(cell))
        {
            for (int i = _customPlacementCells.Count - 1; i >= 0; i--)
            {
                if (_customPlacementCells[i] == cell)
                {
                    _customPlacementCells.RemoveAt(i);
                    break;
                }
            }
        }
    }

    public void ClearCustomPlacementCells()
    {
        _customPlacementCells.Clear();
        _customPlacementSet?.Clear();
    }
}
