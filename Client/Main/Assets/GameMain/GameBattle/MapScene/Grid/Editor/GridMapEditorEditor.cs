using Dragon.Logic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GridMapEditor))]
public class GridMapEditorEditor : Editor
{
    private SerializedProperty _walkabilityDataProp;
    private SerializedProperty _mapConfigIdProp;
    private SerializedProperty _gridPaintModeProp;

    private void OnEnable()
    {
        _walkabilityDataProp = serializedObject.FindProperty("_walkabilityData");
        _mapConfigIdProp = serializedObject.FindProperty("_mapConfigId");
        _gridPaintModeProp = serializedObject.FindProperty("_gridPaintMode");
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
            EditorGUILayout.LabelField("行走阻挡", editor.WalkabilityData.BlockedCells.Count.ToString());
            EditorGUILayout.LabelField("可摆放区域", editor.WalkabilityData.CustomPlacementCells.Count.ToString());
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

        string[] paintModeLabels = { "关闭", "行走阻挡", "可摆放区域" };
        int paintModeIndex = Mathf.Clamp(_gridPaintModeProp.enumValueIndex, 0, paintModeLabels.Length - 1);
        int nextPaintMode = EditorGUILayout.Popup("绘制模式", paintModeIndex, paintModeLabels);
        if (nextPaintMode != paintModeIndex)
        {
            _gridPaintModeProp.enumValueIndex = nextPaintMode;
        }

        GridPaintMode paintMode = (GridPaintMode)nextPaintMode;
        EditorGUILayout.HelpBox(GetPaintModeHelp(paintMode), MessageType.None);

        EditorGUILayout.HelpBox(
            "通过 Tools/Map/Create GridMap Editor 创建 MapGridRoot。\n" +
            "Gizmo：红格是行走阻挡，蓝格是可自定义摆放区域。",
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
            if (GUILayout.Button("清空行走阻挡"))
            {
                ClearWalkBlocked(editor);
            }

            if (GUILayout.Button("清空摆放区域"))
            {
                ClearCustomPlacement(editor);
            }
        }

        if (GUILayout.Button("刷新地图 Gizmo"))
        {
            MapWalkabilityEditorUtility.RefreshMapGridGizmos();
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void OnSceneGUI()
    {
        GridMapEditor editor = (GridMapEditor)target;
        if (editor.GridPaintMode == GridPaintMode.None || editor.WalkabilityData == null)
        {
            return;
        }

        Event currentEvent = Event.current;
        if (currentEvent.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        }

        bool painting = !currentEvent.shift;
        if (TryPickCell(editor, currentEvent.mousePosition, out Vector2Int hoverCell))
        {
            DrawHoverCell(editor, hoverCell, painting);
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

        if (!PaintCell(editor, cell, painting))
        {
            currentEvent.Use();
            return;
        }

        currentEvent.Use();
        SceneView.RepaintAll();
    }

    private static string GetPaintModeHelp(GridPaintMode paintMode)
    {
        switch (paintMode)
        {
            case GridPaintMode.WalkBlocked:
                return "行走阻挡：左键点击或拖拽标记不可走，Shift + 左键擦除。需保持当前对象选中。";
            case GridPaintMode.CustomPlacement:
                return "可摆放区域：左键点击或拖拽标记可以自定义摆放，Shift + 左键擦除。需保持当前对象选中。";
            default:
                return "绘制已关闭。切换绘制模式后，在 Scene 视图里涂格子。";
        }
    }

    private static bool PaintCell(GridMapEditor editor, Vector2Int cell, bool painting)
    {
        MapWalkabilityData data = editor.WalkabilityData;
        if (editor.GridPaintMode == GridPaintMode.WalkBlocked)
        {
            if (data.IsBlocked(cell) == painting)
            {
                return false;
            }

            Undo.RecordObject(data, painting ? "Paint Blocked Cell" : "Erase Blocked Cell");
            data.SetBlocked(cell, painting);
        }
        else
        {
            if (data.IsCustomPlacementCell(cell) == painting)
            {
                return false;
            }

            Undo.RecordObject(data, painting ? "Paint Custom Placement Cell" : "Erase Custom Placement Cell");
            data.SetCustomPlacementCell(cell, painting);
        }

        data.RebuildCache();
        EditorUtility.SetDirty(data);
        return true;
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

    private static void DrawHoverCell(GridMapEditor editor, Vector2Int cell, bool willPaint)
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

        bool customPlacement = editor.GridPaintMode == GridPaintMode.CustomPlacement;
        Color fillColor;
        Color wireColor;
        if (customPlacement)
        {
            fillColor = willPaint
                ? new Color(0.04f, 0.16f, 0.72f, 0.5f)
                : new Color(0.2f, 0.9f, 1f, 0.22f);
            wireColor = willPaint
                ? new Color(0.02f, 0.12f, 0.55f, 1f)
                : new Color(0.2f, 0.9f, 1f, 0.95f);
        }
        else
        {
            fillColor = willPaint
                ? new Color(1f, 0.85f, 0.2f, 0.22f)
                : new Color(0.2f, 0.9f, 1f, 0.22f);
            wireColor = willPaint
                ? new Color(1f, 0.85f, 0.2f, 0.95f)
                : new Color(0.2f, 0.9f, 1f, 0.95f);
        }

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

    private static void ClearWalkBlocked(GridMapEditor editor)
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

    private static void ClearCustomPlacement(GridMapEditor editor)
    {
        if (editor.WalkabilityData == null)
        {
            return;
        }

        Undo.RecordObject(editor.WalkabilityData, "Clear Custom Placement");
        editor.WalkabilityData.ClearCustomPlacementCells();
        editor.WalkabilityData.RebuildCache();
        EditorUtility.SetDirty(editor.WalkabilityData);
        SceneView.RepaintAll();
    }
}
