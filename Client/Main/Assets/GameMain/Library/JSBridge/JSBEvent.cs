namespace Dragon.Library
{
    /// <summary>
    /// 通用 JSBridge 消息 event 常量（<see cref="JSBMessage.Event"/>）。
    /// Town 业务 event 在此追加。
    /// </summary>
    public static class JSBEvent
    {
        /// <summary>玩家坐标同步（上传 / 下发）。</summary>
        public const string PlayerCoord = "player_coord";
        
        /// <summary>聊天室消息（上传 / 广播）。</summary>
        public const string ChatMessage = "game_chat_message";

        /// <summary>聊天室表情（上传 / 广播）。</summary>
        public const string ChatEmoji = "game_chat_emoji";
    }
}
