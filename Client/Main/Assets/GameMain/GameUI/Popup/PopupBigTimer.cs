using System.Collections;
using DG.Tweening;
using Dragon.Audio;
using TMPro;
using UnityEngine;

public class PopupBigTimerData : PopupBaseData
{
    /// <summary>从该秒数开始往下播到 1（通常为 5）。</summary>
    public int startSeconds = 5;
}

/// <summary>
/// 阶段紧急倒计时大字：打开后内部自播 5→1，每秒 ScaleIn 一个数字、展示 0.7s 后隐藏，播完关闭。
/// </summary>
public class PopupBigTimer : PopupBase<PopupBigTimerData>
{
    public const string PopupAddress = "popup_big_timer";

    private const float DisplayDuration = 0.7f;
    private const float TickIntervalSeconds = 1f;
    private const float ScaleInDuration = 0.25f;
    private const float ScaleInOvershoot = 1.2f;

    [SerializeField] private TextMeshProUGUI _timerText;
    [SerializeField] private RectTransform _digitRect;

    private Vector3 _digitDefaultScale = Vector3.one;
    private Tween _scaleTween;
    private Coroutine _sequenceCoroutine;

    private void Awake()
    {
        if (_digitRect == null && _timerText != null)
        {
            _digitRect = _timerText.rectTransform;
        }

        if (_digitRect != null)
        {
            _digitDefaultScale = _digitRect.localScale;
        }
    }

    protected override void OnOpen(PopupBigTimerData data)
    {
        StopSequenceIfRunning();
        KillScaleTween();

        int startSeconds = data != null ? data.startSeconds : 5;
        if (startSeconds < 1)
        {
            Close();
            return;
        }

        SetDigitVisible(false);
        _sequenceCoroutine = StartCoroutine(PlayCountdownSequence(startSeconds));
    }

    protected override void OnClose()
    {
        StopSequenceIfRunning();
        KillScaleTween();
        SetDigitVisible(false);
    }

    private IEnumerator PlayCountdownSequence(int startSeconds)
    {
        for (int remaining = startSeconds; remaining >= 1; remaining--)
        {
            ShowDigit(remaining);
            yield return new WaitForSecondsRealtime(DisplayDuration);
            SetDigitVisible(false);

            if (remaining > 1)
            {
                float gap = TickIntervalSeconds - DisplayDuration;
                if (gap > 0f)
                {
                    yield return new WaitForSecondsRealtime(gap);
                }
            }
        }

        _sequenceCoroutine = null;
        Close();
    }

    private void ShowDigit(int remainingSeconds)
    {
        if (_timerText != null)
        {
            _timerText.text = remainingSeconds.ToString();
        }

        SetDigitVisible(true);
        PlayScaleIn();
        AudioManager.Instance.PlaySfx(AudioAddressDefine.SfxUiTimerTick);
    }

    private void PlayScaleIn()
    {
        if (_digitRect == null)
        {
            return;
        }

        KillScaleTween();
        _digitRect.localScale = Vector3.zero;
        _scaleTween = _digitRect
            .DOScale(_digitDefaultScale, ScaleInDuration)
            .SetEase(Ease.OutBack, ScaleInOvershoot)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    private void SetDigitVisible(bool visible)
    {
        if (_digitRect == null)
        {
            return;
        }

        if (!visible)
        {
            KillScaleTween();
            _digitRect.localScale = _digitDefaultScale;
        }

        _digitRect.gameObject.SetActive(visible);
    }

    private void KillScaleTween()
    {
        if (_scaleTween != null && _scaleTween.IsActive())
        {
            _scaleTween.Kill();
        }

        _scaleTween = null;
    }

    private void StopSequenceIfRunning()
    {
        if (_sequenceCoroutine == null)
        {
            return;
        }

        StopCoroutine(_sequenceCoroutine);
        _sequenceCoroutine = null;
    }
}
