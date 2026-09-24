using Dragon.Logic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(HomeAreaHandler))]
public class HomeAreaHandlerEditor : Editor
{
    private SerializedProperty _gridXProp;
    private SerializedProperty _gridYProp;
    private SerializedProperty _paintBlockedCellsProp;

    private void OnEnable()
    {
        _gridXProp = serializedObject.FindProperty("_gridX");
        _gridYProp = serializedObject.FindProperty("_gridY");
        _paintBlockedCellsProp = serializedObject.FindProperty("_paintBlockedCells");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "_blockedLocalCells", "_paintBlockedCells");

        HomeAreaHandler handler = (HomeAreaHandler)target;
        EditorGUILayout.LabelField("Blocked Cells", handler.BlockedLocalCells.Count.ToString());
        EditorGUILayout.PropertyField(_paintBlockedCellsProp, new GUIContent("Paint Blocked Cells"));
        if (_paintBlockedCellsProp.boolValue)
        {
            EditorGUILayout.HelpBox(
                "在 Scene 视图中，只能涂这块占地里面的格子：\n" +
                "• 左键点击/拖拽：标记阻挡\n" +
                "• Shift + 左键：擦除\n" +
                "• 需保持当前对象选中",
                MessageType.None);
        }

        if (GUILayout.Button("清空家园阻挡"))
        {
            Undo.RecordObject(handler, "Clear Home Area Blocked Cells");
            handler.ClearBlockedLocalCells();
            EditorUtility.SetDirty(handler);
            SceneView.RepaintAll();
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void OnSceneGUI()
    {
        HomeAreaHandler handler = (HomeAreaHandler)target;
        if (!handler.PaintBlockedCells)
        {
            return;
        }

        Event currentEvent = Event.current;
        if (currentEvent.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        }

        GridMapEditor mapEditor = FindObjectOfType<GridMapEditor>();
        DiamondGridSystem grid = mapEditor != null ? mapEditor.ResolveGridForEditor() : null;
        if (grid == null)
        {
            return;
        }

        if (TryPickLocalCell(handler, grid, currentEvent.mousePosition, out Vector2Int hoverCell))
        {
            DrawHoverCell(mapEditor, grid, handler, hoverCell, !currentEvent.shift);
        }

        if (currentEvent.alt)
        {
            return;
        }

        if (currentEvent.type != EventType.MouseDown && currentEvent.type != EventType.MouseDrag)
        {
            return;
        }

        if (currentEvent.button != 0)
        {
            return;
        }

        if (!TryPickLocalCell(handler, grid, currentEvent.mousePosition, out Vector2Int localCell))
        {
            return;
        }

        bool shouldBlock = !currentEvent.shift;
        if (handler.IsLocalCellBlocked(localCell) == shouldBlock)
        {
            currentEvent.Use();
            return;
        }

        Undo.RecordObject(handler, shouldBlock ? "Paint Home Area Blocked Cell" : "Erase Home Area Blocked Cell");
        handler.SetLocalCellBlocked(localCell, shouldBlock);
        EditorUtility.SetDirty(handler);
        currentEvent.Use();
        SceneView.RepaintAll();
    }

    private static bool TryPickLocalCell(
        HomeAreaHandler handler,
        DiamondGridSystem grid,
        Vector2 guiPosition,
        out Vector2Int localCell)
    {
        localCell = default;
        if (!MapWalkabilityEditorUtility.TryGetMouseWorldPosition(guiPosition, out Vector2 worldPoint))
        {
            return false;
        }

        return handler.TryGetLocalCell(grid, worldPoint, out localCell);
    }

    private static void DrawHoverCell(
        GridMapEditor mapEditor,
        DiamondGridSystem grid,
        HomeAreaHandler handler,
        Vector2Int localCell,
        bool willBlock)
    {
        Vector3 origin = MapGridUtility.GetGridWorldOrigin(mapEditor.transform);
        Vector2 footprintLocal = handler.FootprintLogicPosition - origin;
        Vector2Int anchor = grid.GetAnchorFromWorld(footprintLocal, handler.GridX, handler.GridY);
        Vector2Int worldCell = anchor + localCell;
        Vector2[] corners = new Vector2[4];
        grid.GetCellCorners(worldCell.x, worldCell.y, corners);

        Vector3 top = origin + (Vector3)corners[0];
        Vector3 right = origin + (Vector3)corners[1];
        Vector3 bottom = origin + (Vector3)corners[2];
        Vector3 left = origin + (Vector3)corners[3];

        Color fillColor = willBlock
            ? new Color(1f, 0.25f, 0.2f, 0.28f)
            : new Color(0.2f, 0.9f, 1f, 0.22f);
        Color wireColor = willBlock
            ? new Color(1f, 0.35f, 0.25f, 0.95f)
            : new Color(0.2f, 0.9f, 1f, 0.95f);

        Handles.color = fillColor;
        Handles.DrawAAConvexPolygon(top, right, bottom, left);
        Handles.color = wireColor;
        Handles.DrawLine(top, right);
        Handles.DrawLine(right, bottom);
        Handles.DrawLine(bottom, left);
        Handles.DrawLine(left, top);
    }
}
