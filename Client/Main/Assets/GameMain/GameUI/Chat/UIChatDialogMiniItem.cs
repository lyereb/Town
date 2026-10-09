using System;
using Dragon.Logic;
using TMPro;
using UnityEngine;

/// <summary>
/// 战斗 HUD 迷你聊天项：身份色前缀 + 去用户名后的正文（最长 9 字）。
/// </summary>
public class UIChatDialogMiniItem : MonoBehaviour
{
    private const int MaxBodyCharCount = 9;
    private const string TruncationSuffix = "..";

    [SerializeField] private TextMeshProUGUI _messageText;

    public void Init(bool isLocalSender, string userName, string content)
    {
        if (_messageText == null)
        {
            Debug.LogWarning("[UIChatDialogMiniItem] Message text is not assigned.");
            return;
        }

        string body = ExtractMessageBody(content);
        body = TruncateBody(body, MaxBodyCharCount);
        _messageText.richText = true;
        _messageText.text = body;
    }

    /// <summary>
    /// 从「用户名：正文」解析正文；无分隔符时整段视为正文。
    /// </summary>
    private static string ExtractMessageBody(string content)
    {
        string message = content ?? string.Empty;
        if (!TrySplitDisplayContent(message, out _, out string body))
        {
            return message;
        }

        return body ?? string.Empty;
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

    private static string TruncateBody(string body, int maxCharCount)
    {
        if (string.IsNullOrEmpty(body) || body.Length <= maxCharCount)
        {
            return body ?? string.Empty;
        }

        return body.Substring(0, maxCharCount) + TruncationSuffix;
    }
}
