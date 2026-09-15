using Dragon.Logic;

namespace Dragon.Audio
{
    /// <summary>
    /// 本机可控角色脚步声：进入移动状态后播放循环脚步。
    /// </summary>
    public static class CharacterFootstepAudio
    {
        private const float FootstepVolume = 1f;

        private static string _activeAddress;

        public static void Start(Character character)
        {
            if (!CanPlay(character))
            {
                Stop();
                return;
            }

            EnsurePlaying(AudioAddressDefine.SfxFootstepOutdoorLoop);
        }

        public static void Stop()
        {
            if (_activeAddress == null)
            {
                return;
            }

            _activeAddress = null;
            AudioManager.Instance?.StopSfxLoop();
        }

        public static void Update(Character character)
        {
            if (!CanPlay(character))
            {
                Stop();
                return;
            }

            EnsurePlaying(AudioAddressDefine.SfxFootstepOutdoorLoop);
        }

        private static void EnsurePlaying(string address)
        {
            if (string.IsNullOrEmpty(address))
            {
                return;
            }

            _activeAddress = address;
            AudioManager.Instance.PlaySfxLoop(address, FootstepVolume);
        }

        private static bool CanPlay(Character character)
        {
            return character != null &&
                   IsLocalControlled(character) &&
                   !character.IsDead;
        }

        private static bool IsLocalControlled(Character character)
        {
            return MapSceneManager.Instance?.LocalControlledEntity == character;
        }
    }
}
