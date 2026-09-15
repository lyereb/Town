using System.Collections.Generic;

namespace Dragon.Logic
{
    /// <summary>
    /// 本局实体与本机操控角色（与对局 roster 分离的运行时会话）。
    /// </summary>
    public class BattleSession
    {
        private int _localNetworkPlayerId;
        private int _nextEntityInstanceId = 1;
        private readonly Dictionary<int, Character> _charactersByOwnerId = new Dictionary<int, Character>();

        public long LocalNetworkPlayerId => _localNetworkPlayerId;

        public Character LocalControlledEntity { get; private set; }

        public IReadOnlyDictionary<int, Character> CharactersById => _charactersByOwnerId;

        public void Reset(int localNetworkPlayerId)
        {
            _localNetworkPlayerId = localNetworkPlayerId;
            _nextEntityInstanceId = 1;
            _charactersByOwnerId.Clear();
            LocalControlledEntity = null;
        }

        public int AllocateEntityInstanceId()
        {
            return _nextEntityInstanceId++;
        }

        public void RegisterCharacter(Character character)
        {
            if (character == null || character.OwnerPlayerId <= 0)
            {
                return;
            }

            _charactersByOwnerId[character.OwnerPlayerId] = character;
        }

        public void UnregisterCharacter(Character character)
        {
            if (character == null || character.OwnerPlayerId <= 0)
            {
                return;
            }

            if (_charactersByOwnerId.TryGetValue(character.OwnerPlayerId, out Character existing) &&
                existing == character)
            {
                _charactersByOwnerId.Remove(character.OwnerPlayerId);
            }

            if (LocalControlledEntity == character)
            {
                LocalControlledEntity = null;
            }
        }

        public bool TryGetCharacterByOwner(int ownerPlayerId, out Character character)
        {
            return _charactersByOwnerId.TryGetValue(ownerPlayerId, out character);
        }

        public void ResolveLocalControlledEntity()
        {
            Character resolved = null;

            foreach (KeyValuePair<int, Character> pair in _charactersByOwnerId)
            {
                Character character = pair.Value;
                if (character == null || character.IsDead || character.Authority != ControlAuthority.LocalHuman)
                {
                    continue;
                }

                if (_localNetworkPlayerId > 0 && character.OwnerPlayerId == _localNetworkPlayerId)
                {
                    LocalControlledEntity = character;
                    return;
                }

                resolved ??= character;
            }

            LocalControlledEntity = resolved;
        }

        public bool SetLocalControlledEntity(Character character)
        {
            if (character != null &&
                (character.IsDead || character.Authority != ControlAuthority.LocalHuman))
            {
                return false;
            }

            LocalControlledEntity = character;
            return true;
        }
    }
}
