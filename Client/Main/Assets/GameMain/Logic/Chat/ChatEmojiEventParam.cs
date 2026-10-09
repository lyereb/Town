namespace Dragon.Logic
{
    /// <summary>
    /// 表情 EventManager 事件参数，供场景头顶播放等逻辑消费。
    /// </summary>
    public sealed class ChatEmojiEventParam
    {
        public long UserId { get; }
        public int EmojiId { get; }
        public bool IsLocalSender { get; }
        public long Timestamp { get; }

        public ChatEmojiEventParam(long userId, int emojiId, bool isLocalSender, long timestamp = 0)
        {
            UserId = userId;
            EmojiId = emojiId;
            IsLocalSender = isLocalSender;
            Timestamp = timestamp;
        }
    }
}
