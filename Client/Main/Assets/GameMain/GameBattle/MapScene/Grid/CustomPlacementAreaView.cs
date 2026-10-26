using System.Collections.Generic;
using Dragon.Logic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 可自定义摆放区域的地面高亮。一张网格盖住全部可摆放格，进入摆放时显示。
/// </summary>
[DisallowMultipleComponent]
public class CustomPlacementAreaView : MonoBehaviour
{
    public const string ObjectName = "CustomPlacementArea";

    private const string SortingLayerName = "StaticObj";
    private const int SortingOrder = -32000;

    private static readonly Color FillColor = new Color(0.15f, 0.45f, 0.95f, 0.32f);
    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private static Texture2D _whiteTexture;

    private Mesh _mesh;
    private MeshRenderer _renderer;
    private Material _material;
    private bool _hasCells;

    public static CustomPlacementAreaView Ensure(Transform parent)
    {
        Transform existing = parent.Find(ObjectName);
        if (existing != null && existing.TryGetComponent(out CustomPlacementAreaView view))
        {
            return view;
        }

        GameObject areaObject = new GameObject(ObjectName);
        areaObject.transform.SetParent(parent, false);
        areaObject.transform.localPosition = Vector3.zero;
        areaObject.transform.localRotation = Quaternion.identity;
        areaObject.transform.localScale = Vector3.one;
        return areaObject.AddComponent<CustomPlacementAreaView>();
    }

    private void Awake()
    {
        EnsureRenderer();
        SetVisible(false);
    }

    private void OnDestroy()
    {
        if (_mesh != null)
        {
            Destroy(_mesh);
            _mesh = null;
        }

        if (_material != null)
        {
            Destroy(_material);
            _material = null;
        }
    }

    public void Rebuild(DiamondGridSystem grid)
    {
        EnsureRenderer();
        _hasCells = false;
        if (grid == null)
        {
            ClearMesh();
            SetVisible(false);
            return;
        }

        IReadOnlyCollection<Vector2Int> cells = grid.CustomPlacementCells;
        if (cells == null || cells.Count == 0)
        {
            ClearMesh();
            SetVisible(false);
            return;
        }

        Vector3 origin = transform.parent != null ? transform.parent.position : Vector3.zero;
        int cellCount = cells.Count;
        Vector3[] vertices = new Vector3[cellCount * 4];
        Vector2[] uvs = new Vector2[vertices.Length];
        Color[] colors = new Color[vertices.Length];
        int[] triangles = new int[cellCount * 6];
        Vector2[] corners = new Vector2[4];
        int cellIndex = 0;
        foreach (Vector2Int cell in cells)
        {
            grid.GetCellCorners(cell.x, cell.y, corners);
            int vertexIndex = cellIndex * 4;
            for (int i = 0; i < 4; i++)
            {
                vertices[vertexIndex + i] = new Vector3(corners[i].x - origin.x, corners[i].y - origin.y, 0f);
                uvs[vertexIndex + i] = new Vector2(0.5f, 0.5f);
                colors[vertexIndex + i] = FillColor;
            }

            int triangleIndex = cellIndex * 6;
            triangles[triangleIndex] = vertexIndex;
            triangles[triangleIndex + 1] = vertexIndex + 1;
            triangles[triangleIndex + 2] = vertexIndex + 2;
            triangles[triangleIndex + 3] = vertexIndex;
            triangles[triangleIndex + 4] = vertexIndex + 2;
            triangles[triangleIndex + 5] = vertexIndex + 3;
            cellIndex++;
        }

        if (_mesh == null)
        {
            _mesh = new Mesh
            {
                name = "CustomPlacementAreaMesh",
                hideFlags = HideFlags.HideAndDontSave,
            };
        }
        else
        {
            _mesh.Clear();
        }

        if (vertices.Length > 65000)
        {
            _mesh.indexFormat = IndexFormat.UInt32;
        }

        _mesh.vertices = vertices;
        _mesh.uv = uvs;
        _mesh.colors = colors;
        _mesh.triangles = triangles;
        _mesh.RecalculateBounds();
        _renderer.GetComponent<MeshFilter>().sharedMesh = _mesh;
        _hasCells = true;
    }

    public void SetVisible(bool visible)
    {
        EnsureRenderer();
        _renderer.enabled = visible && _hasCells;
    }

    private void EnsureRenderer()
    {
        MeshFilter meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null)
        {
            meshFilter = gameObject.AddComponent<MeshFilter>();
        }

        if (_renderer == null)
        {
            _renderer = GetComponent<MeshRenderer>();
            if (_renderer == null)
            {
                _renderer = gameObject.AddComponent<MeshRenderer>();
            }
        }

        if (_material == null)
        {
            Shader shader = FindSpriteShader();
            if (shader == null)
            {
                Debug.LogError("[CustomPlacementArea] Sprite shader is missing.");
                return;
            }

            _material = new Material(shader)
            {
                name = "CustomPlacementArea",
                hideFlags = HideFlags.HideAndDontSave,
            };
            _material.SetTexture(MainTexId, GetWhiteTexture());
            _material.SetColor(ColorId, Color.white);
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _renderer.sortingLayerName = SortingLayerName;
            _renderer.sortingOrder = SortingOrder;
        }

        if (meshFilter.sharedMesh == null && _mesh != null)
        {
            meshFilter.sharedMesh = _mesh;
        }
    }

    private void ClearMesh()
    {
        if (_mesh != null)
        {
            _mesh.Clear();
        }
    }

    private static Shader FindSpriteShader()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader != null)
        {
            return shader;
        }

        shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            return shader;
        }

        return Shader.Find("Unlit/Transparent");
    }

    private static Texture2D GetWhiteTexture()
    {
        if (_whiteTexture != null)
        {
            return _whiteTexture;
        }

        _whiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            name = "CustomPlacementAreaWhite",
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point,
        };
        _whiteTexture.SetPixel(0, 0, Color.white);
        _whiteTexture.Apply();
        return _whiteTexture;
    }
}
