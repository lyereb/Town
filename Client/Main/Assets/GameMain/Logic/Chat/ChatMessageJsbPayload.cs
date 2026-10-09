using Newtonsoft.Json;

namespace Dragon.Logic
{
    /// <summary>
    /// 聊天 JSBridge 消息 data 字段（<see cref="JSBEvent.ChatMessage"/>）。
    /// </summary>
    public class ChatMessageJsbPayload
    {
        [JsonProperty("user_id")]
        public long UserId;

        [JsonProperty("content")]
        public string Content;

        [JsonProperty("timestamp")]
        public long Timestamp;
    }
}
