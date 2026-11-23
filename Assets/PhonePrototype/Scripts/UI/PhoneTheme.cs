using System.Collections.Generic;
using UnityEngine;

namespace TteokBangatgan.Phone
{
    /// <summary>핸드폰 UI 색상 팔레트와 한글 폰트 해석기.</summary>
    public static class PhoneTheme
    {
        public static readonly Color Backdrop   = Hex("#4C3023");
        public static readonly Color PhoneBody  = Hex("#4C3023");
        public static readonly Color PhoneEdge  = Hex("#7C4B2E");
        public static readonly Color Screen      = Hex("#F7EDD8");
        public static readonly Color ScreenAlt   = Hex("#FFF5E3");
        public static readonly Color StatusBar   = Hex("#F7EDD8");
        public static readonly Color Divider     = Hex("#CDA36A");
        public static readonly Color TextPrimary = Hex("#4C3023");
        public static readonly Color TextMuted   = Hex("#82705D");
        public static readonly Color Accent      = Hex("#41664B");
        public static readonly Color AccentWarm  = Hex("#7C4B2E");
        public static readonly Color AccentGreen = Hex("#41664B");
        public static readonly Color BubbleMe    = Hex("#41664B");
        public static readonly Color BubbleHer   = Hex("#FFF5E3");
        public static readonly Color BubbleMeTxt = Hex("#FFF5E3");
        public static readonly Color BubbleHerTxt= Hex("#4C3023");
        public static readonly Color LineGreen   = Hex("#41664B");
        public static readonly Color LineBg      = Hex("#F7EDD8");
        public static readonly Color LineField   = Hex("#FFF5E3");
        public static readonly Color Gold        = Hex("#CDA36A");
        public static readonly Color ToastBg     = Hex("#4C3023");

        public static readonly Color MutedRed = Hex("#A55450");
        // DDUKDDUK ShopTheme 팔레트의 GrayPaper. 비어 있거나 잠긴 칸에 사용한다.
        public static readonly Color GrayPaper = Hex("#D3D2CB");
        static Font _font;

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }

        /// <summary>
        /// 한글을 그릴 수 있는 폰트를 반환한다.
        /// 1) OS 폰트  2) Resources/Fonts/KoreanFont  3) Unity 기본 폰트 순으로 시도한다.
        /// </summary>
        public static Font GetFont()
        {
            if (_font != null) return _font;

            string[] osNames =
            {
                "Noto Sans CJK KR", "Noto Sans CJK JP", "Noto Sans CJK SC",
                "Noto Sans CJK TC", "NanumGothic", "NanumBarunGothic",
                "Malgun Gothic", "Apple SD Gothic Neo", "Source Han Sans KR"
            };
            foreach (var name in osNames)
            {
                try
                {
                    var f = UnityEngine.Font.CreateDynamicFontFromOSFont(name, 32);
                    if (f != null && f.HasCharacter('가'))
                    {
                        _font = f;
                        return _font;
                    }
                }
                catch { /* 다음 후보 시도 */ }
            }

            var bundled = Resources.Load<Font>("Fonts/KoreanFont");
            if (bundled != null && bundled.HasCharacter('가'))
            {
                _font = bundled;
                return _font;
            }

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 32);
            Debug.LogWarning("[Phone] 한글 OS 폰트를 찾지 못했습니다. 일부 글자가 네모(□)로 보일 수 있습니다.");
            return _font;
        }
    }
}
