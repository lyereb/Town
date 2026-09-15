using UnityEngine;

[DisallowMultipleComponent]
public class EntitySpriteAnimator : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _renderer;
    [SerializeField] private SpriteAnimationClip[] _clips;

    private SpriteAnimationClip _currentClip;
    private int _frameIndex;
    private float _timer;
    private bool _flipX;

    private void Awake()
    {
        if (_renderer == null)
        {
            _renderer = GetComponent<SpriteRenderer>();
        }
    }

    public void Play(string clipName, bool restart = true)
    {
        SpriteAnimationClip clip = FindClip(clipName);
        if (clip == null || clip.Frames == null || clip.Frames.Length == 0)
        {
            return;
        }

        if (!restart && _currentClip == clip)
        {
            return;
        }

        _currentClip = clip;
        _frameIndex = 0;
        _timer = 0f;
        ApplyFrame();
    }

    public void SetFlipX(bool flip)
    {
        _flipX = flip;
        if (_renderer != null)
        {
            _renderer.flipX = flip;
        }
    }

    public void SetAlpha(float alpha)
    {
        if (_renderer == null)
        {
            return;
        }

        Color color = _renderer.color;
        color.a = Mathf.Clamp01(alpha);
        _renderer.color = color;
    }

    public void ResetAlpha()
    {
        SetAlpha(1f);
    }

    /// <summary>非循环 clip 从第 0 帧播到最后一帧所需时长；单帧或缺失时返回 0。</summary>
    public float GetClipDuration(string clipName)
    {
        SpriteAnimationClip clip = FindClip(clipName);
        if (clip == null || clip.Frames == null || clip.Frames.Length <= 1)
        {
            return 0f;
        }

        float frameDuration = 1f / Mathf.Max(clip.FrameRate, 0.01f);
        return (clip.Frames.Length - 1) * frameDuration;
    }

    public void Tick(float dt)
    {
        if (_currentClip == null || _currentClip.Frames == null || _currentClip.Frames.Length <= 1)
        {
            return;
        }

        if (!_currentClip.Loop && _frameIndex >= _currentClip.Frames.Length - 1)
        {
            return;
        }

        _timer += dt;
        float frameDuration = 1f / Mathf.Max(_currentClip.FrameRate, 0.01f);
        while (_timer >= frameDuration)
        {
            _timer -= frameDuration;
            AdvanceFrame();
            ApplyFrame();
        }
    }

    private void AdvanceFrame()
    {
        if (_currentClip.Loop)
        {
            _frameIndex = (_frameIndex + 1) % _currentClip.Frames.Length;
            return;
        }

        if (_frameIndex < _currentClip.Frames.Length - 1)
        {
            _frameIndex++;
        }
    }

    private void ApplyFrame()
    {
        if (_renderer == null || _currentClip == null || _currentClip.Frames == null || _currentClip.Frames.Length == 0)
        {
            return;
        }

        _renderer.sprite = _currentClip.Frames[_frameIndex];
        _renderer.flipX = _flipX;
    }

    private SpriteAnimationClip FindClip(string clipName)
    {
        if (_clips == null || string.IsNullOrEmpty(clipName))
        {
            return null;
        }

        for (int i = 0; i < _clips.Length; i++)
        {
            if (_clips[i] != null && _clips[i].Name == clipName)
            {
                return _clips[i];
            }
        }

        return null;
    }
}
