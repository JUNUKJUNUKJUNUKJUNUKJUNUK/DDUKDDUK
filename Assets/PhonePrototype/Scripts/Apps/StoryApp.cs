using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    public class StoryApp : IPhoneApp
    {
        public string Title => "소은과의 시간";

        static readonly Color Ink = PhoneTheme.TextPrimary;
        static readonly Color Accent = PhoneTheme.Accent;
        static readonly Color Dialogue = PhoneTheme.Screen;
        static readonly Color Pale = PhoneTheme.Hex("#FFF5E3");
        static readonly Color Night = PhoneTheme.Hex("#452B1B");

        readonly string activityId;

        public StoryApp(string activityId) { this.activityId = activityId; }

        public void Build(RectTransform container, PhoneShell shell)
        {
            var story = shell.Stories.Find(activityId);
            var progress = shell.State.Stories.Find(s => s.activityId == activityId);
            if (story != null && progress != null)
            {
                progress.Normalize(story);
                if (IsPhoneConversation(story, progress))
                {
                    shell.StorySound.SetMusic(story.music, shell.State.Sound);
                    BuildConversation(container, shell, story, progress);
                    return;
                }
            }
            var frame = Panel(container, "StoryFrame", Night, 0, 0, 1, 1);
            GlassBackdropSource.Mark(frame);
            if (story == null || progress == null)
            {
                Label(frame, "Unavailable", "데이트 앱에서 약속을 먼저 정해주세요.", 38, Color.white,
                    TextAnchor.MiddleCenter, .12f, .32f, .88f, .68f);
                Button(frame, "Back", "돌아가기", .38f, .2f, .62f, .28f, shell.Back);
                return;
            }

            progress.Normalize(story);
            shell.StorySound.SetMusic(story.music, shell.State.Sound);
            var node = progress.completed ? null : story.nodes[progress.cursor];
            var location = FindLocation(story, progress);
            var speaks = node?.speaker?.StartsWith("소은", StringComparison.Ordinal) == true;
            var artwork = SceneArtwork.KeyFor(location);
            if (Application.isPlaying && artwork != null && shell.State.RememberScene(location))
                shell.SaveProgress();
            BuildStage(frame, story, location, artwork, speaks);

            bool choosing = node?.type == "choice";
            var lineBox = Panel(frame, "Dialogue", Pale, .13f, .084f, .87f, choosing ? .302f : .252f, UiCorners.Dialogue);
            var footer = UiFactory.Rect("Controls", frame);
            Place(footer, .13f, .021f, .87f, .068f);
            Panel(footer, "ToolbarRule", new Color(Pale.r, Pale.g, Pale.b, .19f), 0, .97f, 1, 1);
            Button(footer, "Sound", shell.State.Sound ? "소리 끄기" : "소리 켜기", 0, .02f, .12f, .94f, () =>
            {
                shell.State.Sound = !shell.State.Sound;
                if (!shell.State.Sound) shell.StorySound.StopEffects();
                shell.SaveProgress();
                shell.RenderStack();
            });
            var status = Label(footer, "Status", "자동 저장", 19, PhoneTheme.Gold, TextAnchor.MiddleCenter, .39f, .08f, .61f, .9f);
            Button(footer, "Save", "저장", .126f, .02f, .208f, .94f, () =>
            {
                shell.SaveProgress();
                shell.StorySound.PlayEffect("Save", shell.State.Sound);
                status.text = "저장했어요";
            });
            Button(footer, "Exit", "목록으로  ›", .855f, .02f, 1, .94f, shell.Back);

            if (progress.completed)
            {
                var endingTitle = progress.result switch
                {
                    "seoul" => "서울행",
                    "together" => "함께하는 내일",
                    "promise" => "별 아래의 약속",
                    _ => "데이트 종료"
                };
                Speaker(lineBox, endingTitle);
                Label(lineBox, "Completion", story.ending ? "임소은 루트를 끝까지 읽었어요." : "오늘 함께한 이야기가 끝났어요.",
                    34, Ink, TextAnchor.MiddleLeft, .035f, .10f, .66f, .66f);
                Button(lineBox, "Replay", "처음부터 읽기", .68f, .23f, .96f, .72f, () =>
                {
                    progress.Replay();
                    if (story.ending)
                        progress.result = StoryData.EndingFor(shell.State.AffinityOf(shell.Database.FindHeroine("soeun")));
                    shell.SaveProgress();
                    shell.RenderStack();
                });
                return;
            }

            var speaker = string.IsNullOrEmpty(node.speaker)
                ? node.type == "choice" ? "선택" : node.type == "stage" ? "장면" : "이야기"
                : node.speaker.Replace("소은 메시지", "소은 · 문자").Replace("주인공 메시지", "주인공 · 문자");
            Speaker(lineBox, speaker);
            var label = Label(lineBox, "Line", node.text, 34, Ink, TextAnchor.MiddleLeft,
                .035f, choosing ? .45f : .10f, choosing ? .965f : .83f, .68f);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 23;
            label.resizeTextMaxSize = 34;
            label.verticalOverflow = VerticalWrapMode.Truncate;

            if (choosing)
            {
                var choices = UiFactory.Rect("Choices", lineBox);
                Place(choices, .035f, .086f, .965f, .399f);
                var row = choices.gameObject.AddComponent<HorizontalLayoutGroup>();
                row.spacing = 12;
                row.childControlWidth = row.childControlHeight = true;
                row.childForceExpandWidth = row.childForceExpandHeight = true;

                for (int i = 0; i < node.options.Count; i++)
                {
                    var option = node.options[i];
                    var choice = UiFactory.Button(choices, "Choice_" + i, option.text, 25,
                        PhoneTheme.Hex("#E7E9D8"), Accent,
                        () => Advance(shell, story, progress, option), UiCorners.Control);
                    choice.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    var choiceText = choice.GetComponentInChildren<Text>();
                    choiceText.resizeTextForBestFit = true;
                    choiceText.resizeTextMinSize = 19;
                    choiceText.resizeTextMaxSize = 25;
                    UiFactory.Stretch(choiceText.rectTransform, 16, 6, 16, 6);
                }
            }
            else
            {
                Button(lineBox, "Advance", "다음  ›", .85f, .14f, .966f, .52f, () => Advance(shell, story, progress));
            }
        }

        public bool UsesPhone(PhoneShell shell)
        {
            var story = shell.Stories.Find(activityId);
            var progress = shell.State.Stories.Find(p => p.activityId == activityId);
            if (story == null || progress == null) return false;
            progress.Normalize(story);
            return IsPhoneConversation(story, progress);
        }

        static bool IsPhoneConversation(StoryData story, StoryProgress progress)
        {
            return !progress.completed && ConversationStart(story, progress, progress.cursor) >= 0;
        }

        static int ConversationStart(StoryData story, StoryProgress progress, int cursor)
        {
            var current = story.nodes[cursor];
            if (!current.phone && !StoryMessage(current.speaker, out _)) return -1;
            int start = -1;
            for (int i = cursor; i >= 0; i--)
            {
                var node = story.nodes[i];
                if (!MatchesBranch(node, progress)) continue;
                if (node.text?.Contains("휴대폰 화면 닫힘") == true) break;
                if (node.type == "stage" && node.text?.Contains("대화 상대:") == true)
                    return i;
                if (StoryMessage(node.speaker, out _)) start = i;
                else if (!node.phone) break;
            }
            return start;
        }

        static void BuildConversation(RectTransform container, PhoneShell shell, StoryData story, StoryProgress progress)
        {
            shell.CreateAppScreen(container, "임소은", true, out var body);
            var scroll = UiFactory.Scroll(body, "StoryMessages", out var content, 18,
                new RectOffset(28, 28, 24, 24));
            UiFactory.Stretch((RectTransform)scroll.transform, 0, 0, 0, 150);
            int start = ConversationStart(story, progress, progress.cursor);
            for (int i = start; i <= progress.cursor; i++)
            {
                var entry = story.nodes[i];
                if (!MatchesBranch(entry, progress)) continue;
                if (!StoryMessage(entry.speaker, out var incoming)) continue;
                var row = UiFactory.Rect("MessageRow", content);
                var bubble = UiFactory.Panel(row, incoming ? "Incoming" : "Outgoing",
                    incoming ? PhoneTheme.BubbleHer : PhoneTheme.BubbleMe, true, 29);
                bubble.sprite = UiSprites.SlicedRounded(29);
                bubble.type = Image.Type.Sliced;
                var text = UiFactory.Label(bubble.transform, "Message", entry.text, 28,
                    incoming ? PhoneTheme.BubbleHerTxt : PhoneTheme.BubbleMeTxt, TextAnchor.UpperLeft);
                text.rectTransform.sizeDelta = new Vector2(550, 100);
                float height = Mathf.Max(80, text.preferredHeight + 44);
                UiFactory.Size(row, height);
                var rect = (RectTransform)bubble.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(incoming ? 0 : 1, 1);
                rect.sizeDelta = new Vector2(594, height);
                UiFactory.Stretch(text.rectTransform, 22, 22, 22, 22);
            }
            var node = story.nodes[progress.cursor];
            if (node.type == "narration")
            {
                var narration = UiFactory.Label(content, "ConversationNote", node.text, 24,
                    PhoneTheme.TextMuted, TextAnchor.MiddleCenter);
                narration.rectTransform.sizeDelta = new Vector2(700, 100);
                UiFactory.Size(narration.rectTransform, Mathf.Max(64, narration.preferredHeight + 28));
            }
            else if (start == progress.cursor && !StoryMessage(node.speaker, out _))
            {
                var intro = UiFactory.Label(content, "ConversationStart", "임소은과의 대화", 25,
                    PhoneTheme.TextMuted, TextAnchor.MiddleCenter);
                UiFactory.Size(intro.rectTransform, 80);
            }
            int following = progress.cursor + 1;
            while (following < story.nodes.Count &&
                (!MatchesBranch(story.nodes[following], progress) || IsProductionCue(story.nodes[following])))
                following++;
            bool closes = following == story.nodes.Count || ConversationStart(story, progress, following) < 0;
            var next = UiFactory.Button(body, "Advance", closes ? "장면으로 돌아가기  ›" : "다음 메시지  ›", 26, PhoneTheme.Accent,
                PhoneTheme.BubbleMeTxt, () => Advance(shell, story, progress), UiCorners.Control);
            var nextRect = (RectTransform)next.transform;
            nextRect.anchorMin = new Vector2(0, 0);
            nextRect.anchorMax = new Vector2(1, 0);
            nextRect.pivot = new Vector2(.5f, 0);
            nextRect.sizeDelta = new Vector2(-72, 92);
            nextRect.anchoredPosition = new Vector2(0, 27);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            scroll.verticalNormalizedPosition = 0;
        }

        static void Advance(PhoneShell shell, StoryData story, StoryProgress progress, StoryOption option = null)
        {
            progress.Advance(story, option);
            while (!progress.completed && IsProductionCue(story.nodes[progress.cursor]))
                progress.Advance(story);
            if (option != null) shell.PlaySound("Choice");
            else if (!progress.completed && StoryMessage(story.nodes[progress.cursor].speaker, out var incoming))
            {
                if (incoming && shell.State.Notifications) shell.PlaySound("Ping", notification: true);
                else if (!incoming) shell.PlaySound("Message");
                else shell.PlaySound("Advance");
            }
            else shell.PlaySound("Advance");
            shell.SaveProgress();
            shell.RenderStack();
        }

        static bool IsProductionCue(StoryNode node)
        {
            if (node.type != "stage" || string.IsNullOrEmpty(node.text)) return false;
            if (node.text.Contains("대화 상대:")) return false;
            return node.text.StartsWith("배경:", StringComparison.Ordinal) ||
                node.text.StartsWith("배경 전환:", StringComparison.Ordinal) ||
                node.text.StartsWith("효과음:", StringComparison.Ordinal) ||
                node.text.StartsWith("환경음:", StringComparison.Ordinal) ||
                node.text.StartsWith("암전", StringComparison.Ordinal) ||
                node.text.StartsWith("휴대폰 화면 닫힘", StringComparison.Ordinal);
        }

        static bool StoryMessage(string speaker, out bool incoming)
        {
            incoming = speaker?.StartsWith("소은", StringComparison.Ordinal) == true;
            return speaker?.Contains("문자") == true || speaker?.Contains("메시지") == true;
        }

        static void BuildStage(RectTransform frame, StoryData story, string location, string artwork, bool speaks)
        {
            var interior = location.Contains("화방") || location.Contains("서점") || location.Contains("떡") || location.Contains("호프");
            var stars = location.Contains("천문대") || location.Contains("잔디밭") || location.Contains("언덕");
            var stage = Panel(frame, "Stage", interior ? PhoneTheme.Hex("#82705D") : PhoneTheme.Hex("#3F6545"),
                0, .085f, 1, 1);
            GlassBackdropSource.Mark(stage, true);
            if (SceneArtwork.Add(stage, "SceneBackdrop", artwork) != null)
            {
                stage.gameObject.AddComponent<RectMask2D>();
            }
            else
            {
                Panel(stage, "LeftLight", interior ? PhoneTheme.Hex("#CDA36A") : PhoneTheme.Hex("#82705D"), 0, 0, .27f, 1);
                Panel(stage, "RightShade", PhoneTheme.Hex("#452B1B"), .73f, 0, 1, 1);
                if (stars)
                {
                    Panel(stage, "Star1", Pale, .155f, .7f, .158f, .705f);
                    Panel(stage, "Star2", Pale, .785f, .84f, .787f, .844f);
                    Panel(stage, "Star3", Pale, .88f, .68f, .883f, .686f);
                    Panel(stage, "Star4", Pale, .21f, .88f, .213f, .885f);
                }
            }

            var art = Resources.Load<Texture2D>("Story/Art/Soeun");
            if (art != null)
            {
                var column = UiFactory.Rect("PortraitColumn", stage);
                Place(column, .295f, .025f, .705f, .965f);
                var portrait = UiFactory.Rect("SoeunPortrait", column).gameObject.AddComponent<RawImage>();
                portrait.texture = art;
                portrait.color = speaks ? Color.white : PhoneTheme.Hex("#D3D2CB");
                portrait.raycastTarget = false;
                var shadow = portrait.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.10f, 0.11f, 0.22f, .44f);
                shadow.effectDistance = new Vector2(12f, -12f);
                var aspect = portrait.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                aspect.aspectRatio = (float)art.width / art.height;
            }

            var chapter = Panel(frame, "Chapter", new Color(Night.r, Night.g, Night.b, .9f),
                .04f, .843f, .283f, .947f, UiCorners.Row);
            var title = Label(chapter, "StoryTitle", story.title, 26, Color.white, TextAnchor.MiddleLeft, .07f, .44f, .93f, .93f);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 18;
            title.resizeTextMaxSize = 26;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            Label(chapter, "Location", location, 22, Dialogue,
                TextAnchor.MiddleLeft, .07f, .08f, .96f, .51f);
        }

        static bool MatchesBranch(StoryNode node, StoryProgress progress)
        {
            return (string.IsNullOrEmpty(node.branch) || node.branch == progress.branch) &&
                (string.IsNullOrEmpty(node.result) || node.result == progress.result);
        }

        static string FindLocation(StoryData story, StoryProgress progress)
        {
            for (int i = Mathf.Min(progress.cursor, story.nodes.Count - 1); i >= 0; i--)
            {
                var node = story.nodes[i];
                if (!MatchesBranch(node, progress)) continue;
                if (!string.IsNullOrEmpty(node.location)) return node.location;
                if (node.type != "stage") continue;
                const string change = "배경 전환:";
                const string background = "배경:";
                var marker = node.text.StartsWith(change, StringComparison.Ordinal) ? change
                    : node.text.StartsWith(background, StringComparison.Ordinal) ? background : null;
                if (marker != null) return node.text.Substring(marker.Length).Trim();
            }
            return "임소은과의 데이트";
        }

        static void Speaker(RectTransform frame, string speaker)
        {
            var name = Label(frame, "Speaker", speaker, 25, Accent, TextAnchor.MiddleLeft, .035f, .70f, .90f, .93f);
            name.fontStyle = FontStyle.Bold;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 18;
            name.resizeTextMaxSize = 25;
        }

        static RectTransform Panel(Transform parent, string name, Color color, float left, float bottom,
            float right, float top, int radius = 0)
        {
            var image = UiFactory.Panel(parent, name, color);
            if (radius > 0)
            {
                image.sprite = UiSprites.SlicedRounded(radius);
                image.type = Image.Type.Sliced;
            }
            var rect = (RectTransform)image.transform;
            Place(rect, left, bottom, right, top);
            return rect;
        }

        static Text Label(Transform parent, string name, string text, int size, Color color,
            TextAnchor alignment, float left, float bottom, float right, float top)
        {
            var label = UiFactory.Label(parent, name, text, size, color, alignment);
            Place((RectTransform)label.transform, left, bottom, right, top);
            return label;
        }

        static Button Button(Transform parent, string name, string text, float left, float bottom,
            float right, float top, UnityAction callback)
        {
            bool secondary = name == "Sound" || name == "Save" || name == "Exit";
            var button = UiFactory.Button(parent, name, text, secondary ? 20 : 25,
                secondary ? new Color(1, 1, 1, .12f) : Accent, Pale, callback, UiCorners.Control);
            if (secondary)
            {
                var colors = button.colors;
                colors.normalColor = new Color(1, 1, 1, 0);
                colors.pressedColor = new Color(1, 1, 1, .45f);
                button.colors = colors;
                button.targetGraphic.canvasRenderer.SetColor(colors.normalColor);
            }
            Place((RectTransform)button.transform, left, bottom, right, top);
            return button;
        }

        static void Place(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
