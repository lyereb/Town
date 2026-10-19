using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 通用交互按钮。按 <see cref="InteractButtonType"/> 显示对应图标。
/// </summary>
[DisallowMultipleComponent]
public class UIInteractButton : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _icon;

    [Header("图标")]
    [SerializeField] private Sprite _inviteSettleIcon;
    [SerializeField] private Sprite _buildIcon;
    [SerializeField] private Sprite _openDetailIcon;
    [SerializeField] private Sprite _harvestIcon;
    [SerializeField] private Sprite _stealIcon;
    [SerializeField] private Sprite _accelerateIcon;

    public Button Button => _button;

    public InteractButtonType ButtonType { get; private set; }

    private void Awake()
    {
        if (_button == null)
        {
            _button = GetComponent<Button>();
        }

        if (_icon == null)
        {
            _icon = GetComponent<Image>();
        }
    }

    public void Init(InteractButtonType buttonType)
    {
        ButtonType = buttonType;
        if (_button == null)
        {
            _button = GetComponent<Button>();
        }

        if (_icon == null)
        {
            _icon = GetComponent<Image>();
        }

        BindClick();

        if (_icon == null)
        {
            Debug.LogWarning($"[UIInteractButton] Icon is not assigned. type={buttonType}");
            return;
        }

        Sprite icon = GetIcon(buttonType);
        if (icon == null)
        {
            Debug.LogWarning($"[UIInteractButton] Icon sprite is not assigned. type={buttonType}");
        }

        _icon.sprite = icon;
    }

    private void OnDestroy()
    {
        if (_button != null)
        {
            _button.onClick.RemoveListener(OnClick);
        }
    }

    private void BindClick()
    {
        if (_button == null)
        {
            Debug.LogWarning($"[UIInteractButton] Button is not assigned. type={ButtonType}");
            return;
        }

        _button.onClick.RemoveListener(OnClick);
        _button.onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
        switch (ButtonType)
        {
            case InteractButtonType.InviteSettle:
                OnInviteSettle();
                break;
            case InteractButtonType.Build:
                OnBuild();
                break;
            case InteractButtonType.OpenDetail:
                OnOpenDetail();
                break;
            case InteractButtonType.Harvest:
                OnHarvest();
                break;
            case InteractButtonType.Steal:
                OnSteal();
                break;
            case InteractButtonType.Accelerate:
                OnAccelerate();
                break;
            default:
                Debug.LogWarning($"[UIInteractButton] Unsupported button type={ButtonType}");
                break;
        }
    }

    private void OnInviteSettle()
    {
        Debug.Log("[UIInteractButton] InviteSettle");
    }

    private void OnBuild()
    {
        UIInteractButtonPrompt prompt = GetComponentInParent<UIInteractButtonPrompt>();
        if (prompt == null)
        {
            Debug.LogWarning("[UIInteractButton] UIInteractButtonPrompt is missing.");
            return;
        }

        prompt.OpenBuildingList();
    }

    private void OnOpenDetail()
    {
        UIInteractButtonPrompt prompt = GetComponentInParent<UIInteractButtonPrompt>();
        if (prompt == null)
        {
            Debug.LogWarning("[UIInteractButton] UIInteractButtonPrompt is missing.");
            return;
        }

        prompt.OpenBuildingDetail();
    }

    private void OnHarvest()
    {
        Debug.Log("[UIInteractButton] Harvest");
    }

    private void OnSteal()
    {
        Debug.Log("[UIInteractButton] Steal");
    }

    private void OnAccelerate()
    {
        Debug.Log("[UIInteractButton] Accelerate");
    }

    private Sprite GetIcon(InteractButtonType buttonType)
    {
        switch (buttonType)
        {
            case InteractButtonType.InviteSettle:
                return _inviteSettleIcon;
            case InteractButtonType.Build:
                return _buildIcon;
            case InteractButtonType.OpenDetail:
                return _openDetailIcon;
            case InteractButtonType.Harvest:
                return _harvestIcon;
            case InteractButtonType.Steal:
                return _stealIcon;
            case InteractButtonType.Accelerate:
                return _accelerateIcon;
            default:
                return null;
        }
    }
}
