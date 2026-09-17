using cfg.dragon;
using SimpleJSON;
using UnityEditor;
using UnityEngine;

public static class MapWalkabilityEditorUtility
{
    private const string MapConfigPath = "Assets/AddressableAssets/Configs/dragon_tbmap.json";

    [InitializeOnLoadMethod]
    private static void RegisterEditorBridge()
    {
        GridMapEditorBridge.LoadMapConfig = CreateMapData;
    }

    public static void RefreshMapGridGizmos()
    {
        AssetDatabase.ImportAsset(MapConfigPath, ImportAssetOptions.ForceUpdate);

        GridMapEditor[] editors = UnityEngine.Object.FindObjectsOfType<GridMapEditor>(true);
        for (int i = 0; i < editors.Length; i++)
        {
            editors[i]?.InvalidateEditorGridCache();
        }

        SceneView.RepaintAll();
    }

    public static MapData CreateMapData(int mapConfigId)
    {
        map mapConfig = LoadMapConfig(mapConfigId);
        if (mapConfig == null)
        {
            return null;
        }

        MapData mapData = new MapData();
        mapData.Initialize(mapConfig);
        return mapData;
    }

    public static map LoadMapConfig(int mapConfigId)
    {
        TextAsset jsonAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(MapConfigPath);
        if (jsonAsset == null)
        {
            Debug.LogError($"[MapWalkability] Missing map config: {MapConfigPath}");
            return null;
        }

        JSONNode root = JSON.Parse(jsonAsset.text);
        if (root == null || !root.IsArray)
        {
            Debug.LogError("[MapWalkability] Invalid map config json.");
            return null;
        }

        foreach (JSONNode node in root.Children)
        {
            map mapConfig = map.Deserializemap(node);
            if (mapConfig.Id == mapConfigId)
            {
                return mapConfig;
            }
        }

        Debug.LogError($"[MapWalkability] Map config not found, id={mapConfigId}");
        return null;
    }

    public static MapWalkabilityData CreateWalkabilityAsset(GridMapEditor editor, string assetName = null)
    {
        const string root = "Assets/AddressableAssets/Data";
        const string directory = root + "/MapWalkability";
        if (!AssetDatabase.IsValidFolder(root))
        {
            AssetDatabase.CreateFolder("Assets/AddressableAssets", "Data");
        }

        if (!AssetDatabase.IsValidFolder(directory))
        {
            AssetDatabase.CreateFolder(root, "MapWalkability");
        }

        string fileName = string.IsNullOrEmpty(assetName)
            ? $"MapWalkability_{editor.MapConfigId}.asset"
            : assetName;
        string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{directory}/{fileName}");

        MapWalkabilityData data = ScriptableObject.CreateInstance<MapWalkabilityData>();
        data.SetMapConfigId(editor.MapConfigId);
        AssetDatabase.CreateAsset(data, assetPath);
        AssetDatabase.SaveAssets();
        return data;
    }

    public static bool TryGetMouseWorldPosition(Vector2 guiPosition, out Vector2 worldPosition)
    {
        worldPosition = default;
        SceneView sceneView = SceneView.lastActiveSceneView;
        if (sceneView == null || sceneView.camera == null)
        {
            return false;
        }

        Ray ray = HandleUtility.GUIPointToWorldRay(guiPosition);
        if (sceneView.in2DMode)
        {
            worldPosition = new Vector2(ray.origin.x, ray.origin.y);
            return true;
        }

        if (Mathf.Abs(ray.direction.z) > 0.0001f)
        {
            float enter = -ray.origin.z / ray.direction.z;
            Vector3 hit = ray.GetPoint(enter);
            worldPosition = new Vector2(hit.x, hit.y);
            return true;
        }

        worldPosition = new Vector2(ray.origin.x, ray.origin.y);
        return true;
    }
}
