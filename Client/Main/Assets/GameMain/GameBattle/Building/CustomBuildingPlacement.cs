using System;
using System.Collections.Generic;
using cfg.entity.dragon;
using Dragon.Config;
using Dragon.Logic;
using Dragon.Resource;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 自定义建造的临时摆放物。挂在摆放预制体根节点上，根节点对齐占地中心，缩放保持 1。
/// 子节点：
/// - 建筑图：SpriteRenderer，写入即将建造的图片
/// - 格子根节点，下面放一个默认隐藏的 <see cref="CustomBuildingPlacementCell"/> 模板
/// - 按钮根节点：取消按钮的 OnClick 绑 OnCancel，确认按钮的 OnClick 绑 OnConfirm
/// 拖动时按菱形格子吸附。确认和取消只抛出事件，不在这里生成正式建筑。
/// </summary>
[DisallowMultipleComponent]
public class CustomBuildingPlacement : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _buildingRenderer;
    [SerializeField] private Transform _cellRoot;
    [SerializeField] private CustomBuildingPlacementCell _cellPrefab;
    [SerializeField] private Transform _buttonRoot;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private float _previewAlpha = 0.85f;
    [SerializeField] private float _buttonLift = 0.35f;
    [SerializeField] private Color _validCellColor = new Color(0.35f, 0.9f, 0.45f, 0.55f);
    [SerializeField] private Color _invalidCellColor = new Color(0.95f, 0.3f, 0.28f, 0.55f);

    private readonly List<Vector2Int> _footprint = new List<Vector2Int>();
    private readonly List<CustomBuildingPlacementCell> _cells = new List<CustomBuildingPlacementCell>();

    private int _gridX = 1;
    private int _gridY = 1;
    private bool _active;
    private bool _dragging;
    private int _pointerId = -1;
    private Vector2 _grabOffset;

    public static bool IsDragging { get; private set; }

    public int BuildingId { get; private set; }

    public Vector2Int Anchor { get; private set; }

    public bool CanPlace { get; private set; }

    /// <summary>占地中心，可直接当作建筑的逻辑坐标。</summary>
    public Vector3 LogicPosition => new Vector3(transform.position.x, transform.position.y, 0f);

    public event Action<CustomBuildingPlacement> Confirmed;

    public event Action<CustomBuildingPlacement> Canceled;

    private void Awake()
    {
        if (_cellPrefab != null)
        {
            _cellPrefab.gameObject.SetActive(false);
        }

        if (_buildingRenderer != null)
        {
            _buildingRenderer.enabled = false;
        }

        EnsureEventCamera();
    }

    private void OnDisable()
    {
        StopDragging();
    }

    private void Update()
    {
        if (!_active)
        {
            return;
        }

        UpdateDrag();
    }

    private void LateUpdate()
    {
        if (_active)
        {
            SyncCellSorting();
        }
    }

    /// <summary>按建筑配置显示预览，并把占地中心吸附到离 <paramref name="worldPosition"/> 最近的格子。</summary>
    public void Begin(int buildingId, Vector3 worldPosition)
    {
        building config = ConfigManager.Instance.Tables.Tbbuilding.GetOrDefault(buildingId);
        if (config == null)
        {
            Debug.LogWarning($"[CustomBuildingPlacement] Building config is missing. id={buildingId}");
            return;
        }

        DiamondGridSystem grid = Grid;
        if (grid == null)
        {
            Debug.LogWarning("[CustomBuildingPlacement] DiamondGridSystem is missing.");
            return;
        }

        BuildingId = buildingId;
        _gridX = Mathf.Max(1, config.GridX);
        _gridY = Mathf.Max(1, config.GridY);
        _active = true;
        EnsureEventCamera();
        ApplyBuildingSprite(config);
        ApplyAnchor(grid, grid.GetAnchorFromWorld(new Vector2(worldPosition.x, worldPosition.y), _gridX, _gridY));
    }

    /// <summary>长按已经按住时，预览生成后直接接着拖，不必再点一次。</summary>
    public void GrabHeldPointer()
    {
        if (!_active || _dragging || !TryGetHeldPointer(out int pointerId, out Vector2 screen))
        {
            return;
        }

        if (IsPointerOverButtons(screen) || !TryScreenToWorld(screen, out Vector2 world))
        {
            return;
        }

        _dragging = true;
        _pointerId = pointerId;
        _grabOffset = world - (Vector2)transform.position;
        IsDragging = true;
    }

    /// <summary>确认摆放（绑定确认按钮 OnClick）。由外部决定生成建筑或留下预览。</summary>
    public void OnConfirm()
    {
        if (!_active)
        {
            return;
        }

        Confirmed?.Invoke(this);
    }

    /// <summary>取消摆放（绑定取消按钮 OnClick）。</summary>
    public void OnCancel()
    {
        if (!_active)
        {
            return;
        }

        Canceled?.Invoke(this);
        Destroy(gameObject);
    }

    private void UpdateDrag()
    {
        if (!TryReadPointer(out int pointerId, out Vector2 screen, out bool pressed, out bool released))
        {
            return;
        }

        if (pressed)
        {
            if (!IsPointerOverButtons(screen) && TryScreenToWorld(screen, out Vector2 pressedWorld) && ContainsWorldPoint(pressedWorld))
            {
                _dragging = true;
                _pointerId = pointerId;
                _grabOffset = pressedWorld - (Vector2)transform.position;
                IsDragging = true;
            }

            return;
        }

        if (!_dragging || pointerId != _pointerId)
        {
            return;
        }

        if (released)
        {
            StopDragging();
            return;
        }

        if (TryScreenToWorld(screen, out Vector2 world))
        {
            MoveTo(world - _grabOffset);
        }
    }

    private void MoveTo(Vector2 desiredCenter)
    {
        DiamondGridSystem grid = Grid;
        if (grid == null)
        {
            return;
        }

        Vector2Int anchor = grid.GetAnchorFromWorld(desiredCenter, _gridX, _gridY);
        if (anchor == Anchor)
        {
            return;
        }

        ApplyAnchor(grid, anchor);
    }

    private void ApplyAnchor(DiamondGridSystem grid, Vector2Int anchor)
    {
        Anchor = anchor;
        Vector2 center = grid.GetFootprintCenterWorld(anchor, _gridX, _gridY);
        transform.position = new Vector3(center.x, center.y, transform.position.z);
        RebuildFootprint(grid, anchor);
        RefreshCells(grid);
        PlaceButtons(grid, anchor);
    }

    private void RebuildFootprint(DiamondGridSystem grid, Vector2Int anchor)
    {
        _footprint.Clear();
        CanPlace = true;
        foreach (Vector2Int cell in DiamondGridSystem.EnumerateFootprint(anchor, _gridX, _gridY))
        {
            _footprint.Add(cell);
            if (!CanPlaceOnCell(grid, cell))
            {
                CanPlace = false;
            }
        }
    }

    private static bool CanPlaceOnCell(DiamondGridSystem grid, Vector2Int cell)
    {
        if (!grid.IsCustomPlacementCell(cell))
        {
            return false;
        }

        return !grid.IsOccupiedByCustomBuilding(cell);
    }

    private void RefreshCells(DiamondGridSystem grid)
    {
        if (_cellPrefab == null || _cellRoot == null)
        {
            Debug.LogWarning("[CustomBuildingPlacement] Cell prefab or cell root is not assigned.");
            return;
        }

        int sortingOrder = _buildingRenderer != null ? _buildingRenderer.sortingOrder - 1 : 0;
        for (int i = 0; i < _footprint.Count; i++)
        {
            CustomBuildingPlacementCell cellView = GetCell(i, grid.CellWidth, grid.CellHeight);
            Vector2Int cell = _footprint[i];
            Vector2 cellCenter = grid.GetCellCenter(cell.x, cell.y);
            cellView.transform.localPosition = new Vector3(
                cellCenter.x - transform.position.x,
                cellCenter.y - transform.position.y,
                0f);
            cellView.SetState(CanPlaceOnCell(grid, cell), _validCellColor, _invalidCellColor, sortingOrder);
        }

        for (int i = _footprint.Count; i < _cells.Count; i++)
        {
            if (_cells[i] != null)
            {
                _cells[i].gameObject.SetActive(false);
            }
        }
    }

    private CustomBuildingPlacementCell GetCell(int index, float cellWidth, float cellHeight)
    {
        if (index < _cells.Count && _cells[index] != null)
        {
            _cells[index].gameObject.SetActive(true);
            return _cells[index];
        }

        CustomBuildingPlacementCell cell = Instantiate(_cellPrefab, _cellRoot, false);
        cell.gameObject.SetActive(true);
        cell.FitToCell(cellWidth, cellHeight);
        if (index < _cells.Count)
        {
            _cells[index] = cell;
        }
        else
        {
            _cells.Add(cell);
        }

        return cell;
    }

    private void SyncCellSorting()
    {
        if (_buildingRenderer == null)
        {
            return;
        }

        int sortingOrder = _buildingRenderer.sortingOrder - 1;
        DiamondGridSystem grid = Grid;
        int count = Mathf.Min(_footprint.Count, _cells.Count);
        for (int i = 0; i < count; i++)
        {
            CustomBuildingPlacementCell cellView = _cells[i];
            if (cellView == null || grid == null)
            {
                continue;
            }

            cellView.SetState(CanPlaceOnCell(grid, _footprint[i]), _validCellColor, _invalidCellColor, sortingOrder);
        }
    }

    private void EnsureEventCamera()
    {
        if (_buttonRoot == null)
        {
            return;
        }

        Canvas canvas = _buttonRoot.GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = _buttonRoot.GetComponentInParent<Canvas>();
        }

        if (canvas != null && canvas.renderMode == RenderMode.WorldSpace && canvas.worldCamera == null)
        {
            canvas.worldCamera = Camera.main;
        }
    }

    private void PlaceButtons(DiamondGridSystem grid, Vector2Int anchor)
    {
        if (_buttonRoot == null)
        {
            return;
        }

        Vector2 topCell = grid.GetCellCenter(anchor.x + _gridX - 1, anchor.y);
        float top = topCell.y + grid.HalfHeight + Mathf.Max(0f, _buttonLift);
        Vector3 buttonPosition = _buttonRoot.position;
        _buttonRoot.position = new Vector3(transform.position.x, top, buttonPosition.z);
    }

    private void ApplyBuildingSprite(building config)
    {
        if (_buildingRenderer == null)
        {
            Debug.LogWarning($"[CustomBuildingPlacement] Building renderer is not assigned. id={config.Id}");
            return;
        }

        Color color = _buildingRenderer.color;
        color.a = Mathf.Clamp01(_previewAlpha);
        _buildingRenderer.color = color;
        _buildingRenderer.enabled = false;
        if (string.IsNullOrEmpty(config.SpriteName))
        {
            Debug.LogWarning($"[CustomBuildingPlacement] Sprite name is empty. id={config.Id}");
            return;
        }

        int buildingId = config.Id;
        string spriteName = config.SpriteName;
        ResourceManager.Instance.LoadAsync<Sprite>(
            spriteName,
            sprite =>
            {
                if (_buildingRenderer == null || BuildingId != buildingId)
                {
                    return;
                }

                _buildingRenderer.sprite = sprite;
                _buildingRenderer.enabled = sprite != null;
            },
            exception =>
            {
                Debug.LogError($"[CustomBuildingPlacement] Load sprite failed. id={buildingId}, error={exception.Message}");
            });
    }

    private bool ContainsWorldPoint(Vector2 world)
    {
        DiamondGridSystem grid = Grid;
        if (grid != null)
        {
            Vector2Int cell = grid.WorldToNearestCell(world);
            for (int i = 0; i < _footprint.Count; i++)
            {
                if (_footprint[i] == cell)
                {
                    return true;
                }
            }
        }

        if (_buildingRenderer == null)
        {
            return false;
        }

        Bounds bounds = _buildingRenderer.bounds;
        return world.x >= bounds.min.x && world.x <= bounds.max.x
            && world.y >= bounds.min.y && world.y <= bounds.max.y;
    }

    private bool TryScreenToWorld(Vector2 screen, out Vector2 world)
    {
        world = default;
        Camera camera = Camera.main;
        if (camera == null)
        {
            return false;
        }

        float depth = Mathf.Abs(camera.transform.position.z - transform.position.z);
        Vector3 point = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
        world = point;
        return true;
    }

    private bool IsPointerOverButtons(Vector2 screenPoint)
    {
        return ContainsScreenPoint(_confirmButton, screenPoint) || ContainsScreenPoint(_cancelButton, screenPoint);
    }

    private static bool ContainsScreenPoint(Button button, Vector2 screenPoint)
    {
        if (button == null || !button.gameObject.activeInHierarchy)
        {
            return false;
        }

        if (button.transform is not RectTransform rect)
        {
            return false;
        }

        Canvas canvas = button.GetComponentInParent<Canvas>();
        Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        return RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, uiCamera);
    }

    private static bool TryGetHeldPointer(out int pointerId, out Vector2 screen)
    {
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    continue;
                }

                pointerId = touch.fingerId;
                screen = touch.position;
                return true;
            }

            pointerId = -1;
            screen = default;
            return false;
        }

        if (Input.GetMouseButton(0))
        {
            pointerId = -1;
            screen = Input.mousePosition;
            return true;
        }

        pointerId = -1;
        screen = default;
        return false;
    }

    private bool TryReadPointer(out int pointerId, out Vector2 screen, out bool pressed, out bool released)
    {
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (_dragging && touch.fingerId != _pointerId)
                {
                    continue;
                }

                if (!_dragging && touch.phase != TouchPhase.Began)
                {
                    continue;
                }

                pointerId = touch.fingerId;
                screen = touch.position;
                pressed = touch.phase == TouchPhase.Began;
                released = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
                return true;
            }
        }
        else
        {
            pointerId = -1;
            screen = Input.mousePosition;
            pressed = Input.GetMouseButtonDown(0);
            released = Input.GetMouseButtonUp(0);
            if (pressed || released || (_dragging && Input.GetMouseButton(0)))
            {
                return true;
            }
        }

        pointerId = -1;
        screen = default;
        pressed = false;
        released = false;
        return false;
    }

    private void StopDragging()
    {
        _dragging = false;
        _pointerId = -1;
        IsDragging = false;
    }

    private static DiamondGridSystem Grid => MapSceneManager.Instance != null
        ? MapSceneManager.Instance.DiamondGridSystem
        : null;
}
