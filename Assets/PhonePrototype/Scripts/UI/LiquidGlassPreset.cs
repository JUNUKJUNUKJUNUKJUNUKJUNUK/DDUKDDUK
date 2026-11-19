using UnityEngine;

namespace TteokBangatgan.Phone
{
    public enum GlassFinish { Clear, Regular, Tinted, Solid }

    [System.Serializable]
    public struct GlassMaterialSettings
    {
        public Color Tint;
        [Range(0, 1)] public float Opacity;
        [Range(0, 1)] public float TintMix;
        [Range(0, 24)] public float Blur;
        [Range(0, 40)] public float Refraction;
        [Range(0, 64)] public float EdgeThickness;
        [Range(0, 2)] public float Highlight;
        [Range(0, 1)] public float Shadow;
        [Min(0)] public float CornerRadius;
        [Range(0, 1)] public float Interaction;

        public GlassMaterialSettings(Color tint, float opacity, float tintMix, float blur, float refraction,
            float edgeThickness, float highlight, float shadow, float radius, float interaction)
        {
            Tint = tint;
            Opacity = opacity;
            TintMix = tintMix;
            Blur = blur;
            Refraction = refraction;
            EdgeThickness = edgeThickness;
            Highlight = highlight;
            Shadow = shadow;
            CornerRadius = radius;
            Interaction = interaction;
        }
    }

    [CreateAssetMenu(menuName = "떡방앗간/Liquid Glass Presets")]
    public sealed class LiquidGlassPreset : ScriptableObject
    {
        public GlassMaterialSettings Clear = new GlassMaterialSettings(
            new Color(.96f, .96f, .93f), .94f, .055f, 2.5f, 24, 12, .20f, 0, 44, .52f);
        public GlassMaterialSettings Regular = new GlassMaterialSettings(
            new Color(.99f, .96f, .89f), .96f, .18f, 7, 17, 10, .28f, .025f, 26, .5f);
        public GlassMaterialSettings Tinted = new GlassMaterialSettings(
            new Color(.30f, .19f, .14f), 1f, .68f, 4, 22, 11, .18f, 0, 26, .5f);
        public GlassMaterialSettings Solid = new GlassMaterialSettings(
            new Color(.99f, .96f, .89f), 1f, 1f, 0, 0, 0, 0, 0, 22, 0);

        static LiquidGlassPreset settings;
        internal static LiquidGlassPreset Shared
        {
            get
            {
                if (settings != null) return settings;
                settings = Resources.Load<LiquidGlassPreset>("UI/LiquidGlassPresets");
                if (settings == null)
                {
                    settings = CreateInstance<LiquidGlassPreset>();
                    settings.hideFlags = HideFlags.HideAndDontSave;
                }
                return settings;
            }
        }

        // OnValidate can run off the main thread. Surfaces refresh their graphics on the next Update.
        static int revision;
        internal static int Revision => System.Threading.Volatile.Read(ref revision);
        public void NotifyChanged() => System.Threading.Interlocked.Increment(ref revision);
        void OnValidate()
        {
            NotifyChanged();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += UnityEditor.EditorApplication.QueuePlayerLoopUpdate;
#endif
        }

        public GlassMaterialSettings Get(GlassFinish finish)
        {
            switch (finish)
            {
                case GlassFinish.Clear: return Clear;
                case GlassFinish.Tinted: return Tinted;
                case GlassFinish.Solid: return Solid;
                default: return Regular;
            }
        }
    }
}
