using UnityEngine;

/// <summary>
/// 按海水 Sprite 的范围铺一层网格，交给 SeaWave shader 做持续起伏。
/// Sprite 本身在运行时关掉，退出播放后会回来。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class SeaWaveSurface : MonoBehaviour
{
    [SerializeField] private Material _material;
    [SerializeField] private int _columns = 36;
    [SerializeField] private int _rows = 48;

    private SpriteRenderer _sprite;
    private GameObject _meshObject;
    private MeshFilter _filter;
    private MeshRenderer _meshRenderer;
    private Mesh _mesh;
    private bool _ready;

    private void Start()
    {
        Setup();
    }

    private void OnEnable()
    {
        if (!_ready)
        {
            return;
        }

        ShowWave();
    }

    private void OnDisable()
    {
        HideWave();
    }

    private void OnDestroy()
    {
        if (_mesh != null)
        {
            Destroy(_mesh);
            _mesh = null;
        }

        if (_meshObject != null)
        {
            Destroy(_meshObject);
            _meshObject = null;
        }
    }

    private void Setup()
    {
        _sprite = GetComponent<SpriteRenderer>();
        if (_sprite == null || _sprite.sprite == null || _material == null)
        {
            Debug.LogWarning("[SeaWaveSurface] Sprite or material is missing.", this);
            return;
        }

        if (!EnsureRenderer())
        {
            return;
        }

        RebuildMesh();
        ApplyRendererSettings();
        _ready = true;
        if (isActiveAndEnabled)
        {
            ShowWave();
        }
    }

    private void ShowWave()
    {
        if (_meshRenderer != null)
        {
            _meshRenderer.enabled = true;
        }

        if (_sprite != null)
        {
            _sprite.enabled = false;
        }
    }

    private void HideWave()
    {
        if (_meshRenderer != null)
        {
            _meshRenderer.enabled = false;
        }

        if (_sprite != null)
        {
            _sprite.enabled = true;
        }
    }

    private bool EnsureRenderer()
    {
        if (_meshObject == null)
        {
            _meshObject = new GameObject("SeaWaveMesh");
            _meshObject.hideFlags = HideFlags.DontSave;
            _meshObject.transform.SetParent(transform, false);
            _meshObject.transform.localPosition = Vector3.zero;
            _meshObject.transform.localRotation = Quaternion.identity;
            _meshObject.transform.localScale = Vector3.one;
        }

        _filter = _meshObject.GetComponent<MeshFilter>();
        if (_filter == null)
        {
            _filter = _meshObject.AddComponent<MeshFilter>();
        }

        _meshRenderer = _meshObject.GetComponent<MeshRenderer>();
        if (_meshRenderer == null)
        {
            _meshRenderer = _meshObject.AddComponent<MeshRenderer>();
        }

        if (_filter == null || _meshRenderer == null)
        {
            Debug.LogWarning("[SeaWaveSurface] Failed to create wave mesh renderer.", this);
            return false;
        }

        if (_mesh == null)
        {
            _mesh = new Mesh { name = "SeaWave" };
            _mesh.hideFlags = HideFlags.DontSave;
        }

        _filter.sharedMesh = _mesh;
        return true;
    }

    private void RebuildMesh()
    {
        int columns = Mathf.Clamp(_columns, 2, 80);
        int rows = Mathf.Clamp(_rows, 2, 80);
        int xCount = columns + 1;
        int yCount = rows + 1;

        Bounds bounds = _sprite.sprite.bounds;
        Vector3[] vertices = new Vector3[xCount * yCount];
        Vector2[] uvs = new Vector2[vertices.Length];
        Color[] colors = new Color[vertices.Length];
        Color tint = _sprite.color;

        for (int y = 0; y < yCount; y++)
        {
            float v = y / (float)rows;
            float py = Mathf.Lerp(bounds.min.y, bounds.max.y, v);
            for (int x = 0; x < xCount; x++)
            {
                float u = x / (float)columns;
                int index = y * xCount + x;
                vertices[index] = new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, u), py, 0f);
                uvs[index] = new Vector2(u, v);
                colors[index] = tint;
            }
        }

        int[] triangles = new int[columns * rows * 6];
        int cursor = 0;
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                int i = y * xCount + x;
                triangles[cursor++] = i;
                triangles[cursor++] = i + xCount;
                triangles[cursor++] = i + 1;
                triangles[cursor++] = i + 1;
                triangles[cursor++] = i + xCount;
                triangles[cursor++] = i + xCount + 1;
            }
        }

        _mesh.Clear();
        _mesh.vertices = vertices;
        _mesh.uv = uvs;
        _mesh.colors = colors;
        _mesh.triangles = triangles;
        _mesh.RecalculateBounds();
    }

    private void ApplyRendererSettings()
    {
        _meshRenderer.sharedMaterial = _material;
        _meshRenderer.sortingLayerID = _sprite.sortingLayerID;
        _meshRenderer.sortingOrder = _sprite.sortingOrder;
        _meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _meshRenderer.receiveShadows = false;
        _meshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        _meshRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

        MaterialPropertyBlock block = new MaterialPropertyBlock();
        _meshRenderer.GetPropertyBlock(block);
        block.SetTexture("_MainTex", _sprite.sprite.texture);
        block.SetColor("_Color", _sprite.color);
        _meshRenderer.SetPropertyBlock(block);
    }
}
