using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(MapGridRoot))]
public class MapGridRootEditor : Editor
{
    [MenuItem("Tools/Map/Create GridMap Editor", false, 10)]
    private static void CreateGridMapEditor()
    {
        bool isNew = MapGridRoot.FindExisting() == null;
        MapGridRoot gridRoot = MapGridRoot.EnsureInScene();

        if (gridRoot == null)
        {
            return;
        }

        if (isNew)
        {
            Undo.RegisterCreatedObjectUndo(gridRoot.gameObject, "Create GridMap Editor");
        }

        EditorUtility.SetDirty(gridRoot);
        EditorSceneManager.MarkSceneDirty(gridRoot.gameObject.scene);

        if (gridRoot.GridMapEditor != null)
        {
            Selection.activeGameObject = gridRoot.GridMapEditor.gameObject;
            EditorGUIUtility.PingObject(gridRoot.GridMapEditor.gameObject);
        }
        else
        {
            Selection.activeGameObject = gridRoot.gameObject;
            EditorGUIUtility.PingObject(gridRoot.gameObject);
        }

        SceneView.RepaintAll();
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        MapGridRoot gridRoot = (MapGridRoot)target;
        EditorGUILayout.Space();

        if (GUILayout.Button("Ensure Editor Structure"))
        {
            gridRoot.EnsureStructure();
            EditorUtility.SetDirty(gridRoot);
            EditorSceneManager.MarkSceneDirty(gridRoot.gameObject.scene);
            SceneView.RepaintAll();
        }
    }
}
