namespace Dragon.Audio
{
    /// <summary>
    /// Addressables 音频资源地址。将 AudioClip 注册为相同 address 后即可播放。
    /// </summary>
    public static class AudioAddressDefine
    {
        #region BGM / Ambient

        public const string BgmDay = "bgm_day";
        public const string BgmNight = "bgm_night";

        #endregion

        #region UI
        public const string SfxUiBtnClick = "sfx_ui_btn_click";
        public const string SfxUiBtnRelease = "sfx_ui_btn_release";
        public const string SfxUiWindowOpen = "sfx_ui_window_open";
        public const string SfxUiWindowClose = "sfx_ui_window_close";
        public const string SfxUiTimerTick = "sfx_ui_timertick";
        public const string SfxUiChat = "sfx_ui_chat";
        public const string SfxUiEmoji = "sfx_ui_emoji";
        public const string SfxUiBanner = "sfx_ui_banner";
        public const string SfxUiBannerPlayer = "sfx_ui_banner_player";
        public const string SfxUiBannerEnemy = "sfx_ui_banner_enemy";


        #endregion

        #region Footstep

        /// <summary>地图公共区域脚步 loop（如石砖、草地）。</summary>
        public const string SfxFootstepOutdoorLoop = "sfx_footstep_outdoor_01";

        /// <summary>激活房间内脚步 loop（如木地板、地毯）。</summary>
        public const string SfxFootstepIndoorLoop = "sfx_footstep_indoor_01";

        #endregion

        #region Scene

        public const string SfxSceneGateOpen = "sfx_scene_gate_open";
        public const string SfxSceneEnemyEnter = "sfx_scene_enemy_enter";
        public const string SfxSceneEnemyAttack = "sfx_scene_enemy_attack";
        public const string SfxScenePlayerDeath1 = "sfx_scene_player_death_1";
        public const string SfxScenePlayerDeath2 = "sfx_scene_player_death_2";
        public const string SfxScenePlayerHide = "sfx_scene_player_hide";
        public const string SfxScenePlayerRelease = "sfx_scene_player_release";
        public const string SfxScenePlayerSmoke = "sfx_scene_player_smoke";
        public const string SfxScenePlayerBlink = "sfx_scene_player_blink";
        public const string SfxSceneGetCoin = "sfx_scene_get_coin";
        public const string SfxSceneChestOpen = "sfx_scene_chest_open";
        public const string SfxSceneObjDestroy = "sfx_scene_obj_destroy";

        #endregion
    }
}
