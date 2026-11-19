using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    public sealed class PhotosApp : IPhoneApp
    {
        readonly string location;
        public string Title => "사진";

        public PhotosApp(string location = null) { this.location = location; }

        public void Build(RectTransform container, PhoneShell shell)
        {
            shell.CreateAppScreen(container, location ?? Title, true, out var body);
            if (location != null)
            {
                SceneArtwork.Add(body, "Photo", SceneArtwork.KeyFor(location), cover: false);
                return;
            }

            var scroll = UiFactory.Scroll(body, "Album", out var content, 18, new RectOffset(30, 30, 24, 28));
            UiFactory.Stretch((RectTransform)scroll.transform);
            if (shell.State.VisitedScenes.Count == 0)
            {
                var empty = UiFactory.Label(content, "Empty", "데이트에서 새로운 장소를 방문하면 사진이 여기에 모여요.",
                    29, PhoneTheme.TextMuted, TextAnchor.MiddleCenter);
                UiFactory.Size(empty.rectTransform, 150);
                return;
            }

            for (int i = shell.State.VisitedScenes.Count - 1; i >= 0; i--)
            {
                var scene = shell.State.VisitedScenes[i];
                var key = SceneArtwork.KeyFor(scene);
                if (key == null) continue;
                var card = UiFactory.Button(content, "Photo_" + key, "", 25, PhoneTheme.ScreenAlt, PhoneTheme.TextPrimary,
                    () => shell.OpenPhoneApp(new PhotosApp(scene)), UiCorners.Card);
                var rect = (RectTransform)card.transform;
                UiFactory.Size(rect, 410);
                var preview = UiFactory.Rect("Preview", rect);
                UiFactory.Stretch(preview, 14, 14, 14, 64);
                preview.gameObject.AddComponent<RectMask2D>();
                SceneArtwork.Add(preview, "Image", key);
                var caption = UiFactory.Label(rect, "Caption", scene + "   ›", 27,
                    PhoneTheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
                caption.rectTransform.anchorMax = new Vector2(1, 0);
                caption.rectTransform.anchorMin = Vector2.zero;
                caption.rectTransform.offsetMin = new Vector2(24, 0);
                caption.rectTransform.offsetMax = new Vector2(-24, 60);
            }
        }
    }
}
