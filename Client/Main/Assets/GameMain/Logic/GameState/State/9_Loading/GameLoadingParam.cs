namespace Dragon.Logic
{
    public struct GameLoadingParam
    {
        public GameStateCode TargetState { get; set; }

        /// <summary>固定时长 Loading（<see cref="WaitForSceneReady"/> 为 false 时生效）。</summary>
        public float LoadingTime { get; set; }

        /// <summary>为 true 时等待 <see cref="MapSceneManager.IsEntityLoaded"/>，就绪后再等待 <see cref="PostReadyDelay"/>。</summary>
        public bool WaitForSceneReady { get; set; }

        /// <summary>场景就绪后的额外停留时间（秒）。</summary>
        public float PostReadyDelay { get; set; }
    }
}
