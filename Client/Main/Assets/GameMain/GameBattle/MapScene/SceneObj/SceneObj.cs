using System.Collections.Generic;
using Dragon.Logic;
using UnityEngine;

/// <summary>
/// 场景里直接摆放的固定物件。占地用于吸附，勾选阻挡后整块占地挡住移动并画出 Gizmo。
/// </summary>
[ExecuteAlways]
public class SceneObj : MonoBehaviour
{
    [SerializeField] private int _gridX = 1;
    [SerializeField] private int _gridY = 1;
    [SerializeField] private bool _isBlocked;

    public int GridX => _gridX;
    public int GridY => _gridY;
    public bool IsBlocked => _isBlocked;

    public Vector3 FootprintLogicPosition
    {
        get
        {
            Vector3 renderPos = transform.position;
            return new Vector3(renderPos.x, renderPos.y, 0f);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        _gridX = Mathf.Max(1, _gridX);
        _gridY = Mathf.Max(1, _gridY);
    }
#endif

    public void CollectBlockedWorldCells(DiamondGridSystem grid, List<Vector2Int> results)
    {
        if (!_isBlocked || grid == null || results == null)
        {
            return;
        }

        Vector3 origin = MapGridUtility.GetGridWorldOrigin();
        Vector2 footprintLocal = FootprintLogicPosition - origin;
        Vector2Int anchor = grid.GetAnchorFromWorld(footprintLocal, _gridX, _gridY);
        foreach (Vector2Int cell in DiamondGridSystem.EnumerateFootprint(anchor, _gridX, _gridY))
        {
            results.Add(cell);
        }
    }

    public void ApplyBlockedCells(DiamondGridSystem grid)
    {
        if (!_isBlocked || grid == null)
        {
            return;
        }

        List<Vector2Int> worldCells = new List<Vector2Int>();
        CollectBlockedWorldCells(grid, worldCells);
        for (int i = 0; i < worldCells.Count; i++)
        {
            grid.AddHomeAreaBlockedCell(worldCells[i]);
        }
    }

    public static void ApplyAllBlockedCells(DiamondGridSystem grid)
    {
        if (grid == null)
        {
            return;
        }

        SceneObj[] sceneObjects = FindObjectsOfType<SceneObj>(true);
        for (int i = 0; i < sceneObjects.Length; i++)
        {
            sceneObjects[i].ApplyBlockedCells(grid);
        }
    }
}
