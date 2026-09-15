using System;
using Dragon.Library;
using UnityEngine;

/// <summary>
/// 场景物件序列帧播放器。自行 Update 推进，使用 TimeUtils.DeltaTime 与全局游戏速度一致。
/// 支持：初始停第一帧、Awake 自动播放默认 clip、非循环播完停最后一帧、循环播放。
/// </summary>
[DisallowMultipleComponent]
public class SceneSpriteAnimator : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _renderer;
    [SerializeField] private SpriteAnimationClip[] _clips;
    [SerializeField] private string _defaultClip;
    [SerializeField] private bool _showDefaultFirstFrameOnAwake = true;
    [Tooltip("Awake 时自动 Play Default Clip。开启后优先于仅显示第一帧。")]
    [SerializeField] private bool _playDefaultClipOnAwake;

    private SpriteAnimationClip _currentClip;
    private int _frameIndex;
    private float _timer;
    private bool _isPlaying;

    public bool IsPlaying => _isPlaying;
    public string CurrentClipName => _currentClip != null ? _currentClip.Name : null;

    public event Action<string> OnClipComplete;

    private void Awake()
    {
        if (_renderer == null)
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        ApplyDefaultClipOnAwake();
    }

    private void Update()
    {
        Tick(TimeUtils.DeltaTime);
    }

    private void ApplyDefaultClipOnAwake()
    {
        if (string.IsNullOrEmpty(_defaultClip))
        {
            return;
        }

        if (_playDefaultClipOnAwake)
        {
            Play(_defaultClip);
            return;
        }

        if (_showDefaultFirstFrameOnAwake)
        {
            ShowFirstFrame(_defaultClip);
        }
    }

    public void ShowFirstFrame(string clipName)
    {
        if (!TrySelectClip(clipName, out SpriteAnimationClip clip))
        {
            return;
        }

        _isPlaying = false;
        _currentClip = clip;
        _frameIndex = 0;
        _timer = 0f;
        ApplyFrame();
    }

    public void ShowLastFrame(string clipName)
    {
        if (!TrySelectClip(clipName, out SpriteAnimationClip clip))
        {
            return;
        }

        _isPlaying = false;
        _currentClip = clip;
        _frameIndex = Mathf.Max(clip.Frames.Length - 1, 0);
        _timer = 0f;
        ApplyFrame();
    }

    public void Play(string clipName, bool restart = true)
    {
        if (!TrySelectClip(clipName, out SpriteAnimationClip clip))
        {
            return;
        }

        if (!restart && _isPlaying && _currentClip == clip)
        {
            return;
        }

        _currentClip = clip;
        _frameIndex = 0;
        _timer = 0f;
        _isPlaying = true;
        ApplyFrame();

        if (clip.Frames.Length <= 1 && !clip.Loop)
        {
            CompleteCurrentClip();
        }
    }

    public void Stop(bool holdLastFrame = false)
    {
        _isPlaying = false;
        _timer = 0f;

        if (_currentClip == null || _currentClip.Frames == null || _currentClip.Frames.Length == 0)
        {
            return;
        }

        _frameIndex = holdLastFrame
            ? Mathf.Max(_currentClip.Frames.Length - 1, 0)
            : 0;
        ApplyFrame();
    }

    public void Tick(float dt)
    {
        if (!_isPlaying || _currentClip == null || _currentClip.Frames == null || _currentClip.Frames.Length <= 1)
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

            if (!_isPlaying)
            {
                break;
            }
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

        if (_frameIndex >= _currentClip.Frames.Length - 1)
        {
            CompleteCurrentClip();
        }
    }

    private void CompleteCurrentClip()
    {
        if (!_isPlaying || _currentClip == null)
        {
            return;
        }

        _isPlaying = false;
        OnClipComplete?.Invoke(_currentClip.Name);
    }

    private void ApplyFrame()
    {
        if (_renderer == null || _currentClip == null || _currentClip.Frames == null || _currentClip.Frames.Length == 0)
        {
            return;
        }

        _renderer.sprite = _currentClip.Frames[_frameIndex];
    }

    private bool TrySelectClip(string clipName, out SpriteAnimationClip clip)
    {
        clip = FindClip(clipName);
        return clip != null && clip.Frames != null && clip.Frames.Length > 0;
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
