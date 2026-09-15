using UnityEngine;

/// <summary>
/// 场景静态阻挡盒。挂在场景物件上，不参与 Entity 生成流程。
/// 逻辑占地与 SpriteRenderer 显示尺寸独立配置。
/// </summary>
[DisallowMultipleComponent]
public class StaticSceneBlocker : MonoBehaviour
{
    [SerializeField] private float _width = 1f;
    [SerializeField] private float _depth = 1f;
    [SerializeField] private Vector2 _offset = Vector2.zero;
    [SerializeField] private bool _blockEnabled = true;
    [SerializeField] private Color _gizmoColor = new Color(0.35f, 0.9f, 0.45f, 1f);
    [SerializeField] private float _gizmoHeight = 0.1f;

    private SpriteRenderer _spriteRenderer;

    public float Width => _width;
    public float Depth => _depth;
    public Vector2 Offset => _offset;
    public bool BlockEnabled => _blockEnabled && isActiveAndEnabled;

    public void SetBlockEnabled(bool enabled)
    {
        _blockEnabled = enabled;
        RefreshVisual();
    }

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        RefreshVisual();
    }

    private void RefreshVisual()
    {
        if (_spriteRenderer != null)
        {
            _spriteRenderer.enabled = _blockEnabled;
        }
    }

    public Vector2 Center => new Vector2(transform.position.x + _offset.x, transform.position.y + _offset.y);

    public void GetBounds(out float minX, out float maxX, out float minY, out float maxY)
    {
        Vector2 center = Center;
        float halfWidth = Mathf.Max(0f, _width * 0.5f);
        float halfDepth = Mathf.Max(0f, _depth * 0.5f);
        minX = center.x - halfWidth;
        maxX = center.x + halfWidth;
        minY = center.y - halfDepth;
        maxY = center.y + halfDepth;
    }

    public bool Overlaps(float minX, float maxX, float minY, float maxY)
    {
        if (!BlockEnabled)
        {
            return false;
        }

        GetBounds(out float blockerMinX, out float blockerMaxX, out float blockerMinY, out float blockerMaxY);
        return minX < blockerMaxX && maxX > blockerMinX && minY < blockerMaxY && maxY > blockerMinY;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (!_blockEnabled)
        {
            return;
        }

        float width = Mathf.Max(0.01f, _width);
        float depth = Mathf.Max(0.01f, _depth);
        Vector3 center = new Vector3(Center.x, Center.y, transform.position.z);
        Vector3 size = new Vector3(width, depth, _gizmoHeight);

        Gizmos.color = new Color(_gizmoColor.r, _gizmoColor.g, _gizmoColor.b, 0.18f);
        Gizmos.DrawCube(center, size);
        Gizmos.color = _gizmoColor;
        Gizmos.DrawWireCube(center, size);
    }
#endif
}
