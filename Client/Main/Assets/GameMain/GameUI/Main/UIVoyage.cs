using Cysharp.Threading.Tasks;
using Dragon.GameUI;

public class UIVoyageData : UIBaseData
{
}

/// <summary>
/// 出行界面。挂在预制体 main_voyage 根节点上。
/// </summary>
public class UIVoyage : UIBase<UIVoyageData>
{
    public const string UIAddress = "main_voyage";

    protected override void Init(UIVoyageData data)
    {
    }

    protected override void Show(UIVoyageData data)
    {
    }

    public override void Hide()
    {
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
