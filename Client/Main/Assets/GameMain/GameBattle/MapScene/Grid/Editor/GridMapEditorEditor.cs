using Dragon.Logic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GridMapEditor))]
public class GridMapEditorEditor : Editor
{
    private SerializedProperty _walkabilityDataProp;
    private SerializedProperty _mapConfigIdProp;
    private SerializedProperty _paintModeProp;

    private void OnEnable()
    {
        _walkabilityDataProp = serializedObject.FindProperty("_walkabilityData");
        _mapConfigIdProp = serializedObject.FindProperty("_mapConfigId");
        _paintModeProp = serializedObject.FindProperty("_paintMode");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        GridMapEditor editor = (GridMapEditor)target;

        EditorGUILayout.PropertyField(_walkabilityDataProp);
        EditorGUILayout.PropertyField(_mapConfigIdProp);

        if (editor.WalkabilityData == null)
        {
            EditorGUILayout.HelpBox("请先创建或指定 Walkability Data 资产。", MessageType.Info);
            if (GUILayout.Button("创建 Walkability Data"))
            {
                MapWalkabilityData data = MapWalkabilityEditorUtility.CreateWalkabilityAsset(editor);
                _walkabilityDataProp.objectReferenceValue = data;
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(editor);
            }
        }
        else
        {
            EditorGUILayout.LabelField("Blocked Cells", editor.WalkabilityData.BlockedCells.Count.ToString());
        }

        EditorGUILayout.Space();
        bool snapEnabled = EditorGUILayout.Toggle("摆放吸附到格子", MapGridSnapEditorUtility.Enabled);
        if (snapEnabled != MapGridSnapEditorUtility.Enabled)
        {
            MapGridSnapEditorUtility.Enabled = snapEnabled;
        }

        if (GUILayout.Button("吸附选中物体到格子"))
        {
            MapGridSnapEditorUtility.SnapSelection();
        }

        EditorGUILayout.PropertyField(_paintModeProp, new GUIContent("Paint Mode（Scene 手动画格）"));

        if (_paintModeProp.boolValue)
        {
            EditorGUILayout.HelpBox(
                "在 Scene 视图中：\n" +
                "• 左键点击/拖拽：标记不可走\n" +
                "• Shift + 左键：擦除\n" +
                "• 需保持当前对象选中",
                MessageType.None);
        }

        EditorGUILayout.HelpBox(
            "通过 Tools/Map/Create GridMap Editor 创建 MapGridRoot。\n" +
            "Gizmo 颜色：DiamondGridGizmo（格子线）、GridBlockedCellsGizmo（阻挡/占地）。",
            MessageType.None);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("选中 DiamondGridGizmo"))
            {
                SelectGridGizmo((GridMapEditor)target, DiamondGridGizmoDrawer.ComponentName);
            }

            if (GUILayout.Button("选中 GridBlockedCellsGizmo"))
            {
                SelectGridGizmo((GridMapEditor)target, GridBlockedCellsGizmoDrawer.ComponentName);
            }
        }

        EditorGUILayout.Space();
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("清空全部阻挡"))
            {
                ClearAllBlocked(editor);
            }

            if (GUILayout.Button("刷新地图 Gizmo"))
            {
                MapWalkabilityEditorUtility.RefreshMapGridGizmos();
            }
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void OnSceneGUI()
    {
        GridMapEditor editor = (GridMapEditor)target;
        if (!editor.PaintMode || editor.WalkabilityData == null)
        {
            return;
        }

        Event currentEvent = Event.current;
        if (currentEvent.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        }

        if (TryPickCell(editor, currentEvent.mousePosition, out Vector2Int hoverCell))
        {
            DrawHoverCell(editor, hoverCell, !currentEvent.shift);
        }

        if (currentEvent.alt)
        {
            return;
        }

        if (currentEvent.type != EventType.MouseDown
            && currentEvent.type != EventType.MouseDrag)
        {
            return;
        }

        if (currentEvent.button != 0)
        {
            return;
        }

        if (!TryPickCell(editor, currentEvent.mousePosition, out Vector2Int cell))
        {
            return;
        }

        bool shouldBlock = !currentEvent.shift;
        MapWalkabilityData data = editor.WalkabilityData;
        bool alreadyBlocked = data.IsBlocked(cell);
        if (shouldBlock == alreadyBlocked)
        {
            currentEvent.Use();
            return;
        }

        Undo.RecordObject(data, shouldBlock ? "Paint Blocked Cell" : "Erase Blocked Cell");
        data.SetBlocked(cell, shouldBlock);
        data.RebuildCache();
        EditorUtility.SetDirty(data);
        currentEvent.Use();
        SceneView.RepaintAll();
    }

    private static bool TryPickCell(GridMapEditor editor, Vector2 guiPosition, out Vector2Int cell)
    {
        cell = default;
        if (!MapWalkabilityEditorUtility.TryGetMouseWorldPosition(guiPosition, out Vector2 worldPoint))
        {
            return false;
        }

        return editor.TryPickCellFromWorld(worldPoint, out cell);
    }

    private static void DrawHoverCell(GridMapEditor editor, Vector2Int cell, bool willBlock)
    {
        DiamondGridSystem grid = editor.ResolveGrid();
        if (grid == null)
        {
            return;
        }

        Vector3 origin = MapGridUtility.GetGridWorldOrigin(editor.transform);
        Vector2[] corners = new Vector2[4];
        grid.GetCellCorners(cell.x, cell.y, corners);

        Vector3 top = origin + (Vector3)corners[0];
        Vector3 right = origin + (Vector3)corners[1];
        Vector3 bottom = origin + (Vector3)corners[2];
        Vector3 left = origin + (Vector3)corners[3];

        Color fillColor = willBlock
            ? new Color(1f, 0.85f, 0.2f, 0.22f)
            : new Color(0.2f, 0.9f, 1f, 0.22f);
        Color wireColor = willBlock
            ? new Color(1f, 0.85f, 0.2f, 0.95f)
            : new Color(0.2f, 0.9f, 1f, 0.95f);

        Handles.color = fillColor;
        Handles.DrawAAConvexPolygon(top, right, bottom, left);
        Handles.color = wireColor;
        Handles.DrawLine(top, right);
        Handles.DrawLine(right, bottom);
        Handles.DrawLine(bottom, left);
        Handles.DrawLine(left, top);
    }

    private static void SelectGridGizmo(GridMapEditor editor, string gizmoName)
    {
        MapGridRoot gridRoot = editor.GetComponentInParent<MapGridRoot>();
        if (gridRoot == null)
        {
            gridRoot = MapGridGizmoEditorUtility.EnsureMapGridRoot();
        }

        gridRoot?.EnsureStructure();
        Transform gizmoTransform = gridRoot != null ? gridRoot.transform.Find(gizmoName) : null;
        if (gizmoTransform != null)
        {
            Selection.activeGameObject = gizmoTransform.gameObject;
            EditorGUIUtility.PingObject(gizmoTransform.gameObject);
        }
    }

    private static void ClearAllBlocked(GridMapEditor editor)
    {
        if (editor.WalkabilityData == null)
        {
            return;
        }

        Undo.RecordObject(editor.WalkabilityData, "Clear Walkability");
        editor.WalkabilityData.ClearBlockedCells();
        editor.WalkabilityData.RebuildCache();
        EditorUtility.SetDirty(editor.WalkabilityData);
        SceneView.RepaintAll();
    }
}
