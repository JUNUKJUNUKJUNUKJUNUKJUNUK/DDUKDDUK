using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    public sealed class TitleApp : IPhoneApp
    {
        public string Title => "떡남이네 떡방앗간";
        static readonly Color Cream = PhoneTheme.Hex("#F3EEDB");
        static readonly Color Paper = PhoneTheme.Hex("#FFF9EB");
        static readonly Color Green = PhoneTheme.Hex("#365642");
        static readonly Color Muted = PhoneTheme.Hex("#E0D9C5");
        static readonly Color Ink = PhoneTheme.TextPrimary;
        bool settings;
        bool confirmNew;

        public void Build(RectTransform container, PhoneShell shell)
        {
            var state = shell.State;
            shell.StorySound.SetMusic(state.AlternateTitleMusic ? "TitleAlt" : "Title", state.Sound);
            var background = UiFactory.Panel(container, "TitleBackground", Cream);
            UiFactory.Stretch(background.rectTransform);

            var titleTexture = Resources.Load<Texture2D>("Story/Art/TitleArt");
            if (titleTexture != null)
            {
                var slot = UiFactory.Rect("TitleArtworkSlot", container);
                Place(slot, .085f, .28f, .53f, .82f);
                var title = UiFactory.Rect("TitleArtwork", slot).gameObject.AddComponent<RawImage>();
                title.texture = titleTexture;
                title.raycastTarget = false;
                var fitter = title.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = (float)titleTexture.width / titleTexture.height;
            }

            Menu(container, "NewGame", "새로 하기", .70f, Green, Paper, () =>
            {
                if (state.HasSave) { confirmNew = true; shell.RenderStack(); }
                else shell.StartNewGame();
            });
            var resume = Menu(container, "Continue", "이어 하기", .59f, state.HasSave ? Paper : Muted, Ink, shell.ContinueGame);
            resume.interactable = state.HasSave;
            Menu(container, "Load", "불러오기", .48f, Paper, Ink, () => shell.OpenSaveLoad(SaveLoadMode.Load));
            Menu(container, "Settings", "환경 설정", .37f, Paper, Ink, () => { settings = true; shell.RenderStack(); });
            Menu(container, "Exit", "종료", .26f, Paper, Ink, Application.Quit);

            if (settings) BuildSettings(container, shell);
            if (confirmNew)
            {
                var dialog = Dialog(container, "새로 하기", .24f, .76f);
                var text = UiFactory.Label(dialog, "Prompt", "새로 시작하면 이전 진행 기록이 지워집니다.",
                    30, Ink, TextAnchor.MiddleCenter);
                Place(text.rectTransform, .08f, .39f, .92f, .66f);
                ActionButton(dialog, "Cancel", "취소", .10f, .47f, false, () => { confirmNew = false; shell.RenderStack(); });
                ActionButton(dialog, "Confirm", "새로 하기", .53f, .90f, true, () => { confirmNew = false; shell.StartNewGame(); });
            }
        }

        void BuildSettings(RectTransform container, PhoneShell shell)
        {
            var dialog = Dialog(container, "환경 설정", .13f, .87f);
            var state = shell.State;
            Volume(dialog, "마스터", .70f, state.MasterVolume, v => { state.MasterVolume = v; shell.StorySound.SetLevels(state); });
            Volume(dialog, "BGM", .59f, state.MusicVolume, v => { state.MusicVolume = v; shell.StorySound.SetLevels(state); });
            Volume(dialog, "SFX", .48f, state.EffectsVolume, v => { state.EffectsVolume = v; shell.StorySound.SetLevels(state); });

            var modeLabel = UiFactory.Label(dialog, "ModeLabel", "화면 모드", 27, Ink);
            Place(modeLabel.rectTransform, .10f, .29f, .40f, .39f);
            var mode = UiFactory.Button(dialog, "DisplayMode", Screen.fullScreen ? "■  전체 화면" : "□  창 모드",
                25, Paper, Ink, null, 3);
            Place((RectTransform)mode.transform, .44f, .29f, .89f, .39f);
            var modeText = mode.GetComponentInChildren<Text>();
            bool fullScreen = Screen.fullScreen;
            mode.onClick.AddListener(() =>
            {
                fullScreen = !fullScreen;
                if (fullScreen)
                {
                    var native = Screen.currentResolution;
                    Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
                }
                else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                modeText.text = fullScreen ? "■  전체 화면" : "□  창 모드";
            });

            var speedLabel = UiFactory.Label(dialog, "TextSpeedLabel", "글자 속도", 27, Ink);
            Place(speedLabel.rectTransform, .10f, .175f, .40f, .265f);
            var speed = UiFactory.Button(dialog, "TextSpeed", state.TextSpeedName, 25, Paper, Ink, null, 3);
            Place((RectTransform)speed.transform, .44f, .175f, .89f, .265f);
            var speedText = speed.GetComponentInChildren<Text>();
            speed.onClick.AddListener(() =>
            {
                state.TextSpeed = (state.TextSpeed + 1) % PhoneState.TextSpeedNames.Length;
                speedText.text = state.TextSpeedName;
            });

            ActionButton(dialog, "Defaults", "기본값 복원", .10f, .47f, false, () =>
            {
                state.MasterVolume = 1;
                state.MusicVolume = .36f;
                state.EffectsVolume = .58f;
                state.TextSpeed = 1;
                shell.StorySound.SetLevels(state);
                shell.RenderStack();
            });
            ActionButton(dialog, "Done", "설정 완료", .53f, .90f, true, () =>
            {
                shell.SaveOptions();
                settings = false;
                shell.RenderStack();
            });
        }

        static void Volume(RectTransform parent, string name, float y, float initial, Action<float> changed)
        {
            var label = UiFactory.Label(parent, name, name, 27, Ink);
            Place(label.rectTransform, .10f, y, .33f, y + .084f);
            var value = UiFactory.Label(parent, name + "Value", "", 25, Ink, TextAnchor.MiddleRight);
            Place(value.rectTransform, .75f, y, .90f, y + .084f);
            var rect = UiFactory.Rect(name + "Slider", parent);
            Place(rect, .36f, y, .77f, y + .084f);
            var slider = rect.gameObject.AddComponent<Slider>();
            var track = UiFactory.Panel(rect, "Track", Muted);
            Place(track.rectTransform, 0, .44f, 1, .56f);
            var fillArea = UiFactory.Rect("FillArea", rect);
            Place(fillArea, 0, .44f, 1, .56f);
            var fill = UiFactory.Panel(fillArea, "Fill", Green);
            UiFactory.Stretch(fill.rectTransform);
            var handles = UiFactory.Rect("HandleArea", rect);
            Place(handles, 0, .5f, 1, .5f);
            handles.offsetMin = new Vector2(10, -18);
            handles.offsetMax = new Vector2(-10, 18);
            var handle = UiFactory.Panel(handles, "Handle", Green);
            handle.rectTransform.sizeDelta = new Vector2(26, 0);
            handle.raycastTarget = true;
            track.raycastTarget = true;
            slider.targetGraphic = handle;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.SetValueWithoutNotify(initial);
            value.text = Mathf.RoundToInt(initial * 100) + "%";
            slider.onValueChanged.AddListener(v =>
            {
                value.text = Mathf.RoundToInt(v * 100) + "%";
                changed(v);
            });
        }

        static RectTransform Dialog(RectTransform container, string heading, float bottom, float top)
        {
            var dim = UiFactory.Panel(container, "ModalOverlay", new Color(.16f, .12f, .09f, .38f));
            dim.raycastTarget = true;
            UiFactory.Stretch(dim.rectTransform);
            var box = UiFactory.Panel(dim.transform, "Dialog", Paper);
            Place(box.rectTransform, .305f, bottom, .695f, top);
            var label = UiFactory.Label(box.transform, "Heading", heading, 42, Ink,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(label.rectTransform, .10f, .81f, .90f, .96f);
            return box.rectTransform;
        }

        static Button Menu(RectTransform parent, string name, string label, float y, Color bg, Color fg, UnityAction action)
        {
            var button = UiFactory.Button(parent, name, label, 33, bg, fg, action, 3);
            Place((RectTransform)button.transform, .625f, y, .885f, y + .096f);
            return button;
        }

        static void ActionButton(RectTransform parent, string name, string text, float left, float right, bool primary, UnityAction action)
        {
            var button = UiFactory.Button(parent, name, text, 29, primary ? Green : Cream, primary ? Paper : Ink, action, 3);
            Place((RectTransform)button.transform, left, .055f, right, .155f);
        }

        static void Place(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
