using System;
using System.Collections.Generic;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.FloatingText;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar
{
    /// <summary>
    /// Particle pop in the world, then pooled HUD images that arc into the solid fill's tip.
    /// </summary>
    public sealed class XpOrbFlight : MonoBehaviour, IXpOrbFlight
    {
        [SerializeField]
        private Image fillImage;

        [SerializeField]
        private float flightSeconds = 0.45f;

        [SerializeField]
        private float staggerSeconds = 0.05f;

        [SerializeField]
        private float arcHeight = 80f;

        [SerializeField]
        private float orbSize = 18f;

        [SerializeField]
        private Color orbColor = new(1f, 0.82f, 0.28f, 1f);

        private readonly List<XpOrbBurstPlayer> bursts = new();
        private readonly List<OrbMover> movers = new();
        private RectTransform orbLayer;
        private Transform burstRoot;
        private Sprite sprite;
        private Texture2D spriteTexture;
        private int generation;

        private void Awake()
        {
            if (this.fillImage == null)
            {
                var fill = this.transform.Find("FillImage");
                if (fill != null)
                {
                    this.fillImage = fill.GetComponent<Image>();
                }
            }
        }

        private void OnDestroy()
        {
            this.CancelAll();
            if (this.burstRoot != null)
            {
                Destroy(this.burstRoot.gameObject);
                this.burstRoot = null;
            }

            if (this.spriteTexture != null)
            {
                Destroy(this.spriteTexture);
                this.spriteTexture = null;
            }
        }

        public bool TryLaunch(
            Vector3 origin,
            int orbCount,
            float scale,
            Action onFirstArrived,
            Action onOrbFinished)
        {
            if (orbCount <= 0 || onFirstArrived == null || !this.TryProject(origin, out var originPoint))
            {
                return false;
            }

            var burst = this.RentBurst();
            var generationAtLaunch = this.generation;
            burst.Play(origin, orbCount, positions =>
            {
                if (generationAtLaunch != this.generation)
                {
                    return;
                }

                this.Handoff(positions, originPoint, orbCount, scale, onFirstArrived, onOrbFinished);
            });
            return true;
        }

        public void EmphasizeOne()
        {
            for (var i = this.movers.Count - 1; i >= 0; i--)
            {
                var mover = this.movers[i];
                if (mover.Rect != null && mover.Rect.gameObject.activeSelf)
                {
                    mover.Scale *= 1.25f;
                    return;
                }
            }
        }

        public void CancelAll()
        {
            this.generation++;
            for (var i = 0; i < this.bursts.Count; i++)
            {
                if (this.bursts[i] != null)
                {
                    this.bursts[i].Cancel();
                }
            }

            for (var i = 0; i < this.movers.Count; i++)
            {
                var mover = this.movers[i];
                mover.Token++;
                if (mover.Tween.isAlive)
                {
                    mover.Tween.Stop();
                }

                if (mover.Rect != null)
                {
                    mover.Rect.gameObject.SetActive(false);
                }
            }
        }

        internal Vector2 FillTip()
        {
            var layer = this.OrbLayer();
            if (this.fillImage == null || layer == null)
            {
                return Vector2.zero;
            }

            var rect = this.fillImage.rectTransform;
            var localTip = new Vector3(
                Mathf.Lerp(rect.rect.xMin, rect.rect.xMax, this.fillImage.fillAmount),
                rect.rect.center.y,
                0f);
            var screen = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(localTip));
            return this.ScreenToLayer(screen, layer);
        }

        private void Handoff(
            IReadOnlyList<Vector3> worldPoints,
            Vector2 originPoint,
            int count,
            float scale,
            Action onFirstArrived,
            Action onOrbFinished)
        {
            var points = new List<Vector2>(count);
            if (worldPoints != null)
            {
                for (var i = 0; i < worldPoints.Count && points.Count < count; i++)
                {
                    if (this.TryProject(worldPoints[i], out var point))
                    {
                        points.Add(point);
                    }
                }
            }

            if (points.Count == 0)
            {
                for (var i = 0; i < count; i++)
                {
                    points.Add(originPoint);
                }
            }

            for (var i = 0; i < points.Count; i++)
            {
                this.Launch(points[i], scale, i, i == 0, onFirstArrived, onOrbFinished);
            }

            for (var i = points.Count; i < count; i++)
            {
                onOrbFinished?.Invoke();
            }
        }

        private void Launch(
            Vector2 start,
            float scale,
            int index,
            bool releases,
            Action onFirstArrived,
            Action onOrbFinished)
        {
            var mover = this.RentMover();
            mover.ActiveToken = ++mover.Token;
            mover.Start = start;
            mover.Scale = Mathf.Max(0.2f, scale);
            mover.Releases = releases;
            mover.OnFirst = onFirstArrived;
            mover.OnFinished = onOrbFinished;
            mover.Generation = this.generation;
            mover.Rect.gameObject.SetActive(true);
            mover.Rect.anchoredPosition = start;
            mover.Rect.localScale = Vector3.one * mover.Scale;
            var image = mover.Rect.GetComponent<Image>();
            image.sprite = this.OrbSprite();
            image.color = this.OrbColor();

            if (mover.Tween.isAlive)
            {
                mover.Tween.Stop();
            }

            var duration = this.flightSeconds + (index * this.staggerSeconds);
            mover.Tween = Tween.Custom(
                    mover,
                    0f,
                    1f,
                    new TweenSettings(Mathf.Max(0.05f, duration), Ease.InQuad),
                    static (target, t) => target.Place(t))
                .OnComplete(mover, static target => target.Finish());
        }

        private OrbMover RentMover()
        {
            for (var i = 0; i < this.movers.Count; i++)
            {
                var pooled = this.movers[i];
                if (pooled.Rect != null && !pooled.Rect.gameObject.activeSelf)
                {
                    return pooled;
                }
            }

            var layer = this.OrbLayer();
            var orb = new GameObject("XpOrb", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            orb.layer = 5;
            var rect = orb.GetComponent<RectTransform>();
            rect.SetParent(layer, false);
            rect.sizeDelta = new Vector2(this.orbSize, this.orbSize);
            var image = orb.GetComponent<Image>();
            image.raycastTarget = false;
            var mover = new OrbMover
            {
                Flight = this,
                Rect = rect,
            };
            this.movers.Add(mover);
            orb.SetActive(false);
            return mover;
        }

        private XpOrbBurstPlayer RentBurst()
        {
            if (this.burstRoot == null)
            {
                var root = new GameObject("XpOrbBursts");
                this.burstRoot = root.transform;
            }

            for (var i = 0; i < this.bursts.Count; i++)
            {
                if (this.bursts[i] != null && this.bursts[i].Available)
                {
                    return this.bursts[i];
                }
            }

            var burstObject = new GameObject("XpOrbBurst");
            burstObject.transform.SetParent(this.burstRoot, false);
            var player = burstObject.AddComponent<XpOrbBurstPlayer>();
            this.bursts.Add(player);
            return player;
        }

        private RectTransform OrbLayer()
        {
            if (this.orbLayer != null)
            {
                return this.orbLayer;
            }

            var rootCanvas = this.GetComponentInParent<Canvas>()?.rootCanvas;
            var parent = rootCanvas != null ? rootCanvas.transform : this.transform;
            var layerObject = new GameObject("XpOrbs", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            layerObject.layer = 5;
            this.orbLayer = layerObject.GetComponent<RectTransform>();
            this.orbLayer.SetParent(parent, false);
            this.orbLayer.anchorMin = new Vector2(0.5f, 0.5f);
            this.orbLayer.anchorMax = new Vector2(0.5f, 0.5f);
            this.orbLayer.pivot = new Vector2(0.5f, 0.5f);
            this.orbLayer.anchoredPosition = Vector2.zero;
            var rootRect = parent as RectTransform;
            var size = rootRect != null ? rootRect.rect.size : Vector2.zero;
            if (size.x < 1f || size.y < 1f)
            {
                Canvas.ForceUpdateCanvases();
                size = rootRect != null ? rootRect.rect.size : Vector2.zero;
            }

            if (size.x < 1f || size.y < 1f)
            {
                size = new Vector2(Mathf.Max(1f, Screen.width), Mathf.Max(1f, Screen.height));
            }

            this.orbLayer.sizeDelta = size;
            var canvas = layerObject.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 80;
            var group = layerObject.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return this.orbLayer;
        }

        private bool TryProject(Vector3 world, out Vector2 canvasPoint)
        {
            canvasPoint = default;
            var camera = Camera.main;
            var layer = this.OrbLayer();
            if (camera == null || layer == null)
            {
                return false;
            }

            var viewport = camera.WorldToViewportPoint(world);
            if (!FloatingTextProjection.IsOnScreen(viewport))
            {
                return false;
            }

            canvasPoint = this.ScreenToLayer(camera.WorldToScreenPoint(world), layer);
            return true;
        }

        private Vector2 ScreenToLayer(Vector3 screen, RectTransform layer)
        {
            var size = layer.rect.size;
            if (size.x < 1f || size.y < 1f)
            {
                size = layer.sizeDelta;
            }

            return FloatingTextProjection.ScreenToCanvasCenter(
                screen,
                new Vector2(Screen.width, Screen.height),
                size);
        }

        private Color OrbColor()
        {
            if (this.fillImage == null)
            {
                return this.orbColor;
            }

            var color = this.fillImage.color;
            if (color.maxColorComponent > 0.98f && color.r > 0.9f && color.g > 0.9f && color.b > 0.9f)
            {
                return this.orbColor;
            }

            color.a = 1f;
            return color;
        }

        private Sprite OrbSprite()
        {
            if (this.sprite != null)
            {
                return this.sprite;
            }

            const int size = 32;
            this.spriteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "XpOrb",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x - center) / center;
                    var dy = (y - center) / center;
                    var distance = Mathf.Sqrt((dx * dx) + (dy * dy));
                    var alpha = Mathf.Clamp01(1f - Mathf.SmoothStep(0.55f, 1f, distance));
                    pixels[(y * size) + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            this.spriteTexture.SetPixels32(pixels);
            this.spriteTexture.Apply(false, false);
            this.sprite = Sprite.Create(this.spriteTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return this.sprite;
        }

        private sealed class OrbMover
        {
            public XpOrbFlight Flight;
            public RectTransform Rect;
            public Tween Tween;
            public Vector2 Start;
            public float Scale;
            public bool Releases;
            public Action OnFirst;
            public Action OnFinished;
            public int Generation;
            public int Token;
            public int ActiveToken;

            public void Place(float t)
            {
                if (this.Token != this.ActiveToken || this.Flight.generation != this.Generation || this.Rect == null)
                {
                    return;
                }

                var end = this.Flight.FillTip();
                var control = XpOrbPath.Control(this.Start, end, this.Flight.arcHeight);
                this.Rect.anchoredPosition = XpOrbPath.Quadratic(this.Start, control, end, t);
                var size = Mathf.Lerp(this.Scale, this.Scale * 0.45f, t);
                this.Rect.localScale = new Vector3(size, size, 1f);
            }

            public void Finish()
            {
                if (this.Token != this.ActiveToken || this.Flight.generation != this.Generation)
                {
                    return;
                }

                this.Token++;
                if (this.Rect != null)
                {
                    this.Rect.gameObject.SetActive(false);
                }

                this.OnFinished?.Invoke();
                if (this.Releases)
                {
                    this.OnFirst?.Invoke();
                }
            }
        }
    }
}
