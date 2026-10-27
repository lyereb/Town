using Cysharp.Threading.Tasks;
using DG.Tweening;
using Dragon.GameUI;
using Dragon.Library;
using Dragon.Logic;
using UnityEngine;
using UnityEngine.UI;

public class UICustomData : UIBaseData
{
}

/// <summary>
/// 自定义建造界面。挂在预制体 main_custom 根节点上。
/// </summary>
public class UICustom : UIBase<UICustomData>
{
    public const string UIAddress = "main_custom";

    [SerializeField] private RectTransform _longPressIndicator;
    [SerializeField] private Image _longPressFill;

    private Tween _longPressFillTween;

    protected override void Init(UICustomData data)
    {
        HideLongPressIndicator();
    }

    protected override void Show(UICustomData data)
    {
        HideLongPressIndicator();
        MapSceneManager.Instance.SetCustomPlacementAreaVisible(true);
    }

    public override void Hide()
    {
        HideLongPressIndicator();
        MapSceneManager.Instance.CustomBuildingPlacementSession?.Stop();
        MapSceneManager.Instance.SetCustomPlacementAreaVisible(false);
    }

    /// <summary>在按下位置显示长按计时，并在 <paramref name="duration"/> 秒内把填充从 0 转到 1。</summary>
    public void ShowLongPressIndicator(Vector2 screenPosition, float duration)
    {
        if (_longPressIndicator == null || _longPressFill == null)
        {
            Debug.LogWarning("[UICustom] Long press indicator is not assigned.");
            return;
        }

        _longPressFill.raycastTarget = false;
        PlaceLongPressIndicator(screenPosition);
        _longPressFillTween?.Kill();
        _longPressFill.fillAmount = 0f;
        _longPressIndicator.gameObject.SetActive(true);
        _longPressFillTween = _longPressFill
            .DOFillAmount(1f, Mathf.Max(0.01f, duration))
            .SetEase(Ease.Linear)
            .SetUpdate(true)
            .SetTarget(_longPressFill);
    }

    /// <summary>长按判定成功：填满后隐藏。</summary>
    public void CompleteLongPressIndicator()
    {
        _longPressFillTween?.Kill();
        _longPressFillTween = null;
        if (_longPressFill != null)
        {
            _longPressFill.fillAmount = 1f;
        }

        HideLongPressIndicator();
    }

    public void HideLongPressIndicator()
    {
        _longPressFillTween?.Kill();
        _longPressFillTween = null;
        if (_longPressIndicator != null)
        {
            _longPressIndicator.gameObject.SetActive(false);
        }
    }

    /// <summary>打开建造商店（绑定商店按钮 OnClick）。</summary>
    public void OnOpenBuildingShop()
    {
        if (GameCenter.PopupManager == null)
        {
            Debug.LogWarning("[UICustom] OnOpenBuildingShop ignored, PopupManager is null.");
            return;
        }

        GameCenter.PopupManager.OpenPopup(PopupBuildingShop.PopupAddress, new PopupBuildingShopData());
    }

    /// <summary>返回战斗主界面（绑定关闭按钮 OnClick）。</summary>
    public void OnBackToFight()
    {
        OpenFightAsync().Forget();
    }

    private async UniTaskVoid OpenFightAsync()
    {
        await GameUIManager.Instance.OpenMainUI<UIFight, UIFightData>("main_fight", new UIFightData());
    }

    private void PlaceLongPressIndicator(Vector2 screenPosition)
    {
        RectTransform parent = _longPressIndicator.parent as RectTransform;
        if (parent == null)
        {
            return;
        }

        Canvas canvas = _longPressIndicator.GetComponentInParent<Canvas>();
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPosition, eventCamera, out Vector2 localPoint))
        {
            return;
        }

        _longPressIndicator.anchoredPosition = localPoint;
    }
}
