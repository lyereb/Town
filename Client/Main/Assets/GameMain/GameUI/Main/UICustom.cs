using Cysharp.Threading.Tasks;
using Dragon.GameUI;
using Dragon.Library;
using Dragon.Logic;
using UnityEngine;

public class UICustomData : UIBaseData
{
}

/// <summary>
/// 自定义建造界面。挂在预制体 main_custom 根节点上。
/// </summary>
public class UICustom : UIBase<UICustomData>
{
    public const string UIAddress = "main_custom";

    protected override void Init(UICustomData data)
    {
    }

    protected override void Show(UICustomData data)
    {
        MapSceneManager.Instance.SetCustomPlacementAreaVisible(true);
    }

    public override void Hide()
    {
        MapSceneManager.Instance.CustomBuildingPlacementSession?.Stop();
        MapSceneManager.Instance.SetCustomPlacementAreaVisible(false);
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
}
