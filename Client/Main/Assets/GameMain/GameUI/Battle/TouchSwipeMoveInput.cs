using Dragon.GameInput;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dragon.GameUI
{
    /// <summary>
    /// 隐形滑动移动：按下后朝某个方向拖动即产生移动输入，松手停止。
    /// 拖动距离小于阈值时视为场景点击。
    /// 锚点随手指超出最大拖动半径的部分动态偏移，避免长距离拖动时方向被顶死。
    /// <see cref="_scaleMoveSpeedByDragDistance"/> 为 false 时，过死区即满速；为 true 时按拖动距离线性变速。
    /// </summary>
    public class TouchSwipeMoveInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float MaxDragRadius = 100f;
        private const float DeadZone = 0.22f;
        private const float TapDragThreshold = 25f;
        private readonly bool _scaleMoveSpeedByDragDistance = true;

        private int _activePointerId = -1;
        private Vector2 _initialPressScreenPosition;
        private Vector2 _anchorScreenPosition;
        private bool _isDragging;

        public static TouchSwipeMoveInput Create(Transform parent)
        {
            var go = new GameObject("TouchSwipeMoveInput", typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.SetAsFirstSibling();

            var image = go.AddComponent<Image>();
            image.color = Color.clear;
            image.raycastTarget = true;

            return go.AddComponent<TouchSwipeMoveInput>();
        }

        public void CancelActiveGesture()
        {
            if (_activePointerId < 0)
            {
                return;
            }

            InputManager.Instance.BattleInput.SetTouchMove(Vector2.zero);
            _activePointerId = -1;
            _isDragging = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (TouchPinchZoomInput.IsPinching || Input.touchCount >= 2)
            {
                return;
            }

            if (_activePointerId >= 0)
            {
                return;
            }

            _activePointerId = eventData.pointerId;
            _initialPressScreenPosition = eventData.position;
            _anchorScreenPosition = eventData.position;
            _isDragging = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            ApplySwipeMove(eventData.position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            FinishPointer(eventData.position);
        }

        private void ApplySwipeMove(Vector2 currentScreenPosition)
        {
            if (TouchPinchZoomInput.IsPinching || Input.touchCount >= 2)
            {
                InputManager.Instance.BattleInput.SetTouchMove(Vector2.zero);
                return;
            }

            Vector2 offset = currentScreenPosition - _anchorScreenPosition;
            Vector2 clampedOffset = Vector2.ClampMagnitude(offset, MaxDragRadius);
            if (offset != clampedOffset)
            {
                _anchorScreenPosition += offset - clampedOffset;
            }

            if (clampedOffset.sqrMagnitude >= TapDragThreshold * TapDragThreshold)
            {
                _isDragging = true;
            }

            Vector2 input = clampedOffset / MaxDragRadius;
            if (input.magnitude < DeadZone)
            {
                input = Vector2.zero;
            }
            else if (_scaleMoveSpeedByDragDistance)
            {
                float scaled = (input.magnitude - DeadZone) / (1f - DeadZone);
                input = input.normalized * scaled;
            }
            else
            {
                input = input.normalized;
            }

            InputManager.Instance.BattleInput.SetTouchMove(input);
        }

        private void FinishPointer(Vector2 currentScreenPosition)
        {
            InputManager.Instance.BattleInput.SetTouchMove(Vector2.zero);

            if (!_isDragging)
            {
                Vector2 offset = currentScreenPosition - _initialPressScreenPosition;
                if (offset.sqrMagnitude < TapDragThreshold * TapDragThreshold)
                {
                    InputManager.Instance.BattleInput.NotifySceneTap(currentScreenPosition);
                }
            }

            _activePointerId = -1;
            _isDragging = false;
        }

        private void OnDisable()
        {
            _activePointerId = -1;
            _isDragging = false;
            if (InputManager.Instance != null)
            {
                InputManager.Instance.BattleInput.SetTouchMove(Vector2.zero);
            }
        }
    }
}
