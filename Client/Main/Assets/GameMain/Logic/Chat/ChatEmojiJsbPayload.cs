using Newtonsoft.Json;

namespace Dragon.Logic
{
    /// <summary>
    /// 表情 JSBridge 消息 data 字段（<see cref="JSBEvent.ChatEmoji"/>）。
    /// </summary>
    public sealed class ChatEmojiJsbPayload
    {
        [JsonProperty("user_id")]
        public long UserId;

        [JsonProperty("emoji_id")]
        public int EmojiId;

        [JsonProperty("timestamp")]
        public long Timestamp;
    }
}
