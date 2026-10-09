using Dragon.Logic;
using TMPro;
using UnityEngine;

/// <summary>
/// 自适应长宽的聊天气泡（TMP）。
/// Prefab 建议层级：
/// ChatBubble (本脚本 + RectTransform + 背景 Image)
///   └─ MessageText (TextMeshProUGUI，中心锚点 + 绝对宽高)
/// </summary>
[ExecuteAlways]
public class UIChatBubble : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform _bubbleRect;
    [SerializeField] private RectTransform _textRect;
    [SerializeField] private TextMeshProUGUI _messageText;

    [Header("Layout")]
    [SerializeField] private float _maxTextWidth = 400f;
    [SerializeField] private Vector2 _textPadding = new Vector2(24f, 16f);
    [SerializeField] private float _minBubbleWidth = 80f;
    [SerializeField] private float _minBubbleHeight = 48f;

    public RectTransform BubbleRect => ResolveBubbleRect();
    public float MaxTextWidth => _maxTextWidth;

    private void Awake()
    {
        EnsureReferences();
        ConfigureTextMesh();
    }

    private void OnValidate()
    {
        EnsureReferences();
        ConfigureTextMesh();
        RefreshLayout();
    }

    /// <summary>
    /// 按气泡外框可用宽度反推文本最大宽度（扣除左右 padding）。
    /// </summary>
    public void SetMaxTextWidthFromBubbleOuterWidth(float bubbleOuterWidth)
    {
        float textMaxWidth = bubbleOuterWidth - _textPadding.x * 2f;
        _maxTextWidth = Mathf.Max(1f, textMaxWidth);
    }

    public void SetMaxTextWidth(float maxTextWidth)
    {
        _maxTextWidth = Mathf.Max(1f, maxTextWidth);
    }

    public void SetMessage(string message)
    {
        EnsureReferences();
        ConfigureTextMesh();

        if (_messageText != null)
        {
            _messageText.text = message ?? string.Empty;
        }

        RefreshLayout();
    }

    public void SetMessage(ChatMessageEventParam message)
    {
        if (message == null)
        {
            SetMessage(string.Empty);
            return;
        }

        SetMessage(message.Content);
    }

    public void RefreshLayout()
    {
        if (_messageText == null)
        {
            return;
        }

        string text = _messageText.text ?? string.Empty;
        _messageText.ForceMeshUpdate();

        float maxWidth = Mathf.Max(1f, _maxTextWidth);
        Vector2 preferred = _messageText.GetPreferredValues(text, maxWidth, 0f);
        float textWidth = Mathf.Clamp(preferred.x, 0f, maxWidth);
        float textHeight = Mathf.Max(preferred.y, _messageText.fontSize);

        RectTransform textRect = ResolveTextRect();
        ApplyRectSize(textRect, textWidth, textHeight);

        float bubbleWidth = Mathf.Max(textWidth + _textPadding.x * 2f, _minBubbleWidth);
        float bubbleHeight = Mathf.Max(textHeight + _textPadding.y * 2f, _minBubbleHeight);
        ApplyRectSize(ResolveBubbleRect(), bubbleWidth, bubbleHeight);
    }

    private void EnsureReferences()
    {
        if (_messageText == null)
        {
            _messageText = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (_textRect == null && _messageText != null)
        {
            _textRect = _messageText.rectTransform;
        }

        if (_bubbleRect == null)
        {
            _bubbleRect = transform as RectTransform;
        }
    }

    private void ConfigureTextMesh()
    {
        if (_messageText == null)
        {
            return;
        }

        _messageText.enableWordWrapping = true;
        _messageText.overflowMode = TextOverflowModes.Overflow;
        _messageText.enableAutoSizing = false;
        _messageText.richText = true;
    }

    private RectTransform ResolveBubbleRect()
    {
        return _bubbleRect != null ? _bubbleRect : transform as RectTransform;
    }

    private RectTransform ResolveTextRect()
    {
        if (_textRect != null)
        {
            return _textRect;
        }

        return _messageText != null ? _messageText.rectTransform : null;
    }

    private static void ApplyRectSize(RectTransform rect, float width, float height)
    {
        if (rect == null)
        {
            return;
        }

        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
    }
}
