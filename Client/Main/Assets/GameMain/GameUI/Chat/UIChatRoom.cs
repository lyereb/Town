using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Dragon.Audio;
using Dragon.GameUI;
using Dragon.Library;
using Dragon.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class UIChatRoom : MonoBehaviour
{
    // 高度拉伸（1x/2x）功能暂时关闭
    // private enum ChatFrameSizeState
    // {
    //     OneX = 1,
    //     TwoX = 2,
    // }

    private enum ChatRoomVisibilityState
    {
        Visible,
        Hidden,
    }

    [Header("Chat Input")]
    [SerializeField] private TMP_InputField _chatInputField;
    [Tooltip("打图集时生成的 *_Support.asset，用于过滤未收录 Unicode emoji")]
    [SerializeField] private TmpEmojiSupportAsset _emojiSupportAsset;

    [Header("Chat Frame")]
    [FormerlySerializedAs("_chatRoomRect")]
    [SerializeField] private RectTransform _chatFrameRect;
    [Tooltip("聊天框显示时开启；点击后隐藏聊天框")]
    [SerializeField] private GameObject _chatVisibilityMask;
    // [Tooltip("2x 时在 1x 基准高度上增加的值")]
    // [FormerlySerializedAs("_expandedHeight")]
    // private float _expandHeightDelta = 600f;
    // private float _sizeTransitionDuration = 0.2f;
    private float _visibilityTransitionDuration = 0.2f;

    // Toggle Size Button 功能暂时关闭
    // [Header("Toggle Size Button")]
    // [SerializeField] private Image _toggleSizeButtonImage;
    // [Tooltip("聊天框可见且为 1x 大小时显示")]
    // [FormerlySerializedAs("_oneXButtonSprite")]
    // [SerializeField] private Sprite _toggleButtonOneXSprite;
    // [Tooltip("聊天框可见且为 2x 大小时显示")]
    // [FormerlySerializedAs("_twoXButtonSprite")]
    // [SerializeField] private Sprite _toggleButtonTwoXSprite;
    // [Tooltip("聊天框隐藏时显示（点击恢复显示）")]
    // [FormerlySerializedAs("_showChatButtonSprite")]
    // [SerializeField] private Sprite _toggleButtonHiddenSprite;

    [Header("Message List")]
    [SerializeField] private ScrollRect _messageScrollRect;
    [SerializeField] private Transform _messageContainer;
    [SerializeField] private UIChatDialogItem _localMessagePrefab;
    [SerializeField] private UIChatDialogItem _otherMessagePrefab;

    [Header("Rapid Message")]
    [SerializeField] private GameObject _rapidMessagePanel;
    [SerializeField] private Image _rapidMessageToggleButtonImage;
    [SerializeField] private Color _rapidMessageToggleActiveColor = new Color(0.35f, 0.65f, 1f, 1f);

    [Header("Mobile Keyboard")]
    private float _keyboardMoveDuration = 0.2f;

    private readonly List<UIChatDialogItem> _dialogItems = new List<UIChatDialogItem>();
    private bool _chatEventsRegistered;
    private bool _chatInputSanitizeRegistered;
    private bool _chatInputSanitizing;
    private bool _chatInputFocusEventsRegistered;
    private bool _rapidMessageButtonsBound;
    private bool _rapidMessageClosing;
    private bool _rapidMessageToggleDefaultColorCached;
    private Color _rapidMessageToggleDefaultColor;
    private UIDisplayEffect _rapidMessageDisplayEffect;
    private bool _mobileKeyboardBridgeRegistered;

    private RectTransform _panelRect;
    private Vector2 _panelBaselineAnchoredPosition;
    private bool _panelBaselineCached;
    private float _currentKeyboardOffset;
    private Tween _keyboardMoveTween;
    private Coroutine _pendingKeyboardResetCoroutine;
    // 点发送时 EndEdit 先于 Button OnClick；延迟回落避免面板先下移导致点击丢失。
    private const float KeyboardResetDelaySeconds = 0.08f;

    private float _collapsedHeight;
    private Vector3 _baselineLocalPosition;
    private bool _frameBaselineCached;
    // private ChatFrameSizeState _sizeState = ChatFrameSizeState.OneX;
    private ChatRoomVisibilityState _visibilityState = ChatRoomVisibilityState.Hidden;
    // private Tween _sizeTransitionTween;
    private Tween _visibilityTransitionTween;
    private Coroutine _scrollRefreshCoroutine;
    private System.Action<bool> _visibilityTransitionCompletedHandler;

    // public bool IsExpanded => _sizeState == ChatFrameSizeState.TwoX;
    public bool IsChatRoomVisible => _visibilityState == ChatRoomVisibilityState.Visible;

    private void Awake()
    {
        EnsureFrameBaseline();
    }

    public void Init(bool startVisible = false)
    {
        EnsureFrameBaseline();
        EnsurePanelBaseline();
        ClearMessageList();
        RegisterMobileKeyboardBridge();
        RegisterChatEvents();
        RegisterChatInputSanitize();
        RegisterChatInputFocusEvents();
        EnsureRapidMessageSetup();
        ResetToDefaultState(startVisible);
    }

    public void Show(bool startVisible = false)
    {
        EnsurePanelBaseline();
        RegisterMobileKeyboardBridge();
        EnsureRapidMessageSetup();
        ResetToDefaultState(startVisible);
        RegisterChatEvents();
        RegisterChatInputSanitize();
        RegisterChatInputFocusEvents();
    }

    public void Hide()
    {
        StopAllTransitions();
        ClearKeyboardOffset(animated: false);
        HideRapidMessagePanel(animated: false);
        UnbindRapidMessageButtons();
        UnregisterMobileKeyboardBridge();
        UnregisterChatEvents();
        UnregisterChatInputSanitize();
        UnregisterChatInputFocusEvents();
    }

    /// <summary>
    /// 隐藏整个聊天室（含输入框）：沿 X 按 Screen.width 移出屏幕（绑定隐藏按钮 OnClick）。
    /// </summary>
    public void OnHideChatRoom()
    {
        if (_visibilityState == ChatRoomVisibilityState.Hidden)
        {
            return;
        }

        ApplyVisibilityState(ChatRoomVisibilityState.Hidden, animated: true);
    }

    /// <summary>
    /// 显示整个聊天室（含输入框）：由外部按钮调用。
    /// </summary>
    public void OnShowChatRoom()
    {
        if (_visibilityState == ChatRoomVisibilityState.Visible)
        {
            return;
        }

        ApplyVisibilityState(ChatRoomVisibilityState.Visible, animated: true);
    }

    /// <summary>
    /// 可见性过渡结束后回调（param：当前是否可见）。用于外部同步显示按钮。
    /// </summary>
    public void SetVisibilityTransitionCompletedHandler(System.Action<bool> handler)
    {
        _visibilityTransitionCompletedHandler = handler;
    }

    /// <summary>
    /// Toggle Size Button 功能暂时关闭（Prefab OnClick 仍可绑定此空方法）。
    /// </summary>
    public void OnToggleChatFrameSize()
    {
        // if (_visibilityState == ChatRoomVisibilityState.Hidden)
        // {
        //     ApplyVisibilityState(ChatRoomVisibilityState.Visible, animated: true);
        //     return;
        // }
        //
        // ChatFrameSizeState nextState = _sizeState == ChatFrameSizeState.OneX
        //     ? ChatFrameSizeState.TwoX
        //     : ChatFrameSizeState.OneX;
        // EnsureCollapsedHeightReady();
        // ApplySizeState(nextState, animated: true);
    }

    /// <summary>
    /// 打开/关闭定型文快捷消息框（绑定快捷消息按钮 OnClick）。
    /// </summary>
    public void OnRapidMessage()
    {
        if (_rapidMessagePanel == null)
        {
            Debug.LogWarning("[UIChatRoom] OnRapidMessage ignored, rapid message panel is not assigned.");
            return;
        }

        if (_rapidMessagePanel.activeSelf && !_rapidMessageClosing)
        {
            HideRapidMessagePanel(animated: true);
            return;
        }

        if (!_rapidMessagePanel.activeSelf)
        {
            ShowRapidMessagePanel();
        }
    }

    /// <summary>
    /// 发送定型文快捷消息（由快捷按钮调用）。
    /// </summary>
    public void SendRapidMessage(string content)
    {
        if (!GameCenter.ChatRoomManager.SendMessage(content))
        {
            return;
        }

        HideRapidMessagePanel(animated: true);
    }

    /// <summary>
    /// 关闭定型文快捷消息框（绑定透明遮罩 Button OnClick）。
    /// </summary>
    public void OnCloseRapidMessage()
    {
        HideRapidMessagePanel(animated: true);
    }

    /// <summary>
    /// 发送聊天输入框中的消息（可绑定发送按钮 OnClick）。
    /// </summary>
    public void OnSendChatMessage()
    {
        if (_chatInputField == null)
        {
            Debug.LogWarning("[UIChatRoom] OnSendChatMessage ignored, chat input field is not assigned.");
            return;
        }

        // 取消 EndEdit 触发的延迟回落，避免发送后面板先掉下去再弹起。
        CancelPendingKeyboardReset();

        string content = _chatInputField.text;
        if (!GameCenter.ChatRoomManager.SendMessage(content))
        {
            return;
        }

        _chatInputField.text = string.Empty;
        _chatInputField.ActivateInputField();
    }

    private void RegisterMobileKeyboardBridge()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (_mobileKeyboardBridgeRegistered)
        {
            return;
        }

        if (JSBManager.Instance.IsAndroidNative)
        {
            JSBManager.Instance.RegisterHandler(
                JSBridgeMethod.OnKeyboardHeightChanged,
                OnAndroidKeyboardHeightChanged);
        }
        else
        {
            JSBManager.Instance.RegisterHandler(
                JSBridgeMethod.MobileKeyboardHeightChanged,
                OnMobileKeyboardHeightChanged);
        }

        _mobileKeyboardBridgeRegistered = true;
#endif
    }

    private void UnregisterMobileKeyboardBridge()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (!_mobileKeyboardBridgeRegistered)
        {
            return;
        }

        JSBManager.Instance.UnregisterHandler(JSBridgeMethod.OnKeyboardHeightChanged);
        JSBManager.Instance.UnregisterHandler(JSBridgeMethod.MobileKeyboardHeightChanged);
        _mobileKeyboardBridgeRegistered = false;
#endif
    }

    private void OnAndroidKeyboardHeightChanged(string data)
    {
        if (string.IsNullOrEmpty(data))
        {
            ClearKeyboardOffset(animated: true);
            return;
        }

        AndroidKeyboardHeightPayload payload = JsonUtility.FromJson<AndroidKeyboardHeightPayload>(data);
        if (payload == null || !payload.isOpen || payload.height <= 0f)
        {
            ClearKeyboardOffset(animated: true);
            return;
        }

        CancelPendingKeyboardReset();
        ApplyKeyboardOffset(payload.height, animated: true);
    }

    private void OnMobileKeyboardHeightChanged(string data)
    {
        if (string.IsNullOrEmpty(data))
        {
            ClearKeyboardOffset(animated: true);
            return;
        }

        MobileKeyboardHeightPayload payload = JsonUtility.FromJson<MobileKeyboardHeightPayload>(data);
        // height<=0 或未聚焦：回基准位，不上移。拿不到键盘高度时也不再用 fallback 顶面板。
        if (payload == null || !payload.focused || payload.height <= 0f)
        {
            ClearKeyboardOffset(animated: true);
            return;
        }

        CancelPendingKeyboardReset();

        // JS 报的是 CSS 像素；按 layoutHeight 比例映射到 Unity Screen 像素，
        // 再经 ConvertScreenPixelsToCanvasUnits 转成 Canvas 单位，作为距屏幕底边的绝对 Y。
        float heightPx = ResolveKeyboardHeightInScreenPixels(payload);
        ApplyKeyboardOffset(heightPx, animated: true);
    }

    private float ResolveKeyboardHeightInScreenPixels(MobileKeyboardHeightPayload payload)
    {
        if (payload == null || payload.height <= 0f)
        {
            return 0f;
        }

        if (payload.layoutHeight > 0f && Screen.height > 0)
        {
            return payload.height / payload.layoutHeight * Screen.height;
        }

        return payload.height;
    }

    private void EnsurePanelBaseline()
    {
        if (_panelBaselineCached)
        {
            return;
        }

        _panelRect = transform as RectTransform;
        if (_panelRect == null)
        {
            return;
        }

        _panelBaselineAnchoredPosition = _panelRect.anchoredPosition;
        _panelBaselineCached = true;
    }

    /// <summary>
    /// 清除键盘顶起：回到 Prefab 基准 Y。height=0 / 测不到高度时走这里，不会把 Y 设成 0。
    /// </summary>
    private void ClearKeyboardOffset(bool animated)
    {
        ApplyKeyboardOffset(0f, animated);
    }

    private void ApplyKeyboardOffset(float keyboardHeightPx, bool animated)
    {
        EnsurePanelBaseline();
        if (_panelRect == null)
        {
            return;
        }

        float canvasOffset = ConvertScreenPixelsToCanvasUnits(keyboardHeightPx);
        // 只有换算后的键盘高度高于基准 Y 才顶起；测不到或过小则保持基准位（不上移、也不贴底）。
        if (canvasOffset > 0f && canvasOffset <= _panelBaselineAnchoredPosition.y)
        {
            canvasOffset = 0f;
        }

        if (Mathf.Approximately(canvasOffset, _currentKeyboardOffset))
        {
            return;
        }

        _currentKeyboardOffset = canvasOffset;
        Vector2 targetPosition = ResolvePanelAnchoredPosition();
        if (!animated || _keyboardMoveDuration <= 0f)
        {
            StopKeyboardMoveTransition();
            StopVisibilityTransition(notifyIfInterrupted: true);
            _panelRect.anchoredPosition = targetPosition;
            return;
        }

        StopVisibilityTransition(notifyIfInterrupted: true);
        StartKeyboardMoveTransition(targetPosition);
    }

    private float ConvertScreenPixelsToCanvasUnits(float screenPixels)
    {
        if (screenPixels <= 0f)
        {
            return 0f;
        }

        Canvas canvas = _panelRect != null ? _panelRect.GetComponentInParent<Canvas>() : null;
        if (canvas == null || canvas.scaleFactor <= 0f)
        {
            return screenPixels;
        }

        return screenPixels / canvas.scaleFactor;
    }

    private void StartKeyboardMoveTransition(Vector2 targetPosition)
    {
        StopKeyboardMoveTransition();
        _keyboardMoveTween = _panelRect
            .DOAnchorPos(targetPosition, _keyboardMoveDuration)
            .SetEase(Ease.Linear)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    private void StopKeyboardMoveTransition()
    {
        if (_keyboardMoveTween == null || !_keyboardMoveTween.IsActive())
        {
            _keyboardMoveTween = null;
            return;
        }

        _keyboardMoveTween.Kill();
        _keyboardMoveTween = null;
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

    private void RegisterChatInputSanitize()
    {
        if (_emojiSupportAsset != null)
        {
            TmpEmojiSanitize.SetSupportAsset(_emojiSupportAsset);
        }

        if (_chatInputSanitizeRegistered || _chatInputField == null)
        {
            return;
        }

        _chatInputField.onValueChanged.AddListener(OnChatInputValueChanged);
        _chatInputSanitizeRegistered = true;
    }

    private void UnregisterChatInputSanitize()
    {
        if (!_chatInputSanitizeRegistered || _chatInputField == null)
        {
            return;
        }

        _chatInputField.onValueChanged.RemoveListener(OnChatInputValueChanged);
        _chatInputSanitizeRegistered = false;
    }

    private void OnChatInputValueChanged(string value)
    {
        if (_chatInputSanitizing || _chatInputField == null)
        {
            return;
        }

        string filtered = TmpEmojiSanitize.RemoveUnsupported(value);
        if (filtered == value)
        {
            return;
        }

        _chatInputSanitizing = true;
        int caret = _chatInputField.stringPosition;
        _chatInputField.text = filtered;
        _chatInputField.stringPosition = Mathf.Clamp(caret, 0, filtered.Length);
        _chatInputSanitizing = false;
    }

    private void RegisterChatInputFocusEvents()
    {
        if (_chatInputFocusEventsRegistered || _chatInputField == null)
        {
            return;
        }

        _chatInputField.onEndEdit.AddListener(OnChatInputEndEdit);
        _chatInputFocusEventsRegistered = true;
    }

    private void UnregisterChatInputFocusEvents()
    {
        if (!_chatInputFocusEventsRegistered || _chatInputField == null)
        {
            return;
        }

        _chatInputField.onEndEdit.RemoveListener(OnChatInputEndEdit);
        _chatInputFocusEventsRegistered = false;
    }

    private void OnChatInputEndEdit(string _)
    {
        // JSBridge 复位消息偶发丢失时，结束编辑仍保证面板回落。
        // 延迟执行：点发送时 EndEdit 早于 OnClick，若立刻下移会导致发送按钮点空。
        ScheduleKeyboardResetAfterEndEdit();
    }

    private void ScheduleKeyboardResetAfterEndEdit()
    {
        CancelPendingKeyboardReset();
        if (!isActiveAndEnabled)
        {
            ClearKeyboardOffset(animated: true);
            return;
        }

        _pendingKeyboardResetCoroutine = StartCoroutine(CoDelayedKeyboardReset());
    }

    private void CancelPendingKeyboardReset()
    {
        if (_pendingKeyboardResetCoroutine == null)
        {
            return;
        }

        StopCoroutine(_pendingKeyboardResetCoroutine);
        _pendingKeyboardResetCoroutine = null;
    }

    private IEnumerator CoDelayedKeyboardReset()
    {
        yield return null;
        yield return new WaitForSecondsRealtime(KeyboardResetDelaySeconds);
        _pendingKeyboardResetCoroutine = null;

        if (_chatInputField != null && _chatInputField.isFocused)
        {
            yield break;
        }

        ClearKeyboardOffset(animated: true);
    }

    private void OnChatMessageSent(object param, object sender)
    {
        ChatMessageEventParam message = param as ChatMessageEventParam;
        if (message == null)
        {
            return;
        }

        AppendMessage(_localMessagePrefab, message, true);
    }

    private void OnChatMessageReceived(object param, object sender)
    {
        ChatMessageEventParam message = param as ChatMessageEventParam;
        if (message == null || message.IsLocalSender)
        {
            return;
        }

        AppendMessage(_otherMessagePrefab, message, false);
    }

    private void AppendMessage(UIChatDialogItem prefab, ChatMessageEventParam message, bool isLocalSender)
    {
        if (prefab == null)
        {
            Debug.LogWarning("[UIChatRoom] Message prefab is not assigned.");
            return;
        }

        if (_messageContainer == null)
        {
            Debug.LogWarning("[UIChatRoom] Message container is not assigned.");
            return;
        }

        UIChatDialogItem dialogItem = Instantiate(prefab, _messageContainer);
        dialogItem.Init(isLocalSender, message.UserName, message.Content);
        _dialogItems.Add(dialogItem);
        AudioManager.Instance.PlaySfx(AudioAddressDefine.SfxUiChat);
        RequestRefreshMessageScrollPosition();
    }

    private void ClearMessageList()
    {
        for (int i = 0; i < _dialogItems.Count; i++)
        {
            if (_dialogItems[i] != null)
            {
                Destroy(_dialogItems[i].gameObject);
            }
        }

        _dialogItems.Clear();

        if (_messageContainer == null)
        {
            return;
        }

        for (int i = _messageContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(_messageContainer.GetChild(i).gameObject);
        }

        RequestRefreshMessageScrollPosition();
    }

    private void RequestRefreshMessageScrollPosition()
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        if (_scrollRefreshCoroutine != null)
        {
            StopCoroutine(_scrollRefreshCoroutine);
        }

        _scrollRefreshCoroutine = StartCoroutine(CoRefreshMessageScrollPositionNextFrame());
    }

    private IEnumerator CoRefreshMessageScrollPositionNextFrame()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        RefreshMessageScrollPosition();
        _scrollRefreshCoroutine = null;
    }

    private void RefreshMessageScrollPosition()
    {
        ScrollRect scrollRect = ResolveMessageScrollRect();
        RectTransform content = ResolveMessageContentRect();
        if (scrollRect == null || content == null)
        {
            return;
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(content);

        RectTransform viewport = scrollRect.viewport != null
            ? scrollRect.viewport
            : scrollRect.transform as RectTransform;
        if (viewport == null)
        {
            return;
        }

        float contentHeight = content.rect.height;
        float viewportHeight = viewport.rect.height;
        float emptySpace = viewportHeight - contentHeight;

        if (emptySpace > 0f)
        {
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, -emptySpace);
        }
        else
        {
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, 0f);
        }

        scrollRect.verticalNormalizedPosition = 0f;
    }

    private ScrollRect ResolveMessageScrollRect()
    {
        if (_messageScrollRect != null)
        {
            return _messageScrollRect;
        }

        if (_messageContainer == null)
        {
            return null;
        }

        return _messageContainer.GetComponentInParent<ScrollRect>();
    }

    private RectTransform ResolveMessageContentRect()
    {
        return _messageContainer as RectTransform;
    }

    /// <summary>
    /// 进入 UI 时恢复默认：高度与框体位置回到 Prefab 基准值；可见性由 startVisible 决定。
    /// </summary>
    private void ResetToDefaultState(bool startVisible)
    {
        StopAllTransitions();
        EnsureFrameBaseline();
        EnsurePanelBaseline();

        // _sizeState = ChatFrameSizeState.OneX;
        _visibilityState = startVisible
            ? ChatRoomVisibilityState.Visible
            : ChatRoomVisibilityState.Hidden;
        ApplyFrameLocalPosition(_baselineLocalPosition);
        ApplyFrameHeight(_collapsedHeight);
        _currentKeyboardOffset = 0f;
        if (_panelRect != null)
        {
            _panelRect.anchoredPosition = ResolvePanelAnchoredPosition();
        }

        // RefreshToggleButtonSprite();
        RefreshChatVisibilityMask();
        HideRapidMessagePanel(animated: false);
        RequestRefreshMessageScrollPosition();
    }

    private void RefreshChatVisibilityMask()
    {
        if (_chatVisibilityMask == null)
        {
            return;
        }

        bool visible = _visibilityState == ChatRoomVisibilityState.Visible;
        if (_chatVisibilityMask.activeSelf != visible)
        {
            _chatVisibilityMask.SetActive(visible);
        }
    }

    private void EnsureRapidMessageSetup()
    {
        if (_rapidMessagePanel == null)
        {
            return;
        }

        _rapidMessageDisplayEffect = _rapidMessagePanel.GetComponent<UIDisplayEffect>();
        HideRapidMessagePanel(animated: false);
        BindRapidMessageButtons();
    }

    private void BindRapidMessageButtons()
    {
        if (_rapidMessagePanel == null || _rapidMessageButtonsBound)
        {
            return;
        }

        _rapidMessageButtonsBound = true;

        UIChatRapidMessageButton[] buttons =
            _rapidMessagePanel.GetComponentsInChildren<UIChatRapidMessageButton>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i]?.Bind(this);
        }
    }

    private void UnbindRapidMessageButtons()
    {
        UIChatRapidMessageButton[] buttons =
            _rapidMessagePanel != null
                ? _rapidMessagePanel.GetComponentsInChildren<UIChatRapidMessageButton>(true)
                : Array.Empty<UIChatRapidMessageButton>();
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i]?.Unbind();
        }

        _rapidMessageButtonsBound = false;
    }

    private void ShowRapidMessagePanel()
    {
        if (_rapidMessagePanel == null)
        {
            return;
        }

        _rapidMessageClosing = false;
        _rapidMessagePanel.SetActive(true);
        RefreshRapidMessageToggleButtonVisual();
    }

    private void HideRapidMessagePanel(bool animated)
    {
        if (_rapidMessagePanel == null || !_rapidMessagePanel.activeSelf)
        {
            _rapidMessageClosing = false;
            RefreshRapidMessageToggleButtonVisual();
            return;
        }

        if (!animated
            || _rapidMessageDisplayEffect == null
            || !_rapidMessageDisplayEffect.HasExitEffect)
        {
            _rapidMessagePanel.SetActive(false);
            _rapidMessageClosing = false;
            RefreshRapidMessageToggleButtonVisual();
            return;
        }

        _rapidMessageClosing = true;
        RefreshRapidMessageToggleButtonVisual();
        _rapidMessageDisplayEffect.PlayExit(() =>
        {
            _rapidMessageClosing = false;
            if (_rapidMessagePanel != null)
            {
                _rapidMessagePanel.SetActive(false);
            }

            RefreshRapidMessageToggleButtonVisual();
        });
    }

    private void EnsureRapidMessageToggleButtonBaseline()
    {
        if (_rapidMessageToggleDefaultColorCached || _rapidMessageToggleButtonImage == null)
        {
            return;
        }

        _rapidMessageToggleDefaultColor = _rapidMessageToggleButtonImage.color;
        _rapidMessageToggleDefaultColorCached = true;
    }

    private void RefreshRapidMessageToggleButtonVisual()
    {
        if (_rapidMessageToggleButtonImage == null)
        {
            return;
        }

        EnsureRapidMessageToggleButtonBaseline();
        bool isOpen = _rapidMessagePanel != null
            && (_rapidMessagePanel.activeSelf || _rapidMessageClosing);
        _rapidMessageToggleButtonImage.color = isOpen
            ? _rapidMessageToggleActiveColor
            : _rapidMessageToggleDefaultColor;
    }

    /// <summary>
    /// 仅首次读取框体 Prefab 布局，作为 1x 高度与默认显示位置基准。
    /// </summary>
    private void EnsureFrameBaseline()
    {
        if (_frameBaselineCached)
        {
            return;
        }

        RectTransform frameRect = ResolveChatFrameRect();
        if (frameRect == null)
        {
            return;
        }

        _collapsedHeight = frameRect.sizeDelta.y;
        if (_collapsedHeight <= 0f)
        {
            _collapsedHeight = frameRect.rect.height;
        }

        _baselineLocalPosition = frameRect.localPosition;
        _frameBaselineCached = true;
    }

    // private void EnsureCollapsedHeightReady()
    // {
    //     if (_collapsedHeight > 0f)
    //     {
    //         return;
    //     }
    //
    //     RectTransform frameRect = ResolveChatFrameRect();
    //     if (frameRect == null)
    //     {
    //         Debug.LogWarning("[UIChatRoom] Chat frame rect is not assigned.");
    //         return;
    //     }
    //
    //     _collapsedHeight = GetFrameHeight(frameRect);
    // }

    // private void ApplySizeState(ChatFrameSizeState state, bool animated)
    // {
    //     _sizeState = state;
    //     RefreshToggleButtonSprite();
    //
    //     float targetHeight = GetHeightForState(state);
    //     if (!animated || _sizeTransitionDuration <= 0f)
    //     {
    //         StopSizeTransition();
    //         ApplyFrameHeight(targetHeight);
    //         RequestRefreshMessageScrollPosition();
    //         return;
    //     }
    //
    //     StartSizeTransition(targetHeight);
    // }

    private void ApplyVisibilityState(ChatRoomVisibilityState state, bool animated)
    {
        EnsurePanelBaseline();
        if (_panelRect == null)
        {
            return;
        }

        _visibilityState = state;
        // RefreshToggleButtonSprite();
        RefreshChatVisibilityMask();
        if (state == ChatRoomVisibilityState.Hidden)
        {
            _currentKeyboardOffset = 0f;
        }

        Vector2 targetPosition = ResolvePanelAnchoredPosition();

        if (!animated || _visibilityTransitionDuration <= 0f)
        {
            StopVisibilityTransition();
            StopKeyboardMoveTransition();
            _panelRect.anchoredPosition = targetPosition;
            NotifyVisibilityTransitionCompleted();
            return;
        }

        StopKeyboardMoveTransition();
        StartVisibilityTransition(targetPosition);
    }

    private void NotifyVisibilityTransitionCompleted()
    {
        _visibilityTransitionCompletedHandler?.Invoke(IsChatRoomVisible);
    }

    /// <summary>
    /// 面板目标位置：键盘高度有效且高于基准时 Y=键盘高度（距屏幕底边）；
    /// 否则（含测不到高度 / height=0）保持 Prefab 基准 Y，不会落到 0；
    /// 隐藏时再叠加 Screen.width 的 X 偏移。
    /// </summary>
    private Vector2 ResolvePanelAnchoredPosition()
    {
        float hideOffsetX = _visibilityState == ChatRoomVisibilityState.Hidden
            ? ResolveHideOffsetX()
            : 0f;
        float baselineY = _panelBaselineAnchoredPosition.y;
        float targetY = _currentKeyboardOffset > baselineY
            ? _currentKeyboardOffset
            : baselineY;
        return new Vector2(_panelBaselineAnchoredPosition.x + hideOffsetX, targetY);
    }

    /// <summary>
    /// 隐藏位移：严格按照 Screen.width。
    /// </summary>
    private float ResolveHideOffsetX()
    {
        return Screen.width;
    }

    // private float GetHeightForState(ChatFrameSizeState state)
    // {
    //     return state == ChatFrameSizeState.TwoX
    //         ? _collapsedHeight + _expandHeightDelta
    //         : _collapsedHeight;
    // }

    // private static float GetFrameHeight(RectTransform frameRect)
    // {
    //     float height = frameRect.rect.height;
    //     return height > 0f ? height : frameRect.sizeDelta.y;
    // }

    // private void RefreshToggleButtonSprite()
    // {
    //     if (_toggleSizeButtonImage == null)
    //     {
    //         return;
    //     }
    //
    //     Sprite targetSprite = ResolveToggleButtonSprite();
    //     if (targetSprite == null)
    //     {
    //         return;
    //     }
    //
    //     _toggleSizeButtonImage.sprite = targetSprite;
    // }
    //
    // private Sprite ResolveToggleButtonSprite()
    // {
    //     if (_visibilityState == ChatRoomVisibilityState.Hidden)
    //     {
    //         return _toggleButtonHiddenSprite;
    //     }
    //
    //     return _sizeState == ChatFrameSizeState.OneX
    //         ? _toggleButtonOneXSprite
    //         : _toggleButtonTwoXSprite;
    // }

    // private void StartSizeTransition(float targetHeight)
    // {
    //     RectTransform frameRect = ResolveChatFrameRect();
    //     if (frameRect == null)
    //     {
    //         return;
    //     }
    //
    //     StopSizeTransition();
    //
    //     float height = GetFrameHeight(frameRect);
    //     _sizeTransitionTween = DOTween.To(
    //             () => height,
    //             value =>
    //             {
    //                 height = value;
    //                 ApplyFrameHeight(value);
    //             },
    //             targetHeight,
    //             _sizeTransitionDuration)
    //         .SetEase(Ease.Linear)
    //         .SetUpdate(true)
    //         .OnComplete(RequestRefreshMessageScrollPosition)
    //         .SetLink(gameObject);
    // }

    private void StartVisibilityTransition(Vector2 targetPosition)
    {
        EnsurePanelBaseline();
        if (_panelRect == null)
        {
            return;
        }

        StopVisibilityTransition();
        _visibilityTransitionTween = _panelRect
            .DOAnchorPos(targetPosition, _visibilityTransitionDuration)
            .SetEase(Ease.Linear)
            .SetUpdate(true)
            .OnComplete(NotifyVisibilityTransitionCompleted)
            .SetLink(gameObject);
    }

    private void ApplyFrameHeight(float height)
    {
        RectTransform frameRect = ResolveChatFrameRect();
        if (frameRect == null)
        {
            return;
        }

        frameRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
    }

    private void ApplyFrameLocalPosition(Vector3 localPosition)
    {
        RectTransform frameRect = ResolveChatFrameRect();
        if (frameRect == null)
        {
            return;
        }

        frameRect.localPosition = localPosition;
    }

    // private void StopSizeTransition()
    // {
    //     if (_sizeTransitionTween == null || !_sizeTransitionTween.IsActive())
    //     {
    //         _sizeTransitionTween = null;
    //         return;
    //     }
    //
    //     _sizeTransitionTween.Kill();
    //     _sizeTransitionTween = null;
    // }

    private void StopVisibilityTransition(bool notifyIfInterrupted = false)
    {
        bool wasActive = _visibilityTransitionTween != null && _visibilityTransitionTween.IsActive();
        if (!wasActive)
        {
            _visibilityTransitionTween = null;
            return;
        }

        _visibilityTransitionTween.Kill();
        _visibilityTransitionTween = null;

        if (notifyIfInterrupted)
        {
            NotifyVisibilityTransitionCompleted();
        }
    }

    private void StopAllTransitions()
    {
        // StopSizeTransition();
        StopVisibilityTransition();
        StopKeyboardMoveTransition();
        CancelPendingKeyboardReset();

        if (_scrollRefreshCoroutine != null)
        {
            StopCoroutine(_scrollRefreshCoroutine);
            _scrollRefreshCoroutine = null;
        }
    }

    private RectTransform ResolveChatFrameRect()
    {
        if (_chatFrameRect != null)
        {
            return _chatFrameRect;
        }

        return transform as RectTransform;
    }

    private void OnDisable()
    {
        StopAllTransitions();
        ClearKeyboardOffset(animated: false);
        HideRapidMessagePanel(animated: false);
        UnregisterMobileKeyboardBridge();
        UnregisterChatEvents();
        UnregisterChatInputSanitize();
        UnregisterChatInputFocusEvents();
    }

    private void OnDestroy()
    {
        UnbindRapidMessageButtons();
        UnregisterMobileKeyboardBridge();
        UnregisterChatEvents();
        UnregisterChatInputSanitize();
        UnregisterChatInputFocusEvents();
        ClearMessageList();
    }
}
