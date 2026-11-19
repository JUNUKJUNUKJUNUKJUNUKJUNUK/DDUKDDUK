using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>데이트 앱: 히로인 선택 → 평일/주말 활동 선택 → 비용 확인 후 약속.</summary>
    public class DateApp : IPhoneApp
    {
        public string Title => "데이트";

        string _heroineId;
        HeroineData _pending;
        ActivityData _pendingActivity;
        bool _pendingWeekend;

        public void Build(RectTransform container, PhoneShell shell)
        {
            shell.CreateAppScreen(container, "데이트", true, out var body);

            var active = shell.Database.ActiveHeroines();
            if (string.IsNullOrEmpty(_heroineId) && active.Count == 1) _heroineId = active[0].id;

            if (string.IsNullOrEmpty(_heroineId))
                BuildHeroineList(body, shell);
            else
                BuildActivityList(body, shell, shell.Database.FindHeroine(_heroineId));

            if (_pending != null && _pendingActivity != null)
                BuildConfirm(container, shell);
        }

        // -------------------------------------------------------------- step 1

        void BuildHeroineList(RectTransform body, PhoneShell shell)
        {
            var scroll = UiFactory.Scroll(body, "Heroines", out var content, 14f, new RectOffset(32, 32, 24, 24));
            UiFactory.Stretch((RectTransform)scroll.transform);

            var intro = UiFactory.Label(content, "Intro", "누구와 데이트할까요?", 26, PhoneTheme.TextMuted, TextAnchor.MiddleLeft);
            UiFactory.Size((RectTransform)intro.transform, 46f);

            foreach (var h in shell.Database.ActiveHeroines())
                BuildHeroineRow(content, h, shell);
        }

        void BuildHeroineRow(RectTransform parent, HeroineData h, PhoneShell shell)
        {
            var row = UiFactory.Panel(parent, "H_" + h.id, PhoneTheme.ScreenAlt, true, UiCorners.Row);
            UiFactory.Size((RectTransform)row.transform, 124f);
            row.raycastTarget = true;
            var btn = row.gameObject.AddComponent<Button>();
            btn.targetGraphic = row;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(() => { _heroineId = h.id; shell.RenderStack(); });

            var rt = (RectTransform)row.transform;

            var avatar = UiFactory.Panel(rt, "Avatar", PhoneTheme.Hex(h.color));
            avatar.sprite = UiSprites.Circle(160);
            avatar.type = Image.Type.Simple;
            var aRt = (RectTransform)avatar.transform;
            aRt.anchorMin = aRt.anchorMax = new Vector2(0f, 0.5f);
            aRt.pivot = new Vector2(0f, 0.5f);
            aRt.sizeDelta = new Vector2(92f, 92f);
            aRt.anchoredPosition = new Vector2(20f, 0f);
            var ini = UiFactory.Label(aRt, "Ini", string.IsNullOrEmpty(h.initial) ? h.name.Substring(0, 1) : h.initial,
                40, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch((RectTransform)ini.transform);

            var name = UiFactory.Label(rt, "Name", h.name, 32, PhoneTheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            var nRt = (RectTransform)name.transform;
            nRt.anchorMin = new Vector2(0f, 0f);
            nRt.anchorMax = new Vector2(1f, 1f);
            nRt.offsetMin = new Vector2(140f, 58f);
            nRt.offsetMax = new Vector2(-160f, -20f);

            var role = UiFactory.Label(rt, "Role", h.role, 21, PhoneTheme.TextMuted, TextAnchor.MiddleLeft);
            var rRt = (RectTransform)role.transform;
            rRt.anchorMin = new Vector2(0f, 0f);
            rRt.anchorMax = new Vector2(1f, 1f);
            rRt.offsetMin = new Vector2(140f, 18f);
            rRt.offsetMax = new Vector2(-160f, -70f);

            var aff = UiFactory.Panel(rt, "Affinity", PhoneTheme.Hex("#F7EDD8"), true, UiCorners.Row);
            var affRt = (RectTransform)aff.transform;
            affRt.anchorMin = affRt.anchorMax = new Vector2(1f, 0.5f);
            affRt.pivot = new Vector2(1f, 0.5f);
            affRt.sizeDelta = new Vector2(130f, 56f);
            affRt.anchoredPosition = new Vector2(-20f, 0f);
            var affTxt = UiFactory.Label(affRt, "T", "호감 " + shell.State.AffinityOf(h), 24, PhoneTheme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch((RectTransform)affTxt.transform);
        }

        // -------------------------------------------------------------- step 2

        void BuildActivityList(RectTransform body, PhoneShell shell, HeroineData h)
        {
            if (h == null) { _heroineId = null; BuildHeroineList(body, shell); return; }

            var scroll = UiFactory.Scroll(body, "Activities", out var content, 10f, new RectOffset(32, 32, 28, 24));
            UiFactory.Stretch((RectTransform)scroll.transform);

            var gap0 = UiFactory.Rect("Gap0", content);
            UiFactory.Size(gap0, 16f);

            var header = UiFactory.Label(content, "Pick", Korean.Wa(h.name) + " 무엇을 할까요?  ·  호감 " + shell.State.AffinityOf(h), 26, PhoneTheme.TextMuted, TextAnchor.MiddleLeft);
            UiFactory.Size((RectTransform)header.transform, 46f);

            var dayLabel = UiFactory.Label(content, "WeekdayLabel", "평일 · 저녁", 22, PhoneTheme.AccentWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Size((RectTransform)dayLabel.transform, 40f);
            foreach (var a in shell.Database.weekdayActivities)
                BuildActivityRow(content, h, a, false, shell);

            var weekGap = UiFactory.Rect("WeekGap", content);
            UiFactory.Size(weekGap, 14f);

            var weekLabel = UiFactory.Label(content, "WeekendLabel", "주말 · 특별 데이트", 22, PhoneTheme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Size((RectTransform)weekLabel.transform, 40f);
            foreach (var a in h.weekendActivities)
                BuildActivityRow(content, h, a, true, shell);
            foreach (var a in shell.Database.commonWeekend)
                BuildActivityRow(content, h, a, true, shell);
        }

        void BuildActivityRow(RectTransform parent, HeroineData h, ActivityData a, bool weekend, PhoneShell shell)
        {
            var story = h.id == "soeun" ? shell.Stories.Find(a.id) : null;
            bool started = story != null && shell.State.Stories.Exists(s => s.activityId == a.id);
            string locked = story == null ? "준비 중" : started ? null : story.LockedReason(shell.State, h);
            bool available = locked == null;
            var row = UiFactory.Panel(parent, "A_" + a.id, available ? PhoneTheme.ScreenAlt : Color.clear,
                true, UiCorners.Row);
            UiFactory.Size((RectTransform)row.transform, 88f);
            var btn = row.gameObject.AddComponent<Button>();
            btn.targetGraphic = row;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            btn.colors = colors;
            btn.interactable = available;
            row.raycastTarget = available;
            btn.onClick.AddListener(() =>
            {
                if (started) { shell.OpenApp(new StoryApp(a.id)); return; }
                _pending = h; _pendingActivity = a; _pendingWeekend = weekend; shell.RenderStack(); });

            var rt = (RectTransform)row.transform;

            var tag = UiFactory.Panel(rt, "Tag", Color.clear);
            var tRt = (RectTransform)tag.transform;
            tRt.anchorMin = tRt.anchorMax = new Vector2(0f, 0.5f);
            tRt.pivot = new Vector2(0f, 0.5f);
            tRt.sizeDelta = new Vector2(78f, 46f);
            tRt.anchoredPosition = new Vector2(20f, 0f);
            var tTxt = UiFactory.Label(tRt, "T", weekend ? "주말" : "평일", 20,
                weekend ? PhoneTheme.Accent : PhoneTheme.AccentWarm, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch((RectTransform)tTxt.transform);

            var name = UiFactory.Label(rt, "Name", a.name, 26,
                available ? PhoneTheme.TextPrimary : PhoneTheme.TextMuted, TextAnchor.MiddleLeft,
                available ? FontStyle.Bold : FontStyle.Normal);
            var nRt = (RectTransform)name.transform;
            nRt.anchorMin = new Vector2(0f, 0f);
            nRt.anchorMax = new Vector2(1f, 1f);
            nRt.offsetMin = new Vector2(116f, 0f);
            nRt.offsetMax = new Vector2(-262f, 0f);

            string detail = locked ?? (started ? "이어 읽기" : a.cost <= 0 ? "무료" : PhoneFormat.Money(a.cost));
            var cost = UiFactory.Label(rt, "ActivityState", detail, available ? 24 : 21,
                available ? PhoneTheme.Accent : PhoneTheme.TextMuted, TextAnchor.MiddleRight,
                available ? FontStyle.Bold : FontStyle.Normal);
            var cRt = cost.rectTransform;
            cRt.anchorMin = new Vector2(1f, 0f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.offsetMin = new Vector2(-254f, 0f);
            cRt.offsetMax = new Vector2(available ? -62f : -24f, 0f);

            if (available)
            {
                var arrow = UiFactory.Label(rt, "Open", "›", 32, PhoneTheme.Accent, TextAnchor.MiddleCenter);
                arrow.rectTransform.anchorMin = new Vector2(1f, 0f);
                arrow.rectTransform.anchorMax = new Vector2(1f, 1f);
                arrow.rectTransform.offsetMin = new Vector2(-56f, 0f);
                arrow.rectTransform.offsetMax = new Vector2(-16f, 0f);
            }
            else
            {
                var divider = UiFactory.Panel(rt, "Divider", new Color(.30f, .19f, .14f, .13f));
                divider.rectTransform.anchorMin = Vector2.zero;
                divider.rectTransform.anchorMax = Vector2.right;
                divider.rectTransform.offsetMin = new Vector2(16f, 0f);
                divider.rectTransform.offsetMax = new Vector2(-16f, 1f);
            }
        }

        // -------------------------------------------------------------- confirm

        void BuildConfirm(RectTransform container, PhoneShell shell)
        {
            var tint = PhoneTheme.Backdrop;
            tint.a = .55f;
            var overlay = UiFactory.Panel(container, "Overlay", tint);
            UiFactory.Stretch((RectTransform)overlay.transform);
            overlay.raycastTarget = true;

            var card = UiFactory.Panel(overlay.transform, "Card", PhoneTheme.ScreenAlt, true, UiCorners.Card);
            var cardRt = (RectTransform)card.transform;
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0f);
            cardRt.pivot = new Vector2(0.5f, 0f);
            cardRt.sizeDelta = new Vector2(740f, 386f);
            cardRt.anchoredPosition = new Vector2(0, 24f);

            var title = UiFactory.Label(cardRt, "Title", Korean.Wa(_pending.name) + " 데이트", 32, PhoneTheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            var titleRt = (RectTransform)title.transform;
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.offsetMin = new Vector2(24f, 0f);
            titleRt.offsetMax = new Vector2(-24f, -28f);
            titleRt.sizeDelta = new Vector2(titleRt.sizeDelta.x, 44f);

            var what = UiFactory.Label(cardRt, "What",
                $"‘{_pendingActivity.name}’\n{(_pendingWeekend ? "주말" : "평일")} 데이트를 진행할까요?",
                26, PhoneTheme.TextMuted, TextAnchor.UpperCenter);
            var whatRt = (RectTransform)what.transform;
            whatRt.anchorMin = new Vector2(0f, 1f);
            whatRt.anchorMax = new Vector2(1f, 1f);
            whatRt.pivot = new Vector2(0.5f, 1f);
            whatRt.offsetMin = new Vector2(30f, 0f);
            whatRt.offsetMax = new Vector2(-30f, -92f);
            whatRt.sizeDelta = new Vector2(whatRt.sizeDelta.x, 100f);

            var cost = UiFactory.Label(cardRt, "Cost",
                "비용 " + (_pendingActivity.cost <= 0 ? "무료" : PhoneFormat.Money(_pendingActivity.cost)) +
                "   ·   보유 " + PhoneFormat.Money(shell.State.Money),
                24, PhoneTheme.AccentWarm, TextAnchor.MiddleCenter, FontStyle.Bold);
            var costRt = (RectTransform)cost.transform;
            costRt.anchorMin = new Vector2(0f, 1f);
            costRt.anchorMax = new Vector2(1f, 1f);
            costRt.pivot = new Vector2(0.5f, 1f);
            costRt.offsetMin = new Vector2(24f, 0f);
            costRt.offsetMax = new Vector2(-24f, -206f);
            costRt.sizeDelta = new Vector2(costRt.sizeDelta.x, 40f);

            var yes = UiFactory.Button(cardRt, "Yes", "약속한다", 30, PhoneTheme.Accent, Color.white,
                () => Confirm(shell), 22);
            var yRt = (RectTransform)yes.transform;
            yRt.anchorMin = yRt.anchorMax = new Vector2(0f, 0f);
            yRt.pivot = new Vector2(0f, 0f);
            yRt.sizeDelta = new Vector2(320f, 88f);
            yRt.anchoredPosition = new Vector2(36f, 40f);

            var no = UiFactory.Button(cardRt, "No", "다음에", 30, PhoneTheme.Screen, PhoneTheme.TextPrimary,
                () => { _pending = null; _pendingActivity = null; shell.RenderStack(); }, 22);
            var nRt = (RectTransform)no.transform;
            nRt.anchorMin = nRt.anchorMax = new Vector2(1f, 0f);
            nRt.pivot = new Vector2(1f, 0f);
            nRt.sizeDelta = new Vector2(320f, 88f);
            nRt.anchoredPosition = new Vector2(-36f, 40f);
        }

        void Confirm(PhoneShell shell)
        {
            int cost = _pendingActivity.cost;
            var activityId = _pendingActivity.id;
            var story = _pending.id == "soeun" ? shell.Stories.Find(activityId) : null;
            var started = story != null && shell.State.Stories.Exists(s => s.activityId == activityId);
            var locked = story == null ? "아직 준비 중인 데이트예요"
                : started ? null : story.LockedReason(shell.State, _pending);
            if (locked != null || (!started && shell.State.Money < cost))
            {
                shell.Toast(locked ?? "보유금이 부족해요");
                _pending = null;
                _pendingActivity = null;
                shell.RenderStack();
                return;
            }

            if (!started)
            {
                shell.State.Money -= cost;
                var progress = shell.State.Progress(activityId);
                if (story.ending)
                    progress.result = StoryData.EndingFor(shell.State.AffinityOf(_pending));

                var thread = shell.Database.FindThread(_pending.id);
                if (thread != null)
                    thread.messages.Add(new ChatMessageData { from = "me", text = $"오늘 {_pendingActivity.name} 어때?" });
                shell.SaveProgress();
            }

            if (!started) shell.PlaySound("Confirm");
            _pending = null;
            _pendingActivity = null;
            _heroineId = null;
            shell.OpenApp(new StoryApp(activityId));
        }
    }
}
