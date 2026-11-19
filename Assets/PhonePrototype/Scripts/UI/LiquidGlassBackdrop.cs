using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>
    /// Built-in uGUI compositor. A single disabled camera renders an allowlisted visual tree
    /// into a cached texture BEFORE the foreground overlay. Glass and text cannot feed back.
    /// No original objects, cameras, input layers or illustrations are moved or modified.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class LiquidGlassBackdrop : MonoBehaviour
    {
        public enum Quality { Full, Reduced, Solid }
        public Quality QualityLevel = Quality.Full;
        public Canvas SourceCanvas;
        public int CaptureCount { get; private set; }
        public double LastCaptureCpuMs { get; private set; }
        public long TextureBytes => sharp == null ? 0 :
            (long)sharp.width * sharp.height * 8 + (long)small.width * small.height * 4 + (long)large.width * large.height * 4;
        public RenderTexture SharpTexture => sharp;
        public RenderTexture SmallBlurTexture => small;
        public RenderTexture LargeBlurTexture => large;
        Camera captureCamera;
        Canvas captureCanvas;
        RenderTexture sharp, small, large;
        Material blurMaterial;
        bool dirty = true;
        int outputWidth, outputHeight;
        Quality lastQuality;
        readonly List<GlassBackdropSource> sources = new List<GlassBackdropSource>();

        public void Invalidate(Canvas canvas = null)
        {
            if (canvas != null) SourceCanvas = canvas;
            dirty = true;
        }

        void LateUpdate()
        {
            if (SourceCanvas == null || !SourceCanvas.isActiveAndEnabled) return;
            bool animated = sources.Exists(s => s != null && s.Animated && s.isActiveAndEnabled);
            if (dirty || animated || Screen.width != outputWidth || Screen.height != outputHeight || QualityLevel != lastQuality)
                CaptureNow(SourceCanvas, Screen.width, Screen.height);
        }

        public void CaptureNow(Canvas canvas, int width, int height)
        {
            SourceCanvas = canvas;
            // This backend is intentionally Built-in only. A future SRP needs its own capture backend.
            bool available = QualityLevel != Quality.Solid && GraphicsSettings.currentRenderPipeline == null && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            Shader.SetGlobalFloat("_LGAvailable", available ? 1 : 0);
            outputWidth = width; outputHeight = height; lastQuality = QualityLevel;
            if (!available || canvas == null || width < 1 || height < 1)
            {
                Shader.SetGlobalTexture("_LGSharp", Texture2D.grayTexture);
                Shader.SetGlobalTexture("_LGBlurSmall", Texture2D.grayTexture);
                Shader.SetGlobalTexture("_LGBlurLarge", Texture2D.grayTexture);
                Release(ref sharp); Release(ref small); Release(ref large);
                dirty = false; return;
            }
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var previousTarget = RenderTexture.active;
            try
            {
            EnsureRig();
            int divisor = QualityLevel == Quality.Reduced ? 2 : 1;
            Allocate(ref sharp, Mathf.Max(1, width / divisor), Mathf.Max(1, height / divisor), 24, "Glass sharp");
            Allocate(ref small, Mathf.Max(1, sharp.width / 2), Mathf.Max(1, sharp.height / 2), 0, "Glass blur near");
            Allocate(ref large, Mathf.Max(1, sharp.width / 4), Mathf.Max(1, sharp.height / 4), 0, "Glass blur far");
            UiFactory.Clear(captureCanvas.transform);
            sources.Clear();
            sources.AddRange(canvas.GetComponentsInChildren<GlassBackdropSource>());
            Canvas.ForceUpdateCanvases();
            // A constant-pixel canvas mirrors the ALREADY resolved source geometry. No duplicate layout passes.
            var sourceRect = ((RectTransform)canvas.transform).rect;
            var canvasRect = (RectTransform)captureCanvas.transform;
            captureCamera.targetTexture = sharp;
            captureCanvas.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            var holder = UiFactory.Rect("ResolvedBackdrop", captureCanvas.transform);
            holder.anchorMin = holder.anchorMax = holder.pivot = new Vector2(.5f, .5f);
            holder.sizeDelta = sourceRect.size;
            holder.localScale = new Vector3(sharp.width / Mathf.Max(1, sourceRect.width), sharp.height / Mathf.Max(1, sourceRect.height), 1);
            foreach (Transform child in canvas.transform) CopyTree(child as RectTransform, holder, false);
            Canvas.ForceUpdateCanvases();
            captureCamera.Render();
            // Two separable Gaussian levels; each is shared by all surfaces and reused while static.
            Blur(sharp, small, 1.5f);
            Blur(small, large, 2.5f);
            captureCanvas.gameObject.SetActive(false);
            captureCamera.targetTexture = null;
            Shader.SetGlobalTexture("_LGSharp", sharp);
            Shader.SetGlobalTexture("_LGBlurSmall", small);
            Shader.SetGlobalTexture("_LGBlurLarge", large);
            Shader.SetGlobalVector("_LGOutputSize", new Vector4(width, height, 1f / width, 1f / height));
            dirty = false;
            CaptureCount++;
            stopwatch.Stop();
            LastCaptureCpuMs = stopwatch.Elapsed.TotalMilliseconds;
            }
            finally
            {
                if (captureCanvas != null) captureCanvas.gameObject.SetActive(false);
                if (captureCamera != null) captureCamera.targetTexture = null;
                RenderTexture.active = previousTarget;
            }
        }

        void EnsureRig()
        {
            if (captureCamera != null) return;
            var go = new GameObject("Liquid glass background camera") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0, 0, -10000);
            captureCamera = go.AddComponent<Camera>();
            captureCamera.enabled = false;
            captureCamera.clearFlags = CameraClearFlags.SolidColor;
            captureCamera.backgroundColor = PhoneTheme.Backdrop;
            captureCamera.orthographic = true;
            captureCamera.nearClipPlane = .1f;
            captureCamera.farClipPlane = 100;
            captureCamera.allowHDR = false;
            captureCamera.allowMSAA = false;
            var ui = new GameObject("Capture visuals only", typeof(RectTransform), typeof(Canvas));
            ui.hideFlags = HideFlags.HideAndDontSave;
            ui.transform.SetParent(go.transform, false);
            captureCanvas = ui.GetComponent<Canvas>();
            captureCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            captureCanvas.worldCamera = captureCamera;
            captureCanvas.planeDistance = 10;
            captureCanvas.sortingOrder = -100;
            blurMaterial = new Material(Resources.Load<Shader>("UI/LiquidGlassBlur")) { hideFlags = HideFlags.HideAndDontSave };
        }

        bool ContainsSource(RectTransform source)
        {
            if (source == null || !source.gameObject.activeInHierarchy) return false;
            return source.GetComponentInChildren<GlassBackdropSource>() != null;
        }

        void CopyTree(RectTransform source, RectTransform parent, bool inherited)
        {
            if (source == null || !source.gameObject.activeInHierarchy || (!inherited && !ContainsSource(source))) return;
            var marker = source.GetComponent<GlassBackdropSource>();
            bool draw = inherited || marker != null;
            // A source ancestor may contain foreground children. They must never enter the capture.
            if (source.GetComponent<LiquidGlassSurface>() != null || source.GetComponent<Text>() != null) return;
            var copy = UiFactory.Rect(source.name, parent);
            copy.anchorMin = copy.anchorMax = new Vector2(.5f, .5f);
            copy.pivot = source.pivot;
            copy.sizeDelta = source.rect.size;
            copy.localPosition = source.localPosition;
            copy.localRotation = source.localRotation;
            copy.localScale = source.localScale;
            var mask = source.GetComponent<Mask>();
            if (draw || mask != null)
            {
                var src = source.GetComponent<Image>();
                if (src != null)
                {
                    var image = copy.gameObject.AddComponent<Image>();
                    image.sprite = src.sprite; image.type = src.type; image.color = src.color;
                    image.preserveAspect = src.preserveAspect;
                    image.pixelsPerUnitMultiplier = src.pixelsPerUnitMultiplier;
                    image.fillCenter = src.fillCenter;
                    image.raycastTarget = false;
                }
                var raw = source.GetComponent<RawImage>();
                if (raw != null)
                {
                    var image = copy.gameObject.AddComponent<RawImage>();
                    image.texture = raw.texture; image.color = raw.color; image.uvRect = raw.uvRect;
                    image.raycastTarget = false;
                }
                var shadow = source.GetComponent<Shadow>();
                if (shadow != null)
                {
                    var s = copy.gameObject.AddComponent<Shadow>();
                    s.effectColor = shadow.effectColor; s.effectDistance = shadow.effectDistance;
                    s.useGraphicAlpha = shadow.useGraphicAlpha;
                }
            }
            if (mask != null) copy.gameObject.AddComponent<Mask>().showMaskGraphic = mask.showMaskGraphic;
            var rectMask = source.GetComponent<RectMask2D>();
            if (rectMask != null) { var m = copy.gameObject.AddComponent<RectMask2D>(); m.padding = rectMask.padding; m.softness = rectMask.softness; }
            foreach (Transform child in source) CopyTree(child as RectTransform, copy, inherited || marker != null && marker.IncludeChildren);
        }

        void Blur(RenderTexture source, RenderTexture destination, float radius)
        {
            var temporary = RenderTexture.GetTemporary(destination.width, destination.height, 0, RenderTextureFormat.ARGB32);
            temporary.filterMode = FilterMode.Bilinear;
            blurMaterial.SetVector("_Direction", new Vector4(radius / source.width, 0, 0, 0));
            Graphics.Blit(source, temporary, blurMaterial);
            blurMaterial.SetVector("_Direction", new Vector4(0, radius / destination.height, 0, 0));
            Graphics.Blit(temporary, destination, blurMaterial);
            RenderTexture.ReleaseTemporary(temporary);
        }

        static void Allocate(ref RenderTexture texture, int width, int height, int depth, string name)
        {
            if (texture != null && texture.width == width && texture.height == height) return;
            Release(ref texture);
            texture = new RenderTexture(width, height, depth, RenderTextureFormat.ARGB32)
            { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            texture.Create();
        }

        static void Release(ref RenderTexture texture)
        {
            if (texture == null) return;
            if (RenderTexture.active == texture) RenderTexture.active = null;
            texture.Release();
            if (Application.isPlaying) Destroy(texture); else DestroyImmediate(texture);
            texture = null;
        }

        void OnDestroy()
        {
            Shader.SetGlobalFloat("_LGAvailable", 0);
            Shader.SetGlobalTexture("_LGSharp", Texture2D.grayTexture);
            Shader.SetGlobalTexture("_LGBlurSmall", Texture2D.grayTexture);
            Shader.SetGlobalTexture("_LGBlurLarge", Texture2D.grayTexture);
            Release(ref sharp); Release(ref small); Release(ref large);
            if (blurMaterial != null) { if (Application.isPlaying) Destroy(blurMaterial); else DestroyImmediate(blurMaterial); }
        }
    }
}
