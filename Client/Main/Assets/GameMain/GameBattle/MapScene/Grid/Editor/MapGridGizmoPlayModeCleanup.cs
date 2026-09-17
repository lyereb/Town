using Dragon.Logic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 退出 Play 后清理 Gizmo 绑定的运行时格子数据，避免编辑模式残留蓝色占地预览。
/// </summary>
[InitializeOnLoad]
public static class MapGridGizmoPlayModeCleanup
{
    static MapGridGizmoPlayModeCleanup()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode)
        {
            return;
        }

        GridBlockedCellsGizmoDrawer[] blockedDrawers =
            UnityEngine.Object.FindObjectsOfType<GridBlockedCellsGizmoDrawer>(true);
        for (int i = 0; i < blockedDrawers.Length; i++)
        {
            blockedDrawers[i]?.Unbind();
        }

        DiamondGridGizmoDrawer[] gridDrawers =
            UnityEngine.Object.FindObjectsOfType<DiamondGridGizmoDrawer>(true);
        for (int i = 0; i < gridDrawers.Length; i++)
        {
            gridDrawers[i]?.Unbind();
        }

        MapGridRoot.FindExisting()?.UnbindRuntimeGrid();
        MapSceneManager.Instance?.DiamondGridSystem?.ClearOccupancy();
        MapGridGizmoEditorUtility.TryEnsureCurrentSceneGizmos();
    }
}
