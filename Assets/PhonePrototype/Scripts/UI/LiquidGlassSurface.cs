using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>Shared optical material with preset values encoded in each surface mesh.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Image))]
    public sealed class LiquidGlassSurface : BaseMeshEffect
    {
        [SerializeField] GlassFinish preset = GlassFinish.Regular;
        [SerializeField, Tooltip("Leave at -1 to use the preset. Use a value for fixed component geometry.")]
        float radiusOverride = -1;

        public GlassFinish Preset => preset;
        public float Response { get; private set; }
        internal GlassMaterialSettings Resolved { get; private set; }
        static Material sharedMaterial;
        Material originalMaterial;
        Color originalColor;
        Sprite originalSprite;
        Image.Type originalImageType;
        int revision = -1;
        bool needsRefresh;
        float? diagnosticBlur, diagnosticRefraction;
        GlassMaterialSettings? diagnosticSettings;
        public float BlurRadius { get => Resolved.Blur; set { var s = diagnosticSettings ?? Resolved; s.Blur = value; diagnosticSettings = s; } }
        public float RefractionStrength { get => Resolved.Refraction; set { var s = diagnosticSettings ?? Resolved; s.Refraction = value; diagnosticSettings = s; } }
        public float EdgeThickness { get => Resolved.EdgeThickness; set { var s = diagnosticSettings ?? Resolved; s.EdgeThickness = value; diagnosticSettings = s; } }
        public float HighlightIntensity { get => Resolved.Highlight; set { var s = diagnosticSettings ?? Resolved; s.Highlight = value; diagnosticSettings = s; } }
        public static LiquidGlassSurface Attach(Image image, float radius = 40, float tint = .22f)
        {
            var surface = Attach(image, GlassFinish.Regular, radius);
            var settings = surface.Resolved;
            settings.Tint = image.color;
            settings.TintMix = tint;
            surface.diagnosticSettings = settings;
            surface.Refresh();
            return surface;
        }

        public static LiquidGlassSurface Attach(Image image, GlassFinish preset, float radius = -1)
        {
            var surface = image.GetComponent<LiquidGlassSurface>() ?? image.gameObject.AddComponent<LiquidGlassSurface>();
            surface.preset = preset;
            surface.radiusOverride = radius;
            surface.Refresh();
            if (image.GetComponent<Selectable>() != null && image.GetComponent<LiquidGlassInteractionController>() == null)
                image.gameObject.AddComponent<LiquidGlassInteractionController>();
            return surface;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            var image = (Image)graphic;
            if (image == null) return;
            originalMaterial = image.material;
            originalColor = image.color;
            originalSprite = image.sprite;
            originalImageType = image.type;
            Refresh();
        }

        protected override void OnDisable()
        {
            if (graphic is Image image)
            {
                image.material = originalMaterial;
                image.color = originalColor;
                image.sprite = originalSprite;
                image.type = originalImageType;
            }
            base.OnDisable();
        }

        void Update()
        {
            if (needsRefresh || revision != LiquidGlassPreset.Revision) Refresh();
        }

#if UNITY_EDITOR
        protected override void OnValidate() { base.OnValidate(); needsRefresh = true; }
#endif

        internal void SetDiagnosticOptics(float? blur, float? refraction)
        {
            diagnosticBlur = blur;
            diagnosticRefraction = refraction;
            Refresh();
        }

        public void Refresh()
        {
            if (!IsActive() || !(graphic is Image image)) return;
            needsRefresh = false;
            revision = LiquidGlassPreset.Revision;
            var settings = diagnosticSettings ?? LiquidGlassPreset.Shared.Get(preset);
            if (radiusOverride >= 0) settings.CornerRadius = radiusOverride;
            if (diagnosticBlur.HasValue) settings.Blur = diagnosticBlur.Value;
            if (diagnosticRefraction.HasValue) settings.Refraction = diagnosticRefraction.Value;
            Resolved = settings;

            if (preset != GlassFinish.Solid && sharedMaterial == null)
            {
                var shader = Resources.Load<Shader>("UI/LiquidGlassOptical");
                if (shader != null && shader.isSupported)
                    sharedMaterial = new Material(shader) { name = "Liquid Glass (shared)", hideFlags = HideFlags.HideAndDontSave };
            }
            bool optical = preset != GlassFinish.Solid && sharedMaterial != null;
            image.material = optical ? sharedMaterial : originalMaterial;
            image.sprite = optical || settings.CornerRadius <= 0 ? originalSprite
                : UiSprites.SlicedRounded(Mathf.Clamp(Mathf.RoundToInt(settings.CornerRadius), 1, 126));
            image.type = optical || image.sprite == originalSprite ? originalImageType : Image.Type.Sliced;
            var color = settings.Tint;
            color.a = settings.Opacity;
            image.color = color;
            var canvas = image.canvas;
            if (optical && canvas != null) canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 |
                AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3;
            image.SetVerticesDirty();
        }

        public void SetResponse(float response)
        {
            if (Mathf.Abs(Response - response) < .0005f) return;
            Response = response;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper helper)
        {
            if (!IsActive() || preset == GlassFinish.Solid || sharedMaterial == null || graphic.material != sharedMaterial) return;
            var rect = ((RectTransform)transform).rect;
            if (rect.width <= 0 || rect.height <= 0) return;
            var settings = Resolved;
            // Shadow geometry extends past the silhouette without changing the hit rectangle.
            float margin = settings.Shadow > 0 ? 18f : 2f;
            helper.Clear();
            for (int i = 0; i < 4; i++)
            {
                bool right = i == 2 || i == 3, top = i == 1 || i == 2;
                var local = new Vector2(right ? rect.width * .5f + margin : -rect.width * .5f - margin,
                    top ? rect.height * .5f + margin : -rect.height * .5f - margin);
                var vertex = UIVertex.simpleVert;
                vertex.position = new Vector3(local.x + rect.center.x, local.y + rect.center.y, 0);
                vertex.color = graphic.color;
                vertex.uv1 = new Vector4(local.x, local.y, rect.width, rect.height);
                vertex.uv2 = new Vector4(settings.CornerRadius, settings.Blur, settings.Refraction, settings.EdgeThickness);
                vertex.uv3 = new Vector4(settings.Highlight, settings.TintMix, settings.Shadow,
                    Response < -2 ? -4 : Response * settings.Interaction);
                helper.AddVert(vertex);
            }
            helper.AddTriangle(0, 1, 2);
            helper.AddTriangle(2, 3, 0);
        }
    }
}
