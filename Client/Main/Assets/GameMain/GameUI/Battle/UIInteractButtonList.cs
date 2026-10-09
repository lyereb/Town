using System.Collections.Generic;
using Dragon.GameUI;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 建筑交互按钮。显示哪些由外部按规则传入，本脚本只负责生成和排布。
/// </summary>
public enum InteractButtonType
{
    /// <summary>邀请入驻。未入驻的居民区域，岛主可邀请别人加入。</summary>
    InviteSettle,

    /// <summary>建造。靠近地基时打开建造面板。</summary>
    Build,

    /// <summary>打开建筑详情。</summary>
    OpenDetail,

    /// <summary>收菜。</summary>
    Harvest,

    /// <summary>偷菜。</summary>
    Steal,

    /// <summary>加速。靠近别人的建筑时帮对方加速生产。</summary>
    Accelerate,
}

/// <summary>
/// 挂在交互按钮列表的父对象上。
/// 序列化一个通用按钮模板和一个间隔预制体；外部传入要启用的类型后，按从左到右的顺序克隆按钮并初始化图标，按钮之间插入间隔。
/// 离开交互范围时调用 <see cref="Hide"/>。
/// </summary>
[DisallowMultipleComponent]
public class UIInteractButtonList : MonoBehaviour
{
    [Header("按钮模板")]
    [SerializeField] private UIInteractButton _button;

    [Header("间隔")]
    [SerializeField] private RectTransform _spacing;

    private readonly List<UIInteractButton> _spawnedButtons = new List<UIInteractButton>();
    private readonly List<GameObject> _spawnedSpacings = new List<GameObject>();
    private readonly List<InteractButtonType> _visibleTypes = new List<InteractButtonType>();
    private UIDisplayEffect _displayEffect;
    private bool _showing;
    private bool _hiding;
    private int _hideVersion;

    public bool IsVisible => gameObject.activeSelf && _spawnedButtons.Count > 0;

    public IReadOnlyList<InteractButtonType> VisibleTypes => _visibleTypes;

    private void Awake()
    {
        _displayEffect = GetComponent<UIDisplayEffect>();
        HideTemplate(_button);
        HideTemplate(_spacing);
        if (!_showing)
        {
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 按传入顺序刷新按钮。重复类型只保留第一次。空列表会隐藏。
    /// </summary>
    public void Show(IReadOnlyList<InteractButtonType> buttonTypes)
    {
        CancelHide();

        if (buttonTypes == null || buttonTypes.Count == 0)
        {
            Hide();
            return;
        }

        _showing = true;
        bool wasActive = gameObject.activeSelf;

        if (IsSameVisibleSet(buttonTypes))
        {
            gameObject.SetActive(true);
            if (wasActive)
            {
                ReplayShowEffect();
            }

            return;
        }

        ClearSpawnedButtons();
        _visibleTypes.Clear();

        var typesToShow = new List<InteractButtonType>(buttonTypes.Count);
        for (int i = 0; i < buttonTypes.Count; i++)
        {
            InteractButtonType buttonType = buttonTypes[i];
            if (typesToShow.Contains(buttonType))
            {
                continue;
            }

            typesToShow.Add(buttonType);
        }

        if (_button == null)
        {
            Debug.LogWarning("[UIInteractButtonList] Button template is not assigned.");
            _showing = false;
            Hide();
            return;
        }

        var spawnedRects = new List<RectTransform>(typesToShow.Count * 2);
        for (int i = 0; i < typesToShow.Count; i++)
        {
            InteractButtonType buttonType = typesToShow[i];
            UIInteractButton button = Instantiate(_button, transform, false);
            button.gameObject.SetActive(true);
            button.Init(buttonType);
            _spawnedButtons.Add(button);
            _visibleTypes.Add(buttonType);

            RectTransform buttonRect = button.transform as RectTransform;
            if (buttonRect != null)
            {
                spawnedRects.Add(buttonRect);
            }

            if (i >= typesToShow.Count - 1)
            {
                continue;
            }

            RectTransform spacingRect = SpawnSpacing();
            if (spacingRect != null)
            {
                spawnedRects.Add(spacingRect);
            }
        }

        if (_spawnedButtons.Count == 0)
        {
            _showing = false;
            Hide();
            return;
        }

        LayoutButtons(spawnedRects);
        gameObject.SetActive(true);
        if (wasActive)
        {
            ReplayShowEffect();
        }
    }

    /// <summary>
    /// 离开交互范围时隐藏列表。有退场特效时先播放，结束后再关掉对象并清掉按钮。
    /// </summary>
    public void Hide()
    {
        if (!gameObject.activeSelf)
        {
            FinishHide();
            return;
        }

        if (_hiding)
        {
            return;
        }

        _showing = false;
        if (_displayEffect == null || !_displayEffect.HasExitEffect)
        {
            FinishHide();
            return;
        }

        _hiding = true;
        int hideVersion = ++_hideVersion;
        _displayEffect.PlayExit(() =>
        {
            if (hideVersion != _hideVersion)
            {
                return;
            }

            FinishHide();
        });
    }

    private void CancelHide()
    {
        _hideVersion++;
        _hiding = false;
    }

    private void FinishHide()
    {
        _hiding = false;
        _showing = false;
        ClearSpawnedButtons();
        _visibleTypes.Clear();
        if (gameObject.activeSelf)
        {
            gameObject.SetActive(false);
        }
    }

    private void ReplayShowEffect()
    {
        if (_displayEffect == null)
        {
            _displayEffect = GetComponent<UIDisplayEffect>();
        }

        _displayEffect?.Play();
    }

    private bool IsSameVisibleSet(IReadOnlyList<InteractButtonType> buttonTypes)
    {
        if (!gameObject.activeSelf || _visibleTypes.Count == 0)
        {
            return false;
        }

        int uniqueCount = 0;
        for (int i = 0; i < buttonTypes.Count; i++)
        {
            bool duplicated = false;
            for (int j = 0; j < i; j++)
            {
                if (buttonTypes[j] == buttonTypes[i])
                {
                    duplicated = true;
                    break;
                }
            }

            if (duplicated)
            {
                continue;
            }

            if (uniqueCount >= _visibleTypes.Count || _visibleTypes[uniqueCount] != buttonTypes[i])
            {
                return false;
            }

            uniqueCount++;
        }

        return uniqueCount == _visibleTypes.Count;
    }

    private void LayoutButtons(List<RectTransform> rects)
    {
        int count = rects.Count;
        if (count == 0)
        {
            return;
        }

        float totalWidth = 0f;
        var widths = new float[count];
        for (int i = 0; i < count; i++)
        {
            RectTransform rect = rects[i];
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            float width = rect.rect.width;
            if (width <= 0.01f)
            {
                width = rect.sizeDelta.x;
            }

            widths[i] = Mathf.Max(width, 0f);
            totalWidth += widths[i];
        }

        float cursor = -totalWidth * 0.5f;
        for (int i = 0; i < count; i++)
        {
            float centerX = cursor + widths[i] * 0.5f;
            rects[i].anchoredPosition = new Vector2(centerX, 0f);
            cursor += widths[i];
        }
    }

    private RectTransform SpawnSpacing()
    {
        if (_spacing == null)
        {
            Debug.LogWarning("[UIInteractButtonList] Spacing prefab is not assigned.");
            return null;
        }

        RectTransform spacing = Instantiate(_spacing, transform, false);
        spacing.gameObject.SetActive(true);
        _spawnedSpacings.Add(spacing.gameObject);
        return spacing;
    }

    private void ClearSpawnedButtons()
    {
        for (int i = 0; i < _spawnedButtons.Count; i++)
        {
            UIInteractButton button = _spawnedButtons[i];
            if (button != null)
            {
                Destroy(button.gameObject);
            }
        }

        _spawnedButtons.Clear();

        for (int i = 0; i < _spawnedSpacings.Count; i++)
        {
            GameObject spacing = _spawnedSpacings[i];
            if (spacing != null)
            {
                Destroy(spacing);
            }
        }

        _spawnedSpacings.Clear();
    }

    private static void HideTemplate(Component template)
    {
        if (template == null || !template.gameObject.scene.IsValid())
        {
            return;
        }

        template.gameObject.SetActive(false);
    }
}
