using System;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>스마트폰 홈 화면과 앱 아이콘.</summary>
    public class HomeApp : IPhoneApp
    {
        public string Title => "홈";

        public void Build(RectTransform container, PhoneShell shell)
        {
            var now = DateTime.Now;
            string[] days = { "일", "월", "화", "수", "목", "금", "토" };
            var clock = UiFactory.Rect("HomeClock", container);
            clock.anchorMin = clock.anchorMax = clock.pivot = new Vector2(.5f, 1);
            clock.sizeDelta = new Vector2(700, 255);
            clock.anchoredPosition = new Vector2(0, -152);
            var date = UiFactory.Label(clock, "Date", $"{now.Month}월 {now.Day}일 {days[(int)now.DayOfWeek]}요일",
                30, PhoneTheme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Stretch(date.rectTransform, 4, 0, 4, 199);
            var time = UiFactory.Label(clock, "Time", now.ToString("HH:mm"), 124, PhoneTheme.TextPrimary,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Stretch(time.rectTransform, 0, 56, 4, 50);
            var info = UiFactory.Label(clock, "Info", "보유금 " + PhoneFormat.Money(shell.State.Money) + "   ·   평판 " + shell.State.Reputation,
                26, PhoneTheme.TextPrimary);
            UiFactory.Stretch(info.rectTransform, 4, 205, 4, 0);

            var resume = shell.State.Stories.FindLast(s => !s.completed);
            var invitation = UiFactory.Button(container, "DateShortcut", "", 28, PhoneTheme.ScreenAlt,
                PhoneTheme.TextPrimary, () => shell.OpenPhoneApp(resume == null ? (IPhoneApp)new DateApp() : new StoryApp(resume.activityId)),
                UiCorners.Card);
            var card = (RectTransform)invitation.transform;
            card.anchorMin = card.anchorMax = new Vector2(.5f, .46f);
            card.sizeDelta = new Vector2(700, 170);
            var heading = UiFactory.Label(card, "Heading", resume == null ? "소은과 약속 잡기" : "진행 중인 데이트",
                34, PhoneTheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Stretch(heading.rectTransform, 36, 24, 105, 77);
            var action = UiFactory.Label(card, "Action", resume == null ? "데이트 목록" : "이어서 읽기",
                25, PhoneTheme.Accent);
            UiFactory.Stretch(action.rectTransform, 36, 91, 105, 25);
            var arrow = UiFactory.Label(card, "Arrow", "›", 52, PhoneTheme.Accent, TextAnchor.MiddleRight);
            UiFactory.Stretch(arrow.rectTransform, 610, 0, 34, 0);

            var apps = UiFactory.Rect("Apps", container);
            apps.anchorMin = apps.anchorMax = new Vector2(.5f, .27f);
            apps.sizeDelta = new Vector2(620, 190);
            BuildIcon(apps, "히로인", Glyph.Profile, PhoneTheme.LineGreen, -1.5f, 0,
                () => shell.OpenPhoneApp(new HeroineApp()), true);
            BuildIcon(apps, "게임", Glyph.Game, PhoneTheme.MutedRed, -.5f, 0,
                () => shell.OpenPhoneApp(new Games.GamesApp()), true);
            BuildIcon(apps, "사진", Glyph.Photo, PhoneTheme.AccentWarm, .5f, 0,
                () => shell.OpenPhoneApp(new PhotosApp()), true);
            BuildIcon(apps, "엔딩", Glyph.Ending, PhoneTheme.Hex("#452B1B"), 1.5f, 0,
                () => shell.OpenPhoneApp(new EndingsApp()), true);

            var dock = UiFactory.GlassPanel(container, "Dock", PhoneTheme.ScreenAlt, true, Mathf.RoundToInt(UiCorners.HomeDockRadius));
            var dockRt = dock.rectTransform;
            dockRt.anchorMin = dockRt.anchorMax = dockRt.pivot = new Vector2(.5f, 0);
            dockRt.sizeDelta = new Vector2(UiCorners.HomeDockWidth, UiCorners.HomeDockHeight);
            dockRt.anchoredPosition = new Vector2(0, UiCorners.HomeDockBottom - 104f);
            LiquidGlassSurface.Attach(dock, GlassFinish.Clear, UiCorners.HomeDockRadius);

            BuildIcon(dockRt, "메시지", Glyph.Message, PhoneTheme.LineGreen, -1, shell.State.TotalUnread(),
                () => shell.OpenPhoneApp(new MessagesApp()));
            BuildIcon(dockRt, "데이트", Glyph.Heart, PhoneTheme.MutedRed, 0, 0,
                () => shell.OpenPhoneApp(new DateApp()));
            BuildIcon(dockRt, "설정", Glyph.Settings, PhoneTheme.AccentWarm, 1, 0,
                () => shell.OpenPhoneApp(new SettingsApp()));
        }

        enum Glyph { Message, Heart, Settings, Profile, Game, Photo, Ending }
        static readonly Sprite[] icons = new Sprite[7];

        static Sprite IconSprite(Glyph glyph, Color color)
        {
            int index = (int)glyph;
            if (icons[index] != null) return icons[index];
            const int size = 160;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size * 2f - 1f;
                float v = (y + .5f) / size * 2f - 1f;
                Color fill = color;
                fill.a = GlyphCoverage(glyph, u, v);
                pixels[y * size + x] = fill;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return icons[index] = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
        }

        static float GlyphCoverage(Glyph glyph, float x, float y)
        {
            switch (glyph)
            {
                case Glyph.Message:
                    float bubble = 1f - new Vector2(x / .51f, (y - .055f) / .38f).magnitude;
                    float tail = Mathf.Min(-x - .13f, Mathf.Min(y + .48f, x + .40f + (y + .48f) * .73f));
                    tail = Mathf.Min(tail, -.08f - y);
                    return Mathf.Clamp01(Mathf.Max(bubble * .38f, tail) * 74f + .5f);
                case Glyph.Heart:
                    float heart = Mathf.Sqrt(Mathf.Abs(x) * .47f) - y - .05f;
                    return Mathf.Clamp01((.44f - new Vector2(x, heart).magnitude) * 74f + .5f);
                case Glyph.Profile:
                    return Mathf.Clamp01(74f * Mathf.Max(.21f - new Vector2(x, y - .25f).magnitude,
                        Mathf.Min(.36f - new Vector2(x, y + .39f).magnitude, y + .48f)) + .5f);
                case Glyph.Game:
                    float gamepad = Mathf.Min(.52f - Mathf.Abs(x), .30f - Mathf.Abs(y));
                    float cross = Mathf.Min(.14f - Mathf.Abs(x + .24f), .14f - Mathf.Abs(y));
                    cross = Mathf.Min(cross, Mathf.Max(.042f - Mathf.Abs(x + .24f), .042f - Mathf.Abs(y)));
                    float dot = .073f - new Vector2(x - .25f, y).magnitude;
                    return Mathf.Clamp01(74f * Mathf.Min(gamepad, -Mathf.Max(cross, dot)) + .5f);
                case Glyph.Photo:
                    float frame = Mathf.Min(.50f - Mathf.Abs(x), .36f - Mathf.Abs(y));
                    float lens = .16f - new Vector2(x, y).magnitude;
                    return Mathf.Clamp01(74f * Mathf.Min(frame, -lens) + .5f);
                case Glyph.Ending:
                    // 다섯 꼭지 별
                    float starRadius = new Vector2(x, y).magnitude;
                    float starAngle = Mathf.Atan2(x, y) * 5f;
                    float starEdge = .22f + .24f * Mathf.Pow(Mathf.Clamp01(Mathf.Cos(starAngle) * .5f + .5f), 3f);
                    return Mathf.Clamp01((starEdge - starRadius) * 74f + .5f);
                default:
                    float radius = new Vector2(x, y).magnitude;
                    float angle = Mathf.Atan2(y, x) * 8f;
                    float outer = .43f + .095f * Mathf.Clamp01(Mathf.Cos(angle) * 3f);
                    return Mathf.Clamp01(Mathf.Min(outer - radius, radius - .20f) * 74f + .5f);
            }
        }

        static void BuildIcon(RectTransform parent, string name, Glyph glyph, Color color, float xNorm,
            int badge, Action onClick, bool showLabel = false)
        {
            var button = UiFactory.Button(parent, "Icon_" + name, "", 24, color,
                PhoneTheme.TextPrimary, () => onClick(), Mathf.RoundToInt(UiCorners.HomeIconSize * .25f));
            var iRt = (RectTransform)button.transform;
            iRt.sizeDelta = new Vector2(UiCorners.HomeIconSize, UiCorners.HomeIconSize);
            float gap = showLabel ? 190f :(UiCorners.HomeDockWidth - 2 * 19f * UiCorners.HomeScale - UiCorners.HomeIconSize) / 2f;
            iRt.anchoredPosition = new Vector2(xNorm * gap, 0);
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(.82f, .82f, .82f, 1);
            button.colors = colors;
            button.targetGraphic.canvasRenderer.SetColor(colors.normalColor);

            var symbol = UiFactory.Panel(iRt, "Symbol", Color.white);
            symbol.sprite = IconSprite(glyph, PhoneTheme.Screen);
            symbol.rectTransform.sizeDelta = new Vector2(UiCorners.HomeIconSize, UiCorners.HomeIconSize);
            symbol.rectTransform.anchoredPosition = Vector2.zero;
            if (showLabel)
            {
                var label = UiFactory.Label(iRt, "AppName", name, 25, PhoneTheme.TextPrimary,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, 0f);
                label.rectTransform.sizeDelta = new Vector2(150f, 42f);
                label.rectTransform.anchoredPosition = new Vector2(0, -29f);
            }

            if (badge > 0)
            {
                var ring = UiFactory.Panel(iRt, "BadgeRing", Color.white);
                ring.sprite = UiSprites.Circle(96);
                var ringRt = (RectTransform)ring.transform;
                ringRt.anchorMin = ringRt.anchorMax = new Vector2(1f, 1f);
                ringRt.pivot = new Vector2(0.5f, 0.5f);
                ringRt.sizeDelta = new Vector2(46f, 46f);
                ringRt.anchoredPosition = new Vector2(-5f, -2f);

                var dot = UiFactory.Panel(iRt, "Badge", PhoneTheme.MutedRed, true, UiCorners.Control);
                var dRt = (RectTransform)dot.transform;
                dRt.anchorMin = dRt.anchorMax = new Vector2(1f, 1f);
                dRt.pivot = new Vector2(0.5f, 0.5f);
                dRt.sizeDelta = new Vector2(40f, 40f);
                dRt.anchoredPosition = new Vector2(-5f, -2f);
                var num = UiFactory.Label(dRt, "Num", badge.ToString(), 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiFactory.Stretch((RectTransform)num.transform, 4, 0, 4, 0);
            }
        }
    }
}
