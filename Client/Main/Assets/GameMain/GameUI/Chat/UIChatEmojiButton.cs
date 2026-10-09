using System;
using cfg.dragon;
using Dragon.Config;
using Dragon.Resource;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 聊天表情按钮：按配置表加载图标，点击后回调发送绑定的 emojiId。
/// </summary>
public class UIChatEmojiButton : MonoBehaviour
{
    [SerializeField] private int _emojiId;
    [SerializeField] private Button _button;
    [SerializeField] private Image _iconImage;

    private Action<int> _onSendEmoji;
    private bool _bound;

    private void Awake()
    {
        if (_button == null)
        {
            _button = GetComponent<Button>();
        }

        if (_iconImage == null)
        {
            Transform iconTransform = transform.Find("Icon");
            if (iconTransform != null)
            {
                _iconImage = iconTransform.GetComponent<Image>();
            }
        }
    }

    private void OnEnable()
    {
        RefreshIcon();
    }

    public void Bind(Action<int> onSendEmoji)
    {
        if (_bound)
        {
            return;
        }

        _onSendEmoji = onSendEmoji;
        if (_button == null)
        {
            _button = GetComponent<Button>();
        }

        if (_button == null)
        {
            Debug.LogWarning("[UIChatEmojiButton] Button is not assigned.");
            return;
        }

        _button.onClick.AddListener(OnClick);
        _bound = true;
    }

    public void Unbind()
    {
        if (!_bound || _button == null)
        {
            _bound = false;
            _onSendEmoji = null;
            return;
        }

        _button.onClick.RemoveListener(OnClick);
        _bound = false;
        _onSendEmoji = null;
    }

    private void RefreshIcon()
    {
        if (_iconImage == null || _emojiId <= 0)
        {
            return;
        }

        emoji config = ConfigManager.Instance?.Tables?.Tbemoji?.GetOrDefault(_emojiId);
        if (config == null || string.IsNullOrEmpty(config.Addr))
        {
            Debug.LogWarning($"[UIChatEmojiButton] Emoji config not found, emojiId={_emojiId}.");
            return;
        }

        SpriteLoader.Instance.SetImage(_iconImage, config.Addr);
    }

    private void OnClick()
    {
        if (_emojiId <= 0)
        {
            Debug.LogWarning("[UIChatEmojiButton] Emoji id is invalid.");
            return;
        }

        _onSendEmoji?.Invoke(_emojiId);
    }

    private void OnDestroy()
    {
        Unbind();
    }
}
