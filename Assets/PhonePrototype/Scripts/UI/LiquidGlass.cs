using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    // Compatibility factory for the existing code-built UI. Surface parameters remain Inspector-editable.
    public static class LiquidGlass
    {
        static Sprite wallpaper;
        public static void Apply(Image image, float radius = 32, float tint = -1)
        {
            LiquidGlassSurface.Attach(image, image.color.grayscale < .55f ? GlassFinish.Tinted : GlassFinish.Regular, radius);
        }
        public static void Wallpaper(Transform parent)
        {
            if (wallpaper == null)
            {
                const int w = 256, h = 512;
                var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var uv = new Vector2((float)x / w, (float)y / h);
                    var c = Color.Lerp(PhoneTheme.Screen, PhoneTheme.ScreenAlt, uv.y);
                    c = Color.Lerp(c, PhoneTheme.Gold, .55f * Mathf.Exp(-(uv - new Vector2(.9f, .75f)).sqrMagnitude * 13));
                    c = Color.Lerp(c, PhoneTheme.Accent, .32f * Mathf.Exp(-(uv - new Vector2(.05f, .36f)).sqrMagnitude * 11));
                    c = Color.Lerp(c, PhoneTheme.AccentWarm, .18f * Mathf.Exp(-(uv - new Vector2(.85f, .05f)).sqrMagnitude * 12));
                    pixels[y * w + x] = c;
                }
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                wallpaper = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f));
            }
            var image = UiFactory.Panel(parent, "GlassWallpaper", Color.white);
            GlassBackdropSource.Mark(image);
            image.sprite = wallpaper;
            UiFactory.Stretch(image.rectTransform);
        }
    }
}
