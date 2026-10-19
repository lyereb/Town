using cfg.entity.dragon;
using Dragon.Config;
using Dragon.Resource;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PopupBuildingDetailData : PopupBaseData
{
    public int buildingId;
}

/// <summary>
/// 建筑详情。挂在预制体 popup_buildling_detail 根节点上。
/// </summary>
public class PopupBuildingDetail : PopupBase<PopupBuildingDetailData>
{
    public const string PopupAddress = "popup_buildling_detail";

    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private Image _icon;

    public int BuildingId { get; private set; }

    protected override void OnOpen(PopupBuildingDetailData data)
    {
        int buildingId = data != null ? data.buildingId : 0;
        BuildingId = buildingId;
        ApplyConfig(buildingId);
    }

    private void ApplyConfig(int buildingId)
    {
        building config = ConfigManager.Instance.Tables.Tbbuilding.GetOrDefault(buildingId);
        if (config == null)
        {
            Debug.LogWarning($"[PopupBuildingDetail] Building config is missing. id={buildingId}");
            if (_nameText != null)
            {
                _nameText.text = string.Empty;
            }

            return;
        }

        if (_nameText != null)
        {
            _nameText.text = config.DisplayName;
        }
        else
        {
            Debug.LogWarning($"[PopupBuildingDetail] Name text is not assigned. id={buildingId}");
        }

        if (_icon == null)
        {
            Debug.LogWarning($"[PopupBuildingDetail] Icon is not assigned. id={buildingId}");
            return;
        }

        if (string.IsNullOrEmpty(config.SpriteName))
        {
            Debug.LogWarning($"[PopupBuildingDetail] Sprite name is empty. id={buildingId}");
            return;
        }

        SpriteLoader.Instance.SetImage(_icon, config.SpriteName);
    }
}
