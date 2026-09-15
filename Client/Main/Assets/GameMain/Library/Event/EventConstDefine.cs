namespace Dragon.Library
{
    /// <summary>
    /// 消息常量定义
    /// </summary>
    public class EventConstDefine
    {
        //核心基础消息ID
        public const int EVENT_MAIN_BASE_ID = 0;
        //UI消息的基础ID
        public const int EVENT_UI_BASE_ID = 100000;
        //战斗消息的基础ID
        public const int EVENT_BATTLE_BASE_ID = 200000;
    }

    /// <summary>
    /// 主消息定义
    /// </summary>
    public class MainEventDefine
    {
        //基础
        private const int EID_BASE = EventConstDefine.EVENT_MAIN_BASE_ID;
        /// <summary>
        /// 道具数量发生任何变化后派发；param 为 <see cref="Dragon.Logic.ItemChangeEventParam"/>。
        /// </summary>
        public const int EID_ITEM_INVENTORY_CHANGED = EID_BASE + 1;

        /// <summary>本地语言设置变更；无 param，读 <see cref="LocalSettingManager.Language"/>。</summary>
        public const int EID_LOCAL_SETTING_LANGUAGE_CHANGED = EID_BASE + 2;

        /// <summary>本地音量/全局声音开关变更；无 param，读 <see cref="LocalSettingManager"/>。</summary>
        public const int EID_LOCAL_SETTING_VOLUME_CHANGED = EID_BASE + 3;

        /// <summary>大厅地图选择变更（已废弃，保留事件 ID）。</summary>
        public const int EID_LOBBY_MAP_SELECTION_CHANGED = EID_BASE + 4;

        /// <summary>大厅玩法模式变更（已废弃，保留事件 ID）。</summary>
        public const int EID_LOBBY_GAME_MODE_CHANGED = EID_BASE + 5;
    }

    /// <summary>
    /// UI消息定义
    /// </summary>
    public class UIEventDefine
    {
        //基础
        private const int EID_BASE = EventConstDefine.EVENT_UI_BASE_ID;

        /// <summary>收到聊天消息（已废弃，保留事件 ID）。</summary>
        public const int EID_CHAT_MESSAGE_RECEIVED = EID_BASE + 1;

        /// <summary>本机发送聊天消息（已废弃，保留事件 ID）。</summary>
        public const int EID_CHAT_MESSAGE_SENT = EID_BASE + 2;        
    }

    /// <summary>
    /// 逻辑消息定义
    /// </summary>
    public class BattleEventDefine
    {
        //基础
        private const int EID_BASE = EventConstDefine.EVENT_BATTLE_BASE_ID;
        public const int EID_BATTLE_ATTACK_EVENT = EID_BASE + 1;

        /// <summary>对局 game_start 解析完成；无 param。</summary>
        public const int EID_BATTLE_GAME_START_RECEIVED = EID_BASE + 2;

        /// <summary>本机视角类型变化（已废弃，保留事件 ID）。</summary>
        public const int EID_BATTLE_LOCAL_VIEW_KIND_CHANGED = EID_BASE + 3;

        /// <summary>战斗 HUD 击打次数等统计变化；无 param。</summary>
        public const int EID_BATTLE_FIGHT_HUD_STATS_CHANGED = EID_BASE + 4;

        /// <summary>傀儡（Ghost）数量变化；无 param。</summary>
        public const int EID_BATTLE_GHOST_COUNT_CHANGED = EID_BASE + 5;

        /// <summary>玩家发送/收到表情（已废弃，保留事件 ID）。</summary>
        public const int EID_BATTLE_PLAYER_EMOTE = EID_BASE + 6;

        /// <summary>近距离可交互目标变化（已废弃，保留事件 ID）。</summary>
        public const int EID_BATTLE_PROXIMITY_INTERACT_CHANGED = EID_BASE + 7;

        /// <summary>阶段倒计时刷新（已废弃，保留事件 ID）。</summary>
        public const int EID_BATTLE_PHASE_COUNTDOWN_REFRESH = EID_BASE + 8;

        /// <summary>本机 boost 持有状态变化（已废弃，保留事件 ID）。</summary>
        public const int EID_BATTLE_LOCAL_BOOST_CHANGED = EID_BASE + 9;

        /// <summary>需选房间的 boost 道具进入选房间模式；无 param。</summary>
        public const int EID_BATTLE_BLINK_ROOM_SELECT_OPENED = EID_BASE + 10;

        /// <summary>选房间 boost UI 关闭；无 param。</summary>
        public const int EID_BATTLE_BLINK_ROOM_SELECT_CLOSED = EID_BASE + 11;

        /// <summary>选房间 boost 确认目标房间（已废弃，保留事件 ID）。</summary>
        public const int EID_BATTLE_BLINK_ROOM_SELECTED = EID_BASE + 12;

        /// <summary>取消选房间 boost；无 param。</summary>
        public const int EID_BATTLE_BLINK_ROOM_SELECT_CANCELLED = EID_BASE + 13;

        /// <summary>对局内玩家金币数量变化（本机 HUD 刷新）。</summary>
        public const int EID_BATTLE_COIN_COUNT_CHANGED = EID_BASE + 14;

        /// <summary>幸存者模式 survivor_night（已废弃，保留事件 ID）。</summary>
        public const int EID_BATTLE_SURVIVOR_NIGHT_RECEIVED = EID_BASE + 15;
    }
}
