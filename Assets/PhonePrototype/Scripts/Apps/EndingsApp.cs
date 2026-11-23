using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>
    /// 엔딩 앱: 임소은 루트의 엔딩(서울행·함께하는 내일·별 아래의 약속)을 사진 앱과 같은 2열 앨범 틀로 보여 준다.
    /// 엔딩 이야기(StoryData.ending)의 StoryProgress.completedBranches에 들어 있는 결과만 "본 엔딩"으로 표시한다.
    /// 엔딩 CG는 아직 없으므로 그림 칸은 비워 두고 본 엔딩/안 본 엔딩만 구분한다.
    /// </summary>
    public sealed class EndingsApp : IPhoneApp
    {
        /// <summary>엔딩 결과 값. 이름은 StoryApp.EndingTitle, 판정은 StoryData.EndingFor와 같은 값을 쓴다.</summary>
        public static readonly string[] EndingIds = { "seoul", "together", "promise" };

        public string Title => "엔딩";

        /// <summary>엔딩 이야기에서 끝까지 본 결과 값 모음.</summary>
        public static HashSet<string> SeenEndings(PhoneShell shell)
        {
            var seen = new HashSet<string>();
            foreach (var progress in shell.State.Stories)
            {
                var story = shell.Stories.Find(progress.activityId);
                if (story == null || !story.ending || progress.completedBranches == null) continue;
                foreach (var result in progress.completedBranches) seen.Add(result);
            }
            return seen;
        }

        public void Build(RectTransform container, PhoneShell shell)
        {
            shell.CreateAppScreen(container, Title, true, out var body);
            var scroll = UiFactory.Scroll(body, "Endings", out var content, 18, new RectOffset(30, 30, 20, 28));
            UiFactory.Stretch((RectTransform)scroll.transform);

            var seen = SeenEndings(shell);
            int count = 0;
            foreach (var id in EndingIds) if (seen.Contains(id)) count++;
            int total = EndingIds.Length;

            var summary = UiFactory.Panel(content, "Summary", PhoneTheme.ScreenAlt, true, UiCorners.Row).rectTransform;
            UiFactory.Size(summary, 112);
            var caption = UiFactory.Label(summary, "Caption", "본 엔딩", 24, PhoneTheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(caption.rectTransform, .05f, .50f, .60f, .92f);
            var counter = UiFactory.Label(summary, "Count", $"{count} / {total}", 30, PhoneTheme.Accent, TextAnchor.MiddleRight, FontStyle.Bold);
            Place(counter.rectTransform, .60f, .50f, .95f, .92f);
            var track = UiFactory.Panel(summary, "Track", PhoneTheme.Screen, true, 8).rectTransform;
            Place(track, .05f, .20f, .95f, .34f);
            if (count > 0)
            {
                var fill = UiFactory.Panel(track, "Fill", PhoneTheme.Accent, true, 8).rectTransform;
                Place(fill, 0, 0, (float)count / total, 1);
            }

            if (count == 0)
            {
                var empty = UiFactory.Label(content, "Empty", "임소은 루트를 끝까지 읽으면 본 엔딩이 여기에 표시돼요.",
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

            foreach (var id in EndingIds)
            {
                if (seen.Contains(id)) SeenTile(gridRect, id);
                else UnseenTile(gridRect, id);
            }
        }

        static void SeenTile(RectTransform grid, string id)
        {
            var card = UiFactory.Panel(grid, "Ending_" + id, PhoneTheme.ScreenAlt, true, UiCorners.Card).rectTransform;
            // 엔딩 CG 자리. 그림이 아직 없어 색 면과 "본 엔딩" 표시만 둔다.
            var preview = UiFactory.Panel(card, "Preview", PhoneTheme.Accent, true, UiCorners.Row).rectTransform;
            UiFactory.Stretch(preview, 12, 12, 12, 64);
            var mark = UiFactory.Label(preview, "Mark", "본 엔딩", 30, PhoneTheme.ScreenAlt, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch(mark.rectTransform);
            Caption(card, StoryApp.EndingTitle(id), PhoneTheme.TextPrimary, FontStyle.Bold);
        }

        static void UnseenTile(RectTransform grid, string id)
        {
            var card = UiFactory.Panel(grid, "Locked_" + id, PhoneTheme.Screen, true, UiCorners.Card).rectTransform;
            var hole = UiFactory.Panel(card, "Placeholder", PhoneTheme.GrayPaper, true, UiCorners.Row).rectTransform;
            UiFactory.Stretch(hole, 12, 12, 12, 64);
            var mark = UiFactory.Label(hole, "Mark", "?", 72, PhoneTheme.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch(mark.rectTransform);
            Caption(card, "아직 보지 않은 엔딩", PhoneTheme.TextMuted, FontStyle.Normal);
        }

        static void Caption(RectTransform card, string text, Color color, FontStyle style)
        {
            var label = UiFactory.Label(card, "Caption", text, 23, color, TextAnchor.MiddleLeft, style);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 17;
            label.resizeTextMaxSize = 23;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = new Vector2(1, 0);
            label.rectTransform.offsetMin = new Vector2(20, 4);
            label.rectTransform.offsetMax = new Vector2(-20, 60);
        }

        static void Place(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
