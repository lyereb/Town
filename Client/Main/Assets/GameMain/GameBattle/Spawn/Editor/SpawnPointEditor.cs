using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SpawnPoint))]
public class SpawnPointEditor : Editor
{
    private SerializedProperty _entityTypeProp;
    private SerializedProperty _characterTypeProp;
    private SerializedProperty _interactableTypeProp;
    private SerializedProperty _configIdProp;
    private SerializedProperty _sortOrderProp;

    private void OnEnable()
    {
        _entityTypeProp = serializedObject.FindProperty("_entityType");
        _characterTypeProp = serializedObject.FindProperty("_characterType");
        _interactableTypeProp = serializedObject.FindProperty("_interactableType");
        _configIdProp = serializedObject.FindProperty("_configId");
        _sortOrderProp = serializedObject.FindProperty("_sortOrder");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(_entityTypeProp);

        EntityType entityType = (EntityType)_entityTypeProp.enumValueIndex;
        if (entityType == EntityType.Character)
        {
            EditorGUILayout.PropertyField(_characterTypeProp);
            CharacterType characterType = (CharacterType)_characterTypeProp.enumValueIndex;
            if (characterType == CharacterType.Player
                || characterType == CharacterType.Npc)
            {
                EditorGUILayout.PropertyField(_sortOrderProp);
            }
        }
        else if (entityType == EntityType.Interactable)
        {
            EditorGUILayout.PropertyField(_interactableTypeProp);
        }

        EditorGUILayout.PropertyField(_configIdProp);

        serializedObject.ApplyModifiedProperties();

        SpawnPoint spawnPoint = (SpawnPoint)target;
        if (SpawnPointConfigEditorUtility.TryGetPrefabName(spawnPoint, out string prefabName))
        {
            EditorGUILayout.HelpBox($"Prefab: {prefabName}", MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox(
                $"未找到配置: {SpawnPointConfigEditorUtility.DescribeConfigTarget(spawnPoint)}",
                MessageType.Warning);
        }

        SpawnPointLabelEditorUtility.RefreshSpawnPointLabel(spawnPoint);
    }
}
