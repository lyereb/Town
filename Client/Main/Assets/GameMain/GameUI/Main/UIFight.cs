using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Dragon.GameUI;
using Dragon.Library;
using Dragon.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIFightData : UIBaseData
{
}

public class UIFight : UIBase<UIFightData>
{
    public const string UIAddress = "main_fight";

    private const int MaxMiniMessageCount = 2;

    [SerializeField] private UIChatRoom _chatRoomPanel;
    [SerializeField] private GameObject _showChatRoomButton;
    [SerializeField] private GameObject _chatUnreadBadgeRoot;
    [SerializeField] private TextMeshProUGUI _chatUnreadBadgeText;

    [Header("Chat Mini Preview")]
    [SerializeField] private Transform _messageMiniContainer;
    [SerializeField] private UIChatDialogMiniItem _messageMiniPrefab;

    [Header("Emoji")]
    [SerializeField] private GameObject _emojiPanel;
    [SerializeField] private Image _emojiToggleButtonImage;
    [SerializeField] private Color _emojiToggleActiveColor = new Color(0.35f, 0.65f, 1f, 1f);

    [Header("滚动列表")]
    [SerializeField] private ScrollRect _scrollRect;

    private int _chatUnreadCount;
    private bool _chatEventsRegistered;
    private readonly List<UIChatDialogMiniItem> _miniDialogItems = new List<UIChatDialogMiniItem>();
    private bool _emojiButtonsBound;
    private bool _emojiClosing;
    private bool _emojiToggleDefaultColorCached;
    private Color _emojiToggleDefaultColor;
    private UIDisplayEffect _emojiDisplayEffect;

    protected override void Init(UIFightData data)
    {
        TouchSwipeMoveInput swipeMoveInput = TouchSwipeMoveInput.Create(transform);
        TouchPinchZoomInput.Create(transform, swipeMoveInput);
        RegisterChatEvents();
        EnsureEmojiSetup();
        ClearMiniMessageList();
        if (_chatRoomPanel != null)
        {
            _chatRoomPanel.SetVisibilityTransitionCompletedHandler(OnChatRoomVisibilityTransitionCompleted);
            _chatRoomPanel.Init(startVisible: false);
        }

        RefreshChatUnreadBadge();
        RefreshShowChatRoomButton();
    }

    protected override void Show(UIFightData data)
    {
        Debug.Log("[UIFight] Show");
        RegisterChatEvents();
        EnsureEmojiSetup();
        if (_chatRoomPanel != null)
        {
            _chatRoomPanel.Show(startVisible: false);
        }

        ApplyDefaultChatRoomVisibility();
        RefreshChatUnreadBadge();
        RefreshShowChatRoomButton();
    }

    public override void Hide()
    {
        Debug.Log("[UIFight] Hide");
        HideEmojiPanel(animated: false);
        UnbindEmojiButtons();
        if (_chatRoomPanel != null)
        {
            _chatRoomPanel.Hide();
        }

        UnregisterChatEvents();
    }

    /// <summary>
    /// 显示聊天模块（绑定外部「显示聊天」按钮 OnClick）。
    /// </summary>
    public void OnShowChatRoomButtonClick()
    {
        if (_chatRoomPanel == null)
        {
            Debug.LogWarning("[UIFight] OnShowChatRoomButtonClick ignored, chat room panel is not assigned.");
            return;
        }

        ClearChatUnreadBadge();
        SetShowChatRoomButtonVisible(false);
        _chatRoomPanel.OnShowChatRoom();
    }

    /// <summary>
    /// 打开菜单（绑定菜单按钮 OnClick）。
    /// </summary>
    public void OnOpenMenu()
    {
        if (GameCenter.PopupManager == null)
        {
            Debug.LogWarning("[UIFight] OnOpenMenu ignored, PopupManager is null.");
            return;
        }

        GameCenter.PopupManager.OpenPopup(PopupMenu.PopupAddress, new PopupMenuData());
    }

    /// <summary>
    /// 打开自定义建造界面（绑定按钮 OnClick）。从 main_fight 切到 main_custom。
    /// </summary>
    public void OnOpenCustomBuild()
    {
        OpenCustomBuildAsync().Forget();
    }

    private async UniTaskVoid OpenCustomBuildAsync()
    {
        await GameUIManager.Instance.OpenMainUI<UICustom, UICustomData>(UICustom.UIAddress, new UICustomData());
    }

    /// <summary>
    /// 打开出行界面（绑定按钮 OnClick）。从 main_fight 切到 main_voyage。
    /// </summary>
    public void OnOpenVoyage()
    {
        OpenVoyageAsync().Forget();
    }

    private async UniTaskVoid OpenVoyageAsync()
    {
        await GameUIManager.Instance.OpenMainUI<UIVoyage, UIVoyageData>(UIVoyage.UIAddress, new UIVoyageData());
    }

    /// <summary>
    /// 打开/关闭表情框（绑定 ShowEmoji 按钮 OnClick）。
    /// </summary>
    public void OnEmoji()
    {
        if (_emojiPanel == null)
        {
            Debug.LogWarning("[UIFight] OnEmoji ignored, emoji panel is not assigned.");
            return;
        }

        if (_emojiPanel.activeSelf && !_emojiClosing)
        {
            HideEmojiPanel(animated: true);
            return;
        }

        if (!_emojiPanel.activeSelf)
        {
            ShowEmojiPanel();
        }
    }

    /// <summary>
    /// 发送表情（由表情按钮调用）。
    /// </summary>
    public void SendEmoji(int emojiId)
    {
        if (GameCenter.ChatRoomManager == null)
        {
            Debug.LogWarning("[UIFight] SendEmoji ignored, ChatRoomManager is null.");
            return;
        }

        GameCenter.ChatRoomManager.SendEmoji(emojiId);
    }

    /// <summary>
    /// 关闭表情框（绑定透明遮罩 Button OnClick）。
    /// </summary>
    public void OnCloseEmoji()
    {
        HideEmojiPanel(animated: true);
    }

    private void EnsureEmojiSetup()
    {
        if (_emojiPanel == null)
        {
            return;
        }

        _emojiDisplayEffect = _emojiPanel.GetComponent<UIDisplayEffect>();
        HideEmojiPanel(animated: false);
        BindEmojiButtons();
    }

    private void BindEmojiButtons()
    {
        if (_emojiPanel == null || _emojiButtonsBound)
        {
            return;
        }

        _emojiButtonsBound = true;

        UIChatEmojiButton[] buttons = _emojiPanel.GetComponentsInChildren<UIChatEmojiButton>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i]?.Bind(SendEmoji);
        }
    }

    private void UnbindEmojiButtons()
    {
        UIChatEmojiButton[] buttons = _emojiPanel != null
            ? _emojiPanel.GetComponentsInChildren<UIChatEmojiButton>(true)
            : System.Array.Empty<UIChatEmojiButton>();
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i]?.Unbind();
        }

        _emojiButtonsBound = false;
    }

    private void ShowEmojiPanel()
    {
        if (_emojiPanel == null)
        {
            return;
        }

        _emojiClosing = false;
        _emojiPanel.SetActive(true);
        RefreshEmojiToggleButtonVisual();
        ResetEmojiScrollToTopAsync().Forget();
    }

    private async UniTaskVoid ResetEmojiScrollToTopAsync()
    {
        if (_scrollRect == null)
        {
            return;
        }

        _scrollRect.enabled = false;
        ApplyEmojiScrollToTop();

        await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
        ApplyEmojiScrollToTop();

        const int ScaleInWaitMs = 300;
        await UniTask.Delay(ScaleInWaitMs, ignoreTimeScale: true);
        ApplyEmojiScrollToTop();

        _scrollRect.enabled = true;
        ApplyEmojiScrollToTop();
    }

    private void ApplyEmojiScrollToTop()
    {
        if (_scrollRect == null)
        {
            return;
        }

        RectTransform content = _scrollRect.content;
        if (content != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        }

        Canvas.ForceUpdateCanvases();
        _scrollRect.StopMovement();

        if (content != null)
        {
            Vector2 pos = content.anchoredPosition;
            pos.y = -content.rect.height * (1f - content.pivot.y);
            content.anchoredPosition = pos;
        }

        _scrollRect.verticalNormalizedPosition = 1f;
    }

    private void HideEmojiPanel(bool animated)
    {
        if (_emojiPanel == null || !_emojiPanel.activeSelf)
        {
            _emojiClosing = false;
            RefreshEmojiToggleButtonVisual();
            return;
        }

        if (!animated
            || _emojiDisplayEffect == null
            || !_emojiDisplayEffect.HasExitEffect)
        {
            _emojiPanel.SetActive(false);
            _emojiClosing = false;
            RefreshEmojiToggleButtonVisual();
            return;
        }

        _emojiClosing = true;
        RefreshEmojiToggleButtonVisual();
        _emojiDisplayEffect.PlayExit(() =>
        {
            _emojiClosing = false;
            if (_emojiPanel != null)
            {
                _emojiPanel.SetActive(false);
            }

            RefreshEmojiToggleButtonVisual();
        });
    }

    private void EnsureEmojiToggleButtonBaseline()
    {
        if (_emojiToggleDefaultColorCached || _emojiToggleButtonImage == null)
        {
            return;
        }

        _emojiToggleDefaultColor = _emojiToggleButtonImage.color;
        _emojiToggleDefaultColorCached = true;
    }

    private void RefreshEmojiToggleButtonVisual()
    {
        if (_emojiToggleButtonImage == null)
        {
            return;
        }

        EnsureEmojiToggleButtonBaseline();
        bool isOpen = _emojiPanel != null
            && (_emojiPanel.activeSelf || _emojiClosing);
        _emojiToggleButtonImage.color = isOpen
            ? _emojiToggleActiveColor
            : _emojiToggleDefaultColor;
    }

    private void OnChatRoomVisibilityTransitionCompleted(bool isVisible)
    {
        if (isVisible)
        {
            ClearChatUnreadBadge();
        }
        else
        {
            HideEmojiPanel(animated: false);
        }

        SetShowChatRoomButtonVisible(!isVisible);
    }

    private void RefreshShowChatRoomButton()
    {
        if (_chatRoomPanel == null)
        {
            return;
        }

        SetShowChatRoomButtonVisible(!_chatRoomPanel.IsChatRoomVisible);
    }

    /// <summary>
    /// 聊天室默认隐藏；若当前已展开则收起并同步显示按钮。
    /// </summary>
    private void ApplyDefaultChatRoomVisibility()
    {
        if (_chatRoomPanel == null)
        {
            return;
        }

        if (!_chatRoomPanel.IsChatRoomVisible)
        {
            RefreshShowChatRoomButton();
            return;
        }

        _chatRoomPanel.OnHideChatRoom();
        RefreshShowChatRoomButton();
    }

    private void SetShowChatRoomButtonVisible(bool visible)
    {
        if (_showChatRoomButton != null)
        {
            _showChatRoomButton.SetActive(visible);
        }
    }

    private void RegisterChatEvents()
    {
        if (_chatEventsRegistered)
        {
            return;
        }

        EventManager.Instance.Register(UIEventDefine.EID_CHAT_MESSAGE_SENT, OnChatMessageSent);
        EventManager.Instance.Register(UIEventDefine.EID_CHAT_MESSAGE_RECEIVED, OnChatMessageReceived);
        _chatEventsRegistered = true;
    }

    private void UnregisterChatEvents()
    {
        if (!_chatEventsRegistered)
        {
            return;
        }

        EventManager.Instance.UnRegister(UIEventDefine.EID_CHAT_MESSAGE_SENT, OnChatMessageSent);
        EventManager.Instance.UnRegister(UIEventDefine.EID_CHAT_MESSAGE_RECEIVED, OnChatMessageReceived);
        _chatEventsRegistered = false;
    }

    private void OnChatMessageSent(object param, object sender)
    {
        ChatMessageEventParam message = param as ChatMessageEventParam;
        if (message == null)
        {
            return;
        }

        AppendMiniMessage(message, isLocalSender: true);
    }

    private void OnChatMessageReceived(object param, object sender)
    {
        ChatMessageEventParam message = param as ChatMessageEventParam;
        if (message == null || message.IsLocalSender)
        {
            return;
        }

        AppendMiniMessage(message, isLocalSender: false);

        if (_chatRoomPanel != null && _chatRoomPanel.IsChatRoomVisible)
        {
            return;
        }

        _chatUnreadCount++;
        RefreshChatUnreadBadge();
    }

    private void AppendMiniMessage(ChatMessageEventParam message, bool isLocalSender)
    {
        if (_messageMiniPrefab == null || _messageMiniContainer == null)
        {
            return;
        }

        UIChatDialogMiniItem dialogItem = Instantiate(_messageMiniPrefab, _messageMiniContainer);
        dialogItem.Init(isLocalSender, message.UserName, message.Content);
        _miniDialogItems.Add(dialogItem);

        while (_miniDialogItems.Count > MaxMiniMessageCount)
        {
            UIChatDialogMiniItem oldest = _miniDialogItems[0];
            _miniDialogItems.RemoveAt(0);
            if (oldest != null)
            {
                Destroy(oldest.gameObject);
            }
        }
    }

    private void ClearMiniMessageList()
    {
        for (int i = 0; i < _miniDialogItems.Count; i++)
        {
            if (_miniDialogItems[i] != null)
            {
                Destroy(_miniDialogItems[i].gameObject);
            }
        }

        _miniDialogItems.Clear();

        if (_messageMiniContainer == null)
        {
            return;
        }

        for (int i = _messageMiniContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(_messageMiniContainer.GetChild(i).gameObject);
        }
    }

    private void ClearChatUnreadBadge()
    {
        _chatUnreadCount = 0;
        RefreshChatUnreadBadge();
    }

    private void RefreshChatUnreadBadge()
    {
        bool visible = _chatUnreadCount > 0;
        if (_chatUnreadBadgeRoot != null)
        {
            _chatUnreadBadgeRoot.SetActive(visible);
        }

        if (!visible || _chatUnreadBadgeText == null)
        {
            return;
        }

        _chatUnreadBadgeText.text = _chatUnreadCount > 99
            ? "99+"
            : _chatUnreadCount.ToString();
    }

    private void OnDestroy()
    {
        HideEmojiPanel(animated: false);
        UnbindEmojiButtons();
        UnregisterChatEvents();
        if (_chatRoomPanel != null)
        {
            _chatRoomPanel.SetVisibilityTransitionCompletedHandler(null);
        }
    }
}
