using System.Collections.Generic;
using Dragon.Logic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class MapGridSnapEditorUtility
{
    private const string EnabledPrefKey = "MapGridSnap.Enabled";
    private static bool _snapScheduled;

    static MapGridSnapEditorUtility()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    public static bool Enabled
    {
        get => EditorPrefs.GetBool(EnabledPrefKey, true);
        set => EditorPrefs.SetBool(EnabledPrefKey, value);
    }

    [MenuItem("Tools/Map/吸附选中物体到格子")]
    public static void SnapSelectionMenu()
    {
        SnapSelection();
    }

    private static void OnSceneGUI(SceneView sceneView)
    {
        if (!Enabled || Application.isPlaying)
        {
            return;
        }

        Event currentEvent = Event.current;
        if (currentEvent == null || currentEvent.type != EventType.MouseUp || currentEvent.button != 0)
        {
            return;
        }

        if (Tools.current != Tool.Move && Tools.current != Tool.Transform && Tools.current != Tool.Rect)
        {
            return;
        }

        if (_snapScheduled)
        {
            return;
        }

        _snapScheduled = true;
        EditorApplication.delayCall += SnapSelectionDeferred;
    }

    private static void SnapSelectionDeferred()
    {
        _snapScheduled = false;
        if (!Enabled || Application.isPlaying)
        {
            return;
        }

        SnapSelection();
    }

    public static void SnapSelection()
    {
        Transform[] targets = CollectSnapTargets();
        if (targets.Length == 0)
        {
            return;
        }

        GridMapEditor mapEditor = Object.FindObjectOfType<GridMapEditor>();
        DiamondGridSystem grid = mapEditor != null ? mapEditor.ResolveGridForEditor() : null;
        if (grid == null)
        {
            return;
        }

        for (int i = 0; i < targets.Length; i++)
        {
            SnapTransform(targets[i], grid);
        }
    }

    private static void SnapTransform(Transform target, DiamondGridSystem grid)
    {
        if (!TryGetFootprint(target, out int gridX, out int gridY))
        {
            gridX = 1;
            gridY = 1;
        }

        Vector3 origin = MapGridUtility.GetGridWorldOrigin(target);
        Vector2 localWorld = target.position - origin;
        Vector2Int anchor = grid.GetAnchorFromWorld(localWorld, gridX, gridY);
        Vector2 center = grid.GetFootprintCenterWorld(anchor, gridX, gridY);
        Vector3 snapped = new Vector3(origin.x + center.x, origin.y + center.y, target.position.z);
        if ((snapped - target.position).sqrMagnitude < 0.000001f)
        {
            return;
        }

        Undo.RecordObject(target, "Snap To Grid");
        target.position = snapped;
        EditorUtility.SetDirty(target);
        if (target.gameObject.scene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
        }
    }

    private static bool TryGetFootprint(Transform target, out int gridX, out int gridY)
    {
        gridX = 1;
        gridY = 1;
        if (target == null)
        {
            return false;
        }

        HomeAreaHandler handler = target.GetComponent<HomeAreaHandler>();
        if (handler != null)
        {
            gridX = handler.GridX;
            gridY = handler.GridY;
            return true;
        }

        SceneObj sceneObj = target.GetComponent<SceneObj>();
        if (sceneObj != null)
        {
            gridX = sceneObj.GridX;
            gridY = sceneObj.GridY;
            return true;
        }

        SpawnPoint spawnPoint = target.GetComponent<SpawnPoint>();
        if (spawnPoint != null
            && SpawnPointConfigEditorUtility.TryReadFootprint(spawnPoint, out gridX, out gridY))
        {
            return true;
        }

        HomeAreaSpawnPoint homeAreaSpawnPoint = target.GetComponent<HomeAreaSpawnPoint>();
        if (homeAreaSpawnPoint != null
            && SpawnPointConfigEditorUtility.TryReadInteractableFootprint(
                homeAreaSpawnPoint.InteractableType,
                homeAreaSpawnPoint.ConfigId,
                out gridX,
                out gridY))
        {
            return true;
        }

        return false;
    }

    private static Transform[] CollectSnapTargets()
    {
        Transform[] selected = Selection.transforms;
        List<Transform> targets = new List<Transform>();
        for (int i = 0; i < selected.Length; i++)
        {
            Transform current = selected[i];
            if (current == null || IsUnderMapGridRoot(current))
            {
                continue;
            }

            bool covered = false;
            for (int j = 0; j < targets.Count; j++)
            {
                if (current.IsChildOf(targets[j]) || targets[j].IsChildOf(current))
                {
                    if (current.IsChildOf(targets[j]))
                    {
                        covered = true;
                    }
                    else
                    {
                        targets[j] = current;
                        covered = true;
                    }

                    break;
                }
            }

            if (!covered)
            {
                targets.Add(current);
            }
        }

        return targets.ToArray();
    }

    private static bool IsUnderMapGridRoot(Transform target)
    {
        Transform gridRoot = MapGridUtility.FindMapGridRoot(target);
        return gridRoot != null && (target == gridRoot || target.IsChildOf(gridRoot));
    }
}
