using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SpawnPointLabelEditorUtility
{
    private static readonly Dictionary<int, int> LastWarnedConfigIds = new Dictionary<int, int>();

    static SpawnPointLabelEditorUtility()
    {
        SpawnPointEditorBridge.RequestRefreshLabel = RefreshSpawnPointLabel;
        EditorApplication.delayCall += RefreshAllSpawnPointLabels;
        EditorSceneManager.sceneOpened += OnSceneOpened;
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        RefreshAllSpawnPointLabels();
    }

    public static void RefreshAllSpawnPointLabels()
    {
        if (Application.isPlaying)
        {
            return;
        }

        SpawnPoint[] spawnPoints = UnityEngine.Object.FindObjectsOfType<SpawnPoint>(true);
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            RefreshSpawnPointLabel(spawnPoints[i]);
        }
    }

    public static void RefreshSpawnPointLabel(SpawnPoint spawnPoint)
    {
        if (spawnPoint == null || Application.isPlaying)
        {
            return;
        }

        spawnPoint.EnsureNameLabel();
        TextMeshPro label = spawnPoint.NameLabel;
        if (label == null)
        {
            return;
        }

        if (SpawnPointConfigEditorUtility.TryGetPrefabName(spawnPoint, out string prefabName))
        {
            label.text = prefabName;
            LastWarnedConfigIds.Remove(spawnPoint.GetInstanceID());
            return;
        }

        label.text = $"Missing:{spawnPoint.ConfigId}";
        WarnMissingConfig(spawnPoint);
    }

    private static void WarnMissingConfig(SpawnPoint spawnPoint)
    {
        int instanceId = spawnPoint.GetInstanceID();
        if (LastWarnedConfigIds.TryGetValue(instanceId, out int lastConfigId)
            && lastConfigId == spawnPoint.ConfigId)
        {
            return;
        }

        LastWarnedConfigIds[instanceId] = spawnPoint.ConfigId;
        Debug.LogWarning(
            $"[SpawnPoint] 配置不存在: {SpawnPointConfigEditorUtility.DescribeConfigTarget(spawnPoint)}, " +
            $"object='{spawnPoint.name}', path='{GetHierarchyPath(spawnPoint.transform)}'",
            spawnPoint);
    }

    private static string GetHierarchyPath(Transform transform)
    {
        if (transform == null)
        {
            return string.Empty;
        }

        string path = transform.name;
        while (transform.parent != null)
        {
            transform = transform.parent;
            path = transform.name + "/" + path;
        }

        return path;
    }
}
