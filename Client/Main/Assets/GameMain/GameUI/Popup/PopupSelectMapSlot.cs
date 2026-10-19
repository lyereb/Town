using System;
using cfg.dragon;
using Dragon.Config;
using Dragon.Resource;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 选图列表中的单张地图。由 <see cref="PopupSelectMap"/> 传入地图 id。
/// </summary>
public class PopupSelectMapSlot : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private Image _icon;
    [SerializeField] private GameObject _selected;
    [SerializeField] private Button _button;

    private Action<PopupSelectMapSlot> _onClick;

    public int MapId { get; private set; }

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

    public void Init(int mapId, Action<PopupSelectMapSlot> onClick)
    {
        MapId = mapId;
        _onClick = onClick;
        SetSelected(false);
        BindClick();
        ApplyConfig(mapId);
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
            Debug.LogWarning($"[PopupSelectMapSlot] Button is not assigned. mapId={MapId}");
            return;
        }

        _button.onClick.RemoveListener(OnClick);
        _button.onClick.AddListener(OnClick);
    }

    private void ApplyConfig(int mapId)
    {
        map config = ConfigManager.Instance.Tables.Tbmap.GetOrDefault(mapId);
        if (config == null)
        {
            Debug.LogWarning($"[PopupSelectMapSlot] Map config is missing. id={mapId}");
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
            Debug.LogWarning($"[PopupSelectMapSlot] Name text is not assigned. id={mapId}");
        }

        if (_icon == null)
        {
            Debug.LogWarning($"[PopupSelectMapSlot] Icon is not assigned. id={mapId}");
            return;
        }

        if (string.IsNullOrEmpty(config.SpriteName))
        {
            Debug.LogWarning($"[PopupSelectMapSlot] Sprite name is empty. id={mapId}");
            return;
        }

        SpriteLoader.Instance.SetImage(_icon, config.SpriteName);
    }

    private void OnClick()
    {
        _onClick?.Invoke(this);
    }
}
