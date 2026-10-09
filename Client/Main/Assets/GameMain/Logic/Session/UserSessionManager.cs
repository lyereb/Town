using System;
using Newtonsoft.Json;
using UnityEngine;
using Dragon.Library;

namespace Dragon.Logic
{
    /// <summary>
    /// 管理 Native 注入的用户会话信息，与本地游戏存档分离。
    /// </summary>
    public class UserSessionManager
    {
        #region //静态变量

        protected static UserSessionManager _instance;

        public static UserSessionManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new UserSessionManager();
                }

                return _instance;
            }
        }

        #endregion

        private bool _initialized;

        public UserSessionInfo Session { get; private set; }

        public bool IsReady => Session != null;

        /// <summary>
        /// 用户会话就绪时触发（收到 userInfo 后）。
        /// </summary>
        public event Action<UserSessionInfo> SessionReady;

        /// <summary>
        /// 注册 JSBridge userInfo 回调。须在 JSBManager 发送 unityReady 之前调用。
        /// </summary>
        public void Init()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            JSBManager.Instance.RegisterHandler(JSBridgeMethod.UserInfo, OnUserInfo);
        }

        public void Clear()
        {
            if (_initialized)
            {
                JSBManager.Instance.UnregisterHandler(JSBridgeMethod.UserInfo);
                _initialized = false;
            }

            Session = null;
        }

        private void OnUserInfo(string json)
        {
            // userInfo 仅首次进游戏需要；后台恢复时 Native 可能再推，直接忽略。
            if (Session != null)
            {
                Debug.LogWarning(
                    "[UserSessionManager] Ignore duplicate userInfo, session already ready. " +
                    $"gameId={Session.GameId}, userId={Session.UserId}");
                return;
            }

            if (string.IsNullOrEmpty(json))
            {
                Debug.LogWarning("[UserSessionManager] userInfo payload is empty.");
                return;
            }

            try
            {
                UserSessionInitMessage message = JsonConvert.DeserializeObject<UserSessionInitMessage>(json);
                UserSessionInfo info = message?.Data;
                if (message == null || info == null)
                {
                    Debug.LogError("[UserSessionManager] userInfo invalid: " + json);
                    return;
                }

                Session = info;
                Debug.Log(
                    $"[UserSessionManager] Session ready. gameId={info.GameId}, userId={info.UserId}, userName={info.UserName}");
                SessionReady?.Invoke(info);
            }
            catch (JsonException ex)
            {
                Debug.LogError("[UserSessionManager] Failed to parse userInfo: " + ex.Message);
            }
        }
    }
}
