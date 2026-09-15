using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AOT;
using Dragon.Audio;
using Newtonsoft.Json;
using UnityEngine;

namespace Dragon.Library
{
    /// <summary>
    /// WebGL 与原生 App（Android WebView / iOS WKWebView）通信管理器。
    /// </summary>
    public class JSBManager
    {
        #region Singleton

        private static JSBManager _instance;

        public static JSBManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new JSBManager();
                    JSBridgeRootScript.Create(_instance);
                }

                return _instance;
            }
        }

        #endregion

        private delegate void NativeMessageHandlerDelegate(string method, string data);

        private readonly Dictionary<string, Action<string>> _handlers =
            new Dictionary<string, Action<string>>(StringComparer.Ordinal);

        private readonly Dictionary<string, Action<JSBMessage>> _messageHandlers =
            new Dictionary<string, Action<JSBMessage>>(StringComparer.Ordinal);

        private bool _initialized;
        private bool _generalMessageDispatcherRegistered;

        public bool IsNativeAvailable { get; private set; }

        /// <summary>当前是否运行在 Android WebView（存在 window.AndroidBridge）。</summary>
        public bool IsAndroidNative { get; private set; }

        /// <summary>
        /// 为 true 时拒收入站通用消息（onGameMessage）。
        /// Unity→Native 与 method 通道（userInfo / onGamePause / onGameResume 等）不受影响。
        /// </summary>
        public bool IgnoreIncomingMessages { get; set; }

        public void Init()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;

#if UNITY_WEBGL && !UNITY_EDITOR
            JSBridge_SetNativeMessageHandler(OnNativeMessageFromJS);
            JSBridge_Init();
            IsNativeAvailable = JSBridge_IsNativeAvailable() != 0;
            IsAndroidNative = JSBridge_IsAndroidNative() != 0;
            Debug.Log($"[JSBridge] Initialized. NativeAvailable={IsNativeAvailable}, AndroidNative={IsAndroidNative}");
            CallNative(JSBridgeMethod.UnityReady, "{}");
#else
            IsNativeAvailable = false;
            IsAndroidNative = false;
            Debug.Log("[JSBridge] Editor / non-WebGL mode, native bridge disabled.");
#endif
        }

        /// <summary>Unity → Native，发送通用信封消息。</summary>
        public void SendMessage(string eventName, string data = "")
        {
            if (string.IsNullOrEmpty(eventName))
            {
                Debug.LogError("[JSBridge] SendMessage: event is empty.");
                return;
            }

            CallNative(JSBridgeMethod.SendGeneralMessage, JSBMessage.ToJson(eventName, data));
        }

        /// <summary>Unity → Native，将 payload 序列化为 JSON 后放入 data 字段。</summary>
        public void SendMessage<T>(string eventName, T payload)
        {
            string data = payload == null ? string.Empty : JsonConvert.SerializeObject(payload);
            SendMessage(eventName, data);
        }

        /// <summary>注册 Native → Unity 通用信封回调（按 event 分发）。</summary>
        public void RegisterMessageHandler(string eventName, Action<JSBMessage> handler)
        {
            if (string.IsNullOrEmpty(eventName) || handler == null)
            {
                Debug.LogError("[JSBridge] RegisterMessageHandler: invalid arguments.");
                return;
            }

            EnsureGeneralMessageDispatcher();
            _messageHandlers[eventName] = handler;
        }

        public void UnregisterMessageHandler(string eventName)
        {
            if (string.IsNullOrEmpty(eventName))
            {
                return;
            }

            _messageHandlers.Remove(eventName);
        }

        public void ClearMessageHandlers()
        {
            _messageHandlers.Clear();
        }

        /// <summary>Unity → Native</summary>
        public void CallNative(string method, string data = "")
        {
            if (string.IsNullOrEmpty(method))
            {
                Debug.LogError("[JSBridge] CallNative: method is empty.");
                return;
            }

            data ??= string.Empty;

            // 请求宿主关闭 WebView 前先停掉全部声音，避免关闭过程中仍有音频残留。
            // 必须 try-catch：StopAll 失败不能阻断 close，否则 App 会卡住关不掉。
            if (method == JSBridgeMethod.Close)
            {
                try
                {
                    AudioManager.Instance?.StopAll();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            JSBridge_CallNative(method, data);
#else
            Debug.Log($"[JSBridge] CallNative (mock): {method} | {data}");
#endif
        }

        /// <summary>
        /// 注册全局 Native → Unity method 回调（如 onGamePause / onGameResume）。
        /// 由 <see cref="GameCenter"/> 在 Core 启动时调用，业务 handler 在此集中注册。
        /// </summary>
        public void RegisterGlobalHandlers()
        {
            RegisterHandler(JSBridgeMethod.OnGamePause, OnGamePause);
            RegisterHandler(JSBridgeMethod.OnGameResume, OnGameResume);
        }

        private void OnGamePause(string json)
        {
            Debug.Log($"[JSBridge] OnGamePause received: {json}");
            GameCenterScript.NotifyBackgroundEnter(JSBridgeMethod.OnGamePause);
        }

        private void OnGameResume(string json)
        {
            Debug.Log($"[JSBridge] OnGameResume received: {json}");
            GameCenterScript.NotifyForegroundResume(JSBridgeMethod.OnGameResume);
        }

        /// <summary>注册 Native → Unity 回调（按 method 分发）</summary>
        public void RegisterHandler(string method, Action<string> handler)
        {
            if (string.IsNullOrEmpty(method) || handler == null)
            {
                Debug.LogError("[JSBridge] RegisterHandler: invalid arguments.");
                return;
            }

            _handlers[method] = handler;
        }

        public void UnregisterHandler(string method)
        {
            if (string.IsNullOrEmpty(method))
            {
                return;
            }

            _handlers.Remove(method);
        }

        public void ClearHandlers()
        {
            _handlers.Clear();
            _messageHandlers.Clear();
            _generalMessageDispatcherRegistered = false;
        }

        [MonoPInvokeCallback(typeof(NativeMessageHandlerDelegate))]
        private static void OnNativeMessageFromJS(string method, string data)
        {
            if (_instance == null)
            {
                Debug.LogWarning($"[JSBridge] Message before init: {method}");
                return;
            }

            _instance.DispatchNativeMessage(method, data);
        }

        private void EnsureGeneralMessageDispatcher()
        {
            if (_generalMessageDispatcherRegistered)
            {
                return;
            }

            _generalMessageDispatcherRegistered = true;
            RegisterHandler(JSBridgeMethod.ReceiveGeneralMessage, OnGeneralMessageReceived);
            Debug.Log("[JSBridge] General message dispatcher registered.");
        }

        private void OnGeneralMessageReceived(string json)
        {
            if (IgnoreIncomingMessages)
            {
                Debug.Log($"[JSBridge] Ignore incoming general message: {json}");
                return;
            }

            if (!JSBMessage.TryParse(json, out JSBMessage message))
            {
                Debug.LogError("[JSBridge] Invalid general message: " + json);
                return;
            }

            Debug.Log($"[JSBridge] onGameMessage: {message.Event} | {json}");

            if (string.IsNullOrEmpty(message.Event))
            {
                Debug.LogWarning("[JSBridge] General message missing event.");
                return;
            }

            if (_messageHandlers.TryGetValue(message.Event, out Action<JSBMessage> handler))
            {
                try
                {
                    handler.Invoke(message);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
            else
            {
                Debug.LogWarning($"[JSBridge] No message handler for event: {message.Event}");
            }
        }

        private void DispatchNativeMessage(string method, string data)
        {
            // onGameMessage 在 OnGeneralMessageReceived 中统一打一条（含 event 名），此处跳过避免重复。
            if (method != JSBridgeMethod.ReceiveGeneralMessage)
            {
                Debug.Log($"[JSBridge] Native → Unity: {method} | {data}");
            }

            if (_handlers.TryGetValue(method, out Action<string> handler))
            {
                try
                {
                    handler.Invoke(data ?? string.Empty);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
            else
            {
                Debug.LogWarning($"[JSBridge] No handler registered for: {method}");
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void JSBridge_SetNativeMessageHandler(NativeMessageHandlerDelegate callback);

        [DllImport("__Internal")]
        private static extern void JSBridge_Init();

        [DllImport("__Internal")]
        private static extern void JSBridge_CallNative(string method, string data);

        [DllImport("__Internal")]
        private static extern int JSBridge_IsNativeAvailable();

        [DllImport("__Internal")]
        private static extern int JSBridge_IsAndroidNative();
#endif
    }
}
