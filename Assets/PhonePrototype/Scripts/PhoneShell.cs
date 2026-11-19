using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>
    /// 게임 내 스마트폰 UI의 셸. 캔버스·폰 프레임·상태바·앱 전환을 담당한다.
    /// </summary>
    public class PhoneShell : MonoBehaviour
    {
        // 기준 해상도(1080x1920 세로)
        const float RefW = 1080f;
        const float RefH = 1920f;
        const float PhoneW = 860f;
        const float PhoneH = 1780f;
        const float FrameInset = 16f;
        const float StatusBarH = 92f;
        const float BottomBarH = 104f;

        public PhoneDatabase Database { get; private set; }
        public StoryLibrary Stories { get; private set; }
        public PhoneState State { get; private set; }

        RectTransform _content;
        RectTransform _storyContent;
        Canvas _phoneCanvas;
        Canvas _storyCanvas;
        CanvasGroup _phoneTransition;
        CanvasGroup _storyTransition;
        CanvasGroup _activeTransition;
        float _transitionTime;
        SuikaGame _miniGame;
        const float TransitionDuration = .18f;
        public StoryAudio StorySound { get; private set; }
        public LiquidGlassBackdrop GlassBackdrop { get; private set; }
        Text _clock;
        Text _statusMoney;
        Text _toast;
        CanvasGroup _toastGroup;
        float _toastTimer;
        float _clockTimer;

        readonly List<IPhoneApp> _stack = new List<IPhoneApp>();
        HomeApp _home;
        Button _homeButton;
        AffinityIsland _phoneIsland;

        void Awake()
        {
            Initialize();
        }

        /// <summary>데이터 로드 + UI 구축. (진단 스크립트에서도 호출 가능)</summary>
        public void Initialize()
        {
            if (Database != null) return;
            Database = PhoneDatabaseLoader.Load();
            State = new PhoneState(Database);
            State.Restore(Database);
            Stories = StoryLibrary.Load();
            _home = new HomeApp();
            StorySound = gameObject.AddComponent<StoryAudio>();
            StorySound.SetLevels(State);
            GlassBackdrop = gameObject.AddComponent<LiquidGlassBackdrop>();
            BuildChrome();
            BuildStoryCanvas();
            if (Application.isPlaying) _stack.Add(new TitleApp());
            RenderStack();
        }

        void Update()
        {
            if (_activeTransition != null)
            {
                _transitionTime += Time.unscaledDeltaTime;
                _activeTransition.alpha = Mathf.SmoothStep(0, 1, _transitionTime / TransitionDuration);
                if (_transitionTime >= TransitionDuration) _activeTransition = null;
            }
            _clockTimer -= Time.unscaledDeltaTime;
            if (_clockTimer <= 0f && _clock != null)
            {
                _clockTimer = 10f;
                _clock.text = DateTime.Now.ToString("HH:mm");
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastGroup != null)
                    _toastGroup.alpha = Mathf.Clamp01(_toastTimer * 3f) * Mathf.Clamp01((_toastTimer + 0.2f) * 5f);
            }
        }

        // ---------------------------------------------------------------- build

        void BuildChrome()
        {
            var canvasGo = new GameObject("PhoneCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = _phoneCanvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefW, RefH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var root = (RectTransform)canvasGo.transform;
            _phoneTransition = canvasGo.AddComponent<CanvasGroup>();

            // 어두운 배경
            var backdrop = UiFactory.Panel(root, "Backdrop", PhoneTheme.Backdrop);
            GlassBackdropSource.Mark(backdrop);
            UiFactory.Stretch((RectTransform)backdrop.transform);

            // 폰 바디
            var body = UiFactory.Panel(root, "PhoneBody", PhoneTheme.PhoneBody, true, 64);
            GlassBackdropSource.Mark(body);
            body.sprite = UiSprites.SlicedRounded(104);
            var rim = UiFactory.Panel(body.transform, "Rim", PhoneTheme.PhoneEdge, true, 98);
            GlassBackdropSource.Mark(rim);
            UiFactory.Stretch(rim.rectTransform, 5, 5, 5, 5);
            var bodyRt = (RectTransform)body.transform;
            bodyRt.anchorMin = bodyRt.anchorMax = bodyRt.pivot = new Vector2(0.5f, 0.5f);
            bodyRt.sizeDelta = new Vector2(PhoneW, PhoneH);
            body.raycastTarget = true;

            // 스크린
            var screen = UiFactory.Panel(bodyRt, "Screen", PhoneTheme.Screen, true, 48);
            GlassBackdropSource.Mark(screen);
            screen.sprite = UiSprites.SlicedRounded(86);
            screen.gameObject.AddComponent<Mask>();
            UiFactory.Stretch((RectTransform)screen.transform, FrameInset, FrameInset, FrameInset, FrameInset);

            var screenRt = (RectTransform)screen.transform;

            LiquidGlass.Wallpaper(screenRt);
            BuildStatusBar(screenRt);
            BuildBottomBar(screenRt);

            // 앱이 그려질 영역
            _content = UiFactory.Rect("Content", screenRt);
            UiFactory.Stretch(_content, 0f, StatusBarH, 0f, BottomBarH);

            BuildToast(screenRt);
            _phoneIsland = AffinityIsland.Create(screenRt, this);
        }

        void BuildStoryCanvas()
        {
            var go = new GameObject("StoryCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            _storyCanvas = go.GetComponent<Canvas>();
            _storyTransition = go.AddComponent<CanvasGroup>();
            _storyCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _storyCanvas.sortingOrder = 100;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var root = UiFactory.Panel(go.transform, "StoryBackdrop", PhoneTheme.Backdrop);
            GlassBackdropSource.Mark(root);
            UiFactory.Stretch((RectTransform)root.transform);
            _storyContent = UiFactory.Rect("StoryContent", root.transform);
            var fitter = _storyContent.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 16f / 9f;
        }

        void BuildStatusBar(RectTransform screenRt)
        {
            var bar = UiFactory.Panel(screenRt, "StatusBar", Color.clear);
            var barRt = (RectTransform)bar.transform;
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.sizeDelta = new Vector2(0f, StatusBarH);
            barRt.anchoredPosition = Vector2.zero;

            _clock = UiFactory.Label(barRt, "Clock", DateTime.Now.ToString("HH:mm"), 30, PhoneTheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            var clockRt = (RectTransform)_clock.transform;
            clockRt.anchorMin = new Vector2(0f, 0f);
            clockRt.anchorMax = new Vector2(0.6f, 1f);
            clockRt.offsetMin = new Vector2(42f, 0f);
            clockRt.offsetMax = Vector2.zero;

            _statusMoney = UiFactory.Label(barRt, "Money", "0원", 24, PhoneTheme.TextPrimary, TextAnchor.MiddleRight, FontStyle.Bold);
            var mRt = (RectTransform)_statusMoney.transform;
            mRt.anchorMin = new Vector2(0.6f, 0f);
            mRt.anchorMax = new Vector2(1f, 1f);
            mRt.offsetMin = Vector2.zero;
            mRt.offsetMax = new Vector2(-42f, 0f);

            RefreshStatus();
        }

        void BuildBottomBar(RectTransform screenRt)
        {
            var bar = UiFactory.Panel(screenRt, "BottomBar", Color.clear);
            var barRt = (RectTransform)bar.transform;
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(1f, 0f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.sizeDelta = new Vector2(0f, BottomBarH);
            barRt.anchoredPosition = Vector2.zero;

            // 홈 제스처 인디케이터(MIUI 스타일 얇은 바)
            var pill = UiFactory.Panel(barRt, "HomeIndicator", PhoneTheme.TextPrimary, true, 7);
            var pillRt = (RectTransform)pill.transform;
            pillRt.anchorMin = pillRt.anchorMax = new Vector2(0.5f, 0.5f);
            pillRt.pivot = new Vector2(0.5f, 0.5f);
            pillRt.sizeDelta = new Vector2(180f, 8f);
            pillRt.anchoredPosition = new Vector2(0, -22);

            // 하단 영역 전체를 홈으로 가는 히트 영역으로 사용
            var home = UiFactory.Button(barRt, "HomeHit", "홈", 25, Color.clear,
                PhoneTheme.Accent, PushHome, UiCorners.Control);
            var homeRt = (RectTransform)home.transform;
            homeRt.sizeDelta = new Vector2(186, 60);
            homeRt.anchoredPosition = new Vector2(0, 16);
            _homeButton = home;
        }

        void BuildToast(RectTransform screenRt)
        {
            var holder = UiFactory.Rect("Toast", screenRt);
            holder.anchorMin = new Vector2(0.5f, 0f);
            holder.anchorMax = new Vector2(0.5f, 0f);
            holder.pivot = new Vector2(0.5f, 0f);
            holder.sizeDelta = new Vector2(660f, 84f);
            holder.anchoredPosition = new Vector2(0f, BottomBarH + 30f);

            _toastGroup = holder.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;

            var bg = UiFactory.Panel(holder, "ToastBg", PhoneTheme.ToastBg, true, 30);
            UiFactory.Stretch((RectTransform)bg.transform);

            _toast = UiFactory.Label(holder, "ToastText", "", 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch((RectTransform)_toast.transform, 20, 0, 20, 0);
        }

        // -------------------------------------------------------------- navigation

        public void RenderStack()
        {
            if (_phoneIsland != null) _phoneIsland.SetExpanded(false, true);
            IPhoneApp app = _stack.Count > 0 ? _stack[_stack.Count - 1] : (IPhoneApp)_home;
            bool isStory = app is TitleApp || app is StoryApp storyApp && !storyApp.UsesPhone(this);
            if (Application.isPlaying && _storyCanvas.gameObject.activeSelf != isStory && app is StoryApp)
            {
                _activeTransition = isStory ? _storyTransition : _phoneTransition;
                _transitionTime = 0f;
                _activeTransition.alpha = 0f;
            }
            else
            {
                _activeTransition = null;
                _phoneTransition.alpha = _storyTransition.alpha = 1f;
            }
            _phoneCanvas.gameObject.SetActive(!isStory);
            _storyCanvas.gameObject.SetActive(isStory);
            UiFactory.Clear(_storyContent);
            if (isStory)
            {
                app.Build(_storyContent, this);
                if (app is StoryApp) AffinityIsland.Create(_storyContent, this);
                GlassBackdrop.Invalidate(_storyCanvas);
                return;
            }

            if (!(app is StoryApp)) StorySound.SetMusic(null, false);
            UiFactory.Clear(_content);
            if (_homeButton != null) _homeButton.gameObject.SetActive(_stack.Count > 0);
            app.Build(_content, this);
            _clock.enabled = _statusMoney.enabled = !(app is HomeApp);
            GlassBackdrop.Invalidate(_phoneCanvas);
            RefreshStatus();
        }

        public void PlaySound(string cue, bool notification = false) =>
            StorySound.PlayEffect(cue, State.Sound && (!notification || State.Notifications));

        public void OpenPhoneApp(IPhoneApp app)
        {
            PlaySound("Interface");
            OpenApp(app);
        }

        public void OpenApp(IPhoneApp app)
        {
            _stack.Add(app);
            RenderStack();
        }

        public void Back()
        {
            if (_stack.Count > 0) _stack.RemoveAt(_stack.Count - 1);
            RenderStack();
        }

        public void PushHome()
        {
            _stack.Clear();
            RenderStack();
        }

        public void StartNewGame()
        {
            var options = State;
            Database = PhoneDatabaseLoader.Load();
            State = new PhoneState(Database)
            {
                Sound = options.Sound,
                Vibration = options.Vibration,
                Notifications = options.Notifications,
                AlternateTitleMusic = options.AlternateTitleMusic,
                MasterVolume = options.MasterVolume,
                MusicVolume = options.MusicVolume,
                EffectsVolume = options.EffectsVolume
            };
            SaveProgress();
            PushHome();
        }

        public void RefreshStatus()
        {
            if (_statusMoney != null) _statusMoney.text = PhoneFormat.Money(State.Money);
        }

        public void Toast(string message)
        {
            if (_toast == null) return;
            _toast.text = message;
            _toastTimer = 1.8f;
            if (_toastGroup != null) _toastGroup.alpha = 1f;
        }

        /// <summary>이스터에그: 수박게임 오버레이를 띄운다.</summary>
        public void SaveProgress() => State.Save(Database);
        public void SaveOptions() => State.Save(Database, startGame: false);

        void OnApplicationPause(bool paused) { if (paused && State?.HasSave == true) SaveProgress(); }
        void OnApplicationQuit() { if (State?.HasSave == true) SaveProgress(); }

        public void OpenSuika()
        {
            if (_miniGame != null) return;
            PlaySound("Interface");
            _miniGame = SuikaGame.Create();
        }

        // -------------------------------------------------------------- helpers

        /// <summary>앱 화면의 공통 헤더(뒤로가기 + 제목)를 만들고, 본문 영역을 돌려준다.</summary>
        public RectTransform CreateAppScreen(RectTransform container, string title, bool showBack, out RectTransform body)
        {
            const float headerH = 124f;

            var header = UiFactory.GlassPanel(container, "Header", PhoneTheme.ScreenAlt, true, UiCorners.Card);
            var headerRt = (RectTransform)header.transform;
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.sizeDelta = new Vector2(-48f, headerH - 16);
            headerRt.anchoredPosition = new Vector2(0, -8);

            if (showBack)
            {
                var back = UiFactory.Button(headerRt, "Back", "‹", 46, Color.clear, PhoneTheme.Accent, Back, UiCorners.Control);
                var backRt = (RectTransform)back.transform;
                backRt.anchorMin = new Vector2(0f, 0.5f);
                backRt.anchorMax = new Vector2(0f, 0.5f);
                backRt.pivot = new Vector2(0f, 0.5f);
                backRt.sizeDelta = new Vector2(72f, 72f);
                backRt.anchoredPosition = new Vector2(36f, 0f);
            }

            var titleText = UiFactory.Label(headerRt, "Title", title, 46, PhoneTheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Stretch((RectTransform)titleText.transform, showBack ? 130 : 36, 0, 36, 0);

            body = UiFactory.Rect("Body", container);
            UiFactory.Stretch(body, 0f, headerH, 0f, 0f);
            return headerRt;
        }
    }
}
