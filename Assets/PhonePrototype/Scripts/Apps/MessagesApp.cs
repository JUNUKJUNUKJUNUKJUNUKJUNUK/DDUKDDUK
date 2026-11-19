using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>메시지 목록과 답장 선택이 있는 채팅 화면.</summary>
    public class MessagesApp : IPhoneApp
    {
        public string Title => "메시지";

        string _openHeroineId;
        bool _showLatest;
        const float NavigationHeight = 104f;

        public void Build(RectTransform container, PhoneShell shell)
        {
            if (string.IsNullOrEmpty(_openHeroineId))
            {
                BuildNavigation(container, "메시지", "Back", shell.Back, false);
                var body = UiFactory.Rect("ThreadListBody", container);
                UiFactory.Stretch(body, 0, NavigationHeight + 12, 0, 0);
                BuildThreadList(body, shell);
            }
            else
            {
                BuildThread(container, shell, shell.Database.FindHeroine(_openHeroineId));
            }
        }

        // -------------------------------------------------------------- list (LINE 채팅 목록)

        void BuildThreadList(RectTransform body, PhoneShell shell)
        {
            var scroll = UiFactory.Scroll(body, "ThreadList", out var content, 14f, new RectOffset(36, 36, 26, 20));
            UiFactory.Stretch((RectTransform)scroll.transform);

            foreach (var h in shell.Database.ActiveHeroines())
            {
                var thread = shell.Database.FindThread(h.id);
                int unread = shell.State.UnreadOf(h.id);
                string preview = "대화를 시작해 보세요";
                string time = "";
                if (thread != null)
                {
                    if (thread.messages.Count > 0) preview = thread.messages[thread.messages.Count - 1].text;
                    time = thread.time ?? "";
                }
                BuildThreadRow(content, h, preview, time, unread, shell);
            }
        }

        void BuildThreadRow(RectTransform parent, HeroineData h, string preview, string time, int unread, PhoneShell shell)
        {
            var row = UiFactory.Panel(parent, "Row_" + h.id, PhoneTheme.ScreenAlt, true, 32);
            UiFactory.Size((RectTransform)row.transform, 150f);
            row.raycastTarget = true;

            var btn = row.gameObject.AddComponent<Button>();
            btn.targetGraphic = row;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
            colors.pressedColor = new Color(0.90f, 0.90f, 0.90f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(() =>
            {
                if (shell.State.UnreadOf(h.id) > 0) shell.PlaySound("Ping", notification: true);
                else shell.PlaySound("Interface");
                _openHeroineId = h.id;
                _showLatest = false;
                shell.State.MarkRead(h.id);
                shell.SaveProgress();
                shell.RenderStack();
            });

            var rt = (RectTransform)row.transform;

            // 원형 아바타
            var avatar = UiFactory.Panel(rt, "Avatar", PhoneTheme.Accent);
            avatar.sprite = UiSprites.Circle(160);
            avatar.type = Image.Type.Simple;
            var aRt = (RectTransform)avatar.transform;
            aRt.anchorMin = aRt.anchorMax = new Vector2(0f, 0.5f);
            aRt.pivot = new Vector2(0f, 0.5f);
            aRt.sizeDelta = new Vector2(104f, 104f);
            aRt.anchoredPosition = new Vector2(28f, 0f);
            var initial = UiFactory.Label(aRt, "Initial", string.IsNullOrEmpty(h.initial) ? h.name.Substring(0, 1) : h.initial,
                44, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch((RectTransform)initial.transform);

            // 이름 / 미리보기
            var name = UiFactory.Label(rt, "Name", h.name, 32, PhoneTheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            var nRt = (RectTransform)name.transform;
            nRt.anchorMin = new Vector2(0f, 0f);
            nRt.anchorMax = new Vector2(1f, 1f);
            nRt.offsetMin = new Vector2(158f, 84f);
            nRt.offsetMax = new Vector2(-150f, -16f);

            var prev = UiFactory.Label(rt, "Preview", preview, 25, PhoneTheme.TextMuted, TextAnchor.MiddleLeft);
            var pRt = (RectTransform)prev.transform;
            pRt.anchorMin = new Vector2(0f, 0f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.offsetMin = new Vector2(158f, 16f);
            pRt.offsetMax = new Vector2(-120f, -90f);

            // 시간 (우측 상단)
            var timeText = UiFactory.Label(rt, "Time", time, 22, PhoneTheme.TextMuted, TextAnchor.UpperRight);
            var tRt = (RectTransform)timeText.transform;
            tRt.anchorMin = new Vector2(0f, 0f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.offsetMin = new Vector2(0f, 84f);
            tRt.offsetMax = new Vector2(-28f, -20f);

            // 안읽음 배지
            if (unread > 0)
            {
                var dot = UiFactory.Panel(rt, "Unread", PhoneTheme.Hex("#A55450"), false);
                dot.sprite = UiSprites.Circle(96);
                var dRt = (RectTransform)dot.transform;
                dRt.anchorMin = dRt.anchorMax = new Vector2(1f, 1f);
                dRt.pivot = new Vector2(1f, 1f);
                dRt.sizeDelta = new Vector2(44f, 44f);
                dRt.anchoredPosition = new Vector2(-28f, -30f);
                var num = UiFactory.Label(dRt, "Num", unread.ToString(), 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiFactory.Stretch((RectTransform)num.transform, 4, 0, 4, 0);
            }
        }

        // -------------------------------------------------------------- thread (LINE 채팅)

        void BuildThread(RectTransform body, PhoneShell shell, HeroineData h)
        {
            if (h == null) { _openHeroineId = null; BuildThreadList(body, shell); return; }

            var thread = shell.Database.FindThread(h.id) ?? new ChatThreadData { heroineId = h.id };

            int replyCount = thread.replies?.Count ?? 0;
            float replyPanelH = 96 + Mathf.Ceil(replyCount / 2f) * 82;

            BuildNavigation(body, h.name, "ToList", () =>
            {
                _openHeroineId = null;
                shell.RenderStack();
            }, true);

            // 메시지 스크롤
            var scrollHolder = UiFactory.Rect("ScrollHolder", body);
            UiFactory.Stretch(scrollHolder, 0f, NavigationHeight + 12, 0f, replyPanelH + 32);

            var scroll = UiFactory.Scroll(scrollHolder, "Thread", out var content, 16f, new RectOffset(28, 28, 20, 24));
            UiFactory.Stretch((RectTransform)scroll.transform);

            foreach (var msg in thread.messages)
                BuildBubble(content, msg.text, msg.from == "me");

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            scroll.verticalNormalizedPosition = _showLatest ? 0f : 1f;

            // Fixed reply panel reserves its own space; chat content scrolls above it.
            var replyPanel = UiFactory.Panel(body, "ReplyPanel", PhoneTheme.Screen, true, UiCorners.Card);
            var panelRt = replyPanel.rectTransform;
            panelRt.anchorMin = new Vector2(0, 0);
            panelRt.anchorMax = new Vector2(1, 0);
            panelRt.pivot = new Vector2(.5f, 0);
            panelRt.sizeDelta = new Vector2(-48, replyPanelH);
            panelRt.anchoredPosition = new Vector2(0, 16);
            var caption = UiFactory.Label(panelRt, "ReplyCaption", replyCount > 0 ? "답장 선택" : "새로운 메시지를 기다리는 중", 24,
                PhoneTheme.TextPrimary, TextAnchor.UpperLeft, FontStyle.Bold);
            UiFactory.Stretch(caption.rectTransform, 24, 22, 24, replyPanelH - 58);
            var choices = UiFactory.Rect("ReplyChoices", panelRt);
            UiFactory.Stretch(choices, 24, 68, 24, 18);
            var grid = choices.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.cellSize = new Vector2(358, 70);
            grid.spacing = new Vector2(12, 12);
            if (thread.replies != null)
            foreach (var reply in thread.replies)
            {
                var chip = UiFactory.Button(choices, "Chip", reply.label, 24, PhoneTheme.ScreenAlt, PhoneTheme.Accent, () =>
                {
                    shell.State.SendChatReply(thread, reply.text, Time.realtimeSinceStartupAsDouble);
                    _showLatest = true;
                    shell.PlaySound("Message");
                    shell.SaveProgress();
                    shell.Toast($"{h.name}에게 보냈어요");
                    shell.RenderStack();
                }, UiCorners.Control);
                var label = chip.GetComponentInChildren<Text>();
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 18;
                label.resizeTextMaxSize = 24;
            }
        }
        static void BuildNavigation(RectTransform parent, string title, string backName,
            UnityEngine.Events.UnityAction goBack, bool centered)
        {
            var bar = UiFactory.Rect("MessageNavigation", parent);
            bar.anchorMin = new Vector2(0, 1);
            bar.anchorMax = Vector2.one;
            bar.pivot = new Vector2(.5f, 1);
            bar.sizeDelta = new Vector2(-52, NavigationHeight);
            bar.anchoredPosition = Vector2.zero;

            var back = UiFactory.GlassButton(bar, backName, "‹", 49, PhoneTheme.ScreenAlt,
                PhoneTheme.TextPrimary, goBack, 44);
            var backRect = (RectTransform)back.transform;
            backRect.anchorMin = backRect.anchorMax = new Vector2(0, .5f);
            backRect.pivot = new Vector2(0, .5f);
            backRect.sizeDelta = new Vector2(88, 88);
            backRect.anchoredPosition = Vector2.zero;
            LiquidGlassSurface.Attach((Image)back.targetGraphic, GlassFinish.Clear, 44);
            var label = UiFactory.Label(bar, "NavigationTitle", title, centered ? 36 : 48,
                PhoneTheme.TextPrimary, centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Stretch(label.rectTransform, 110, 0, centered ? 110 : 0, 0);
        }

        // -------------------------------------------------------------- bubble

        static void BuildBubble(RectTransform parent, string message, bool me)
        {
            const float maxTextW = 500f;
            const float padH = 26f;
            const float padV = 18f;
            const float minBubbleW = 90f;

            var row = UiFactory.Rect(me ? "RowMe" : "RowHer", parent);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = Vector2.zero;

            var bubble = UiFactory.Panel(row, "Bubble", me ? PhoneTheme.BubbleMe : PhoneTheme.BubbleHer, true, 22);
            var bRt = (RectTransform)bubble.transform;

            var text = UiFactory.Label(bRt, "Text", message, 26,
                me ? PhoneTheme.BubbleMeTxt : PhoneTheme.BubbleHerTxt, TextAnchor.UpperLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            var tRt = (RectTransform)text.transform;

            tRt.anchorMin = tRt.anchorMax = new Vector2(0.5f, 0.5f);
            tRt.pivot = new Vector2(0.5f, 0.5f);
            tRt.sizeDelta = new Vector2(maxTextW, 40f);

            text.font.RequestCharactersInTexture(message, text.fontSize, text.fontStyle);
            float singleLineW = text.preferredWidth;
            float textH = text.preferredHeight;

            float bubbleW = Mathf.Clamp(singleLineW, minBubbleW, maxTextW) + padH * 2f;
            float bubbleH = textH + padV * 2f;

            bRt.anchorMin = bRt.anchorMax = new Vector2(me ? 1f : 0f, 1f);
            bRt.pivot = new Vector2(me ? 1f : 0f, 1f);
            bRt.sizeDelta = new Vector2(bubbleW, bubbleH);
            bRt.anchoredPosition = Vector2.zero;

            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.pivot = new Vector2(0.5f, 0.5f);
            tRt.offsetMin = new Vector2(padH, padV);
            tRt.offsetMax = new Vector2(-padH, -padV);

            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = bubbleH + 6f;
        }
    }
}
