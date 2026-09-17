using Dragon.Logic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 编辑模式下确保 MapGridRoot 下的格子线 / 阻挡 Gizmo 存在。
/// </summary>
[InitializeOnLoad]
public static class MapGridGizmoEditorUtility
{
    static MapGridGizmoEditorUtility()
    {
        EditorApplication.delayCall += TryEnsureCurrentSceneGizmos;
        EditorSceneManager.sceneOpened += OnSceneOpened;
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        TryEnsureCurrentSceneGizmos();
    }

    public static Transform EnsureMapGridRoot()
    {
        GameObject gridRoot = GameObject.Find(MapGridUtility.MapGridRootName);
        if (gridRoot == null)
        {
            gridRoot = new GameObject(MapGridUtility.MapGridRootName);
        }

        return gridRoot.transform;
    }

    public static void EnsureMapGridGizmos(Transform gridRoot)
    {
        if (gridRoot == null)
        {
            return;
        }

        EnsureDiamondGridGizmo(gridRoot);
        EnsureGridBlockedCellsGizmo(gridRoot);
    }

    public static void TryEnsureCurrentSceneGizmos()
    {
        if (Application.isPlaying)
        {
            return;
        }

        MapWalkabilityPainter painter = UnityEngine.Object.FindObjectOfType<MapWalkabilityPainter>(true);
        SpawnPoint[] spawnPoints = UnityEngine.Object.FindObjectsOfType<SpawnPoint>(true);
        GameObject existingRoot = GameObject.Find(MapGridUtility.MapGridRootName);
        if (painter == null && existingRoot == null && spawnPoints.Length == 0)
        {
            return;
        }

        Transform gridRoot = existingRoot != null ? existingRoot.transform : EnsureMapGridRoot();
        EnsureMapGridGizmos(gridRoot);
        SceneView.RepaintAll();
    }

    private static void EnsureDiamondGridGizmo(Transform gridRoot)
    {
        Transform gizmoTransform = gridRoot.Find(DiamondGridGizmoDrawer.ComponentName);
        GameObject gizmoObject = gizmoTransform != null
            ? gizmoTransform.gameObject
            : new GameObject(DiamondGridGizmoDrawer.ComponentName);

        gizmoObject.transform.SetParent(gridRoot, false);
        gizmoObject.transform.localPosition = Vector3.zero;
        gizmoObject.hideFlags = HideFlags.None;

        if (gizmoObject.GetComponent<DiamondGridGizmoDrawer>() == null)
        {
            gizmoObject.AddComponent<DiamondGridGizmoDrawer>();
        }
    }

    private static void EnsureGridBlockedCellsGizmo(Transform gridRoot)
    {
        Transform gizmoTransform = gridRoot.Find(GridBlockedCellsGizmoDrawer.ComponentName);
        GameObject gizmoObject = gizmoTransform != null
            ? gizmoTransform.gameObject
            : new GameObject(GridBlockedCellsGizmoDrawer.ComponentName);

        gizmoObject.transform.SetParent(gridRoot, false);
        gizmoObject.transform.localPosition = Vector3.zero;
        gizmoObject.hideFlags = HideFlags.None;

        if (gizmoObject.GetComponent<GridBlockedCellsGizmoDrawer>() == null)
        {
            gizmoObject.AddComponent<GridBlockedCellsGizmoDrawer>();
        }
    }
}
