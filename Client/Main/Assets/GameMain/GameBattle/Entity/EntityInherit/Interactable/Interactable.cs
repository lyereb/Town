using DG.Tweening;
using UnityEngine;

public class Interactable : Entity
{
    private const float ClickPopScale = 1.18f;
    private const float ClickPopUpDuration = 0.16f;
    private const float ClickPopDownDuration = 0.24f;
    private const float ClickPopOvershoot = 1.8f;

    public new InteractableData Data => GetData<InteractableData>();

    private Vector3 _clickPopBaseScale = Vector3.one;
    private bool _clickPopBaseScaleCached;
    private Tween _clickPopTween;

    protected override EntityData CreateEntityData(EntityInitContext context)
    {
        InteractableData data = new InteractableData();
        ApplyEntityData(data, context);
        return data;
    }

    protected override void ApplyEntityData(EntityData data, EntityInitContext context)
    {
        base.ApplyEntityData(data, context);
        if (data is InteractableData interactableData && context is InteractableInitContext interactableContext)
        {
            ApplyInteractableData(interactableData, interactableContext);
        }
    }

    protected virtual void ApplyInteractableData(InteractableData data, InteractableInitContext context)
    {
        
    }

    public InteractableType InteractableType => GetInteractableType();

    protected override EntityType GetEntityType()
    {
        return EntityType.Interactable;
    }

    protected virtual InteractableType GetInteractableType()
    {
        return default;
    }

    protected override bool OnFSMSetup()
    {
        FSM.Register(new InteractableBirthState());
        FSM.Register(new InteractableIdleState());
        FSM.Register(new InteractableDeathState());
        return true;
    }

    protected override bool OnInitAfter()
    {
        return true;
    }

    /// <summary>点击反馈：相对静止缩放放大一点，再收回。</summary>
    public void PlayClickPop()
    {
        if (Skin == null)
        {
            return;
        }

        Transform skin = Skin.transform;
        if (!_clickPopBaseScaleCached || _clickPopTween == null || !_clickPopTween.IsActive())
        {
            _clickPopBaseScale = skin.localScale;
            _clickPopBaseScaleCached = true;
        }

        _clickPopTween?.Kill();
        skin.localScale = _clickPopBaseScale;
        _clickPopTween = DOTween.Sequence()
            .Append(skin.DOScale(_clickPopBaseScale * ClickPopScale, ClickPopUpDuration).SetEase(Ease.OutBack, ClickPopOvershoot))
            .Append(skin.DOScale(_clickPopBaseScale, ClickPopDownDuration).SetEase(Ease.OutBack, ClickPopOvershoot))
            .SetTarget(skin);
    }

    protected override bool OnUnInitBefore()
    {
        _clickPopTween?.Kill();
        _clickPopTween = null;
        return base.OnUnInitBefore();
    }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
    }

    protected override void OnLateUpdate(float dt)
    {
        base.OnLateUpdate(dt);
    }
}
