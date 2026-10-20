public class PopupMenuData : PopupBaseData
{
}

/// <summary>
/// 菜单。挂在预制体 popup_menu 根节点上。
/// </summary>
public class PopupMenu : PopupBase<PopupMenuData>
{
    public const string PopupAddress = "popup_menu";

    protected override void OnOpen(PopupMenuData data)
    {
    }
}
