using UnityEngine;
using Dragon.Library;
using Dragon.Logic;

public class Character : Entity, IAttackable
{
    public new CharacterData Data => GetData<CharacterData>();

    private EntityCharacterChat _characterChat;
    private bool _characterChatEventsRegistered;

    public int EntityInstanceId => Data?.EntityInstanceId ?? 0;

    public int OwnerPlayerId => Data?.OwnerPlayerId ?? -1;

    public ControlAuthority Authority => Data?.Authority ?? ControlAuthority.None;

    public CharacterType CharacterType => GetCharacterType();

    public virtual string GetDisplayName()
    {
        return OwnerPlayerId >= 0 ? OwnerPlayerId.ToString() : string.Empty;
    }

    protected override EntityData CreateEntityData(EntityInitContext context)
    {
        CharacterData data = new CharacterData();
        ApplyEntityData(data, context);
        return data;
    }

    protected override void ApplyEntityData(EntityData data, EntityInitContext context)
    {
        base.ApplyEntityData(data, context);
        if (data is CharacterData characterData && context is CharacterInitContext characterContext)
        {
            ApplyCharacterData(characterData, characterContext);
            ApplyUserSaveData(characterData, characterContext);
        }
    }

    protected virtual void ApplyCharacterData(CharacterData data, CharacterInitContext context)
    {
        data.EntityInstanceId = context.EntityInstanceId;
        data.OwnerPlayerId = context.OwnerPlayerId;
        data.SpawnAuthority = context.Authority;
        data.Authority = context.Authority;
    }

    protected override IInputProvider CreateInputProvider()
    {
        CharacterData characterData = Data;
        if (characterData == null)
        {
            return InputProviderFactory.Create(ControlAuthority.None);
        }

        return InputProviderFactory.Create(characterData.Authority);
    }

    /// <summary>
    /// 预留：在配置属性应用完成后注入用户存档加成（如等级、养成、被动等）。
    /// </summary>
    protected virtual void ApplyUserSaveData(CharacterData data, CharacterInitContext context)
    {
    }

    protected override EntityType GetEntityType()
    {
        return EntityType.Character;
    }

    protected virtual CharacterType GetCharacterType()
    {
        return default;
    }

    protected override bool OnFSMSetup()
    {
        FSM.Register(new CharacterBirthState());
        FSM.Register(new CharacterIdleState());
        FSM.Register(new CharacterMoveState());
        FSM.Register(new CharacterRunState());
        FSM.Register(new CharacterJumpState());
        FSM.Register(new CharacterAttackState());
        FSM.Register(new CharacterDeathState());
        return true;
    }

    protected override bool OnInitAfter()
    {
        ApplyCharacterNameTag();
        BindCharacterChat();
        RegisterCharacterChatEvents();
        if (Authority == ControlAuthority.LocalHuman)
        {
            ShowLocalMarkerArrowTemporarily();
        }

        SetVisualFacing(EntityFacingView.Down);
        ChangeToState(EntityStateCode.Idle);
        return true;
    }

    protected override bool OnUnInitBefore()
    {
        UnregisterCharacterChatEvents();
        _characterChat = null;
        return base.OnUnInitBefore();
    }

    private void ApplyCharacterNameTag()
    {
        if (Skin == null || OwnerPlayerId < 0)
        {
            return;
        }

        EntityCharacterNameTag nameTag = Skin.GetComponentInChildren<EntityCharacterNameTag>(true);
        if (nameTag == null)
        {
            return;
        }

        nameTag.SetName(GetDisplayName());
        nameTag.SetColor(EntityCharacterNameTag.ResolveColor(this));
    }

    /// <summary>显示本机角色头顶标记箭头，默认 3 秒后自动隐藏。</summary>
    public void ShowLocalMarkerArrowTemporarily()
    {
        GetLocalMarkerArrow()?.ShowTemporarily();
    }

    /// <summary>对本机当前操控角色显示标记箭头。</summary>
    public static void ShowLocalControlledMarkerArrowTemporarily()
    {
        Character localCharacter = MapSceneManager.Instance?.LocalControlledEntity;
        if (localCharacter == null || localCharacter.IsDead)
        {
            return;
        }

        localCharacter.ShowLocalMarkerArrowTemporarily();
    }

    private EntityLocalMarkerArrow GetLocalMarkerArrow()
    {
        return Skin != null ? Skin.GetComponentInChildren<EntityLocalMarkerArrow>(true) : null;
    }

    private void BindCharacterChat()
    {
        _characterChat = Skin != null ? Skin.GetComponentInChildren<EntityCharacterChat>(true) : null;
    }

    private void RegisterCharacterChatEvents()
    {
        if (_characterChatEventsRegistered || _characterChat == null)
        {
            return;
        }

        EventManager.Instance.Register(UIEventDefine.EID_CHAT_MESSAGE_SENT, OnCharacterChatMessageSent);
        EventManager.Instance.Register(UIEventDefine.EID_CHAT_MESSAGE_RECEIVED, OnCharacterChatMessageReceived);
        EventManager.Instance.Register(BattleEventDefine.EID_BATTLE_PLAYER_EMOTE, OnCharacterChatEmoji);
        _characterChatEventsRegistered = true;
    }

    private void UnregisterCharacterChatEvents()
    {
        if (!_characterChatEventsRegistered)
        {
            return;
        }

        EventManager.Instance.UnRegister(UIEventDefine.EID_CHAT_MESSAGE_SENT, OnCharacterChatMessageSent);
        EventManager.Instance.UnRegister(UIEventDefine.EID_CHAT_MESSAGE_RECEIVED, OnCharacterChatMessageReceived);
        EventManager.Instance.UnRegister(BattleEventDefine.EID_BATTLE_PLAYER_EMOTE, OnCharacterChatEmoji);
        _characterChatEventsRegistered = false;
    }

    private void OnCharacterChatMessageSent(object param, object sender)
    {
        if (param is not ChatMessageEventParam message || !IsLocalChatOwner(message.IsLocalSender))
        {
            return;
        }

        _characterChat?.ShowChat(message.Content);
    }

    private void OnCharacterChatMessageReceived(object param, object sender)
    {
        if (param is not ChatMessageEventParam message
            || message.IsLocalSender
            || !IsRemoteChatOwner(message.UserId))
        {
            return;
        }

        _characterChat?.ShowChat(message.Content);
    }

    private void OnCharacterChatEmoji(object param, object sender)
    {
        if (param is not ChatEmojiEventParam emoji || !IsChatOwner(emoji.UserId, emoji.IsLocalSender))
        {
            return;
        }

        _characterChat?.ShowEmoji(GetChatBubbleName(), emoji.EmojiId);
    }

    private string GetChatBubbleName()
    {
        if (Authority == ControlAuthority.LocalHuman)
        {
            string userName = UserSessionManager.Instance.Session?.UserName;
            if (!string.IsNullOrWhiteSpace(userName))
            {
                return StringUtils.FormatPlayerNameForDisplay(userName.Trim());
            }
        }

        return GetDisplayName();
    }

    private bool IsChatOwner(long userId, bool isLocalSender)
    {
        return isLocalSender ? IsLocalChatOwner(true) : IsRemoteChatOwner(userId);
    }

    private bool IsLocalChatOwner(bool isLocalSender)
    {
        return isLocalSender && Authority == ControlAuthority.LocalHuman;
    }

    private bool IsRemoteChatOwner(long userId)
    {
        return userId > 0 && userId <= int.MaxValue && OwnerPlayerId == (int)userId;
    }

    protected override void OnUpdate(float dt)
    {
        if (IsDead)
        {
            return;
        }

        // 本项目屏蔽远程玩家移动控制
        if (Authority != ControlAuthority.RemoteHuman)
        {
            UpdateMovementControl(dt);
        }

        UpdateAttackControl(dt);
    }

    protected override void OnLateUpdate(float dt)
    {
        base.OnLateUpdate(dt);
    }

    public virtual void OnHit(DamageSettlementResult result)
    {
        if (result == null)
            return;

        // 扣除当前生命值（不做 clamp，按存档/公式结果原样反映）
        CurrentHP -= result.FinalDamage;

        if (CurrentHP <= 0f)
        {
            EnterDeathState();
        }
    }

    /// <summary>服务端 strike 确认后直接进入死亡流程。</summary>
    public void EnterDeathState()
    {
        if (IsDead)
        {
            return;
        }

        CurrentHP = 0f;
        IsDead = true;

        ChangeToState(EntityStateCode.Death);
        ApplyCharacterNameTag();
    }

    /// <summary>白天重置：传送至出生点并恢复可活动状态。</summary>
    public void ResetForDaytime(Vector3 spawnLogicPosition)
    {
        IsDead = false;

        if (Data?.Position != null)
        {
            Data.Position.SetLogicPosition(spawnLogicPosition.x, spawnLogicPosition.y, spawnLogicPosition.z);
            MapSceneManager.Instance?.EntityManager?.SyncEntitySkinTransform(this);
        }

        SetSkinVisible(true);
        ResetSkinAlpha();
        ChangeToState(EntityStateCode.Idle);
        ApplyCharacterNameTag();
    }
}