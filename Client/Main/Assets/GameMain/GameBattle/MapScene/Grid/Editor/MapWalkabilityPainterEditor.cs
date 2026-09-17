using Dragon.Logic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MapWalkabilityPainter))]
public class MapWalkabilityPainterEditor : Editor
{
    [MenuItem("Tools/Map/Map Walkability Painter", false, 10)]
    private static void CreateMapWalkabilityPainter(MenuCommand command)
    {
        Transform gridRoot = MapGridGizmoEditorUtility.EnsureMapGridRoot();

        Transform existing = gridRoot.Find(MapWalkabilityPainter.ComponentName);
        GameObject painterObject = existing != null
            ? existing.gameObject
            : new GameObject(MapWalkabilityPainter.ComponentName);

        painterObject.transform.SetParent(gridRoot, false);
        painterObject.transform.localPosition = Vector3.zero;
        if (painterObject.GetComponent<MapWalkabilityPainter>() == null)
        {
            painterObject.AddComponent<MapWalkabilityPainter>();
        }

        MapGridGizmoEditorUtility.EnsureMapGridGizmos(gridRoot);
        Selection.activeGameObject = painterObject;
        EditorGUIUtility.PingObject(painterObject);
    }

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

        MapWalkabilityPainter painter = (MapWalkabilityPainter)target;

        EditorGUILayout.PropertyField(_walkabilityDataProp);
        EditorGUILayout.PropertyField(_mapConfigIdProp);

        if (painter.WalkabilityData == null)
        {
            EditorGUILayout.HelpBox("请先创建或指定 Walkability Data 资产。", MessageType.Info);
            if (GUILayout.Button("创建 Walkability Data"))
            {
                MapWalkabilityData data = MapWalkabilityEditorUtility.CreateWalkabilityAsset(painter);
                _walkabilityDataProp.objectReferenceValue = data;
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(painter);
            }
        }
        else
        {
            EditorGUILayout.LabelField("Blocked Cells", painter.WalkabilityData.BlockedCells.Count.ToString());
        }

        EditorGUILayout.Space();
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
            "Gizmo 颜色：MapGridRoot/DiamondGridGizmo（格子线）、GridBlockedCellsGizmo（阻挡/占地）。",
            MessageType.None);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("选中 DiamondGridGizmo"))
            {
                SelectGridGizmo((MapWalkabilityPainter)target, DiamondGridGizmoDrawer.ComponentName);
            }

            if (GUILayout.Button("选中 GridBlockedCellsGizmo"))
            {
                SelectGridGizmo((MapWalkabilityPainter)target, GridBlockedCellsGizmoDrawer.ComponentName);
            }
        }

        EditorGUILayout.Space();
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("清空全部阻挡"))
            {
                ClearAllBlocked(painter);
            }

            if (GUILayout.Button("刷新 Scene 视图"))
            {
                SceneView.RepaintAll();
            }
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void OnSceneGUI()
    {
        MapWalkabilityPainter painter = (MapWalkabilityPainter)target;
        if (!painter.PaintMode || painter.WalkabilityData == null)
        {
            return;
        }

        Event currentEvent = Event.current;
        if (currentEvent.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        }

        if (TryPickCell(painter, currentEvent.mousePosition, out Vector2Int hoverCell))
        {
            DrawHoverCell(painter, hoverCell, !currentEvent.shift);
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

        if (!TryPickCell(painter, currentEvent.mousePosition, out Vector2Int cell))
        {
            return;
        }

        bool shouldBlock = !currentEvent.shift;
        MapWalkabilityData data = painter.WalkabilityData;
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

    private static bool TryPickCell(MapWalkabilityPainter painter, Vector2 guiPosition, out Vector2Int cell)
    {
        cell = default;
        if (!MapWalkabilityEditorUtility.TryGetMouseWorldPosition(guiPosition, out Vector2 worldPoint))
        {
            return false;
        }

        return painter.TryPickCellFromWorld(worldPoint, out cell);
    }

    private static void DrawHoverCell(MapWalkabilityPainter painter, Vector2Int cell, bool willBlock)
    {
        DiamondGridSystem grid = painter.ResolveGrid();
        if (grid == null)
        {
            return;
        }

        Vector3 origin = MapGridUtility.GetGridWorldOrigin(painter.transform);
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

    private static void SelectGridGizmo(MapWalkabilityPainter painter, string gizmoName)
    {
        Transform gridRoot = painter.transform.parent;
        if (gridRoot == null)
        {
            gridRoot = MapGridGizmoEditorUtility.EnsureMapGridRoot();
        }

        MapGridGizmoEditorUtility.EnsureMapGridGizmos(gridRoot);
        Transform gizmoTransform = gridRoot.Find(gizmoName);
        if (gizmoTransform != null)
        {
            Selection.activeGameObject = gizmoTransform.gameObject;
            EditorGUIUtility.PingObject(gizmoTransform.gameObject);
        }
    }

    private static void ClearAllBlocked(MapWalkabilityPainter painter)
    {
        if (painter.WalkabilityData == null)
        {
            return;
        }

        Undo.RecordObject(painter.WalkabilityData, "Clear Walkability");
        painter.WalkabilityData.ClearBlockedCells();
        painter.WalkabilityData.RebuildCache();
        EditorUtility.SetDirty(painter.WalkabilityData);
        SceneView.RepaintAll();
    }
}
