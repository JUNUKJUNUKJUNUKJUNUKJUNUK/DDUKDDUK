using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>
    /// 사진 앱: 데이트에서 들른 장소를 2열 앨범으로 모은다.
    /// 아직 가지 않은 장소는 잠긴 칸으로 보여 수집 진행도를 알 수 있게 하고,
    /// 사진을 누르면 크게 보며 이전/다음으로 넘길 수 있다.
    /// </summary>
    public sealed class PhotosApp : IPhoneApp
    {
        string viewing;
        public string Title => "사진";

        public PhotosApp(string location = null) { viewing = location; }

        public void Build(RectTransform container, PhoneShell shell)
        {
            if (viewing != null) BuildViewer(container, shell);
            else BuildAlbum(container, shell);
        }

        /// <summary>앨범 순서대로 방문한 장소 이름(장소별 마지막으로 본 이름)을 돌려준다.</summary>
        static List<string> VisitedInAlbumOrder(PhoneShell shell)
        {
            var result = new List<string>();
            foreach (var (key, _) in SceneArtwork.AllPlaces)
            {
                var scene = shell.State.VisitedScenes.FindLast(s => SceneArtwork.KeyFor(s) == key);
                if (scene != null) result.Add(scene);
            }
            return result;
        }

        void BuildAlbum(RectTransform container, PhoneShell shell)
        {
            shell.CreateAppScreen(container, Title, true, out var body);
            var scroll = UiFactory.Scroll(body, "Album", out var content, 18, new RectOffset(30, 30, 20, 28));
            UiFactory.Stretch((RectTransform)scroll.transform);

            var visited = VisitedInAlbumOrder(shell);
            int total = SceneArtwork.AllPlaces.Length;

            var summary = UiFactory.Panel(content, "Summary", PhoneTheme.ScreenAlt, true, UiCorners.Row).rectTransform;
            UiFactory.Size(summary, 112);
            var caption = UiFactory.Label(summary, "Caption", "함께 간 장소", 24, PhoneTheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(caption.rectTransform, .05f, .50f, .60f, .92f);
            var count = UiFactory.Label(summary, "Count", $"{visited.Count} / {total}", 30, PhoneTheme.Accent, TextAnchor.MiddleRight, FontStyle.Bold);
            Place(count.rectTransform, .60f, .50f, .95f, .92f);
            var track = UiFactory.Panel(summary, "Track", PhoneTheme.Screen, true, 8).rectTransform;
            Place(track, .05f, .20f, .95f, .34f);
            if (visited.Count > 0)
            {
                var fill = UiFactory.Panel(track, "Fill", PhoneTheme.Accent, true, 8).rectTransform;
                Place(fill, 0, 0, (float)visited.Count / total, 1);
            }

            if (visited.Count == 0)
            {
                var empty = UiFactory.Label(content, "Empty", "데이트에서 새로운 장소를 방문하면 사진이 여기에 모여요.",
                    26, PhoneTheme.TextMuted, TextAnchor.MiddleCenter);
                UiFactory.Size(empty.rectTransform, 96);
            }

            var gridRect = UiFactory.Rect("Grid", content);
            var grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(374, 304);
            grid.spacing = new Vector2(20, 20);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;

            foreach (var (key, name) in SceneArtwork.AllPlaces)
            {
                var scene = visited.Find(s => SceneArtwork.KeyFor(s) == key);
                if (scene != null) PhotoTile(gridRect, shell, key, scene);
                else LockedTile(gridRect, key);
            }
        }

        void PhotoTile(RectTransform grid, PhoneShell shell, string key, string scene)
        {
            var card = UiFactory.Button(grid, "Photo_" + key, "", 24, PhoneTheme.ScreenAlt, PhoneTheme.TextPrimary, () =>
            {
                shell.PlaySound("Interface");
                viewing = scene;
                shell.RenderStack();
            }, UiCorners.Card);
            var rect = (RectTransform)card.transform;
            var preview = UiFactory.Panel(rect, "Preview", PhoneTheme.Backdrop, true, UiCorners.Row).rectTransform;
            UiFactory.Stretch(preview, 12, 12, 12, 64);
            preview.gameObject.AddComponent<RectMask2D>();
            SceneArtwork.Add(preview, "Image", key);
            var label = UiFactory.Label(rect, "Caption", scene, 23, PhoneTheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 17;
            label.resizeTextMaxSize = 23;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = new Vector2(1, 0);
            label.rectTransform.offsetMin = new Vector2(20, 4);
            label.rectTransform.offsetMax = new Vector2(-20, 60);
        }

        static void LockedTile(RectTransform grid, string key)
        {
            var card = UiFactory.Panel(grid, "Locked_" + key, PhoneTheme.Screen, true, UiCorners.Card).rectTransform;
            var hole = UiFactory.Panel(card, "Placeholder", PhoneTheme.GrayPaper, true, UiCorners.Row).rectTransform;
            UiFactory.Stretch(hole, 12, 12, 12, 64);
            var mark = UiFactory.Label(hole, "Mark", "?", 72, PhoneTheme.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch(mark.rectTransform);
            var label = UiFactory.Label(card, "Caption", "아직 가지 않은 곳", 22, PhoneTheme.TextMuted, TextAnchor.MiddleLeft);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = new Vector2(1, 0);
            label.rectTransform.offsetMin = new Vector2(20, 4);
            label.rectTransform.offsetMax = new Vector2(-20, 60);
        }

        void BuildViewer(RectTransform container, PhoneShell shell)
        {
            var visited = VisitedInAlbumOrder(shell);
            int index = visited.IndexOf(viewing);
            if (index < 0) { viewing = null; BuildAlbum(container, shell); return; }

            // 뒤로가기는 앱을 닫지 않고 앨범으로 돌아간다.
            shell.CreateAppScreen(container, viewing, false, out var body);
            var header = (RectTransform)container.Find("Header");
            var back = UiFactory.Button(header, "BackToAlbum", "‹", 46, Color.clear, PhoneTheme.Accent, () =>
            {
                viewing = null;
                shell.RenderStack();
            }, UiCorners.Control);
            var backRt = (RectTransform)back.transform;
            backRt.anchorMin = backRt.anchorMax = backRt.pivot = new Vector2(0f, .5f);
            backRt.sizeDelta = new Vector2(72f, 72f);
            backRt.anchoredPosition = new Vector2(36f, 0f);
            var titleRt = (RectTransform)header.Find("Title");
            if (titleRt != null) titleRt.offsetMin = new Vector2(130, titleRt.offsetMin.y);

            var frame = UiFactory.Panel(body, "PhotoFrame", PhoneTheme.Backdrop, true, UiCorners.Card).rectTransform;
            frame.anchorMin = new Vector2(0, 1);
            frame.anchorMax = new Vector2(1, 1);
            frame.pivot = new Vector2(.5f, 1);
            frame.sizeDelta = new Vector2(-48, 540);
            frame.anchoredPosition = new Vector2(0, -16);
            var inner = UiFactory.Rect("Inner", frame);
            UiFactory.Stretch(inner, 14, 14, 14, 14);
            inner.gameObject.AddComponent<RectMask2D>();
            SceneArtwork.Add(inner, "Photo", SceneArtwork.KeyFor(viewing), cover: false);

            var info = UiFactory.Panel(body, "Info", PhoneTheme.ScreenAlt, true, UiCorners.Row).rectTransform;
            info.anchorMin = new Vector2(0, 1);
            info.anchorMax = new Vector2(1, 1);
            info.pivot = new Vector2(.5f, 1);
            info.sizeDelta = new Vector2(-48, 132);
            info.anchoredPosition = new Vector2(0, -576);
            var place = UiFactory.Label(info, "Place", viewing, 30, PhoneTheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(place.rectTransform, .05f, .48f, .75f, .92f);
            var page = UiFactory.Label(info, "Page", $"{index + 1} / {visited.Count}", 24, PhoneTheme.Accent, TextAnchor.MiddleRight, FontStyle.Bold);
            Place(page.rectTransform, .70f, .48f, .95f, .92f);
            var note = UiFactory.Label(info, "Note", "데이트에서 함께 들른 곳", 22, PhoneTheme.TextMuted, TextAnchor.MiddleLeft);
            Place(note.rectTransform, .05f, .10f, .95f, .48f);

            NavButton(body, shell, "Prev", "‹  이전", 0f, index > 0 ? visited[index - 1] : null);
            NavButton(body, shell, "Next", "다음  ›", .5f, index < visited.Count - 1 ? visited[index + 1] : null);
        }

        void NavButton(RectTransform body, PhoneShell shell, string name, string label, float x, string target)
        {
            bool enabled = target != null;
            var button = UiFactory.Button(body, name, label, 27, enabled ? PhoneTheme.Accent : PhoneTheme.Screen,
                enabled ? PhoneTheme.ScreenAlt : PhoneTheme.TextMuted, () =>
                {
                    shell.PlaySound("Interface");
                    viewing = target;
                    shell.RenderStack();
                }, UiCorners.Control);
            button.interactable = enabled;
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(x, 1);
            rect.anchorMax = new Vector2(x + .5f, 1);
            rect.pivot = new Vector2(.5f, 1);
            rect.offsetMin = new Vector2(x == 0 ? 24 : 8, -820);
            rect.offsetMax = new Vector2(x == 0 ? -8 : -24, -732);
        }

        static void Place(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
