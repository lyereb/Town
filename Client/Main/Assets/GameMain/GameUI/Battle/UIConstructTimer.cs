using System.Collections.Generic;
using Dragon.Logic;
using TMPro;
using UnityEngine;

/// <summary>
/// 建造倒计时界面。和交互按钮挂在同一层，按建筑生成计时器并跟随头顶。
/// </summary>
[DisallowMultipleComponent]
public class UIConstructTimer : MonoBehaviour
{
    [SerializeField] private GameObject _timerPrefab;

    [Header("头顶")]
    [Tooltip("计时器底部相对建筑头顶的额外间距，单位是界面本地坐标。")]
    [SerializeField] private float _headPadding = 12f;

    private readonly Dictionary<Building, TimerView> _views = new Dictionary<Building, TimerView>();
    private readonly List<Building> _removeBuffer = new List<Building>();
    private bool _missingPrefabWarned;

    private sealed class TimerView
    {
        public RectTransform Rect;
        public TMP_Text Text;
        public Renderer[] HeadRenderers;
        public int ShownSeconds = -1;
    }

    private void LateUpdate()
    {
        SyncViews();
        PlaceViews();
    }

    private void OnDisable()
    {
        ClearViews();
    }

    private void SyncViews()
    {
        _removeBuffer.Clear();
        foreach (KeyValuePair<Building, TimerView> pair in _views)
        {
            if (!IsConstructing(pair.Key))
            {
                _removeBuffer.Add(pair.Key);
            }
        }

        for (int i = 0; i < _removeBuffer.Count; i++)
        {
            RemoveView(_removeBuffer[i]);
        }

        EntityManager entityManager = MapSceneManager.Instance?.EntityManager;
        if (entityManager == null)
        {
            return;
        }

        IReadOnlyList<Entity> entities = entityManager.Entities;
        for (int i = 0; i < entities.Count; i++)
        {
            if (entities[i] is not Building building || !IsConstructing(building) || _views.ContainsKey(building))
            {
                continue;
            }

            TimerView view = CreateView(building);
            if (view != null)
            {
                _views.Add(building, view);
            }
        }
    }

    private TimerView CreateView(Building building)
    {
        if (_timerPrefab == null)
        {
            if (!_missingPrefabWarned)
            {
                _missingPrefabWarned = true;
                Debug.LogWarning("[UIConstructTimer] Timer prefab is not assigned.");
            }

            return null;
        }

        GameObject instance = Instantiate(_timerPrefab, transform, false);
        instance.SetActive(true);
        return new TimerView
        {
            Rect = instance.transform as RectTransform,
            Text = instance.GetComponentInChildren<TMP_Text>(true),
            HeadRenderers = building.Skin != null
                ? building.Skin.GetComponentsInChildren<Renderer>(false)
                : System.Array.Empty<Renderer>(),
        };
    }

    private void PlaceViews()
    {
        RectTransform parentRect = transform as RectTransform;
        if (parentRect == null)
        {
            return;
        }

        Camera worldCamera = Camera.main;
        Canvas canvas = parentRect.GetComponentInParent<Canvas>();
        Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        foreach (KeyValuePair<Building, TimerView> pair in _views)
        {
            Building building = pair.Key;
            TimerView view = pair.Value;
            if (view.Rect == null)
            {
                continue;
            }

            RefreshText(view, building.Data != null ? building.Data.ConstructRemainingTime : 0f);
            bool visible = worldCamera != null
                && TryGetHeadWorldPosition(building, view.HeadRenderers, out Vector3 headWorldPosition)
                && TryPlace(parentRect, view.Rect, worldCamera, uiCamera, headWorldPosition);
            view.Rect.gameObject.SetActive(visible);
        }
    }

    private bool TryPlace(
        RectTransform parentRect,
        RectTransform timerRect,
        Camera worldCamera,
        Camera uiCamera,
        Vector3 headWorldPosition)
    {
        Vector3 screenPoint = worldCamera.WorldToScreenPoint(headWorldPosition);
        if (screenPoint.z < 0f)
        {
            return false;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect,
                screenPoint,
                uiCamera,
                out Vector2 localPoint))
        {
            return false;
        }

        timerRect.anchorMin = new Vector2(0.5f, 0.5f);
        timerRect.anchorMax = new Vector2(0.5f, 0.5f);
        timerRect.pivot = new Vector2(0.5f, 0.5f);
        Vector2 parentCenter = new Vector2(
            (0.5f - parentRect.pivot.x) * parentRect.rect.width,
            (0.5f - parentRect.pivot.y) * parentRect.rect.height);
        float lift = timerRect.rect.height * 0.5f + _headPadding;
        timerRect.anchoredPosition = localPoint - parentCenter + new Vector2(0f, lift);
        return true;
    }

    private static void RefreshText(TimerView view, float remaining)
    {
        if (view.Text == null)
        {
            return;
        }

        int seconds = Mathf.Max(0, Mathf.CeilToInt(remaining));
        if (seconds == view.ShownSeconds)
        {
            return;
        }

        view.ShownSeconds = seconds;
        int hours = seconds / 3600;
        int minutes = (seconds % 3600) / 60;
        int remainSeconds = seconds % 60;
        view.Text.text = $"{hours:00}:{minutes:00}:{remainSeconds:00}";
    }

    private static bool IsConstructing(Building building)
    {
        return building != null
            && building.Skin != null
            && building.IsCurrentState(EntityStateCode.BuildingConstructing);
    }

    private static bool TryGetHeadWorldPosition(
        Building building,
        Renderer[] headRenderers,
        out Vector3 headWorldPosition)
    {
        headWorldPosition = building?.Data?.Position?.GetRenderPosition() ?? Vector3.zero;
        if (building?.Data?.Position == null)
        {
            return false;
        }

        bool hasBounds = false;
        Bounds bounds = default;
        if (headRenderers != null)
        {
            for (int i = 0; i < headRenderers.Length; i++)
            {
                Renderer renderer = headRenderers[i];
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
        }

        if (hasBounds)
        {
            headWorldPosition = new Vector3(bounds.center.x, bounds.max.y, headWorldPosition.z);
        }

        return true;
    }

    private void RemoveView(Building building)
    {
        if (_views.TryGetValue(building, out TimerView view) && view.Rect != null)
        {
            Destroy(view.Rect.gameObject);
        }

        _views.Remove(building);
    }

    private void ClearViews()
    {
        foreach (KeyValuePair<Building, TimerView> pair in _views)
        {
            if (pair.Value.Rect != null)
            {
                Destroy(pair.Value.Rect.gameObject);
            }
        }

        _views.Clear();
    }
}
