using System;

/// <summary>
/// 供 Editor 刷新 SpawnPoint 场景标签，避免 SpawnPoint 直接依赖 UnityEditor。
/// </summary>
public static class SpawnPointEditorBridge
{
    public static Action<SpawnPoint> RequestRefreshLabel { get; set; }

    public static Action<HomeAreaSpawnPoint> RequestRefreshHomeAreaLabel { get; set; }
}
