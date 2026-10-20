using DG.Tweening;
using Dragon.Audio;
using Dragon.Config;
using Dragon.Logic;
using Dragon.Resource;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using cfg.dragon;

/// <summary>
/// 角色头顶聊天表现：文字和表情都从这里播。挂在 Skin 子节点上。
/// </summary>
[DisallowMultipleComponent]
public class EntityCharacterChat : MonoBehaviour
{
    public const float DefaultDuration = 5f;
    private const float BounceDuration = 0.35f;
    private const float BounceOvershoot = 1.2f;

    [SerializeField] private SpriteRenderer _frameSpriteRenderer;
    [SerializeField] private SpriteRenderer _emojiSpriteRenderer;
    [SerializeField] private TextMeshPro _messageText;

    [Header("文字气泡")]
    [SerializeField] private float _maxTextWidth = 4f;
    [SerializeField] private Vector2 _textPadding = new Vector2(0.35f, 0.22f);
    [SerializeField] private Vector2 _minFrameSize = new Vector2(1.4f, 0.8f);
    [SerializeField] private float _emojiDisplaySize = 0.7f;
    [SerializeField] private float _emojiGap = 0.08f;

    private float _remainingDuration;
    private int _showVersion;
    private float _pinnedBottomY;
    private bool _bottomPinned;
    private Vector3 _defaultScale;
    private Tween _bounceTween;
    private bool _missingTextWarned;

    private void Awake()
    {
        _defaultScale = transform.localScale;
        ResolveReferences();
        if (_frameSpriteRenderer != null)
        {
            _frameSpriteRenderer.drawMode = SpriteDrawMode.Sliced;
        }

        HorizontalLayoutGroup layoutGroup = GetComponent<HorizontalLayoutGroup>();
        if (layoutGroup != null)
        {
            layoutGroup.enabled = false;
        }

        ApplyContentSorting();
        CaptureAuthoredSizes();
        PinBubbleBottom();
        HideImmediate();
    }

    private void CaptureAuthoredSizes()
    {
        if (_frameSpriteRenderer != null)
        {
            Vector2 frameSize = _frameSpriteRenderer.size;
            _minFrameSize = new Vector2(
                Mathf.Max(_minFrameSize.x, frameSize.x),
                Mathf.Max(_minFrameSize.y, frameSize.y));
        }

        if (_emojiSpriteRenderer == null)
        {
            return;
        }

        float authoredEmojiHeight = _emojiSpriteRenderer.size.y * Mathf.Abs(_emojiSpriteRenderer.transform.localScale.y);
        _emojiDisplaySize = Mathf.Max(_emojiDisplaySize, authoredEmojiHeight);
    }

    private void PinBubbleBottom()
    {
        if (_bottomPinned || _frameSpriteRenderer == null)
        {
            return;
        }

        float pivotY = 0.5f;
        float anchorY = transform.localPosition.y;
        if (transform is RectTransform rect)
        {
            pivotY = rect.pivot.y;
            anchorY = rect.anchoredPosition.y;
        }

        _pinnedBottomY = anchorY - _frameSpriteRenderer.size.y * pivotY;
        _bottomPinned = true;
    }

    private void KeepBubbleBottom(float frameHeight)
    {
        PinBubbleBottom();
        float pivotY = 0.5f;
        if (transform is RectTransform rect)
        {
            pivotY = rect.pivot.y;
            Vector2 anchored = rect.anchoredPosition;
            anchored.y = _pinnedBottomY + frameHeight * pivotY;
            rect.anchoredPosition = anchored;
            return;
        }

        Vector3 position = transform.localPosition;
        position.y = _pinnedBottomY + frameHeight * pivotY;
        transform.localPosition = position;
    }

    private void ResolveReferences()
    {
        if (_frameSpriteRenderer == null)
        {
            _frameSpriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (_messageText == null)
        {
            _messageText = GetComponentInChildren<TextMeshPro>(true);
        }

        if (_emojiSpriteRenderer != null)
        {
            return;
        }

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i] != _frameSpriteRenderer)
            {
                _emojiSpriteRenderer = renderers[i];
                return;
            }
        }
    }

    private void ApplyContentSorting()
    {
        if (_frameSpriteRenderer == null)
        {
            return;
        }

        int sortingLayerId = _frameSpriteRenderer.sortingLayerID;
        int sortingOrder = _frameSpriteRenderer.sortingOrder + 1;
        if (_messageText != null)
        {
            _messageText.sortingLayerID = sortingLayerId;
            _messageText.sortingOrder = sortingOrder;
        }

        if (_emojiSpriteRenderer != null)
        {
            _emojiSpriteRenderer.sortingLayerID = sortingLayerId;
            _emojiSpriteRenderer.sortingOrder = sortingOrder;
        }
    }

    private void Update()
    {
        if (_remainingDuration <= 0f)
        {
            return;
        }

        _remainingDuration -= Time.deltaTime;
        if (_remainingDuration <= 0f)
        {
            HideImmediate();
        }
    }

    public void ShowChat(string content)
    {
        if (string.IsNullOrEmpty(content) || _frameSpriteRenderer == null)
        {
            return;
        }

        _showVersion++;
        if (_messageText == null)
        {
            if (!_missingTextWarned)
            {
                _missingTextWarned = true;
                Debug.LogWarning("[EntityCharacterChat] Message text is not assigned.");
            }

            return;
        }

        _messageText.text = content;
        _messageText.enabled = true;
        ClearEmoji();
        LayoutBubble(includeEmoji: false);
        ShowFrame(playSfx: false);
    }

    public void ShowEmoji(string displayName, int emojiId)
    {
        if (emojiId <= 0 || _frameSpriteRenderer == null || _emojiSpriteRenderer == null)
        {
            return;
        }

        emoji config = ConfigManager.Instance?.Tables?.Tbemoji?.GetOrDefault(emojiId);
        if (config == null || string.IsNullOrEmpty(config.Addr))
        {
            Debug.LogWarning($"[EntityCharacterChat] Emoji config is missing. emojiId={emojiId}");
            return;
        }

        if (_messageText == null)
        {
            if (!_missingTextWarned)
            {
                _missingTextWarned = true;
                Debug.LogWarning("[EntityCharacterChat] Message text is not assigned.");
            }

            return;
        }

        int showVersion = ++_showVersion;
        _messageText.text = BuildEmojiPrefix(displayName);
        _messageText.enabled = true;
        ClearEmoji();
        LayoutBubble(includeEmoji: false);
        ShowFrame(playSfx: true);

        ResourceManager.Instance.LoadAsync<Sprite>(
            config.Addr,
            sprite =>
            {
                if (showVersion != _showVersion || sprite == null || _emojiSpriteRenderer == null)
                {
                    return;
                }

                ApplyEmojiSprite(sprite);
                LayoutBubble(includeEmoji: true);
            },
            exception =>
            {
                Debug.LogError($"[EntityCharacterChat] Load emoji failed: {exception.Message}");
            });
    }

    private static string BuildEmojiPrefix(string displayName)
    {
        if (string.IsNullOrEmpty(displayName))
        {
            return string.Empty;
        }

        return displayName + ChatRoomManager.ChatDisplayNameSeparator;
    }

    public void Stop()
    {
        _showVersion++;
        HideImmediate();
    }

    private void ApplyEmojiSprite(Sprite sprite)
    {
        _emojiSpriteRenderer.sprite = sprite;
        _emojiSpriteRenderer.drawMode = SpriteDrawMode.Simple;
        _emojiSpriteRenderer.enabled = true;
        float spriteHeight = sprite.bounds.size.y;
        float scale = spriteHeight > 0.001f ? _emojiDisplaySize / spriteHeight : 1f;
        _emojiSpriteRenderer.transform.localScale = new Vector3(scale, scale, 1f);
    }

    private void LayoutBubble(bool includeEmoji)
    {
        if (_messageText == null || _frameSpriteRenderer == null)
        {
            return;
        }

        _messageText.enableWordWrapping = true;
        float maxWidth = Mathf.Max(0.1f, _maxTextWidth);
        Vector2 preferred = _messageText.GetPreferredValues(_messageText.text, maxWidth, 0f);
        float textWidth = Mathf.Clamp(preferred.x, 0f, maxWidth);
        float textHeight = Mathf.Max(preferred.y, 0.2f);
        bool showEmoji = includeEmoji && _emojiSpriteRenderer != null && _emojiSpriteRenderer.enabled;
        float emojiWidth = 0f;
        float emojiHeight = 0f;
        if (showEmoji)
        {
            Vector3 emojiScale = _emojiSpriteRenderer.transform.localScale;
            Vector3 spriteSize = _emojiSpriteRenderer.sprite != null
                ? _emojiSpriteRenderer.sprite.bounds.size
                : Vector3.one;
            emojiWidth = spriteSize.x * Mathf.Abs(emojiScale.x);
            emojiHeight = spriteSize.y * Mathf.Abs(emojiScale.y);
        }

        float gap = showEmoji && textWidth > 0f ? _emojiGap : 0f;
        float contentWidth = textWidth + gap + emojiWidth;
        float contentHeight = Mathf.Max(textHeight, emojiHeight);
        float frameWidth = Mathf.Max(contentWidth + _textPadding.x * 2f, _minFrameSize.x);
        float frameHeight = Mathf.Max(contentHeight + _textPadding.y * 2f, _minFrameSize.y);
        _frameSpriteRenderer.size = new Vector2(frameWidth, frameHeight);
        KeepBubbleBottom(frameHeight);

        float startX = -contentWidth * 0.5f;
        RectTransform textRect = _messageText.rectTransform;
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0f, 0.5f);
        textRect.sizeDelta = new Vector2(Mathf.Max(textWidth, 0.01f), textHeight);
        textRect.anchoredPosition = new Vector2(startX, 0f);

        if (!showEmoji)
        {
            return;
        }

        float emojiX = startX + textWidth + gap + emojiWidth * 0.5f;
        if (_emojiSpriteRenderer.transform is RectTransform emojiRect)
        {
            emojiRect.anchorMin = new Vector2(0.5f, 0.5f);
            emojiRect.anchorMax = new Vector2(0.5f, 0.5f);
            emojiRect.pivot = new Vector2(0.5f, 0.5f);
            emojiRect.anchoredPosition = new Vector2(emojiX, 0f);
            return;
        }

        Vector3 emojiPosition = _emojiSpriteRenderer.transform.localPosition;
        emojiPosition.x = emojiX;
        emojiPosition.y = 0f;
        _emojiSpriteRenderer.transform.localPosition = emojiPosition;
    }

    private void ShowFrame(bool playSfx)
    {
        _frameSpriteRenderer.enabled = true;
        gameObject.SetActive(true);
        _remainingDuration = DefaultDuration;
        PlayBounce();
        if (playSfx)
        {
            AudioManager.Instance.PlaySfx(AudioAddressDefine.SfxUiEmoji);
        }
    }

    private void HideImmediate()
    {
        _remainingDuration = 0f;
        StopBounce();
        ClearEmoji();
        ClearMessage();

        if (_frameSpriteRenderer != null)
        {
            _frameSpriteRenderer.enabled = false;
        }
    }

    private void ClearEmoji()
    {
        if (_emojiSpriteRenderer == null)
        {
            return;
        }

        _emojiSpriteRenderer.enabled = false;
        _emojiSpriteRenderer.sprite = null;
    }

    private void ClearMessage()
    {
        if (_messageText == null)
        {
            return;
        }

        _messageText.text = string.Empty;
        _messageText.enabled = false;
    }

    private void PlayBounce()
    {
        StopBounce();
        transform.localScale = Vector3.zero;
        _bounceTween = transform
            .DOScale(_defaultScale, BounceDuration)
            .SetEase(Ease.OutBack, BounceOvershoot)
            .SetLink(gameObject);
    }

    private void StopBounce()
    {
        if (_bounceTween != null && _bounceTween.IsActive())
        {
            _bounceTween.Kill();
        }

        _bounceTween = null;
        transform.localScale = _defaultScale;
    }
}
