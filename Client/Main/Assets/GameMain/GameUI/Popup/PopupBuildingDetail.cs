using cfg.entity.dragon;
using Cysharp.Threading.Tasks;
using Dragon.Config;
using Dragon.Resource;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PopupBuildingDetailData : PopupBaseData
{
    public int buildingId;
    public Building building;
}

/// <summary>
/// 建筑详情。挂在预制体 popup_buildling_detail 根节点上。
/// </summary>
public class PopupBuildingDetail : PopupBase<PopupBuildingDetailData>
{
    public const string PopupAddress = "popup_buildling_detail";

    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _levelText;
    [SerializeField] private Image _icon;

    public int BuildingId { get; private set; }

    private Building _building;

    protected override void OnOpen(PopupBuildingDetailData data)
    {
        _building = data?.building;
        int buildingId = data != null ? data.buildingId : 0;
        BuildingId = buildingId;
        ApplyConfig(buildingId);
        ApplyLevel();
    }

    public void OnUpgrade()
    {
        UpgradeAsync().Forget();
    }

    private async UniTaskVoid UpgradeAsync()
    {
        if (_building?.Data?.Config == null)
        {
            Debug.LogWarning("[PopupBuildingDetail] Upgrade ignored, building is missing.");
            return;
        }

        if (_building.Data.IsUpgrading || _building.IsCurrentState(EntityStateCode.BuildingConstructing))
        {
            Debug.LogWarning($"[PopupBuildingDetail] Upgrade ignored, building is constructing. id={BuildingId}");
            return;
        }

        if (_building.Data.Level >= _building.Data.Config.MaxLevel)
        {
            Debug.LogWarning($"[PopupBuildingDetail] Upgrade ignored, building is max level. id={BuildingId}");
            return;
        }

        _building.Data.IsUpgrading = true;
        float remaining = Mathf.Max(0f, await BuildingConstruction.RequestConstructRemainingTime(BuildingId));
        _building.BeginUpgrade(remaining);
        Close();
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

    private void ApplyLevel()
    {
        if (_levelText == null)
        {
            Debug.LogWarning($"[PopupBuildingDetail] Level text is not assigned. id={BuildingId}");
            return;
        }

        int level = _building?.Data != null ? _building.Data.Level : 0;
        _levelText.text = level > 0 ? $"等级{level}" : string.Empty;
    }
}
