using DG.Tweening;
using Dragon.Audio;
using UnityEngine;

/// <summary>
/// 角色头顶表情表现：挂载在 Skin 子节点（建议位于 NameTag 上方）。
/// </summary>
[DisallowMultipleComponent]
public class EntityCharacterEmote : MonoBehaviour
{
    public const float DefaultDuration = 5f;
    private const float BounceDuration = 0.35f;
    private const float BounceOvershoot = 1.2f;
    private const float BreatheHalfDuration = 0.75f;
    private const float BreatheScaleMultiplier = 1.12f;

    [SerializeField] private SpriteRenderer _frameSpriteRenderer;
    [SerializeField] private SpriteRenderer _emojiSpriteRenderer;

    private static readonly Vector2 DefaultEmojiSize = new Vector2(1.8f, 1.8f);
    private static readonly Vector2 DefaultFrameSize = new Vector2(2.2f, 2.2f);

    private float _remainingDuration;
    private Vector3 _defaultScale;
    private Tween _bounceTween;
    private Tween _breathTween;

    private void Awake()
    {
        _defaultScale = transform.localScale;

        if (_frameSpriteRenderer != null)
        {
            _frameSpriteRenderer.drawMode = SpriteDrawMode.Sliced;
            _frameSpriteRenderer.size = DefaultFrameSize;
        }

        if (_emojiSpriteRenderer != null)
        {
            _emojiSpriteRenderer.drawMode = SpriteDrawMode.Sliced;
            _emojiSpriteRenderer.size = DefaultEmojiSize;
        }

        HideImmediate();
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

    public void Play(Sprite sprite, float duration = DefaultDuration)
    {
        if (_frameSpriteRenderer == null || _emojiSpriteRenderer == null || sprite == null)
        {
            return;
        }

        // Sliced 模式下赋值 sprite 会重置 size 为贴图原生尺寸，需先设 sprite 再设置 size。
        _emojiSpriteRenderer.sprite = sprite;
        _frameSpriteRenderer.size = DefaultFrameSize;
        _emojiSpriteRenderer.size = DefaultEmojiSize;
        _frameSpriteRenderer.enabled = true;
        _emojiSpriteRenderer.enabled = true;
        gameObject.SetActive(true);
        _remainingDuration = Mathf.Max(duration, 0.01f);
        PlayBounce();
        AudioManager.Instance.PlaySfx(AudioAddressDefine.SfxUiEmoji);
    }

    public void Stop()
    {
        HideImmediate();
    }

    private void HideImmediate()
    {
        _remainingDuration = 0f;
        StopBreathing();
        StopBounce();

        if (_frameSpriteRenderer != null)
        {
            _frameSpriteRenderer.enabled = false;
        }

        if (_emojiSpriteRenderer != null)
        {
            _emojiSpriteRenderer.enabled = false;
            _emojiSpriteRenderer.sprite = null;
        }
    }

    private void PlayBounce()
    {
        StopBreathing();
        StopBounce();
        transform.localScale = Vector3.zero;
        _bounceTween = transform
            .DOScale(_defaultScale, BounceDuration)
            .SetEase(Ease.OutBack, BounceOvershoot)
            .OnComplete(StartBreathing)
            .SetLink(gameObject);
    }

    private void StartBreathing()
    {
        StopBreathing();
        transform.localScale = _defaultScale;
        Vector3 breatheScale = _defaultScale * BreatheScaleMultiplier;
        _breathTween = transform
            .DOScale(breatheScale, BreatheHalfDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(gameObject);
    }

    private void StopBreathing()
    {
        if (_breathTween != null && _breathTween.IsActive())
        {
            _breathTween.Kill();
        }

        _breathTween = null;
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
