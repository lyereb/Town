using UnityEngine;

namespace Dragon.Logic
{
    /// <summary>
    /// 挂在场景 PlayerCamera 上，配置 2x 模式镜头可移动的世界坐标边界。
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerCameraBounds : MonoBehaviour
    {
        [SerializeField] private bool _enableBounds = true;
        [SerializeField] private float _minX = -50f;
        [SerializeField] private float _maxX = 50f;
        [SerializeField] private float _minY = -50f;
        [SerializeField] private float _maxY = 50f;
        [SerializeField] private Color _gizmoColor = new Color(1f, 0.85f, 0.2f, 1f);

        public bool EnableBounds => _enableBounds;
        public float MinX => _minX;
        public float MaxX => _maxX;
        public float MinY => _minY;
        public float MaxY => _maxY;

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!_enableBounds)
            {
                return;
            }

            float minX = Mathf.Min(_minX, _maxX);
            float maxX = Mathf.Max(_minX, _maxX);
            float minY = Mathf.Min(_minY, _maxY);
            float maxY = Mathf.Max(_minY, _maxY);
            Vector3 center = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, transform.position.z);
            Vector3 size = new Vector3(maxX - minX, maxY - minY, 0.01f);

            Gizmos.color = new Color(_gizmoColor.r, _gizmoColor.g, _gizmoColor.b, 0.15f);
            Gizmos.DrawCube(center, size);
            Gizmos.color = _gizmoColor;
            Gizmos.DrawWireCube(center, size);
        }
#endif
    }
}
