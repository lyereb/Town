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

    public static MapGridRoot EnsureMapGridRoot()
    {
        return MapGridRoot.EnsureInScene(createIfMissing: false);
    }

    public static void TryEnsureCurrentSceneGizmos()
    {
        if (Application.isPlaying)
        {
            return;
        }

        MapGridRoot gridRoot = MapGridRoot.FindExisting();
        if (gridRoot == null
            && Object.FindObjectOfType<GridMapEditor>(true) == null
            && Object.FindObjectsOfType<SpawnPoint>(true).Length == 0
            && Object.FindObjectsOfType<HomeAreaSpawnPoint>(true).Length == 0
            && Object.FindObjectsOfType<HomeAreaHandler>(true).Length == 0
            && Object.FindObjectsOfType<SceneObj>(true).Length == 0)
        {
            return;
        }

        gridRoot?.EnsureStructure();
        SceneView.RepaintAll();
    }
}
