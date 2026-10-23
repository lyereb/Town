using Dragon.Logic;
using UnityEngine;

/// <summary>
/// 摆放预览里的一格菱形占地。作为 <see cref="CustomBuildingPlacement"/> 的格子模板。
/// 没指定图片时会生成一块白色菱形，尺寸对齐格子。
/// </summary>
[DisallowMultipleComponent]
public class CustomBuildingPlacementCell : MonoBehaviour
{
    private const int DiamondTextureWidth = 64;
    private const int DiamondTextureHeight = 32;

    private static Sprite _sharedDiamond;

    [SerializeField] private SpriteRenderer _renderer;

    private void Awake()
    {
        EnsureRenderer();
        EnsureSprite();
    }

    public void FitToCell(float cellWidth, float cellHeight)
    {
        EnsureRenderer();
        EnsureSprite();
        if (_renderer == null || _renderer.sprite == null)
        {
            return;
        }

        float pixelsPerUnit = Mathf.Max(0.01f, _renderer.sprite.pixelsPerUnit);
        Vector2 spriteSize = _renderer.sprite.rect.size / pixelsPerUnit;
        float scaleX = spriteSize.x > 0.0001f ? cellWidth / spriteSize.x : 1f;
        float scaleY = spriteSize.y > 0.0001f ? cellHeight / spriteSize.y : 1f;
        transform.localScale = new Vector3(scaleX, scaleY, 1f);
    }

    public void SetState(bool canPlace, Color validColor, Color invalidColor, int sortingOrder)
    {
        EnsureRenderer();
        if (_renderer == null)
        {
            return;
        }

        _renderer.color = canPlace ? validColor : invalidColor;
        _renderer.sortingOrder = sortingOrder;
    }

    private void EnsureRenderer()
    {
        if (_renderer == null)
        {
            _renderer = GetComponent<SpriteRenderer>();
        }
    }

    private void EnsureSprite()
    {
        if (_renderer == null || _renderer.sprite != null)
        {
            return;
        }

        _renderer.sprite = GetSharedDiamond();
    }

    private static Sprite GetSharedDiamond()
    {
        if (_sharedDiamond != null)
        {
            return _sharedDiamond;
        }

        Texture2D texture = new Texture2D(DiamondTextureWidth, DiamondTextureHeight, TextureFormat.RGBA32, false)
        {
            name = "CustomBuildingPlacementDiamond",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };

        Color32[] pixels = new Color32[DiamondTextureWidth * DiamondTextureHeight];
        float centerX = (DiamondTextureWidth - 1) * 0.5f;
        float centerY = (DiamondTextureHeight - 1) * 0.5f;
        for (int y = 0; y < DiamondTextureHeight; y++)
        {
            for (int x = 0; x < DiamondTextureWidth; x++)
            {
                float normalizedX = Mathf.Abs(x - centerX) / centerX;
                float normalizedY = Mathf.Abs(y - centerY) / centerY;
                byte alpha = normalizedX + normalizedY <= 1f ? (byte)180 : (byte)0;
                pixels[y * DiamondTextureWidth + x] = new Color32(255, 255, 255, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();

        float pixelsPerUnit = DiamondTextureWidth / DiamondGridSystem.DefaultCellWidth;
        _sharedDiamond = Sprite.Create(
            texture,
            new Rect(0f, 0f, DiamondTextureWidth, DiamondTextureHeight),
            new Vector2(0.5f, 0.5f),
            pixelsPerUnit);
        _sharedDiamond.name = texture.name;
        _sharedDiamond.hideFlags = HideFlags.HideAndDontSave;
        return _sharedDiamond;
    }
}
