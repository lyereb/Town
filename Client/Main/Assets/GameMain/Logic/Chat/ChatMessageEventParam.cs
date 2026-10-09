namespace Dragon.Logic
{
    /// <summary>
    /// 聊天消息 EventManager 事件参数，供 UI 展示。
    /// </summary>
    public sealed class ChatMessageEventParam
    {
        public long UserId { get; }
        public string UserName { get; }
        public string Content { get; }
        public bool IsLocalSender { get; }
        public long Timestamp { get; }

        public ChatMessageEventParam(
            long userId,
            string userName,
            string content,
            bool isLocalSender,
            long timestamp = 0)
        {
            UserId = userId;
            UserName = userName;
            Content = content;
            IsLocalSender = isLocalSender;
            Timestamp = timestamp;
        }
    }
}
