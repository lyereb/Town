namespace Dragon.Library
{
    /// <summary>
    /// Unity ↔ Native 通信 method 常量。
    /// Unity → Native 与 Native → Unity 共用命名空间，按业务约定区分方向。
    /// </summary>
    public static class JSBridgeMethod
    {
        // Unity → Native
        //Unity以及JS桥加载完成通知Native
        public const string UnityReady = "unityReady";

        //隐藏游戏
        public const string HideGame = "hide";

        //关闭游戏
        public const string Close = "close";

        /// <summary>通用信封消息 Unity → Native，载荷为 <see cref="JSBMessage"/> JSON。</summary>
        public const string SendGeneralMessage = "sendGameMessage";

        // Native → Unity
        /// <summary>Native 下发用户/会话信息（独立通道，由宿主定义载荷）。</summary>
        public const string UserInfo = "userInfo";

        /// <summary>通用信封消息 Native → Unity，载荷为 <see cref="JSBMessage"/> JSON。</summary>
        public const string ReceiveGeneralMessage = "onGameMessage";

        /// <summary>Native 通知游戏进入后台（锁屏 / App 切后台等），与 OnApplicationPause 走同一套逻辑。</summary>
        public const string OnGamePause = "onGamePause";

        /// <summary>Native 通知游戏回到前台，与 OnApplicationFocus 走同一套逻辑（恢复音量 + 软同步）。</summary>
        public const string OnGameResume = "onGameResume";

        /// <summary>WebGL 移动端软键盘高度变化（H5 页面 → Unity），载荷见 MobileKeyboardHeightPayload。iOS 使用。</summary>
        public const string MobileKeyboardHeightChanged = "mobileKeyboardHeightChanged";

        /// <summary>Android 原生软键盘高度变化（Native → Unity），载荷见 AndroidKeyboardHeightPayload。</summary>
        public const string OnKeyboardHeightChanged = "onKeyboardHeightChanged";
    }
}