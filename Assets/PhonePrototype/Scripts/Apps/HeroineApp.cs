using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    public sealed class HeroineApp : IPhoneApp
    {
        public string Title => "히로인 정보";

        public void Build(RectTransform container, PhoneShell shell)
        {
            shell.CreateAppScreen(container, Title, true, out var body);
            var heroine = shell.Database.FindHeroine("soeun");
            if (heroine == null) return;

            var scroll = UiFactory.Scroll(body, "Profile", out var content, 18, new RectOffset(32, 32, 24, 24));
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
            Line(content, heroine.role, 27, 54, PhoneTheme.TextMuted);
            Line(content, $"호감도   {shell.State.AffinityOf(heroine)} / 100", 30, 68, PhoneTheme.Accent, FontStyle.Bold);
            var chat = UiFactory.Button(content, "Messages", "메시지 열기", 27, PhoneTheme.Accent, Color.white,
                () => shell.OpenPhoneApp(new MessagesApp()), UiCorners.Control);
            UiFactory.Size((RectTransform)chat.transform, 84);
        }

        static void Line(RectTransform parent, string text, int font, float height, Color color, FontStyle style = FontStyle.Normal)
        {
            var label = UiFactory.Label(parent, text, text, font, color, TextAnchor.MiddleCenter, style);
            UiFactory.Size(label.rectTransform, height);
        }
    }
}
