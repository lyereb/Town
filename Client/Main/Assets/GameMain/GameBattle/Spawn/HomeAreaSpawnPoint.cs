using TMPro;
using UnityEngine;

/// <summary>
/// 家园区域内的刷点。只作为摆放数据，由 HomeAreaHandler 生成实体。
/// </summary>
[ExecuteAlways]
public class HomeAreaSpawnPoint : MonoBehaviour
{
    [SerializeField] private InteractableType _interactableType = InteractableType.Foundation;
    [SerializeField] private int _configId = 1;
    [SerializeField] private int _sortOrder;
    [SerializeField]
    [Tooltip("编辑模式下是否绘制这个刷点的占地。")]
    private bool _drawGizmo = true;
    [SerializeField] private TextMeshPro _nameLabel;

    public InteractableType InteractableType => _interactableType;
    public int ConfigId => _configId;
    public int SortOrder => _sortOrder;
    public bool DrawGizmo => _drawGizmo;
    public TextMeshPro NameLabel => _nameLabel;

    public void EnsureNameLabel()
    {
        if (_nameLabel != null)
        {
            return;
        }

        Transform nameTransform = transform.Find("Name");
        if (nameTransform != null)
        {
            _nameLabel = nameTransform.GetComponent<TextMeshPro>();
        }

        if (_nameLabel == null)
        {
            _nameLabel = GetComponentInChildren<TextMeshPro>(true);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        EnsureNameLabel();
        SpawnPointEditorBridge.RequestRefreshHomeAreaLabel?.Invoke(this);
    }

    private void OnEnable()
    {
        if (!Application.isPlaying)
        {
            EnsureNameLabel();
            SpawnPointEditorBridge.RequestRefreshHomeAreaLabel?.Invoke(this);
        }
    }
#endif

    public Vector3 SpawnLogicPosition
    {
        get
        {
            Vector3 renderPos = transform.position;
            return new Vector3(renderPos.x, renderPos.y, 0f);
        }
    }
}
