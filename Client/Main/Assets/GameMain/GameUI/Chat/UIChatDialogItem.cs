using System;
using Dragon.Logic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 单条聊天对话项：挂载在对话 Prefab 根节点。
/// </summary>
public class UIChatDialogItem : MonoBehaviour
{
    private const float WidthInset = 100f;

    [Header("References")]
    [SerializeField] private Image _iconImage;
    [SerializeField] private UIChatBubble _chatBubble;

    [Header("Display")]
    [Tooltip("他人消息用户名颜色")]
    [SerializeField] private Color _userNameColor = new Color(0.29f, 0.56f, 0.89f, 1f);
    [Tooltip("本人消息是否显示用户名前缀（大厅开启）")]
    [SerializeField] private bool _showLocalSenderName;
    [Tooltip("本人消息用户名颜色")]
    [SerializeField] private Color _localUserNameColor = new Color(0.2f, 0.75f, 0.35f, 1f);

    public void Init(bool isLocalSender, string userName, string content)
    {
        ApplyParentWidth();
        SyncBubbleMaxTextWidth();
        _chatBubble?.SetMessage(BuildDisplayText(isLocalSender, content));
    }

    /// <summary>
    /// 将对话项宽度拉齐到列表可视区域宽度减 <see cref="WidthInset"/>。
    /// </summary>
    private void ApplyParentWidth()
    {
        RectTransform rect = transform as RectTransform;
        if (rect == null)
        {
            return;
        }

        float referenceWidth = ResolveReferenceWidth(rect);
        if (referenceWidth <= 0f)
        {
            return;
        }

        float targetWidth = Mathf.Max(1f, referenceWidth - WidthInset);
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetWidth);

        // 防止父级 VerticalLayoutGroup（ChildControlWidth）用气泡内容首选宽覆盖
        LayoutElement layoutElement = GetComponent<LayoutElement>();
        if (layoutElement == null)
        {
            layoutElement = gameObject.AddComponent<LayoutElement>();
        }

        layoutElement.minWidth = -1f;
        layoutElement.preferredWidth = targetWidth;
        layoutElement.flexibleWidth = 0f;
    }

    /// <summary>
    /// 优先取 ScrollRect.Viewport 宽度（Lobby Content 可能尚未按拉伸算出正确宽度）。
    /// </summary>
    private static float ResolveReferenceWidth(RectTransform itemRect)
    {
        ScrollRect scrollRect = itemRect.GetComponentInParent<ScrollRect>();
        if (scrollRect != null)
        {
            RectTransform viewport = scrollRect.viewport != null
                ? scrollRect.viewport
                : scrollRect.transform as RectTransform;
            if (viewport != null && viewport.rect.width > 0f)
            {
                return viewport.rect.width;
            }
        }

        RectTransform parentRect = itemRect.parent as RectTransform;
        if (parentRect != null && parentRect.rect.width > 0f)
        {
            return parentRect.rect.width;
        }

        return 0f;
    }

    private void SyncBubbleMaxTextWidth()
    {
        if (_chatBubble == null)
        {
            return;
        }

        RectTransform rect = transform as RectTransform;
        if (rect == null || rect.rect.width <= 0f)
        {
            return;
        }

        float reservedWidth = 0f;
        if (_iconImage != null)
        {
            reservedWidth += _iconImage.rectTransform.rect.width;
        }

        HorizontalLayoutGroup layoutGroup = GetComponent<HorizontalLayoutGroup>();
        if (layoutGroup != null)
        {
            reservedWidth += layoutGroup.spacing + layoutGroup.padding.horizontal;
        }

        float availableBubbleWidth = Mathf.Max(1f, rect.rect.width - reservedWidth);
        _chatBubble.SetMaxTextWidthFromBubbleOuterWidth(availableBubbleWidth);
    }

    /// <summary>
    /// 从「用户名{分隔符}正文」解析并着色；无分隔符时原样展示（兼容旧消息）。
    /// </summary>
    private string BuildDisplayText(bool isLocalSender, string content)
    {
        string message = content ?? string.Empty;
        if (!TrySplitDisplayContent(message, out string displayName, out string body))
        {
            return message;
        }

        if (isLocalSender && !_showLocalSenderName)
        {
            return body;
        }

        Color nameColor = isLocalSender ? _localUserNameColor : _userNameColor;
        string safeUserName = EscapeRichText(displayName);
        string colorTag = ColorUtility.ToHtmlStringRGB(nameColor);
        return $"<color=#{colorTag}><noparse>{safeUserName}</noparse></color>{ChatRoomManager.ChatDisplayNameSeparator}{body}";
    }

    private static bool TrySplitDisplayContent(string content, out string displayName, out string body)
    {
        displayName = null;
        body = null;
        if (string.IsNullOrEmpty(content))
        {
            return false;
        }

        int separatorIndex = content.IndexOf(ChatRoomManager.ChatDisplayNameSeparator, StringComparison.Ordinal);
        if (separatorIndex <= 0)
        {
            return false;
        }

        displayName = content.Substring(0, separatorIndex);
        body = content.Substring(separatorIndex + ChatRoomManager.ChatDisplayNameSeparator.Length);
        return true;
    }

    private static string EscapeRichText(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "未知";
        }

        return value.Replace("<", string.Empty).Replace(">", string.Empty);
    }
}
