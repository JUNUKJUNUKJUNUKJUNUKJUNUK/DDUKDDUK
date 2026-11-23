using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    public enum SaveLoadMode { Save, Load }

    /// <summary>
    /// 수동 저장 슬롯 창. 자동 저장과 별개로 6개의 슬롯에 진행을 기록하고 불러온다.
    /// 스토리 화면·타이틀·휴대폰 어디서 열어도 같은 모양이 되도록 전용 오버레이 캔버스를 사용한다.
    /// 색상은 기존 PhoneTheme 팔레트(크림·그린·브라운)만 사용한다.
    /// </summary>
    public sealed class SaveLoadWindow : MonoBehaviour
    {
        const float DialogW = 1240f;
        const float DialogH = 950f;
        const float Pad = 48f;
        const float CardW = (DialogW - Pad * 2 - 20f) / 2f;
        const float CardH = 150f;

        static readonly Color Ink = PhoneTheme.TextPrimary;
        static readonly Color Muted = PhoneTheme.TextMuted;
        static readonly Color Paper = PhoneTheme.ScreenAlt;
        static readonly Color Card = PhoneTheme.Screen;
        static readonly Color Green = PhoneTheme.Accent;
        static readonly Color Warm = PhoneTheme.AccentWarm;
        static readonly Color Shade = new Color(.16f, .12f, .09f, .46f);

        PhoneShell shell;
        SaveLoadMode mode;
        bool allowSave;
        RectTransform root;
        string status = "";
        Action onConfirm;
        string confirmText, confirmAction;

        public static SaveLoadWindow Open(PhoneShell shell, SaveLoadMode mode, bool allowSave)
        {
            var go = new GameObject("SaveLoadWindow", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 260;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var window = go.AddComponent<SaveLoadWindow>();
            window.shell = shell;
            window.allowSave = allowSave;
            window.mode = allowSave ? mode : SaveLoadMode.Load;
            window.root = (RectTransform)go.transform;
            window.Rebuild();
            return window;
        }

        void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (onConfirm != null) { onConfirm = null; Rebuild(); }
            else Close();
        }

        public void Close()
        {
            shell.PlaySound("Interface");
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        void Rebuild()
        {
            UiFactory.Clear(root);
            var dim = UiFactory.Panel(root, "Shade", Shade);
            dim.raycastTarget = true;
            UiFactory.Stretch(dim.rectTransform);

            var dialog = UiFactory.Panel(root, "Dialog", Paper, true, UiCorners.Card).rectTransform;
            dialog.anchorMin = dialog.anchorMax = dialog.pivot = new Vector2(.5f, .5f);
            dialog.sizeDelta = new Vector2(DialogW, DialogH);
            dialog.GetComponent<Image>().raycastTarget = true;

            var heading = UiFactory.Label(dialog, "Heading", mode == SaveLoadMode.Save ? "저장하기" : "불러오기",
                44, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            TopLeft(heading.rectTransform, Pad, 36, 360, 84);

            BuildTabs(dialog);

            var close = UiFactory.Button(dialog, "Close", "닫기  ×", 24, Card, Ink, Close, UiCorners.Control);
            TopLeft((RectTransform)close.transform, DialogW - Pad - 150, 46, 150, 64);

            var guide = UiFactory.Label(dialog, "Guide", mode == SaveLoadMode.Save
                    ? "저장할 슬롯을 고르세요. 지금 보고 있는 장면 그대로 기록돼요."
                    : "불러올 기록을 고르세요. 저장하지 않은 지금의 진행은 사라져요.",
                23, Muted, TextAnchor.MiddleLeft);
            TopLeft(guide.rectTransform, Pad, 134, DialogW - Pad * 2, 40);

            BuildSlot(dialog, PhoneState.AutoSlot, Pad, 190, DialogW - Pad * 2, 140);
            for (int i = 0; i < PhoneState.ManualSlotCount; i++)
            {
                float x = Pad + (i % 2) * (CardW + 20);
                float y = 350 + (i / 2) * (CardH + 20);
                BuildSlot(dialog, i + 1, x, y, CardW, CardH);
            }

            var footer = UiFactory.Label(dialog, "Status", status, 23, Green, TextAnchor.MiddleCenter, FontStyle.Bold);
            TopLeft(footer.rectTransform, Pad, DialogH - 92, DialogW - Pad * 2, 52);

            if (onConfirm != null) BuildConfirm(dialog);
        }

        void BuildTabs(RectTransform dialog)
        {
            var tabs = UiFactory.Panel(dialog, "Tabs", Card, true, UiCorners.Control).rectTransform;
            TopLeft(tabs, DialogW / 2 - 190, 44, 380, 68);
            Tab(tabs, "SaveTab", "저장", 0, SaveLoadMode.Save, allowSave);
            Tab(tabs, "LoadTab", "불러오기", .5f, SaveLoadMode.Load, true);
        }

        void Tab(RectTransform tabs, string name, string label, float x, SaveLoadMode target, bool enabled)
        {
            bool active = mode == target;
            var button = UiFactory.Button(tabs, name, label, 25,
                active ? Green : new Color(1, 1, 1, 0), active ? Paper : enabled ? Ink : new Color(Muted.r, Muted.g, Muted.b, .45f),
                () => { if (mode == target) return; mode = target; status = ""; shell.PlaySound("Interface"); Rebuild(); },
                UiCorners.Control);
            button.interactable = enabled;
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(x, 0);
            rect.anchorMax = new Vector2(x + .5f, 1);
            rect.offsetMin = new Vector2(6, 6);
            rect.offsetMax = new Vector2(-6, -6);
        }

        void BuildSlot(RectTransform dialog, int slot, float x, float y, float w, float h)
        {
            var info = PhoneState.PeekSlot(slot, shell.Database);
            bool auto = slot == PhoneState.AutoSlot;
            bool usable = mode == SaveLoadMode.Save ? !auto : info.Exists && !info.Corrupt;

            var card = UiFactory.Button(dialog, auto ? "AutoSlot" : "Slot_" + slot, "", 24,
                info.Exists ? Card : new Color(Card.r, Card.g, Card.b, .55f), Ink, () => OnSlot(slot, info), UiCorners.Row);
            card.interactable = usable;
            var colors = card.colors;
            colors.disabledColor = new Color(1, 1, 1, .72f);
            card.colors = colors;
            var rect = (RectTransform)card.transform;
            TopLeft(rect, x, y, w, h);

            // 썸네일: 저장 당시 장소 배경. 없으면 휴대폰/빈 슬롯 표시.
            var thumbSize = new Vector2((h - 24) * 16f / 10f, h - 24);
            var thumb = UiFactory.Panel(rect, "Thumbnail", info.Exists ? PhoneTheme.Backdrop : PhoneTheme.GrayPaper, true, UiCorners.Control).rectTransform;
            thumb.anchorMin = thumb.anchorMax = thumb.pivot = new Vector2(0, .5f);
            thumb.sizeDelta = thumbSize;
            thumb.anchoredPosition = new Vector2(12, 0);
            thumb.gameObject.AddComponent<RectMask2D>();
            var key = info.Exists ? SceneArtwork.KeyFor(info.Location) : null;
            if (SceneArtwork.Add(thumb, "Scene", key) == null)
            {
                var glyph = UiFactory.Label(thumb, "Placeholder", info.Exists ? "휴대폰" : auto ? "AUTO" : "+",
                    info.Exists ? 22 : 40, info.Exists ? Paper : Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiFactory.Stretch(glyph.rectTransform);
            }

            float left = 12 + thumbSize.x + 22;
            var title = UiFactory.Label(rect, "SlotName", auto ? "자동 저장" : "슬롯 " + slot, 24,
                auto ? Warm : Green, TextAnchor.UpperLeft, FontStyle.Bold);
            Inset(title.rectTransform, left, 16, w - left - 130, h - 52);

            var date = UiFactory.Label(rect, "SavedAt", info.SavedAt.HasValue ? info.SavedAt.Value.ToString("MM.dd  HH:mm") : "",
                20, Muted, TextAnchor.UpperRight);
            date.horizontalOverflow = HorizontalWrapMode.Overflow;
            Inset(date.rectTransform, left + 130, 18, auto || !info.Exists ? 22 : 72, h - 50);

            string headline, detail;
            if (info.Corrupt) { headline = "읽을 수 없는 기록"; detail = "데이터가 손상되어 불러올 수 없어요."; }
            else if (!info.Exists)
            {
                headline = auto ? "자동 저장 기록 없음" : "빈 슬롯";
                detail = mode == SaveLoadMode.Save && !auto ? "눌러서 여기에 저장" : "";
            }
            else
            {
                headline = info.Summary;
                detail = $"{PhoneFormat.Money(info.Money)}  ·  호감 {info.Affinity}  ·  데이트 {info.CompletedDates}회";
            }
            if (auto && mode == SaveLoadMode.Save) detail = "자동 저장은 진행할 때마다 갱신돼요. 덮어쓸 수 없어요.";

            var head = UiFactory.Label(rect, "Summary", headline, 26, info.Corrupt ? PhoneTheme.MutedRed : Ink,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            OneLine(head, 19);
            Inset(head.rectTransform, left, h * .34f, 22, h * .32f);
            var line = UiFactory.Label(rect, "Detail", detail, 20, Muted, TextAnchor.MiddleLeft);
            OneLine(line, 16);
            Inset(line.rectTransform, left, h * .68f, 22, 10);

            if (!auto && info.Exists)
            {
                var delete = UiFactory.Button(rect, "Delete", "×", 30, new Color(1, 1, 1, 0), Muted, () =>
                {
                    Ask($"슬롯 {slot}의 기록을 지울까요?\n지운 기록은 되돌릴 수 없어요.", "지우기", () =>
                    {
                        PhoneState.DeleteSlot(slot);
                        status = $"슬롯 {slot}의 기록을 지웠어요.";
                    });
                }, UiCorners.Control);
                var dRect = (RectTransform)delete.transform;
                dRect.anchorMin = dRect.anchorMax = dRect.pivot = new Vector2(1, 1);
                dRect.sizeDelta = new Vector2(52, 52);
                dRect.anchoredPosition = new Vector2(-8, -8);
            }
        }

        void OnSlot(int slot, SaveSlotInfo info)
        {
            if (mode == SaveLoadMode.Save)
            {
                if (info.Exists)
                    Ask($"슬롯 {slot}에 덮어쓸까요?\n이전 기록은 사라져요.", "덮어쓰기", () => DoSave(slot));
                else DoSave(slot);
                return;
            }
            var name = slot == PhoneState.AutoSlot ? "자동 저장" : "슬롯 " + slot;
            Ask($"{name}의 기록을 불러올까요?\n저장하지 않은 지금의 진행은 사라져요.", "불러오기", () =>
            {
                if (shell.LoadSlot(slot)) { Close(); return; }
                status = "기록을 불러오지 못했어요.";
            });
        }

        void DoSave(int slot)
        {
            if (shell.SaveToSlot(slot))
            {
                status = $"슬롯 {slot}에 저장했어요.";
                shell.StorySound.PlayEffect("Save", shell.State.Sound);
            }
            else status = "저장하지 못했어요.";
            Rebuild();
        }

        void Ask(string text, string action, Action confirmed)
        {
            shell.PlaySound("Interface");
            confirmText = text;
            confirmAction = action;
            onConfirm = confirmed;
            Rebuild();
        }

        void BuildConfirm(RectTransform dialog)
        {
            var dim = UiFactory.Panel(dialog, "ConfirmShade", Shade, true, UiCorners.Card);
            dim.raycastTarget = true;
            UiFactory.Stretch(dim.rectTransform);
            var box = UiFactory.Panel(dim.transform, "Confirm", Paper, true, UiCorners.Card).rectTransform;
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(.5f, .5f);
            box.sizeDelta = new Vector2(680, 330);
            var text = UiFactory.Label(box, "Prompt", confirmText, 29, Ink, TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = new Vector2(.06f, .40f);
            text.rectTransform.anchorMax = new Vector2(.94f, .92f);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            ConfirmButton(box, "Cancel", "취소", .06f, .48f, false, () => { onConfirm = null; Rebuild(); });
            ConfirmButton(box, "Accept", confirmAction, .52f, .94f, true, () =>
            {
                var action = onConfirm;
                onConfirm = null;
                action?.Invoke();
                if (this != null && gameObject != null) Rebuild();
            });
        }

        static void ConfirmButton(RectTransform parent, string name, string label, float left, float right, bool primary, UnityAction action)
        {
            var button = UiFactory.Button(parent, name, label, 27, primary ? Green : Card, primary ? Paper : Ink, action, UiCorners.Control);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(left, .09f);
            rect.anchorMax = new Vector2(right, .32f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static void TopLeft(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, -y);
        }

        /// <summary>긴 문구는 글자 크기를 줄이고 넘치는 줄은 잘라 카드 밖으로 나가지 않게 한다.</summary>
        static void OneLine(Text label, int minSize)
        {
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = minSize;
            label.resizeTextMaxSize = label.fontSize;
            label.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>카드 기준 여백(왼쪽, 위, 오른쪽, 아래)으로 배치한다.</summary>
        static void Inset(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
