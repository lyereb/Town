using Dragon.GameUI;
using TMPro;
using UnityEngine;

public class UILoadingData : UIBaseData
{
    public string LoadingText;
}

public class UILoading : UIBase<UILoadingData>
{
    [SerializeField] private TextMeshProUGUI _loadingText;

    protected override void Init(UILoadingData data)
    {
    }

    protected override void Show(UILoadingData data)
    {
        if (_loadingText != null && data != null && !string.IsNullOrEmpty(data.LoadingText))
        {
            _loadingText.text = data.LoadingText;
        }
    }

    public override void Hide()
    {
    }
}
