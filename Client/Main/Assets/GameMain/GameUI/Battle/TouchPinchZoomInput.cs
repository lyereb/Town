using Dragon.GameInput;
using Dragon.Logic;
using UnityEngine;

namespace Dragon.GameUI
{
    /// <summary>
    /// 双指捏合缩放：两指间距增大切换到 Zoom2x，缩小切换到 FullMap。
    /// 缩放期间会暂停 <see cref="TouchSwipeMoveInput"/> 的移动输入。
    /// </summary>
    public class TouchPinchZoomInput : MonoBehaviour
    {
        private const float PinchThreshold = 80f;

        private TouchSwipeMoveInput _swipeMoveInput;
        private bool _isPinching;
        private bool _pinchTriggered;
        private float _pinchStartDistance;

        public static bool IsPinching { get; private set; }

        public static TouchPinchZoomInput Create(Transform parent, TouchSwipeMoveInput swipeMoveInput)
        {
            var go = new GameObject("TouchPinchZoomInput");
            go.transform.SetParent(parent, false);
            var component = go.AddComponent<TouchPinchZoomInput>();
            component._swipeMoveInput = swipeMoveInput;
            return component;
        }

        private void Update()
        {
            if (Input.touchCount >= 2)
            {
                Touch touch0 = Input.GetTouch(0);
                Touch touch1 = Input.GetTouch(1);
                float distance = Vector2.Distance(touch0.position, touch1.position);

                if (!_isPinching)
                {
                    BeginPinch(distance);
                }
                else
                {
                    ProcessPinch(distance);
                }

                return;
            }

            if (_isPinching)
            {
                EndPinch();
            }
        }

        private void BeginPinch(float distance)
        {
            _isPinching = true;
            IsPinching = true;
            _pinchTriggered = false;
            _pinchStartDistance = distance;
            _swipeMoveInput?.CancelActiveGesture();
            InputManager.Instance?.BattleInput?.SetTouchMove(Vector2.zero);
        }

        private void ProcessPinch(float distance)
        {
            if (_pinchTriggered)
            {
                return;
            }

            CameraManager cameraManager = MapSceneManager.Instance?.CameraManager;
            if (cameraManager == null)
            {
                return;
            }

            float delta = distance - _pinchStartDistance;
            if (delta >= PinchThreshold)
            {
                cameraManager.SetZoomMode(CameraZoomMode.Zoom2x);
                _pinchTriggered = true;
            }
            else if (delta <= -PinchThreshold)
            {
                cameraManager.SetZoomMode(CameraZoomMode.FullMap);
                _pinchTriggered = true;
            }
        }

        private void EndPinch()
        {
            _isPinching = false;
            IsPinching = false;
            _pinchTriggered = false;
        }

        private void OnDisable()
        {
            EndPinch();
        }
    }
}
