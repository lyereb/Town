public static class GlobalDefine
{
    public const string MainMenuSceneName = "MainMenu";


    /// <summary>总音量默认倍率（0~1），乘在 BGM / 环境音 / 音效之上。</summary>
    public const float DefaultMasterVolume = 1f;
    /// <summary>BGM 默认主音量（0~1）。</summary>
    public const float DefaultBgmVolume = 0.25f;
    /// <summary>环境音默认主音量（0~1）。</summary>
    public const float DefaultAmbientVolume = 0.6f;
    /// <summary>音效默认主音量（0~1）。</summary>
    public const float DefaultSfxVolume = 1f;

    /// <summary>BGM/环境音默认淡入时长（秒）。</summary>
    public const float DefaultMusicFadeInDuration = 2.5f;
    /// <summary>BGM/环境音默认淡出时长（秒）。</summary>
    public const float DefaultMusicFadeOutDuration = 2.5f;
}

public enum DamageType
{
    Physical,
    Dragon,
    Fire,
    Frost,
    Lightning,
}