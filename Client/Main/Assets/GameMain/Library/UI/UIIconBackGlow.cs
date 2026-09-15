using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Dragon.GameUI
{
    /// <summary>
    /// 道具获取展示用背光光晕：挂在 Icon 容器上，在图标后方生成柔光 + 缓慢旋转光芒。
    /// 期望层级：Icon / BackGlow、BackRays、IconImage（Icon 自身不挂 Image）。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class UIIconBackGlow : MonoBehaviour
    {
        private const string GlowChildName = "BackGlow";
        private const string RaysChildName = "BackRays";
        private const string IconImageChildName = "IconImage";
        private const int GlowTextureSize = 128;
        private const int RaysTextureSize = 256;

        [SerializeField] private Image _glowImage;
        [SerializeField] private Image _raysImage;
        [SerializeField] private Color _glowColor = new Color(1f, 0.9f, 0.45f, 0.85f);
        [SerializeField] private Color _raysColor = new Color(1f, 0.92f, 0.55f, 0.55f);
        [SerializeField] private float _glowSize = 420f;
        [SerializeField] private float _raysSize = 480f;
        [SerializeField] private float _pulseScale = 1.08f;
        [SerializeField] private float _pulseHalfDuration = 0.75f;
        [SerializeField] private float _raysRotateDuration = 12f;
        [SerializeField] private bool _playOnEnable = true;

        private static Sprite s_GlowSprite;
        private static Sprite s_RaysSprite;

        private Sequence _pulseSequence;
        private Tween _raysTween;
        private bool _structureReady;

        private void Awake()
        {
            EnsureStructure();
        }

        private void OnEnable()
        {
            EnsureStructure();
            if (_playOnEnable)
            {
                Play();
            }
        }

        private void OnDisable()
        {
            Stop();
        }

        /// <summary>播放背光呼吸与光芒旋转。</summary>
        public void Play()
        {
            EnsureStructure();
            StopTweens(resetTransform: false);
            StartPulse();
            StartRaysRotate();
        }

        /// <summary>停止动效并恢复默认缩放。</summary>
        public void Stop()
        {
            StopTweens(resetTransform: true);
        }

        private void EnsureStructure()
        {
            if (_structureReady && _glowImage != null && _raysImage != null)
            {
                ApplyVisuals();
                return;
            }

            EnsureIconImageChild();
            _glowImage = EnsureGlowImage(_glowImage, GlowChildName, _glowSize, GetGlowSprite(), _glowColor, siblingIndex: 0);
            _raysImage = EnsureGlowImage(_raysImage, RaysChildName, _raysSize, GetRaysSprite(), _raysColor, siblingIndex: 1);
            EnsureIconImageOnTop();
            ApplyVisuals();
            _structureReady = true;
        }

        private void ApplyVisuals()
        {
            if (_glowImage != null)
            {
                _glowImage.sprite = GetGlowSprite();
                _glowImage.color = _glowColor;
                _glowImage.raycastTarget = false;
                SetSize(_glowImage.rectTransform, _glowSize);
            }

            if (_raysImage != null)
            {
                _raysImage.sprite = GetRaysSprite();
                _raysImage.color = _raysColor;
                _raysImage.raycastTarget = false;
                SetSize(_raysImage.rectTransform, _raysSize);
            }
        }

        private void EnsureIconImageChild()
        {
            Transform existing = transform.Find(IconImageChildName);
            if (existing != null)
            {
                return;
            }

            // 兼容旧 prefab：Icon 自身挂了 Image，迁移到子节点以免挡住背光。
            if (!TryGetComponent(out Image selfImage))
            {
                return;
            }

            GameObject iconImageGo = new GameObject(IconImageChildName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform iconRt = iconImageGo.GetComponent<RectTransform>();
            iconRt.SetParent(transform, false);
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = ((RectTransform)transform).sizeDelta;
            iconRt.anchoredPosition = Vector2.zero;
            iconRt.SetAsLastSibling();

            Image moved = iconImageGo.GetComponent<Image>();
            moved.sprite = selfImage.sprite;
            moved.color = selfImage.color;
            moved.material = selfImage.material;
            moved.type = selfImage.type;
            moved.preserveAspect = selfImage.preserveAspect;
            moved.raycastTarget = selfImage.raycastTarget;

            selfImage.enabled = false;
            Destroy(selfImage);
        }

        private void EnsureIconImageOnTop()
        {
            Transform iconImage = transform.Find(IconImageChildName);
            if (iconImage != null)
            {
                iconImage.SetAsLastSibling();
            }
        }

        private Image EnsureGlowImage(
            Image serialized,
            string childName,
            float size,
            Sprite sprite,
            Color color,
            int siblingIndex)
        {
            if (serialized != null)
            {
                serialized.transform.SetSiblingIndex(siblingIndex);
                return serialized;
            }

            Transform existing = transform.Find(childName);
            if (existing != null && existing.TryGetComponent(out Image existingImage))
            {
                existing.SetSiblingIndex(siblingIndex);
                return existingImage;
            }

            GameObject go = new GameObject(childName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(transform, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            SetSize(rt, size);
            rt.SetSiblingIndex(siblingIndex);

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void StartPulse()
        {
            if (_glowImage == null)
            {
                return;
            }

            Transform glowTf = _glowImage.transform;
            glowTf.localScale = Vector3.one;
            Color glowColor = _glowColor;
            _glowImage.color = glowColor;
            _pulseSequence = DOTween.Sequence()
                .SetUpdate(true)
                .SetLink(gameObject)
                .Append(glowTf.DOScale(_pulseScale, _pulseHalfDuration).SetEase(Ease.InOutSine))
                .Join(_glowImage.DOFade(glowColor.a * 0.55f, _pulseHalfDuration).SetEase(Ease.InOutSine))
                .SetLoops(-1, LoopType.Yoyo);
        }

        private void StartRaysRotate()
        {
            if (_raysImage == null)
            {
                return;
            }

            Transform raysTf = _raysImage.transform;
            raysTf.localRotation = Quaternion.identity;
            _raysTween = raysTf
                .DORotate(new Vector3(0f, 0f, -360f), _raysRotateDuration, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Restart)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        private void StopTweens(bool resetTransform)
        {
            if (_pulseSequence != null && _pulseSequence.IsActive())
            {
                _pulseSequence.Kill();
            }

            _pulseSequence = null;

            if (_raysTween != null && _raysTween.IsActive())
            {
                _raysTween.Kill();
            }

            _raysTween = null;

            if (!resetTransform)
            {
                return;
            }

            if (_glowImage != null)
            {
                _glowImage.transform.localScale = Vector3.one;
                _glowImage.color = _glowColor;
            }

            if (_raysImage != null)
            {
                _raysImage.transform.localRotation = Quaternion.identity;
                _raysImage.color = _raysColor;
            }
        }

        private static void SetSize(RectTransform rt, float size)
        {
            if (rt == null)
            {
                return;
            }

            rt.sizeDelta = new Vector2(size, size);
        }

        private static Sprite GetGlowSprite()
        {
            if (s_GlowSprite != null)
            {
                return s_GlowSprite;
            }

            Texture2D texture = CreateRadialTexture("UIIconBackGlow_Soft", GlowTextureSize, alphaPower: 2.2f, rayCount: 0);
            s_GlowSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            s_GlowSprite.name = "UIIconBackGlow_SoftSprite";
            return s_GlowSprite;
        }

        private static Sprite GetRaysSprite()
        {
            if (s_RaysSprite != null)
            {
                return s_RaysSprite;
            }

            Texture2D texture = CreateRadialTexture("UIIconBackGlow_Rays", RaysTextureSize, alphaPower: 1.6f, rayCount: 12);
            s_RaysSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            s_RaysSprite.name = "UIIconBackGlow_RaysSprite";
            return s_RaysSprite;
        }

        /// <summary>
        /// 生成柔光圆或带径向光芒的贴图（白 RGB + 径向 Alpha，由 Image.color 着色）。
        /// </summary>
        private static Texture2D CreateRadialTexture(string textureName, int size, float alphaPower, int rayCount)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = textureName,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };

            float center = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha = Mathf.Pow(alpha, alphaPower);

                    if (rayCount > 0)
                    {
                        float angle = Mathf.Atan2(dy, dx);
                        float rays = Mathf.Abs(Mathf.Cos(angle * (rayCount * 0.5f)));
                        rays = Mathf.Pow(rays, 6f);
                        float rayAlpha = rays * Mathf.Clamp01(1f - dist);
                        alpha = Mathf.Max(alpha * 0.35f, rayAlpha);
                        alpha *= Mathf.Clamp01(1.05f - dist);
                    }

                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
                }
            }

            texture.Apply(false, false);
            return texture;
        }
    }
}
