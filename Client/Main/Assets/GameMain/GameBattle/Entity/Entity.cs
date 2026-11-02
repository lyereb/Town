using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using Dragon.Library;
using Cysharp.Threading.Tasks;
using Dragon.Resource;

public partial class Entity : FSMHostBase<EntityStateCode>
{
    public Entity() : base("EntityFSM")
    {
    }

    public EntityData Data { get; protected set; }

    public GameObject Skin { get; private set; }

    public EntitySpriteAnimator SpriteAnimator => _spriteAnimator;

    public void SetSkinVisible(bool visible)
    {
        if (Skin != null)
        {
            Skin.SetActive(visible);
        }
    }

    public void SetSkinAlpha(float alpha)
    {
        _spriteAnimator?.SetAlpha(alpha);
    }

    public void ResetSkinAlpha()
    {
        _spriteAnimator?.ResetAlpha();
    }

    private const float FacingFlipThreshold = 0.01f;

    public TData GetData<TData>() where TData : EntityData
    {
        return Data as TData;
    }

    //移动控制器
    private IInputProvider _inputProvider;
    private EntityMovementController _movementController;
    private EntityAttackController _attackController;
    private EntitySpriteAnimator _spriteAnimator;
    private EntityFacingView _facingView = EntityFacingView.Side;
    private bool _facingFlipX;

    #region//公共接口--初始化
    //初始化Entity
    public async UniTask<bool> Initialize(EntityInitContext context)
    {
        try
        {
            //1. 初始化数据
            Data = CreateEntityData(context);

            //2. 初始化皮肤
            GameObject skinPrefab = await OnLoadSkin(context);
            if (skinPrefab == null)
            {
                Debug.LogError("Initialize Fail,OnLoadSkin return null!");
                return false;
            }
            Skin = UnityEngine.Object.Instantiate(skinPrefab);
            if (Skin == null)
            {
                Debug.LogError("Initialize Fail,instantiate skin prefab failed!");
                return false;
            }

            // 先藏起来，等登记到场景并写上坐标后再显示，避免在原点闪一帧。
            Skin.SetActive(false);
            BindSkinComponents();
            SetupController();

            if (!OnInitAfter())
            {
                Debug.LogError("Initialize Fail,OnInitAfter return false!");
                return false;
            }

            // 皮肤仍是隐藏的。把首帧就要显示的外观准备好，再交给场景激活。
            await OnPrepareInitialVisualAsync();
        }
        catch (Exception ex)
        {
            Debug.LogError("Initialize Entity Fail,Except:" + ex.Message);
            return false;
        }
        return true;
    }
    //卸载
    public void Uninitialize()
    {
        OnUnInitBefore();
        DestroyFSM();
    }
    #endregion

    public void Update(float dt)
    {
        //状态机
        OnFSMUpdate(dt);
        OnUpdate(dt);
    }

    public void LateUpdate(float dt)
    {
        OnLateUpdate(dt);
    }

    #region 子类继承
    protected virtual EntityType GetEntityType()
    {
        return default;
    }

    protected virtual EntityData CreateEntityData(EntityInitContext context)
    {
        EntityData data = new EntityData();
        ApplyEntityData(data, context);
        return data;
    }

    protected virtual void ApplyEntityData(EntityData data, EntityInitContext context)
    {
        if (data == null || context == null)
        {
            return;
        }

        data.Position?.SetLogicPosition(context.SpawnLogicPosition);
    }

    protected virtual UniTask<GameObject> OnLoadSkin(EntityInitContext context)
    {
        string prefabName = GetSkinPrefabName(context);
        if (string.IsNullOrEmpty(prefabName))
        {
            Debug.LogError($"{GetType().Name}.OnLoadSkin fail, prefabName is null or empty.");
            return UniTask.FromResult<GameObject>(null);
        }

        return ResourceManager.Instance.LoadAssetAsync<GameObject>(prefabName);
    }

    protected virtual string GetSkinPrefabName(EntityInitContext context)
    {
        return string.Empty;
    }

    protected override bool OnFSMSetup()
    {
        FSM.Register(new EntityIdleState());
        return true;
    }

    /// <summary>
    /// 切状态前。所有 ChangeToState 都会经过这里（含状态内部发起的切换）。
    /// 适合：记录旧状态、埋点预热、同步表现层准备。
    /// 注意：这里不要再调 ChangeToState，避免嵌套切换。
    /// </summary>
    protected override void OnStateChangeBefore(EntityStateCode code)
    {

    }

    /// <summary>
    /// 切状态后。isSuccess 为 false 表示目标未注册或当前状态不允许切换。
    /// 适合：失败告警、成功后刷新动画/UI、广播事件。
    /// </summary>
    protected override void OnStateChangeAfter(EntityStateCode code, bool isSuccess)
    {

    }

    protected virtual bool OnInitAfter()
    {
        return true;
    }

    /// <summary>
    /// 皮肤还没激活时调用。子类在这里把首帧外观准备好，避免激活后闪一帧错误贴图。
    /// </summary>
    protected virtual UniTask OnPrepareInitialVisualAsync()
    {
        return UniTask.CompletedTask;
    }

    protected virtual void OnUpdate(float dt)
    {
        UpdateMovementControl(dt);
        UpdateAttackControl(dt);
    }

    protected void UpdateMovementControl(float dt)
    {
        _movementController?.Update(this, _inputProvider, dt);
    }

    protected void UpdateAttackControl(float dt)
    {
        _attackController?.Update(this, _inputProvider, dt);
    }

    protected virtual void OnLateUpdate(float dt)
    {
        _spriteAnimator?.Tick(dt);
    }

    protected virtual bool OnUnInitBefore()
    {
        _movementController?.ClearState();
        _attackController?.ClearState();
        _inputProvider = null;
        _movementController = null;
        _attackController = null;
        _spriteAnimator = null;
        return true;
    }

    private void BindSkinComponents()
    {
        if (Skin == null)
        {
            return;
        }

        _spriteAnimator = Skin.GetComponentInChildren<EntitySpriteAnimator>(true);
    }

    protected virtual void SetupController()
    {
        _inputProvider = CreateInputProvider();
        _movementController = new EntityMovementController();
        _attackController = new EntityAttackController();
    }

    protected virtual IInputProvider CreateInputProvider()
    {
        return null;
    }

    public void SetInputProvider(IInputProvider inputProvider)
    {
        _inputProvider = inputProvider;
    }

    protected void SetVisualFacing(EntityFacingView view, bool flipX = false)
    {
        _facingView = view;
        _facingFlipX = flipX;
    }

    /// <summary>
    /// 根据移动方向更新朝向：上/下/左右三套素材，侧向素材朝左，左不翻转、右翻转；360° 划分为上60°、下60°、左右各120°。
    /// </summary>
    public void UpdateVisualFacing(Vector2 direction)
    {
        if (direction.sqrMagnitude < FacingFlipThreshold * FacingFlipThreshold)
        {
            return;
        }

        EntityFacingResult facing = EntityFacingResolver.Resolve(direction);
        bool viewChanged = facing.View != _facingView;
        _facingView = facing.View;
        _facingFlipX = facing.FlipX;
        _spriteAnimator?.SetFlipX(_facingFlipX);

        if (viewChanged)
        {
            RefreshStateAnimation();
        }
    }

    public void RefreshStateAnimation(bool restart = true)
    {
        PlayAnimationAction(GetCurrentAnimationAction(), restart);
    }

    public void PlayAnimationAction(string action, bool restart = true)
    {
        if (_spriteAnimator == null || string.IsNullOrEmpty(action))
        {
            return;
        }

        string clipName = EntityAnimationNames.ResolveClipName(action, _facingView);
        _spriteAnimator.SetFlipX(_facingFlipX);
        _spriteAnimator.Play(clipName, restart);
    }

    public float GetStateAnimationDuration(string action)
    {
        if (_spriteAnimator == null)
        {
            return 0f;
        }

        string clipName = EntityAnimationNames.ResolveClipName(action, _facingView);
        return _spriteAnimator.GetClipDuration(clipName);
    }

    private string GetCurrentAnimationAction()
    {
        if (IsCurrentState(EntityStateCode.Death))
        {
            return EntityAnimationNames.Death;
        }

        if (IsCurrentState(EntityStateCode.Move) || IsCurrentState(EntityStateCode.Run))
        {
            return EntityAnimationNames.Move;
        }

        if (IsCurrentState(EntityStateCode.Attack))
        {
            return EntityAnimationNames.Attack;
        }

        return EntityAnimationNames.Idle;
    }
    #endregion
}
