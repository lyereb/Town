using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Dragon.Resource;
using UnityEngine;

namespace Dragon.Audio
{
    /// <summary>
    /// 音频管理：BGM / 环境音双通道交叉淡化，音效多通道池；资源通过 ResourceManager（Addressables 地址）加载。
    /// </summary>
    public class AudioManager
    {
        #region Singleton

        protected static AudioManager _instance;

        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new AudioManager();
                }
                return _instance;
            }
        }

        #endregion

        private const int DefaultSfxChannelCount = 8;

        private const int CrossFadeSourceCount = 2;

        private GameObject _root;
        private SfxChannel[] _sfxChannels;
        private SfxChannel _sfxLoopChannel;
        private string _sfxLoopAddress;
        private string _sfxLoopPendingAddress;

        private MusicChannelGroup _bgmGroup;
        private MusicChannelGroup _ambientGroup;

        private float _bgmVolume = GlobalDefine.DefaultBgmVolume;
        private float _ambientVolume = GlobalDefine.DefaultAmbientVolume;
        private float _sfxVolume = GlobalDefine.DefaultSfxVolume;
        private float _defaultMusicFadeInDuration = GlobalDefine.DefaultMusicFadeInDuration;
        private float _defaultMusicFadeOutDuration = GlobalDefine.DefaultMusicFadeOutDuration;

        private bool _backgroundMuted;
        private float _listenerVolumeBeforeBackgroundMute = 1f;

        private sealed class SfxChannel
        {
            public AudioSource Source;
            public int OpId;
            public CancellationTokenSource Cts;
            public bool Busy;
        }

        private sealed class MusicChannelGroup
        {
            public string Name;
            public float MasterVolume;
            public AudioSource[] Sources;
            public string[] Addresses;
            public float[] RelativeVolumes;
            public bool[] PreservePlaybackPositions;
            public Dictionary<string, float> PlaybackPositions;
            public int ActiveIndex = -1;
            public int OpId;
            public CancellationTokenSource FadeCts;
        }

        public float BgmVolume
        {
            get => _bgmVolume;
            set
            {
                _bgmVolume = Mathf.Clamp01(value);
                if (_bgmGroup != null)
                {
                    _bgmGroup.MasterVolume = _bgmVolume;
                }
                ApplyMasterVolume(_bgmGroup);
            }
        }

        public float AmbientVolume
        {
            get => _ambientVolume;
            set
            {
                _ambientVolume = Mathf.Clamp01(value);
                if (_ambientGroup != null)
                {
                    _ambientGroup.MasterVolume = _ambientVolume;
                }
                ApplyMasterVolume(_ambientGroup);
            }
        }

        public float SfxVolume
        {
            get => _sfxVolume;
            set => _sfxVolume = Mathf.Clamp01(value);
        }

        /// <summary>BGM/环境音默认淡入时长（秒）。</summary>
        public float DefaultMusicFadeInDuration
        {
            get => _defaultMusicFadeInDuration;
            set => _defaultMusicFadeInDuration = Mathf.Max(0f, value);
        }

        /// <summary>BGM/环境音默认淡出时长（秒）。</summary>
        public float DefaultMusicFadeOutDuration
        {
            get => _defaultMusicFadeOutDuration;
            set => _defaultMusicFadeOutDuration = Mathf.Max(0f, value);
        }

        /// <param name="sfxChannelCount">音效同时播放上限；全部占用时会抢占第 0 路。</param>
        public void Init(int sfxChannelCount = DefaultSfxChannelCount)
        {
            Shutdown();

            sfxChannelCount = Mathf.Max(1, sfxChannelCount);
            _root = new GameObject("[AudioManager]");
            UnityEngine.Object.DontDestroyOnLoad(_root);

            _bgmGroup = CreateMusicGroup("BGM", _bgmVolume);
            _ambientGroup = CreateMusicGroup("Ambient", _ambientVolume);

            var sfxRoot = new GameObject("SFX");
            sfxRoot.transform.SetParent(_root.transform, false);
            _sfxChannels = new SfxChannel[sfxChannelCount];
            for (var i = 0; i < sfxChannelCount; i++)
            {
                var go = new GameObject($"SFX_{i}");
                go.transform.SetParent(sfxRoot.transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                _sfxChannels[i] = new SfxChannel { Source = src, OpId = 0, Cts = null, Busy = false };
            }

            var loopGo = new GameObject("SFX_Loop");
            loopGo.transform.SetParent(sfxRoot.transform, false);
            var loopSrc = loopGo.AddComponent<AudioSource>();
            loopSrc.playOnAwake = false;
            loopSrc.loop = true;
            _sfxLoopChannel = new SfxChannel { Source = loopSrc, OpId = 0, Cts = null, Busy = false };
        }

        /// <summary>
        /// 进入后台静音：WebGL 上仅改 AudioListener.volume 经常无效，必须同步设 pause。
        /// 回前台恢复 pause/volume。不改动 BGM/Ambient/SFX 各自的音量偏好。
        /// </summary>
        public void SetBackgroundMuted(bool muted)
        {
            if (muted == _backgroundMuted)
            {
                // 已标记静音时仍强制再打一次 pause，避免首次 volume 静音失效后无法补救。
                if (muted)
                {
                    AudioListener.pause = true;
                    AudioListener.volume = 0f;
                }

                return;
            }

            if (muted)
            {
                _listenerVolumeBeforeBackgroundMute = AudioListener.volume;
                AudioListener.volume = 0f;
                AudioListener.pause = true;
                _backgroundMuted = true;
                Debug.Log(
                    $"[AudioManager] Background mute ON, pause={AudioListener.pause}, " +
                    $"listenerVolume={AudioListener.volume:F3}");
            }
            else
            {
                AudioListener.pause = false;
                AudioListener.volume = _listenerVolumeBeforeBackgroundMute;
                _backgroundMuted = false;
                Debug.Log(
                    $"[AudioManager] Background mute OFF, pause={AudioListener.pause}, " +
                    $"listenerVolume={AudioListener.volume:F3}");
            }
        }

        public void Shutdown()
        {
            if (_backgroundMuted)
            {
                AudioListener.pause = false;
                AudioListener.volume = _listenerVolumeBeforeBackgroundMute;
                _backgroundMuted = false;
            }

            StopAndReleaseAllMusicSources(_bgmGroup);
            StopAndReleaseAllMusicSources(_ambientGroup);
            _bgmGroup = null;
            _ambientGroup = null;

            if (_sfxChannels != null)
            {
                foreach (var ch in _sfxChannels)
                {
                    InvalidateAndStopSfxChannel(ch);
                }
                _sfxChannels = null;
            }

            ReleaseSfxLoopChannel();
            _sfxLoopChannel = null;

            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
                _root = null;
            }
        }

        /// <summary>
        /// 立即停止全部 BGM / 环境音 / 音效（含循环音效），不销毁管理器。
        /// 用于关闭 WebView 等需立刻静音的场景。
        /// 须在 Unity 主线程调用：同步停声，不依赖异步续体清理。
        /// </summary>
        public void StopAll()
        {
            StopAndReleaseAllMusicSources(_bgmGroup);
            StopAndReleaseAllMusicSources(_ambientGroup);

            if (_sfxChannels != null)
            {
                foreach (var ch in _sfxChannels)
                {
                    InvalidateAndStopSfxChannel(ch);
                }
            }

            ReleaseSfxLoopChannel();
        }

        public void StopBgm()
        {
            StopBgm(DefaultMusicFadeOutDuration);
        }

        public void StopBgm(float fadeOutDuration)
        {
            StopMusicInternalAsync(_bgmGroup, fadeOutDuration, CancellationToken.None).Forget();
        }

        public void PlayBgm(string address, bool loop = true, float volume = 1f, float? fadeInDuration = null,
            float? fadeOutDuration = null, bool preservePlaybackPosition = false)
        {
            PlayBgmAsync(address, loop, volume, fadeInDuration, fadeOutDuration, CancellationToken.None,
                preservePlaybackPosition).Forget();
        }

        public async UniTask PlayBgmAsync(string address, bool loop = true, float volume = 1f, float? fadeInDuration = null,
            float? fadeOutDuration = null,
            CancellationToken cancellationToken = default,
            bool preservePlaybackPosition = false)
        {
            if (string.IsNullOrEmpty(address))
            {
                Debug.LogWarning("[AudioManager] BGM 地址为空");
                return;
            }

            if (_bgmGroup == null || _bgmGroup.Sources == null)
            {
                Debug.LogWarning("[AudioManager] 未初始化，请先调用 Init()");
                return;
            }
            await PlayMusicAsync(_bgmGroup, address, loop, volume, fadeInDuration, fadeOutDuration, cancellationToken,
                preservePlaybackPosition);
        }

        public void StopAmbient()
        {
            StopAmbient(DefaultMusicFadeOutDuration);
        }

        public void StopAmbient(float fadeOutDuration)
        {
            StopMusicInternalAsync(_ambientGroup, fadeOutDuration, CancellationToken.None).Forget();
        }

        public void PlayAmbient(string address, bool loop = true, float volume = 1f, float? fadeInDuration = null,
            float? fadeOutDuration = null)
        {
            PlayAmbientAsync(address, loop, volume, fadeInDuration, fadeOutDuration, CancellationToken.None).Forget();
        }

        public async UniTask PlayAmbientAsync(string address, bool loop = true, float volume = 1f,
            float? fadeInDuration = null, float? fadeOutDuration = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(address))
            {
                Debug.LogWarning("[AudioManager] 环境音地址为空");
                return;
            }

            if (_ambientGroup == null || _ambientGroup.Sources == null)
            {
                Debug.LogWarning("[AudioManager] 未初始化，请先调用 Init()");
                return;
            }
            await PlayMusicAsync(_ambientGroup, address, loop, volume, fadeInDuration, fadeOutDuration, cancellationToken,
                preservePlaybackPosition: false);
        }

        public void PlaySfx(string address, float volume = 1f)
        {
            PlaySfxAsync(address, volume, CancellationToken.None).Forget();
        }

        /// <summary>音效播放完成（或被取消/抢占）后完成。</summary>
        public UniTask PlaySfxAsync(string address, float volume = 1f,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(address))
            {
                // Debug.LogWarning("[AudioManager] 音效地址为空");
                return UniTask.CompletedTask;
            }

            var ch = AcquireSfxChannel();
            var opId = ch.OpId;
            return SfxPlayRoutine(ch, opId, address, volume, cancellationToken);
        }

        /// <summary>
        /// 播放循环音效（独立通道，不被普通 SFX 池抢占）。同地址已在播则只刷新音量。
        /// </summary>
        public void PlaySfxLoop(string address, float volume = 1f)
        {
            PlaySfxLoopAsync(address, volume, CancellationToken.None).Forget();
        }

        public async UniTask PlaySfxLoopAsync(string address, float volume = 1f,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(address))
            {
                return;
            }

            SfxChannel ch;
            int opId;
            string addressToRelease = null;
            if (_sfxLoopChannel == null || _sfxLoopChannel.Source == null)
            {
                Debug.LogWarning("[AudioManager] 未初始化，请先调用 Init()");
                return;
            }

            ch = _sfxLoopChannel;
            if (string.Equals(_sfxLoopAddress, address, StringComparison.Ordinal) ||
                string.Equals(_sfxLoopPendingAddress, address, StringComparison.Ordinal))
            {
                if (ch.Source.isPlaying)
                {
                    ch.Source.volume = Mathf.Clamp01(volume) * _sfxVolume;
                }
                return;
            }

            if (!string.IsNullOrEmpty(_sfxLoopAddress))
            {
                addressToRelease = _sfxLoopAddress;
                _sfxLoopAddress = null;
            }

            if (ch.Source.clip != null)
            {
                ch.Source.Stop();
                ch.Source.clip = null;
            }

            PrepareChannel(ch);
            _sfxLoopPendingAddress = address;
            opId = ch.OpId;

            if (!string.IsNullOrEmpty(addressToRelease))
            {
                ResourceManager.Instance.Release<AudioClip>(addressToRelease);
            }

            var loaded = false;
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(ch.Cts.Token, cancellationToken);
            var ct = linked.Token;

            try
            {
                var clip = await ResourceManager.Instance.LoadAssetAsync<AudioClip>(address);
                loaded = true;

                if (ch.OpId != opId || ct.IsCancellationRequested)
                {
                    return;
                }

                ch.Source.clip = clip;
                ch.Source.loop = true;
                ch.Source.volume = Mathf.Clamp01(volume) * _sfxVolume;
                ch.Source.Play();
                _sfxLoopAddress = address;
                _sfxLoopPendingAddress = null;
                loaded = false; // 所有权交给循环通道，StopSfxLoop 时释放
            }
            catch (OperationCanceledException)
            {
                // 正常取消
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AudioManager] 循环音效加载失败: {address}, {ex.Message}");
            }
            finally
            {
                if (loaded)
                {
                    ResourceManager.Instance.Release<AudioClip>(address);
                }

                if (ch.OpId == opId)
                {
                    if (ch.Source == null || !ch.Source.isPlaying)
                    {
                        ch.Busy = false;
                        if (string.Equals(_sfxLoopPendingAddress, address, StringComparison.Ordinal))
                        {
                            _sfxLoopPendingAddress = null;
                        }
                    }
                }
            }
        }

        /// <summary>停止循环音效通道。</summary>
        public void StopSfxLoop()
        {
            ReleaseSfxLoopChannel();
        }

        private void ReleaseSfxLoopChannel()
        {
            if (_sfxLoopChannel == null)
            {
                return;
            }

            var ch = _sfxLoopChannel;
            InvalidateAndStopSfxChannel(ch);
            _sfxLoopPendingAddress = null;
            if (!string.IsNullOrEmpty(_sfxLoopAddress))
            {
                ResourceManager.Instance.Release<AudioClip>(_sfxLoopAddress);
                _sfxLoopAddress = null;
            }
        }

        private SfxChannel AcquireSfxChannel()
        {
            if (_sfxChannels == null || _sfxChannels.Length == 0)
            {
                throw new InvalidOperationException("[AudioManager] 未初始化，请先调用 Init()");
            }

            for (var i = 0; i < _sfxChannels.Length; i++)
            {
                var ch = _sfxChannels[i];
                if (!ch.Busy)
                {
                    PrepareChannel(ch);
                    return ch;
                }
            }

            var victim = _sfxChannels[0];
            CancelAndDisposeChannelCts(victim);
            if (victim.Source != null)
            {
                victim.Source.Stop();
                victim.Source.clip = null;
            }
            PrepareChannel(victim);
            return victim;
        }

        private static void PrepareChannel(SfxChannel ch)
        {
            ch.Busy = true;
            ch.OpId++;
            CancelAndDisposeChannelCts(ch);
            ch.Cts = new CancellationTokenSource();
        }

        /// <summary>作废进行中的异步播放并同步停掉通道（主线程）。</summary>
        private static void InvalidateAndStopSfxChannel(SfxChannel ch)
        {
            if (ch == null)
            {
                return;
            }

            ch.OpId++;
            CancelAndDisposeChannelCts(ch);
            if (ch.Source != null)
            {
                ch.Source.Stop();
                ch.Source.clip = null;
            }
            ch.Busy = false;
        }

        private static void CancelAndDisposeChannelCts(SfxChannel ch)
        {
            var cts = ch.Cts;
            ch.Cts = null;
            if (cts == null)
            {
                return;
            }

            try
            {
                cts.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // 已被别处 Dispose
            }

            cts.Dispose();
        }

        private async UniTask SfxPlayRoutine(SfxChannel ch, int opId, string address, float volume,
            CancellationToken externalCt)
        {
            var loaded = false;
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(ch.Cts.Token, externalCt);
            var ct = linked.Token;

            try
            {
                var clip = await ResourceManager.Instance.LoadAssetAsync<AudioClip>(address);
                loaded = true;

                if (ch.OpId != opId || ct.IsCancellationRequested)
                {
                    return;
                }

                ch.Source.clip = clip;
                ch.Source.volume = Mathf.Clamp01(volume) * _sfxVolume;
                ch.Source.Play();

                await UniTask.WaitUntil(() => !ch.Source.isPlaying, PlayerLoopTiming.Update, ct);
            }
            catch (OperationCanceledException)
            {
                // 正常取消或抢占
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AudioManager] 音效加载失败: {address}, {ex.Message}");
            }
            finally
            {
                if (ch.OpId == opId)
                {
                    if (ch.Source != null)
                    {
                        ch.Source.Stop();
                        ch.Source.clip = null;
                    }

                    ch.Busy = false;
                }

                if (loaded)
                {
                    ResourceManager.Instance.Release<AudioClip>(address);
                }
            }
        }

        private async UniTask PlayMusicAsync(MusicChannelGroup group, string address, bool loop, float volume,
            float? fadeInDuration, float? fadeOutDuration, CancellationToken cancellationToken,
            bool preservePlaybackPosition)
        {
            if (group == null || group.Sources == null)
            {
                return;
            }

            if (group.ActiveIndex >= 0 &&
                string.Equals(group.Addresses[group.ActiveIndex], address, StringComparison.Ordinal) &&
                group.Sources[group.ActiveIndex] != null &&
                group.Sources[group.ActiveIndex].isPlaying)
            {
                group.PreservePlaybackPositions[group.ActiveIndex] = preservePlaybackPosition;
                if (!preservePlaybackPosition)
                {
                    group.PlaybackPositions.Remove(address);
                }
                return;
            }

            var opId = ++group.OpId;
            var resolvedFadeInDuration = Mathf.Max(0f, fadeInDuration ?? DefaultMusicFadeInDuration);
            var resolvedFadeOutDuration = Mathf.Max(0f, fadeOutDuration ?? DefaultMusicFadeOutDuration);
            var nextIndex = group.ActiveIndex == 0 ? 1 : 0;

            var loaded = false;
            try
            {
                var clip = await ResourceManager.Instance.LoadAssetAsync<AudioClip>(address);
                loaded = true;

                if (opId != group.OpId)
                {
                    return;
                }

                var oldIndex = group.ActiveIndex;
                var targetSource = group.Sources[nextIndex];
                SavePlaybackPosition(group, nextIndex);
                ReleaseClipAt(group, nextIndex);
                targetSource.Stop();
                targetSource.clip = clip;
                targetSource.loop = loop;
                group.Addresses[nextIndex] = address;
                loaded = false; // 所有权交给通道，由 ReleaseClipAt 释放
                group.PreservePlaybackPositions[nextIndex] = preservePlaybackPosition;
                var targetRelativeVolume = Mathf.Clamp01(volume);
                group.RelativeVolumes[nextIndex] = targetRelativeVolume;
                targetSource.volume = 0f;
                ApplySavedPlaybackPosition(group, targetSource, address, preservePlaybackPosition);
                targetSource.Play();

                CancelActiveFade(group);
                group.FadeCts = new CancellationTokenSource();
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(group.FadeCts.Token, cancellationToken);
                var ct = linked.Token;
                var targetVolume = targetRelativeVolume * group.MasterVolume;

                if (oldIndex >= 0 && group.Sources[oldIndex] != null && group.Sources[oldIndex].isPlaying)
                {
                    var fadeInTask = FadeSourceVolumeAsync(group.Sources[nextIndex], targetVolume, resolvedFadeInDuration, ct);
                    var fadeOutTask = FadeSourceVolumeAsync(group.Sources[oldIndex], 0f, resolvedFadeOutDuration, ct);
                    await UniTask.WhenAll(fadeInTask, fadeOutTask);
                    if (opId != group.OpId)
                    {
                        return;
                    }

                    SavePlaybackPosition(group, oldIndex);
                    group.Sources[oldIndex].Stop();
                    group.Sources[oldIndex].clip = null;
                    group.RelativeVolumes[oldIndex] = 0f;
                    group.PreservePlaybackPositions[oldIndex] = false;
                    ReleaseClipAt(group, oldIndex);
                }
                else
                {
                    await FadeSourceVolumeAsync(group.Sources[nextIndex], targetVolume, resolvedFadeInDuration, ct);
                    if (opId != group.OpId)
                    {
                        return;
                    }
                }

                group.ActiveIndex = nextIndex;
            }
            catch (OperationCanceledException)
            {
                // 取消时若尚未交给通道，则在 finally 释放
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AudioManager] {group.Name} 异常: {address}, {ex}");
            }
            finally
            {
                if (loaded)
                {
                    ResourceManager.Instance.Release<AudioClip>(address);
                }
            }
        }

        private static async UniTask FadeSourceVolumeAsync(AudioSource source, float targetVolume, float duration,
            CancellationToken externalCt)
        {
            if (source == null)
            {
                return;
            }

            DOTween.Kill(source);

            var resolvedVolume = Mathf.Max(0f, targetVolume);
            if (duration <= 0f)
            {
                source.volume = resolvedVolume;
                return;
            }

            try
            {
                var tween = source
                    .DOFade(resolvedVolume, Mathf.Max(0.01f, duration))
                    .SetUpdate(true);
                await tween.AsyncWaitForCompletion()
                    .AsUniTask()
                    .AttachExternalCancellation(externalCt);
                source.volume = resolvedVolume;
            }
            catch (OperationCanceledException)
            {
                // 淡化被新请求打断属于正常情况
            }
        }

        private static void ApplySavedPlaybackPosition(MusicChannelGroup group, AudioSource source, string address,
            bool preservePlaybackPosition)
        {
            if (!preservePlaybackPosition)
            {
                group.PlaybackPositions.Remove(address);
                return;
            }

            if (source?.clip == null ||
                !group.PlaybackPositions.TryGetValue(address, out float playbackPosition) ||
                source.clip.length <= 0f)
            {
                return;
            }

            source.time = Mathf.Repeat(playbackPosition, source.clip.length);
        }

        private static void SavePlaybackPosition(MusicChannelGroup group, int index)
        {
            if (group?.Sources == null ||
                index < 0 ||
                index >= group.Sources.Length ||
                !group.PreservePlaybackPositions[index] ||
                string.IsNullOrEmpty(group.Addresses[index]))
            {
                return;
            }

            AudioSource source = group.Sources[index];
            if (source?.clip == null)
            {
                return;
            }

            group.PlaybackPositions[group.Addresses[index]] = source.time;
        }

        private async UniTask StopMusicInternalAsync(MusicChannelGroup group, float fadeOutDuration, CancellationToken cancellationToken)
        {
            if (group == null || group.Sources == null || group.ActiveIndex < 0)
            {
                return;
            }

            group.OpId++;
            var index = group.ActiveIndex;
            var source = group.Sources[index];

            CancelActiveFade(group);
            group.FadeCts = new CancellationTokenSource();
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(group.FadeCts.Token, cancellationToken);
            var ct = linked.Token;

            if (source != null && source.isPlaying)
            {
                await FadeSourceVolumeAsync(source, 0f, Mathf.Max(0f, fadeOutDuration), ct);
                SavePlaybackPosition(group, index);
                source.Stop();
                source.clip = null;
            }

            group.RelativeVolumes[index] = 0f;
            group.PreservePlaybackPositions[index] = false;
            ReleaseClipAt(group, index);
            group.ActiveIndex = -1;
        }

        private MusicChannelGroup CreateMusicGroup(string groupName, float initialVolume)
        {
            var groupGo = new GameObject(groupName);
            groupGo.transform.SetParent(_root.transform, false);
            var sources = new AudioSource[CrossFadeSourceCount];

            for (var i = 0; i < CrossFadeSourceCount; i++)
            {
                var go = new GameObject($"{groupName}_{i}");
                go.transform.SetParent(groupGo.transform, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.volume = 0f;
                sources[i] = source;
            }

            if (sources.Length > 0)
            {
                sources[0].volume = initialVolume;
            }

            return new MusicChannelGroup
            {
                Name = groupName,
                MasterVolume = Mathf.Clamp01(initialVolume),
                Sources = sources,
                Addresses = new string[CrossFadeSourceCount],
                RelativeVolumes = new float[CrossFadeSourceCount],
                PreservePlaybackPositions = new bool[CrossFadeSourceCount],
                PlaybackPositions = new Dictionary<string, float>(),
                ActiveIndex = -1,
                OpId = 0,
                FadeCts = null
            };
        }

        private void StopAndReleaseAllMusicSources(MusicChannelGroup group)
        {
            if (group == null || group.Sources == null)
            {
                return;
            }

            group.OpId++;
            group.ActiveIndex = -1;
            CancelActiveFade(group);

            for (var i = 0; i < group.Sources.Length; i++)
            {
                if (group.Sources[i] != null)
                {
                    group.Sources[i].Stop();
                    group.Sources[i].clip = null;
                }
                group.RelativeVolumes[i] = 0f;
                group.PreservePlaybackPositions[i] = false;
                ReleaseClipAt(group, i);
            }

            group.PlaybackPositions.Clear();
        }

        private static void ReleaseClipAt(MusicChannelGroup group, int index)
        {
            if (group?.Addresses == null || index < 0 || index >= group.Addresses.Length)
            {
                return;
            }

            var address = group.Addresses[index];
            group.Addresses[index] = null;
            if (!string.IsNullOrEmpty(address))
            {
                ResourceManager.Instance.Release<AudioClip>(address);
            }
        }

        private static void CancelActiveFade(MusicChannelGroup group)
        {
            KillFadeTweensOnGroup(group);
            CancelAndDisposeFade(ref group.FadeCts);
        }

        private static void KillFadeTweensOnGroup(MusicChannelGroup group)
        {
            if (group?.Sources == null)
            {
                return;
            }

            for (var i = 0; i < group.Sources.Length; i++)
            {
                if (group.Sources[i] != null)
                {
                    DOTween.Kill(group.Sources[i]);
                }
            }
        }

        private static void CancelAndDisposeFade(ref CancellationTokenSource cts)
        {
            var local = cts;
            cts = null;
            if (local == null)
            {
                return;
            }

            try
            {
                local.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // 已被别处 Dispose
            }

            local.Dispose();
        }

        private static void ApplyMasterVolume(MusicChannelGroup group)
        {
            if (group == null || group.Sources == null)
            {
                return;
            }

            for (var i = 0; i < group.Sources.Length; i++)
            {
                if (group.Sources[i] != null)
                {
                    group.Sources[i].volume = group.RelativeVolumes[i] * group.MasterVolume;
                }
            }
        }
    }
}