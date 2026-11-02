using Dragon.Library;
using UnityEngine;
using UnityEngine.UI;

public class PopupMenuData : PopupBaseData
{
}

/// <summary>
/// 菜单。挂在预制体 popup_menu 根节点上。
/// </summary>
public class PopupMenu : PopupBase<PopupMenuData>
{
    public const string PopupAddress = "popup_menu";

    [SerializeField] private Slider _volumeSlider;

    protected override void OnOpen(PopupMenuData data)
    {
        if (_volumeSlider == null)
        {
            return;
        }

        LocalSettingManager settings = GameCenter.LocalSettingManager;
        float volume = settings != null ? settings.MasterVolume : GlobalDefine.DefaultMasterVolume;
        _volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
        _volumeSlider.SetValueWithoutNotify(volume);
        _volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
    }

    protected override void OnClose()
    {
        if (_volumeSlider != null)
        {
            _volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
        }
    }

    private void OnVolumeChanged(float value)
    {
        if (GameCenter.LocalSettingManager == null)
        {
            return;
        }

        GameCenter.LocalSettingManager.SetMasterVolume(value);
    }
}
