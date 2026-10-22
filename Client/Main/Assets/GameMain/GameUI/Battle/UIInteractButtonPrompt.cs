using System.Collections.Generic;
using Dragon.Config;
using Dragon.Library;
using Dragon.Logic;
using UnityEngine;

/// <summary>
/// 靠近检测与交互按钮规则入口。挂在始终激活的对象上，并指定 <see cref="UIInteractButtonList"/>。
/// 不要和按钮列表挂在同一个对象上，列表隐藏后本脚本会一起停掉。
/// </summary>
[DisallowMultipleComponent]
public class UIInteractButtonPrompt : MonoBehaviour
{
    private const int TestButtonCount = 3;

    [SerializeField] private UIInteractButtonList _buttonList;

    [Header("靠近")]
    [Tooltip("玩家占地与交互物占地的格子距离。小于等于该值视为靠近，暂定 1 格。")]
    [SerializeField] private int _maxGridDistance = 1;

    [Header("头顶")]
    [Tooltip("按钮行底部相对交互物头顶的额外间距，单位是界面本地坐标。")]
    [SerializeField] private float _headPadding = 12f;

    private static readonly InteractButtonType[] AllButtonTypes =
        (InteractButtonType[])System.Enum.GetValues(typeof(InteractButtonType));

    private readonly List<InteractButtonType> _buttonTypes = new List<InteractButtonType>(TestButtonCount);
    private readonly InteractButtonType[] _shuffleBuffer = new InteractButtonType[AllButtonTypes.Length];
    private Renderer[] _headRenderers = System.Array.Empty<Renderer>();
    private Interactable _currentInteractable;
    private bool _missingListWarned;

    private void Awake()
    {
        if (_buttonList == null)
        {
            _buttonList = GetComponentInChildren<UIInteractButtonList>(true);
        }

        if (_buttonList != null && _buttonList.gameObject == gameObject)
        {
            Debug.LogWarning(
                "[UIInteractButtonPrompt] Do not place this on the same object as UIInteractButtonList. " +
                "Hiding the list would stop proximity checks.");
        }
    }

    private void LateUpdate()
    {
        if (_buttonList == null)
        {
            if (!_missingListWarned)
            {
                _missingListWarned = true;
                Debug.LogWarning("[UIInteractButtonPrompt] UIInteractButtonList is not assigned.");
            }

            return;
        }

        Character player = MapSceneManager.Instance?.LocalControlledEntity;
        Interactable target = player != null && !player.IsDead
            ? FindNearestInteractable(player)
            : null;
        if (target == null)
        {
            ClearPrompt();
            return;
        }

        if (target != _currentInteractable)
        {
            _currentInteractable = target;
            CacheHeadRenderers(target);
            _buttonTypes.Clear();
            CollectButtonTypes(player, target, _buttonTypes);
            _buttonList.Show(_buttonTypes);
        }

        if (_buttonList.IsVisible)
        {
            PlaceAboveHead(target);
        }
    }

    /// <summary>
    /// 决定当前靠近的交互物要显示哪些按钮。
    /// 按玩家信息和 <see cref="Interactable.InteractableType"/> 填充 <paramref name="results"/>。
    /// 尚未写规则的类型仍走测试随机按钮。
    /// </summary>
    protected virtual void CollectButtonTypes(
        Character player,
        Interactable interactable,
        List<InteractButtonType> results)
    {
        if (interactable.InteractableType == InteractableType.Foundation)
        {
            results.Add(InteractButtonType.Build);
            return;
        }

        if (interactable.InteractableType == InteractableType.Building)
        {
            if (CanInteractWithBuilding(interactable))
            {
                results.Add(InteractButtonType.OpenDetail);
            }

            return;
        }

        CollectTestButtonTypes(results);
    }

    public void OpenBuildingList()
    {
        var buildingIds = new List<int>();
        Foundation foundation = _currentInteractable as Foundation;
        if (foundation != null)
        {
            CollectFoundationBuildingIds(foundation, buildingIds);
        }

        GameCenter.PopupManager.OpenPopup(
            PopupBuildingList.PopupAddress,
            new PopupBuildingListData
            {
                buildingIds = buildingIds,
                foundation = foundation,
            });
    }

    private static void CollectFoundationBuildingIds(Foundation foundation, List<int> results)
    {
        if (foundation.Data?.Config == null)
        {
            Debug.LogWarning("[UIInteractButtonPrompt] Foundation config is missing.");
            return;
        }

        int foundationId = foundation.Data.Config.Id;
        cfg.entity.dragon.foundation config = ConfigManager.Instance.Tables.Tbfoundation.GetOrDefault(foundationId);
        if (config?.BuildingList == null)
        {
            Debug.LogWarning($"[UIInteractButtonPrompt] Foundation building list is missing. id={foundationId}");
            return;
        }

        for (int i = 0; i < config.BuildingList.Count; i++)
        {
            results.Add(config.BuildingList[i]);
        }
    }

    private static bool CanInteractWithBuilding(Interactable interactable)
    {
        return interactable is Building building
            && building.Data?.Config != null
            && building.Data.Config.CanInteract
            && !building.IsCurrentState(EntityStateCode.BuildingConstructing);
    }

    public void OpenBuildingDetail()
    {
        if (_currentInteractable is not Building building || building.Data?.Config == null)
        {
            Debug.LogWarning("[UIInteractButtonPrompt] Building config is missing.");
            return;
        }

        GameCenter.PopupManager.OpenPopup(
            PopupBuildingDetail.PopupAddress,
            new PopupBuildingDetailData
            {
                buildingId = building.Data.Config.Id,
                building = building,
            });
    }

    private void CollectTestButtonTypes(List<InteractButtonType> results)
    {
        int typeCount = AllButtonTypes.Length;
        for (int i = 0; i < typeCount; i++)
        {
            _shuffleBuffer[i] = AllButtonTypes[i];
        }

        for (int i = typeCount - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            InteractButtonType swapped = _shuffleBuffer[i];
            _shuffleBuffer[i] = _shuffleBuffer[swapIndex];
            _shuffleBuffer[swapIndex] = swapped;
        }

        int pickCount = Mathf.Min(TestButtonCount, typeCount);
        for (int i = 0; i < pickCount; i++)
        {
            results.Add(_shuffleBuffer[i]);
        }
    }

    private Interactable FindNearestInteractable(Character player)
    {
        EntityManager entityManager = MapSceneManager.Instance?.EntityManager;
        if (entityManager == null || player?.Data == null)
        {
            return null;
        }

        Interactable nearest = null;
        int nearestGridDistance = int.MaxValue;
        float nearestSqrDistance = float.MaxValue;
        Vector2 playerPosition = player.Data.Position.LogicPosition;
        IReadOnlyList<Entity> entities = entityManager.Entities;
        int maxGridDistance = Mathf.Max(0, _maxGridDistance);

        for (int i = 0; i < entities.Count; i++)
        {
            if (entities[i] is not Interactable interactable || interactable.IsDead || interactable.Data == null)
            {
                continue;
            }

            if (interactable.InteractableType == InteractableType.Building && !CanInteractWithBuilding(interactable))
            {
                continue;
            }

            int gridDistance = GetGridDistance(player.Data, interactable.Data);
            if (gridDistance > maxGridDistance)
            {
                continue;
            }

            Vector2 delta = (Vector2)interactable.Data.Position.LogicPosition - playerPosition;
            float sqrDistance = delta.sqrMagnitude;
            if (gridDistance < nearestGridDistance
                || (gridDistance == nearestGridDistance && sqrDistance < nearestSqrDistance))
            {
                nearest = interactable;
                nearestGridDistance = gridDistance;
                nearestSqrDistance = sqrDistance;
            }
        }

        return nearest;
    }

    private static int GetGridDistance(EntityData left, EntityData right)
    {
        int minDistance = int.MaxValue;
        int leftAnchorX = left.GridAnchorX;
        int leftAnchorY = left.GridAnchorY;
        int rightAnchorX = right.GridAnchorX;
        int rightAnchorY = right.GridAnchorY;

        for (int offsetX = 0; offsetX < left.GridX; offsetX++)
        {
            for (int offsetY = 0; offsetY < left.GridY; offsetY++)
            {
                int leftX = leftAnchorX + offsetX;
                int leftY = leftAnchorY + offsetY;
                for (int otherOffsetX = 0; otherOffsetX < right.GridX; otherOffsetX++)
                {
                    int deltaX = Mathf.Abs(leftX - (rightAnchorX + otherOffsetX));
                    for (int otherOffsetY = 0; otherOffsetY < right.GridY; otherOffsetY++)
                    {
                        int distance = Mathf.Max(deltaX, Mathf.Abs(leftY - (rightAnchorY + otherOffsetY)));
                        if (distance < minDistance)
                        {
                            minDistance = distance;
                        }

                        if (minDistance == 0)
                        {
                            return 0;
                        }
                    }
                }
            }
        }

        return minDistance;
    }

    private void PlaceAboveHead(Interactable interactable)
    {
        RectTransform listRect = _buttonList.transform as RectTransform;
        if (listRect == null)
        {
            return;
        }

        RectTransform parentRect = listRect.parent as RectTransform;
        if (parentRect == null || !TryGetHeadWorldPosition(interactable, out Vector3 headWorldPosition))
        {
            return;
        }

        Camera worldCamera = Camera.main;
        if (worldCamera == null)
        {
            return;
        }

        Vector3 screenPoint = worldCamera.WorldToScreenPoint(headWorldPosition);
        if (screenPoint.z < 0f)
        {
            return;
        }

        Canvas canvas = listRect.GetComponentInParent<Canvas>();
        Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect,
                screenPoint,
                uiCamera,
                out Vector2 localPoint))
        {
            return;
        }

        listRect.anchorMin = new Vector2(0.5f, 0.5f);
        listRect.anchorMax = new Vector2(0.5f, 0.5f);
        listRect.pivot = new Vector2(0.5f, 0.5f);
        Vector2 parentCenter = new Vector2(
            (0.5f - parentRect.pivot.x) * parentRect.rect.width,
            (0.5f - parentRect.pivot.y) * parentRect.rect.height);
        float lift = GetRowHeight(listRect) * 0.5f + _headPadding;
        listRect.anchoredPosition = localPoint - parentCenter + new Vector2(0f, lift);
    }

    private void CacheHeadRenderers(Interactable interactable)
    {
        GameObject skin = interactable?.Skin;
        _headRenderers = skin != null
            ? skin.GetComponentsInChildren<Renderer>(false)
            : System.Array.Empty<Renderer>();
    }

    private bool TryGetHeadWorldPosition(Interactable interactable, out Vector3 headWorldPosition)
    {
        headWorldPosition = interactable?.Data?.Position.GetRenderPosition() ?? Vector3.zero;
        if (interactable?.Data?.Position == null)
        {
            return false;
        }

        bool hasBounds = false;
        Bounds bounds = default;
        for (int i = 0; i < _headRenderers.Length; i++)
        {
            Renderer renderer = _headRenderers[i];
            if (renderer == null || !renderer.enabled)
            {
                continue;
            }

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        if (!hasBounds)
        {
            return true;
        }

        headWorldPosition = new Vector3(bounds.center.x, bounds.max.y, headWorldPosition.z);
        return true;
    }

    private static float GetRowHeight(RectTransform listRect)
    {
        float height = 0f;
        for (int i = 0; i < listRect.childCount; i++)
        {
            RectTransform child = listRect.GetChild(i) as RectTransform;
            if (child == null || !child.gameObject.activeSelf)
            {
                continue;
            }

            float childHeight = child.rect.height;
            if (childHeight <= 0.01f)
            {
                childHeight = child.sizeDelta.y;
            }

            if (childHeight > height)
            {
                height = childHeight;
            }
        }

        return height;
    }

    private void ClearPrompt()
    {
        if (_currentInteractable == null)
        {
            return;
        }

        _currentInteractable = null;
        _headRenderers = System.Array.Empty<Renderer>();
        _buttonList.Hide();
    }
}
