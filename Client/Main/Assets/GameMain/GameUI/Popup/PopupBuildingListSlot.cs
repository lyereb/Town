using System;
using cfg.entity.dragon;
using Dragon.Config;
using Dragon.Resource;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 建造列表中的单个建筑。由 <see cref="PopupBuildingList"/> 传入建筑 id。
/// </summary>
public class PopupBuildingListSlot : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private Image _icon;
    [SerializeField] private GameObject _selected;
    [SerializeField] private Button _button;

    private Action<PopupBuildingListSlot> _onClick;

    public int BuildingId { get; private set; }

    private void Awake()
    {
        if (_button == null)
        {
            _button = GetComponent<Button>();
        }
    }

    private void OnDestroy()
    {
        if (_button != null)
        {
            _button.onClick.RemoveListener(OnClick);
        }
    }

    public void Init(int buildingId, Action<PopupBuildingListSlot> onClick)
    {
        BuildingId = buildingId;
        _onClick = onClick;
        SetSelected(false);
        BindClick();
        ApplyConfig(buildingId);
    }

    public void SetSelected(bool selected)
    {
        if (_selected != null)
        {
            _selected.SetActive(selected);
        }
    }

    private void BindClick()
    {
        if (_button == null)
        {
            Debug.LogWarning($"[PopupBuildingListSlot] Button is not assigned. buildingId={BuildingId}");
            return;
        }

        _button.onClick.RemoveListener(OnClick);
        _button.onClick.AddListener(OnClick);
    }

    private void ApplyConfig(int buildingId)
    {
        building config = ConfigManager.Instance.Tables.Tbbuilding.GetOrDefault(buildingId);
        if (config == null)
        {
            Debug.LogWarning($"[PopupBuildingListSlot] Building config is missing. id={buildingId}");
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
            Debug.LogWarning($"[PopupBuildingListSlot] Name text is not assigned. id={buildingId}");
        }

        if (_icon == null)
        {
            Debug.LogWarning($"[PopupBuildingListSlot] Icon is not assigned. id={buildingId}");
            return;
        }

        if (string.IsNullOrEmpty(config.SpriteName))
        {
            Debug.LogWarning($"[PopupBuildingListSlot] Sprite name is empty. id={buildingId}");
            return;
        }

        SpriteLoader.Instance.SetImage(_icon, config.SpriteName);
    }

    private void OnClick()
    {
        _onClick?.Invoke(this);
    }
}
