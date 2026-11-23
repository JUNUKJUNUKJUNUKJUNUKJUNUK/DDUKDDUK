using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>
    /// 히로인 정보 앱: 초상, 이름, 프로필 기록(나이·생일·직업·좋아하는 것 등), 호감도.
    /// 프로필 항목과 값은 phone_data.json의 heroine.profile에서 그대로 읽는다. 값이 없으면 빈칸으로 둔다.
    /// </summary>
    public sealed class HeroineApp : IPhoneApp
    {
        public string Title => "히로인 정보";

        public void Build(RectTransform container, PhoneShell shell)
        {
            shell.CreateAppScreen(container, Title, true, out var body);
            var heroine = shell.Database.FindHeroine("soeun");
            if (heroine == null) return;

            var scroll = UiFactory.Scroll(body, "Profile", out var content, 14, new RectOffset(32, 32, 24, 32));
            UiFactory.Stretch((RectTransform)scroll.transform);

            var photo = UiFactory.Panel(content, "Portrait", PhoneTheme.ScreenAlt, true, UiCorners.Card);
            UiFactory.Size(photo.rectTransform, 580);
            var texture = Resources.Load<Texture2D>("Story/Art/Soeun");
            if (texture != null)
            {
                var art = UiFactory.Rect("Soeun", photo.transform).gameObject.AddComponent<RawImage>();
                art.texture = texture;
                art.raycastTarget = false;
                var fitter = art.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = (float)texture.width / texture.height;
            }
            Line(content, heroine.name, 44, 68, PhoneTheme.TextPrimary, FontStyle.Bold);
            Line(content, heroine.role, 27, 50, PhoneTheme.TextMuted);

            if (heroine.profile != null && heroine.profile.Count > 0)
            {
                Section(content, "프로필");
                foreach (var entry in heroine.profile)
                    Row(content, entry.label, entry.value);
            }

            Row(content, "호감도", shell.State.AffinityOf(heroine) + " / 100");

            var gap = UiFactory.Rect("Gap", content);
            UiFactory.Size(gap, 10);
            var chat = UiFactory.Button(content, "Messages", "메시지 열기", 27, PhoneTheme.Accent, Color.white,
                () => shell.OpenPhoneApp(new MessagesApp()), UiCorners.Control);
            UiFactory.Size((RectTransform)chat.transform, 84);
        }

        static void Line(RectTransform parent, string text, int font, float height, Color color, FontStyle style = FontStyle.Normal)
        {
            var label = UiFactory.Label(parent, text, text, font, color, TextAnchor.MiddleCenter, style);
            UiFactory.Size(label.rectTransform, height);
        }

        static void Section(RectTransform parent, string text)
        {
            var label = UiFactory.Label(parent, "Section_" + text, text, 22, PhoneTheme.AccentWarm, TextAnchor.LowerLeft, FontStyle.Bold);
            UiFactory.Size(label.rectTransform, 44);
        }

        /// <summary>항목 이름은 왼쪽, 값은 오른쪽. 값이 비어 있으면 빈칸 그대로 둔다.</summary>
        static void Row(RectTransform parent, string label, string value)
        {
            var row = UiFactory.Panel(parent, "Row_" + label, PhoneTheme.ScreenAlt, true, UiCorners.Row).rectTransform;
            UiFactory.Size(row, 78);
            var name = UiFactory.Label(row, "Label", label, 25, PhoneTheme.TextMuted, TextAnchor.MiddleLeft);
            name.rectTransform.anchorMin = Vector2.zero;
            name.rectTransform.anchorMax = new Vector2(.36f, 1);
            name.rectTransform.offsetMin = new Vector2(28, 0);
            name.rectTransform.offsetMax = Vector2.zero;
            var text = UiFactory.Label(row, "Value", value ?? "", 25, PhoneTheme.TextPrimary, TextAnchor.MiddleRight, FontStyle.Bold);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 18;
            text.resizeTextMaxSize = 25;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.rectTransform.anchorMin = new Vector2(.36f, 0);
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = new Vector2(-28, 0);
        }
    }
}
