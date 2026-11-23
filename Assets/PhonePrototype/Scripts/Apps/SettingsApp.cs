using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>설정 앱: 소리·진동·알림 토글과 상태 정보.</summary>
    public class SettingsApp : IPhoneApp
    {
        public string Title => "설정";

        public void Build(RectTransform container, PhoneShell shell)
        {
            shell.CreateAppScreen(container, "설정", true, out var body);

            var scroll = UiFactory.Scroll(body, "Settings", out var content, 14f, new RectOffset(28, 28, 24, 24));
            UiFactory.Stretch((RectTransform)scroll.transform);

            BuildToggle(content, "소리", shell.State.Sound, v =>
            {
                shell.State.Sound = v;
                if (!v) shell.StorySound.StopEffects();
                shell.SaveProgress();
                shell.RenderStack();
            });
            BuildToggle(content, "진동", shell.State.Vibration, v =>
            {
                shell.State.Vibration = v;
                shell.State.VibrationToggles++;
                bool trigger = shell.State.VibrationToggles >= 7;
                if (trigger) shell.State.VibrationToggles = 0;
                shell.SaveProgress();
                shell.RenderStack();
                if (trigger) shell.OpenSuika();
            });
            BuildToggle(content, "알림", shell.State.Notifications, v => { shell.State.Notifications = v; shell.SaveProgress(); shell.RenderStack(); });
            BuildToggle(content, "타이틀 BGM 2", shell.State.AlternateTitleMusic, v =>
            {
                shell.State.AlternateTitleMusic = v;
                shell.SaveOptions();
                shell.RenderStack();
            });

            var speed = UiFactory.Button(content, "TextSpeed", "글자 속도:  " + shell.State.TextSpeedName, 26,
                PhoneTheme.ScreenAlt, PhoneTheme.TextPrimary, null, 20);
            UiFactory.Size((RectTransform)speed.transform, 84f);
            speed.onClick.AddListener(() =>
            {
                shell.State.TextSpeed = (shell.State.TextSpeed + 1) % PhoneState.TextSpeedNames.Length;
                shell.SaveOptions();
                shell.RenderStack();
            });

            var gap = UiFactory.Rect("Gap", content);
            UiFactory.Size(gap, 18f);

            var info = UiFactory.Label(content, "InfoLabel", "정보", 22, PhoneTheme.AccentWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Size((RectTransform)info.transform, 34f);

            BuildInfo(content, "보유금", PhoneFormat.Money(shell.State.Money));
            BuildInfo(content, "시작 보유금", PhoneFormat.Money(shell.Database.startMoney));
            BuildInfo(content, "평판", shell.State.Reputation.ToString());
            BuildInfo(content, "히로인", shell.Database.ActiveHeroines().Count + "명");
            BuildInfo(content, "버전", "1.0.0");
            if (shell.Database.demoHeroineId == "soeun")
                BuildDemoAffinity(content, shell);

            var gap2 = UiFactory.Rect("Gap2", content);
            UiFactory.Size(gap2, 18f);

            var reset = UiFactory.Button(content, "Reset", "보유금 초기화", 28, PhoneTheme.Hex("#FFF5E3"), PhoneTheme.AccentWarm,
                () => { shell.State.Money = shell.Database.startMoney; shell.SaveProgress(); shell.Toast("보유금을 초기화했어요"); shell.RenderStack(); }, 26);
            UiFactory.Size((RectTransform)reset.transform, 96f);

            var saveRow = UiFactory.Rect("SaveLoad", content);
            UiFactory.Size(saveRow, 84f);
            var layout = saveRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            UiFactory.Button(saveRow, "Save", "저장하기", 26, PhoneTheme.Accent, PhoneTheme.ScreenAlt,
                () => shell.OpenSaveLoad(SaveLoadMode.Save), 20);
            UiFactory.Button(saveRow, "Load", "불러오기", 26, PhoneTheme.ScreenAlt, PhoneTheme.TextPrimary,
                () => shell.OpenSaveLoad(SaveLoadMode.Load), 20);

            var title = UiFactory.Button(content, "Title", "타이틀 화면", 26, PhoneTheme.ScreenAlt,
                PhoneTheme.TextPrimary, () => shell.OpenPhoneApp(new TitleApp()), 20);
            UiFactory.Size((RectTransform)title.transform, 76f);
        }

        static void BuildDemoAffinity(RectTransform parent, PhoneShell shell)
        {
            var heroine = shell.Database.FindHeroine("soeun");
            if (heroine == null) return;

            var panel = UiFactory.Panel(parent, "DemoAffinity", PhoneTheme.ScreenAlt, true, UiCorners.Row);
            var rect = (RectTransform)panel.transform;
            UiFactory.Size(rect, 116f);
            var value = UiFactory.Label(rect, "Value", $"데모 · 소은 호감도 {shell.State.AffinityOf(heroine)}",
                26, PhoneTheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Stretch((RectTransform)value.transform, 25, 0, 225);

            for (int i = 0; i < 2; i++)
            {
                int step = i == 0 ? -5 : 5;
                var button = UiFactory.Button(rect, "AdjustAffinity", step < 0 ? "−5" : "+5", 25,
                    PhoneTheme.Accent, Color.white, () =>
                    {
                        shell.State.DemoAffinity = Mathf.Clamp(shell.State.AffinityOf(heroine) + step, 0, 100);
                        shell.State.HasDemoAffinity = true;
                        value.text = $"데모 · 소은 호감도 {shell.State.DemoAffinity}";
                        shell.SaveProgress();
                    }, 12);
                var buttonRect = (RectTransform)button.transform;
                buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(1f, .5f);
                buttonRect.sizeDelta = new Vector2(88f, 62f);
                buttonRect.anchoredPosition = new Vector2(-155f + i * 100f, 0f);
            }
        }

        static void BuildToggle(RectTransform parent, string label, bool value, System.Action<bool> onChange)
        {
            var row = UiFactory.Panel(parent, "Toggle_" + label, PhoneTheme.ScreenAlt, true, UiCorners.Row);
            UiFactory.Size((RectTransform)row.transform, 96f);
            row.raycastTarget = true;

            var btn = row.gameObject.AddComponent<Button>();
            btn.targetGraphic = row;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(() => onChange(!value));

            var rt = (RectTransform)row.transform;

            var text = UiFactory.Label(rt, "Label", label, 28, PhoneTheme.TextPrimary, TextAnchor.MiddleLeft);
            var tRt = (RectTransform)text.transform;
            tRt.anchorMin = new Vector2(0f, 0f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.offsetMin = new Vector2(30f, 0f);
            tRt.offsetMax = new Vector2(-160f, 0f);

            var track = UiFactory.Panel(rt, "Track", value ? PhoneTheme.Accent : PhoneTheme.Divider, true, UiCorners.Row);
            var trRt = (RectTransform)track.transform;
            trRt.anchorMin = trRt.anchorMax = new Vector2(1f, 0.5f);
            trRt.pivot = new Vector2(1f, 0.5f);
            trRt.sizeDelta = new Vector2(104f, 56f);
            trRt.anchoredPosition = new Vector2(-40f, 0f);

            var knob = UiFactory.Panel(trRt, "Knob", Color.white);
            knob.sprite = UiSprites.Circle(80);
            var kRt = (RectTransform)knob.transform;
            kRt.anchorMin = kRt.anchorMax = new Vector2(value ? 1f : 0f, 0.5f);
            kRt.pivot = new Vector2(value ? 1f : 0f, 0.5f);
            kRt.sizeDelta = new Vector2(44f, 44f);
            kRt.anchoredPosition = new Vector2(value ? -6f : 6f, 0f);
        }

        static void BuildInfo(RectTransform parent, string label, string value)
        {
            var row = UiFactory.Panel(parent, "Info_" + label, PhoneTheme.ScreenAlt, true, UiCorners.Row);
            UiFactory.Size((RectTransform)row.transform, 76f);
            var rt = (RectTransform)row.transform;

            var l = UiFactory.Label(rt, "L", label, 25, PhoneTheme.TextMuted, TextAnchor.MiddleLeft);
            var lRt = (RectTransform)l.transform;
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(0.5f, 1f);
            lRt.offsetMin = new Vector2(30f, 0f);
            lRt.offsetMax = Vector2.zero;

            var v = UiFactory.Label(rt, "V", value, 25, PhoneTheme.TextPrimary, TextAnchor.MiddleRight, FontStyle.Bold);
            var vRt = (RectTransform)v.transform;
            vRt.anchorMin = new Vector2(0.5f, 0f);
            vRt.anchorMax = new Vector2(1f, 1f);
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = new Vector2(-30f, 0f);
        }
    }
}
