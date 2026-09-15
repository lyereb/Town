using UnityEngine;
using cfg.dragon;

public class MapData
{
    public map RawConfig { get; private set; }

    public int SceneId { get; private set; }
    public string SceneName { get; private set; }
    public float MapMinX { get; private set; }
    public float MapMaxX { get; private set; }
    public float MapMinY { get; private set; }
    public float MapMaxY { get; private set; }

    public void Initialize(map mapConfig)
    {
        RawConfig = mapConfig;
        SceneId = mapConfig.Id;
        SceneName = mapConfig.SceneName;
        MapMinX = Mathf.Min(mapConfig.MapBoundX.X, mapConfig.MapBoundX.Y);
        MapMaxX = Mathf.Max(mapConfig.MapBoundX.X, mapConfig.MapBoundX.Y);
        MapMinY = Mathf.Min(mapConfig.MapBoundY.X, mapConfig.MapBoundY.Y);
        MapMaxY = Mathf.Max(mapConfig.MapBoundY.X, mapConfig.MapBoundY.Y);
    }
}
