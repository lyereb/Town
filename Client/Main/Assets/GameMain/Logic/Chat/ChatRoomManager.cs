using Dragon.GameUI;
using Dragon.Library;
using Newtonsoft.Json;
using UnityEngine;

namespace Dragon.Logic
{
    /// <summary>
    /// 聊天室管理：通过 JSBridge 通用信封收发消息，经 EventManager 派发给 UI。
    /// </summary>
    public class ChatRoomManager
    {
        #region Singleton

        private static ChatRoomManager _instance;

        public static ChatRoomManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new ChatRoomManager();
                }

                return _instance;
            }
        }

        #endregion

        /// <summary>聊天展示正文里用户名与消息体的分隔符（全角冒号）。</summary>
        public const string ChatDisplayNameSeparator = "：";

        private const float EmojiSendCooldownSeconds = 1f;

        private bool _initialized;
        private float _nextEmojiSendUnscaledTime;

        public void Init()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            JSBManager.Instance.RegisterMessageHandler(JSBEvent.ChatMessage, OnChatMessageReceived);
            JSBManager.Instance.RegisterMessageHandler(JSBEvent.ChatEmoji, OnChatEmojiReceived);
        }

        public void Clear()
        {
            if (_initialized)
            {
                JSBManager.Instance.UnregisterMessageHandler(JSBEvent.ChatMessage);
                JSBManager.Instance.UnregisterMessageHandler(JSBEvent.ChatEmoji);
                _initialized = false;
            }

            _nextEmojiSendUnscaledTime = 0f;
            TmpEmojiSanitize.SetSupportAsset(null);
        }

        /// <summary>
        /// 发送聊天消息（携带本机 userId；content 内已含「用户名：正文」）。
        /// </summary>
        public bool SendMessage(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                Debug.LogWarning("[ChatRoomManager] SendMessage ignored, content is empty.");
                return false;
            }

            if (DebugOnlyObject.TryHandleUnlockCommand(content))
            {
                return true;
            }

            if (!TryResolveLocalUserId(out long userId))
            {
                Debug.LogWarning("[ChatRoomManager] SendMessage ignored, local user id is not ready.");
                return false;
            }

            if (!TryBuildOutgoingChatContent(content, out string outgoingContent))
            {
                Debug.LogWarning("[ChatRoomManager] SendMessage ignored, content is empty after compose.");
                return false;
            }

            var payload = new ChatMessageJsbPayload
            {
                UserId = userId,
                Content = outgoingContent,
            };

            JSBManager.Instance.SendMessage(JSBEvent.ChatMessage, payload);
            DispatchChatEvent(UIEventDefine.EID_CHAT_MESSAGE_SENT, payload, isLocalSender: true);
            return true;
        }

        /// <summary>
        /// 发送表情（携带本机 userId 与 emojiId）。同一客户端有 1 秒冷却。
        /// </summary>
        public bool SendEmoji(int emojiId)
        {
            if (emojiId <= 0)
            {
                Debug.LogWarning("[ChatRoomManager] SendEmoji ignored, emojiId is invalid.");
                return false;
            }

            if (Time.unscaledTime < _nextEmojiSendUnscaledTime)
            {
                return false;
            }

            if (!TryResolveLocalUserId(out long userId))
            {
                Debug.LogWarning("[ChatRoomManager] SendEmoji ignored, local user id is not ready.");
                return false;
            }

            var payload = new ChatEmojiJsbPayload
            {
                UserId = userId,
                EmojiId = emojiId,
            };

            JSBManager.Instance.SendMessage(JSBEvent.ChatEmoji, payload);
            DispatchEmojiEvent(payload, isLocalSender: true);
            _nextEmojiSendUnscaledTime = Time.unscaledTime + EmojiSendCooldownSeconds;
            return true;
        }

        private void OnChatMessageReceived(JSBMessage message)
        {
            if (!TryParseChatPayload(message, out ChatMessageJsbPayload payload))
            {
                return;
            }

            bool isLocalSender = TryResolveLocalUserId(out long localUserId) && localUserId == payload.UserId;
            DispatchChatEvent(UIEventDefine.EID_CHAT_MESSAGE_RECEIVED, payload, isLocalSender);
        }

        private void OnChatEmojiReceived(JSBMessage message)
        {
            if (!TryParseEmojiPayload(message, out ChatEmojiJsbPayload payload))
            {
                return;
            }

            bool isLocalSender = TryResolveLocalUserId(out long localUserId) && localUserId == payload.UserId;
            if (isLocalSender)
            {
                return;
            }

            DispatchEmojiEvent(payload, isLocalSender);
        }

        private void DispatchChatEvent(int eventId, ChatMessageJsbPayload payload, bool isLocalSender)
        {
            // ResolvePlayerRole(payload.UserId, out int role);
            string content = TmpEmojiSanitize.RemoveUnsupported(payload.Content ?? string.Empty);
            if (string.IsNullOrEmpty(content))
            {
                return;
            }

            var param = new ChatMessageEventParam(
                payload.UserId,
                string.Empty,
                content,
                isLocalSender,
                payload.Timestamp);

            EventManager.Instance.TriggerEvent(eventId, param, this);
        }

        private void DispatchEmojiEvent(ChatEmojiJsbPayload payload, bool isLocalSender)
        {
            var param = new ChatEmojiEventParam(
                payload.UserId,
                payload.EmojiId,
                isLocalSender,
                payload.Timestamp);

            EventManager.Instance.TriggerEvent(
                BattleEventDefine.EID_BATTLE_PLAYER_EMOTE,
                param,
                this);
        }

        /// <summary>
        /// 组装对外发送的聊天正文：「展示用用户名：消息体」。
        /// </summary>
        private static bool TryBuildOutgoingChatContent(string messageBody, out string outgoingContent)
        {
            outgoingContent = null;
            string sanitizedBody = TmpEmojiSanitize.RemoveUnsupported(messageBody.Trim());
            if (string.IsNullOrWhiteSpace(sanitizedBody))
            {
                return false;
            }

            if (!TryResolveLocalUserName(out string userName))
            {
                return false;
            }

            string displayName = StringUtils.FormatPlayerNameForDisplay(SanitizeChatPlainSegment(userName));
            if (string.IsNullOrEmpty(displayName))
            {
                displayName = "未知";
            }

            outgoingContent = $"{displayName}{ChatDisplayNameSeparator}{sanitizedBody}";
            return true;
        }

        /// <summary>
        /// 解析本机展示用用户名：优先 Native Session，其次对局/大厅缓存。
        /// </summary>
        private static bool TryResolveLocalUserName(out string userName)
        {
            userName = null;
            UserSessionInfo session = UserSessionManager.Instance.Session;
            if (session != null && !string.IsNullOrWhiteSpace(session.UserName))
            {
                userName = session.UserName.Trim();
                return true;
            }

            if (!TryResolveLocalUserId(out long userId))
            {
                return false;
            }

            userName = userId.ToString();
            return true;
        }


        private static string SanitizeChatPlainSegment(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            return value.Replace("<", string.Empty).Replace(">", string.Empty);
        }

        private static bool TryParseChatPayload(JSBMessage message, out ChatMessageJsbPayload payload)
        {
            payload = null;
            if (message == null || string.IsNullOrEmpty(message.Data))
            {
                Debug.LogWarning("[ChatRoomManager] Chat JSB message data is empty.");
                return false;
            }

            try
            {
                payload = JsonConvert.DeserializeObject<ChatMessageJsbPayload>(message.Data);
                if (payload == null || payload.UserId <= 0 || string.IsNullOrEmpty(payload.Content))
                {
                    Debug.LogWarning("[ChatRoomManager] Chat JSB message invalid: " + message.Data);
                    payload = null;
                    return false;
                }

                return true;
            }
            catch (JsonException ex)
            {
                Debug.LogError("[ChatRoomManager] Failed to parse chat JSB message: " + ex.Message);
                return false;
            }
        }

        private static bool TryParseEmojiPayload(JSBMessage message, out ChatEmojiJsbPayload payload)
        {
            payload = null;
            if (message == null || string.IsNullOrEmpty(message.Data))
            {
                Debug.LogWarning("[ChatRoomManager] Emoji JSB message data is empty.");
                return false;
            }

            try
            {
                payload = JsonConvert.DeserializeObject<ChatEmojiJsbPayload>(message.Data);
                if (payload == null || payload.UserId <= 0 || payload.EmojiId <= 0)
                {
                    Debug.LogWarning("[ChatRoomManager] Emoji JSB message invalid: " + message.Data);
                    payload = null;
                    return false;
                }

                return true;
            }
            catch (JsonException ex)
            {
                Debug.LogError("[ChatRoomManager] Failed to parse emoji JSB message: " + ex.Message);
                return false;
            }
        }

        private static bool TryGetLocalUserId(out long userId)
        {
            userId = 0;
            UserSessionInfo session = UserSessionManager.Instance.Session;
            if (session == null || string.IsNullOrEmpty(session.UserId))
            {
                return false;
            }

            return long.TryParse(session.UserId, out userId);
        }

        private static bool TryResolveLocalUserId(out long userId)
        {
            if (TryGetLocalUserId(out userId))
            {
                return true;
            }

            userId = 0;
            return true;
        }
    }
}
