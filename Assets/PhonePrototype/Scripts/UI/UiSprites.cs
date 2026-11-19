using System.Collections.Generic;
using UnityEngine;

namespace TteokBangatgan.Phone
{
    /// <summary>코드로 둥근 사각형/원/그라데이션 스프라이트를 생성한다(외부 리소스 불필요).</summary>
    public static class UiSprites
    {
        static Sprite _circle;
        static Sprite _gradient;
        static readonly Dictionary<int, Sprite> _roundedCache = new Dictionary<int, Sprite>();

        /// <summary>
        /// 둥근 사각형 스프라이트(Simple 렌더용). 256px 텍스처에 그려 모서리 비율을 작게 유지한다.
        /// Sliced 는 사용하지 않는다(ppu=1 에서 정사각형이 타원으로 렌더되는 문제 우회).
        /// </summary>
        public static Sprite Rounded(int radius = 40)
        {
            if (_roundedCache.TryGetValue(radius, out var cached)) return cached;
            const int size = 256;
            var sprite = BuildRounded(size, size, radius);
            _roundedCache[radius] = sprite;
            return sprite;
        }

        /// <summary>요소의 정확한 크기에 맞춘 둥근 사각형(폰 바디/스크린 등 큰 요소용).</summary>
        public static Sprite RoundedRect(int width, int height, int radius)
        {
            return BuildRounded(width, height, radius);
        }

        static readonly Dictionary<int, Sprite> slicedRounded = new Dictionary<int, Sprite>();

        public static Sprite SlicedRounded(int radius)
        {
            if (slicedRounded.TryGetValue(radius, out var sprite)) return sprite;
            int size = radius * 2 + 4;
            sprite = BuildRounded(size, size, radius, true);
            slicedRounded.Add(radius, sprite);
            return sprite;
        }

        static Sprite BuildRounded(int w, int h, int radius, bool sliced = false)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            float hx = w / 2f;
            float hy = h / 2f;
            float r = radius;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - hx) - (hx - r);
                    float py = Mathf.Abs(y + 0.5f - hy) - (hy - r);
                    float xCorner = Mathf.Max(px, 0f);
                    float yCorner = Mathf.Max(py, 0f);
                    float outside = Mathf.Pow(xCorner * xCorner * xCorner +
                                              yCorner * yCorner * yCorner, 1f / 3f);
                    float d = outside + Mathf.Min(Mathf.Max(px, py), 0f) - r;
                    float a = Mathf.Clamp01(0.5f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();

            var border = sliced ? Vector4.one * (radius + 1) : Vector4.zero;
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f),
                sliced ? 100f : 1f, 0, SpriteMeshType.FullRect, border);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        public static Sprite Circle(int size = 128)
        {
            if (_circle != null) return _circle;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            float half = size / 2f;
            float r = half - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    float a = Mathf.Clamp01(0.5f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();

            _circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 1f);
            _circle.hideFlags = HideFlags.HideAndDontSave;
            return _circle;
        }

        /// <summary>아이콘 입체감용 광택(위는 흰색, 아래로 갈수록 투명).</summary>
        public static Sprite Gloss(int width = 128, int height = 64)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int y = 0; y < height; y++)
            {
                float t = y / (float)(height - 1);
                float a = (1f - t) * 0.32f;
                var c = new Color(1f, 1f, 1f, a);
                for (int x = 0; x < width; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 1f);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        /// <summary>위→아래 세로 그라데이션(홈 화면 배경용).</summary>
        public static Sprite VerticalGradient(Color top, Color bottom, int height = 256)
        {
            if (_gradient != null) return _gradient;

            var tex = new Texture2D(4, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int y = 0; y < height; y++)
            {
                float t = y / (float)(height - 1);
                var c = Color.Lerp(bottom, top, t);
                for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();

            _gradient = Sprite.Create(tex, new Rect(0, 0, 4, height), new Vector2(0.5f, 0.5f), 1f);
            _gradient.hideFlags = HideFlags.HideAndDontSave;
            return _gradient;
        }
    }
}
