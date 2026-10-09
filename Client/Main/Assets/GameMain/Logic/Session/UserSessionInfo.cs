using System.Text;
using Newtonsoft.Json;

namespace Dragon.Logic
{
    /// <summary>
    /// Native 通过 JSBridge userInfo 下发的 onInit 完整响应。
    /// </summary>
    public class UserSessionInitMessage
    {
        [JsonProperty("event")]
        public string Event;

        [JsonProperty("data")]
        public UserSessionInfo Data;
    }

    /// <summary>
    /// onInit 响应中的 data 字段，即当前游戏会话信息（仅内存，不写入存档）。
    /// </summary>
    public class UserSessionInfo
    {
        [JsonProperty("gameId")]
        public string GameId;

        [JsonProperty("conversationId")]
        public string ConversationId;

        [JsonProperty("chatRoomId")]
        public string ChatRoomId;

        [JsonProperty("user")]
        public UserSessionUser User;

        [JsonIgnore]
        public string UserId => User?.Id;

        [JsonIgnore]
        public string UserName => User?.Name;

        [JsonIgnore]
        public string ApiToken => User?.Token;

        /// <summary>
        /// 从 <see cref="ChatRoomId"/> 提取数字后 8 位，转为 int 作为各端一致的随机种子。
        /// 例如 <c>G_123456789012</c> → <c>56789012</c>。
        /// </summary>
        public bool TryGetChatRoomRandomSeed(out int seed)
        {
            return TryParseChatRoomRandomSeed(ChatRoomId, out seed);
        }

        /// <summary>
        /// 从聊天室 ID 字符串提取数字后 8 位作为随机种子（不足 8 位则用全部数字）。
        /// </summary>
        public static bool TryParseChatRoomRandomSeed(string chatRoomId, out int seed)
        {
            seed = 0;
            if (string.IsNullOrEmpty(chatRoomId))
            {
                return false;
            }

            var digits = new StringBuilder(chatRoomId.Length);
            for (int i = 0; i < chatRoomId.Length; i++)
            {
                char c = chatRoomId[i];
                if (c >= '0' && c <= '9')
                {
                    digits.Append(c);
                }
            }

            if (digits.Length == 0)
            {
                return false;
            }

            string digitText = digits.ToString();
            if (digitText.Length > 8)
            {
                digitText = digitText.Substring(digitText.Length - 8);
            }

            return int.TryParse(digitText, out seed);
        }
    }

    public class UserSessionUser
    {
        [JsonProperty("id")]
        public string Id;

        [JsonProperty("name")]
        public string Name;

        [JsonProperty("token")]
        public string Token;
    }
}
