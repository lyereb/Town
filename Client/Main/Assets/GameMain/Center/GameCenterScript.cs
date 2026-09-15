using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dragon.Library
{
    public class GameCenterScript : MonoBehaviour
    {

        private static GameCenterScript _instance;

        public static void Create()
        {
            //创建GameMain
            if (_instance == null)
            {
                GameObject go = new GameObject("[GameMain]");
                _instance = go.AddComponent<GameCenterScript>();
            }
        }

        private bool _isCreated = false;

        /// <summary>进入后台时的 realtimeSinceStartup；&lt; 0 表示当前不在后台计时中。</summary>
        private float _backgroundEnterRealtime = -1f;

        /// <summary>
        /// Native 已通知 pause 且尚未 resume。为 true 时忽略 Unity 系统 Focus/Pause 的“回前台”，
        /// 避免 WebView 在锁屏/切后台时误触发 focus 把音量恢复。
        /// </summary>
        private bool _nativePaused;

        private void Awake()
        {
            Debug.Log("GameCenterScript Awake");
            Application.quitting -= DoApplicationQuit;
            Application.quitting += DoApplicationQuit;
            TimeUtils.Update(Time.deltaTime);
        }

        private void Start()
        {
            Debug.Log("GameCenterScript Start");
            DontDestroyOnLoad(gameObject);

            if (!_isCreated)
            {
                _isCreated = true;
                GameCenter.CreateSystem();
                GameCenter.Initialize();
                SceneManager.LoadScene(GlobalDefine.MainMenuSceneName);
            }
            Debug.Log("GameCenterScript End");
        }

        void Update()
        {
            if (_isCreated)
            {
                try
                {
                    TimeUtils.Update(Time.deltaTime);
                    GameCenter.Update(Time.deltaTime);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        void FixedUpdate()
        {
            if (_isCreated)
            {
                GameCenter.FixedUpdate(Time.deltaTime);
            }
        }

        void LateUpdate()
        {
            if (_isCreated)
            {
                GameCenter.LateUpdate(Time.deltaTime);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                MarkBackgroundEnter("OnApplicationPause");
            }
            else
            {
                LogBackgroundResume("OnApplicationPause");
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                MarkBackgroundEnter("OnApplicationFocus");
            }
            else
            {
                LogBackgroundResume("OnApplicationFocus");
            }
        }

        /// <summary>
        /// Native / 系统 Pause·Focus 共用入口。多次进入只生效一次（静音）。
        /// </summary>
        public static void NotifyBackgroundEnter(string source)
        {
            if (_instance == null)
            {
                GameCenter.OnBackgroundEnter();
                return;
            }

            _instance.MarkBackgroundEnter(source);
        }

        /// <summary>
        /// Native / 系统 Pause·Focus 共用入口。多次回前台只生效一次（恢复音量 + 软同步）。
        /// </summary>
        public static void NotifyForegroundResume(string source)
        {
            if (_instance == null)
            {
                GameCenter.OnForegroundResume();
                return;
            }

            _instance.LogBackgroundResume(source);
        }

        private void MarkBackgroundEnter(string source)
        {
            bool fromNative = source == JSBridgeMethod.OnGamePause;
            if (fromNative)
            {
                _nativePaused = true;
            }

            // Pause / Focus / Native onGamePause 可能先后触发，只记第一次进入后台的时间。
            if (_backgroundEnterRealtime < 0f)
            {
                _backgroundEnterRealtime = Time.realtimeSinceStartup;
                if (_isCreated)
                {
                    GameCenter.OnBackgroundEnter();
                }
            }
            else if (fromNative && _isCreated)
            {
                // 已在后台态，仍强制再静音一次（补救 WebGL volume 静音失效 / 中间被误恢复）。
                GameCenter.OnBackgroundEnter();
            }

            Debug.Log(
                $"[GameCenterScript] {source} enter background, " +
                $"nativePaused={_nativePaused}, focus={Application.isFocused}, " +
                $"realtime={Time.realtimeSinceStartup:F3}");
        }

        private void LogBackgroundResume(string source)
        {
            bool fromNative = source == JSBridgeMethod.OnGameResume;
            if (fromNative)
            {
                _nativePaused = false;
            }
            else if (_nativePaused)
            {
                // Native 仍视为后台时，忽略系统 Focus/Pause 的回前台，防止音量被误开。
                Debug.Log(
                    $"[GameCenterScript] {source} resume ignored (native still paused), " +
                    $"realtime={Time.realtimeSinceStartup:F3}");
                return;
            }

            // Pause / Focus / Native onGameResume 回前台可能连着触发多次，时长只在第一次有效计时上打印。
            if (_backgroundEnterRealtime < 0f)
            {
                if (fromNative && _isCreated)
                {
                    Debug.Log(
                        $"[GameCenterScript] {source} resume foreground without background timer " +
                        $"(e.g. hide/show), realtime={Time.realtimeSinceStartup:F3}");
                    GameCenter.OnForegroundResume();
                }
                else
                {
                    Debug.Log(
                        $"[GameCenterScript] {source} resume foreground (already resumed), " +
                        $"realtime={Time.realtimeSinceStartup:F3}");
                }

                return;
            }

            float duration = Time.realtimeSinceStartup - _backgroundEnterRealtime;
            _backgroundEnterRealtime = -1f;

            Debug.Log(
                $"[GameCenterScript] {source} resume foreground, " +
                $"backgroundDuration={duration:F3}s, realtime={Time.realtimeSinceStartup:F3}");

            if (_isCreated)
            {
                GameCenter.OnForegroundResume();
            }
        }

        void DoApplicationQuit()
        {
            if (_isCreated)
            {
                GameCenter.ApplicationQuit();
            }
        }
    }
}