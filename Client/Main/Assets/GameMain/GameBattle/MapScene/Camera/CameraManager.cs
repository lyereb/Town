using Cinemachine;
using DG.Tweening;
using UnityEngine;

namespace Dragon.Logic
{
    public class CameraManager
    {
        private const string PlayerCameraObjectName = "PlayerCamera";
        private const string FollowAnchorObjectName = "PlayerCameraFollowAnchor";
        // 玩家与锚点在 XY 轴的最大允许偏移（超出后才推动镜头）
        private const float FollowThreshold = 3f;
        private const float Zoom2xScale = 0.5f;
        private const float ZoomTransitionDuration = 0.8f;

        private CinemachineVirtualCamera _virtualCamera;
        private Transform _followAnchor;
        private Character _followTarget;
        private bool _hasBoundTarget;
        private float _baseOrthographicSize;
        private Vector3 _fixedCameraPosition;
        private CameraZoomMode _zoomMode = CameraZoomMode.FullMap;

        private bool _boundsEnabled;
        private float _boundsMinX;
        private float _boundsMaxX;
        private float _boundsMinY;
        private float _boundsMaxY;

        private bool _isTransitioning;
        private float _transitionStartOrthoSize;
        private float _transitionTargetOrthoSize;
        private Vector3 _transitionStartAnchorPos;
        private Vector3 _transitionTargetAnchorPos;
        private CameraZoomMode _transitionTargetMode;
        private Tween _transitionTween;

        public CameraZoomMode ZoomMode => _zoomMode;

        public bool IsTransitioning => _isTransitioning;

        public void Initialize()
        {
            GameObject playerCameraObject = GameObject.Find(PlayerCameraObjectName);
            if (playerCameraObject == null)
            {
                Debug.LogWarning($"CameraManager.Initialize fail, can not find GameObject named '{PlayerCameraObjectName}' in scene.");
                return;
            }

            _virtualCamera = playerCameraObject.GetComponent<CinemachineVirtualCamera>();

            if (_virtualCamera == null)
            {
                Debug.LogWarning($"CameraManager.Initialize fail, '{PlayerCameraObjectName}' has no CinemachineVirtualCameraBase component.");
                return;
            }

            LoadBoundsFromScene(playerCameraObject);
            _baseOrthographicSize = _virtualCamera.m_Lens.OrthographicSize;
            _fixedCameraPosition = _virtualCamera.transform.position;
            ApplyZoomModeInstant(_zoomMode);
        }

        public void SetZoomMode(CameraZoomMode mode)
        {
            if (_virtualCamera == null)
            {
                return;
            }

            if (!_isTransitioning && _zoomMode == mode)
            {
                return;
            }

            EnsureFollowAnchor();
            KillTransition();

            _transitionTargetMode = mode;
            _transitionStartOrthoSize = _virtualCamera.m_Lens.OrthographicSize;
            _transitionTargetOrthoSize = GetOrthographicSizeForMode(mode);
            _transitionStartAnchorPos = _followAnchor.position;
            if (mode == CameraZoomMode.FullMap)
            {
                _transitionTargetAnchorPos = _fixedCameraPosition;
            }

            _isTransitioning = true;
            StartTransitionTween();
        }

        public void BindFollowTarget(Character character)
        {
            if (character?.Skin == null)
            {
                Debug.LogWarning("CameraManager.BindFollowTarget fail, character or character skin is null.");
                return;
            }

            if (_virtualCamera == null)
            {
                Initialize();
                if (_virtualCamera == null)
                {
                    return;
                }
            }

            _followTarget = character;

            if (!_isTransitioning)
            {
                RefreshFollowAnchor();
            }

            _hasBoundTarget = true;
        }

        public void LateUpdate(float dt)
        {
            if (_virtualCamera == null || _followAnchor == null)
            {
                return;
            }

            if (_isTransitioning)
            {
                return;
            }

            if (!_hasBoundTarget || !IsFollowEnabled() || _followTarget?.Skin == null)
            {
                return;
            }

            UpdateAnchorFollow();
        }

        public void Clear()
        {
            KillTransition();

            if (_virtualCamera != null)
            {
                _virtualCamera.Follow = null;
            }

            _virtualCamera = null;
            _followTarget = null;
            _followAnchor = null;
            _hasBoundTarget = false;
            _isTransitioning = false;
            _boundsEnabled = false;
        }

        private void LoadBoundsFromScene(GameObject playerCameraObject)
        {
            PlayerCameraBounds bounds = playerCameraObject.GetComponent<PlayerCameraBounds>();
            if (bounds == null || !bounds.EnableBounds)
            {
                _boundsEnabled = false;
                return;
            }

            _boundsEnabled = true;
            _boundsMinX = Mathf.Min(bounds.MinX, bounds.MaxX);
            _boundsMaxX = Mathf.Max(bounds.MinX, bounds.MaxX);
            _boundsMinY = Mathf.Min(bounds.MinY, bounds.MaxY);
            _boundsMaxY = Mathf.Max(bounds.MinY, bounds.MaxY);
        }

        private bool ShouldClampAnchor()
        {
            if (!_boundsEnabled)
            {
                return false;
            }

            if (_isTransitioning)
            {
                return _transitionTargetMode == CameraZoomMode.Zoom2x;
            }

            return _zoomMode == CameraZoomMode.Zoom2x;
        }

        private Vector3 ClampAnchorToBounds(Vector3 anchorPos)
        {
            float halfHeight = _virtualCamera.m_Lens.OrthographicSize;
            float halfWidth = halfHeight * _virtualCamera.m_Lens.Aspect;

            float minAnchorX = _boundsMinX + halfWidth;
            float maxAnchorX = _boundsMaxX - halfWidth;
            float minAnchorY = _boundsMinY + halfHeight;
            float maxAnchorY = _boundsMaxY - halfHeight;

            if (minAnchorX > maxAnchorX)
            {
                anchorPos.x = (_boundsMinX + _boundsMaxX) * 0.5f;
            }
            else
            {
                anchorPos.x = Mathf.Clamp(anchorPos.x, minAnchorX, maxAnchorX);
            }

            if (minAnchorY > maxAnchorY)
            {
                anchorPos.y = (_boundsMinY + _boundsMaxY) * 0.5f;
            }
            else
            {
                anchorPos.y = Mathf.Clamp(anchorPos.y, minAnchorY, maxAnchorY);
            }

            return anchorPos;
        }

        private void SetAnchorPosition(Vector3 position)
        {
            if (ShouldClampAnchor())
            {
                position = ClampAnchorToBounds(position);
            }

            _followAnchor.position = position;
        }

        private void StartTransitionTween()
        {
            float startOrtho = _transitionStartOrthoSize;
            float targetOrtho = _transitionTargetOrthoSize;
            Vector3 startAnchor = _transitionStartAnchorPos;
            Vector3 fixedTargetAnchor = _transitionTargetAnchorPos;
            bool followDuringTransition = _transitionTargetMode == CameraZoomMode.Zoom2x;

            void ApplyTransition(float t)
            {
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                var lens = _virtualCamera.m_Lens;
                lens.OrthographicSize = Mathf.Lerp(startOrtho, targetOrtho, smoothT);
                _virtualCamera.m_Lens = lens;

                if (followDuringTransition)
                {
                    UpdateTransitionAnchorFollow(smoothT);
                }
                else
                {
                    _followAnchor.position = Vector3.Lerp(startAnchor, fixedTargetAnchor, smoothT);
                }
            }

            _transitionTween = DOTween.To(() => 0f, ApplyTransition, 1f, ZoomTransitionDuration)
                .SetEase(Ease.Linear)
                .OnComplete(CompleteTransition)
                .SetTarget(_virtualCamera);
        }

        private void KillTransition()
        {
            if (_transitionTween == null || !_transitionTween.IsActive())
            {
                _transitionTween = null;
                return;
            }

            _transitionTween.Kill();
            _transitionTween = null;
        }

        private void CompleteTransition()
        {
            _transitionTween = null;
            _isTransitioning = false;
            _zoomMode = _transitionTargetMode;

            var lens = _virtualCamera.m_Lens;
            lens.OrthographicSize = GetOrthographicSizeForMode(_zoomMode);
            _virtualCamera.m_Lens = lens;

            if (_zoomMode == CameraZoomMode.FullMap)
            {
                _followAnchor.position = _fixedCameraPosition;
            }
            else
            {
                UpdateAnchorFollow();
            }
        }

        private bool IsFollowEnabled()
        {
            return _zoomMode == CameraZoomMode.Zoom2x;
        }

        private void ApplyZoomModeInstant(CameraZoomMode mode)
        {
            if (_virtualCamera == null)
            {
                return;
            }

            var lens = _virtualCamera.m_Lens;
            lens.OrthographicSize = GetOrthographicSizeForMode(mode);
            _virtualCamera.m_Lens = lens;

            if (_hasBoundTarget)
            {
                RefreshFollowAnchor();
            }
        }

        private float GetOrthographicSizeForMode(CameraZoomMode mode)
        {
            switch (mode)
            {
                case CameraZoomMode.Zoom2x:
                    return _baseOrthographicSize * Zoom2xScale;
                case CameraZoomMode.FullMap:
                default:
                    return _baseOrthographicSize;
            }
        }

        private void UpdateAnchorFollow()
        {
            if (_followTarget?.Skin == null)
            {
                return;
            }

            Vector3 playerPos = _followTarget.Skin.transform.position;
            Vector3 anchorPos = _followAnchor.position;

            anchorPos.x = UpdateAxisFollow(playerPos.x, anchorPos.x);
            anchorPos.y = UpdateAxisFollow(playerPos.y, anchorPos.y);
            SetAnchorPosition(anchorPos);
        }

        private void UpdateTransitionAnchorFollow(float followBlend)
        {
            if (_followTarget?.Skin == null)
            {
                return;
            }

            Vector3 playerPos = _followTarget.Skin.transform.position;
            Vector3 anchorPos = _followAnchor.position;
            Vector3 followTarget = anchorPos;
            followTarget.x = UpdateAxisFollow(playerPos.x, anchorPos.x);
            followTarget.y = UpdateAxisFollow(playerPos.y, anchorPos.y);
            SetAnchorPosition(Vector3.Lerp(_transitionStartAnchorPos, followTarget, followBlend));
        }

        private void EnsureFollowAnchor()
        {
            if (_followAnchor != null)
            {
                return;
            }

            _followAnchor = GetOrCreateFollowAnchor(_virtualCamera.transform.position);
            _virtualCamera.Follow = _followAnchor;
        }

        private void RefreshFollowAnchor()
        {
            if (IsFollowEnabled() && _followTarget?.Skin != null)
            {
                Vector3 anchorPos = _followTarget.Skin.transform.position;
                if (ShouldClampAnchor())
                {
                    anchorPos = ClampAnchorToBounds(anchorPos);
                }

                _followAnchor = GetOrCreateFollowAnchor(anchorPos);
                _virtualCamera.Follow = _followAnchor;
                SetDampingValues(Vector3.zero);
                _virtualCamera.transform.position = _followAnchor.position;
            }
            else
            {
                _followAnchor = GetOrCreateFollowAnchor(_fixedCameraPosition);
                _virtualCamera.Follow = _followAnchor;
            }
        }

        private static float UpdateAxisFollow(float playerAxis, float anchorAxis)
        {
            float delta = playerAxis - anchorAxis;
            if (Mathf.Abs(delta) <= FollowThreshold)
            {
                return anchorAxis;
            }

            return playerAxis - Mathf.Sign(delta) * FollowThreshold;
        }

        private static Transform GetOrCreateFollowAnchor(Vector3 initialPosition)
        {
            GameObject anchorObject = GameObject.Find(FollowAnchorObjectName);
            if (anchorObject == null)
            {
                anchorObject = new GameObject(FollowAnchorObjectName);
            }

            anchorObject.transform.position = initialPosition;

            return anchorObject.transform;
        }

        private void SetDampingValues(Vector3 damping)
        {
            if (_virtualCamera != null)
            {
                var transposer = _virtualCamera.GetCinemachineComponent<CinemachineFramingTransposer>();
                if (transposer != null)
                {
                    transposer.m_XDamping = damping.x;
                    transposer.m_YDamping = damping.y;
                    transposer.m_ZDamping = damping.z;
                }
            }
        }
    }
}
