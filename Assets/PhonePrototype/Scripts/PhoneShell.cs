using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>
    /// 게임 내 스마트폰 UI의 셸. 캔버스·폰 프레임·상태바·앱 전환을 담당한다.
    ///
    /// 화면은 두 층으로 나뉜다.
    ///  - 스토리 캔버스(16:9): 타이틀과 데이트 장면.
    ///  - 휴대폰 캔버스: 그 위에 놓이는 폰. 세 가지 상태를 가진다.
    ///      Hidden  : 폰 없음. 장면만 보인다.
    ///      Overlay : 장면 위로 폰을 들어 올린 상태. 대화(문자)가 필요하거나 플레이어가 직접 폰을 꺼냈을 때.
    ///      Full    : 진행 중인 장면이 없을 때(홈·데이트 약속 잡기 등) 폰만 보이는 상태.
    /// Hidden ↔ Overlay 전환은 폰을 아래에서 올리고 내리는 애니메이션으로 처리한다.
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

        const float TransitionDuration = .18f;
        const float RaiseDuration = .46f;
        const float LowerDuration = .32f;
        const float DimDuration = .30f;
        const float OverlayDim = .62f;

        enum PhoneMode { Hidden, Overlay, Full }

        public PhoneDatabase Database { get; private set; }
        public StoryLibrary Stories { get; private set; }
        public PhoneState State { get; private set; }

        RectTransform _content;
        RectTransform _storyContent;
        Canvas _phoneCanvas;
        Canvas _storyCanvas;
        CanvasGroup _phoneTransition;
        CanvasGroup _storyTransition;
        RectTransform _phoneRoot;
        RectTransform _phoneBody;
        Image _phoneBackdrop;
        GameObject _lowerButton;
        SuikaGame _miniGame;
        SaveLoadWindow _saveWindow;
        public StoryAudio StorySound { get; private set; }
        public LiquidGlassBackdrop GlassBackdrop { get; private set; }
        Text _clock;
        Text _statusMoney;
        Text _toast;
        CanvasGroup _toastGroup;
        float _toastTimer;
        float _clockTimer;

        // 폰 애니메이션 상태 (0..1)
        PhoneMode _mode = PhoneMode.Hidden;
        float _slide, _slideTarget;   // 0 = 화면 아래, 1 = 제자리
        float _dim, _dimTarget;       // 배경 어둡기(= Backdrop 알파)
        float _fade = 1, _fadeTarget = 1; // 폰 캔버스 전체 알파 (Full 전환용 크로스페이드)
        float _storyFade = 1;
        bool _raising;
        bool _lowerWanted;

        readonly List<IPhoneApp> _stack = new List<IPhoneApp>();
        HomeApp _home;
        Button _homeButton;
        AffinityIsland _phoneIsland;

        /// <summary>장면 대사 자동 진행. 선택지·문자 대화·로그 창에서는 멈춘다.</summary>
        public bool AutoPlay { get; set; }
        /// <summary>이미 읽은 대사 스킵. 처음 보는 대사나 선택지에서 저절로 꺼진다.</summary>
        public bool SkipRead { get; set; }

        /// <summary>폰이 장면 위에 올라와 있는지(애니메이션 포함).</summary>
        public bool PhoneRaised => _mode == PhoneMode.Overlay;
        public bool PhoneVisible => _phoneCanvas != null && _phoneCanvas.gameObject.activeSelf;
        IPhoneApp TopApp => _stack.Count > 0 ? _stack[_stack.Count - 1] : _home;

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
            AnimatePhone(Time.unscaledDeltaTime);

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
            // 스토리 캔버스(100) 위에 폰이 겹쳐 올라온다.
            canvas.sortingOrder = 110;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefW, RefH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var root = _phoneRoot = (RectTransform)canvasGo.transform;
            _phoneTransition = canvasGo.AddComponent<CanvasGroup>();

            // 배경: Full에서는 불투명, Overlay에서는 장면을 어둡게 덮는 반투명 막. 누르면 폰을 내려놓는다.
            var backdrop = _phoneBackdrop = UiFactory.Panel(root, "Backdrop", PhoneTheme.Backdrop);
            GlassBackdropSource.Mark(backdrop);
            UiFactory.Stretch((RectTransform)backdrop.transform);
            backdrop.raycastTarget = true;
            var backdropButton = backdrop.gameObject.AddComponent<Button>();
            backdropButton.transition = Selectable.Transition.None;
            backdropButton.targetGraphic = backdrop;
            backdropButton.onClick.AddListener(() => { if (CanLowerPhone()) LowerPhone(); });

            // 폰 바디
            var body = UiFactory.Panel(root, "PhoneBody", PhoneTheme.PhoneBody, true, 64);
            GlassBackdropSource.Mark(body);
            body.sprite = UiSprites.SlicedRounded(104);
            var rim = UiFactory.Panel(body.transform, "Rim", PhoneTheme.PhoneEdge, true, 98);
            GlassBackdropSource.Mark(rim);
            UiFactory.Stretch(rim.rectTransform, 5, 5, 5, 5);
            var bodyRt = _phoneBody = (RectTransform)body.transform;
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

            // 폰 오른쪽 아래, 폰과 함께 움직이는 '내려놓기' 버튼 (플레이어가 직접 꺼낸 경우에만 표시)
            var lower = UiFactory.Button(bodyRt, "LowerPhone", "↓  내려놓기", 30, PhoneTheme.ScreenAlt,
                PhoneTheme.TextPrimary, LowerPhone, UiCorners.Control);
            var lowerRt = (RectTransform)lower.transform;
            lowerRt.anchorMin = lowerRt.anchorMax = new Vector2(1f, 0f);
            lowerRt.pivot = new Vector2(0f, 0f);
            lowerRt.sizeDelta = new Vector2(236f, 96f);
            lowerRt.anchoredPosition = new Vector2(36f, 48f);
            _lowerButton = lower.gameObject;
            _lowerButton.SetActive(false);

            canvasGo.SetActive(false);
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
            go.SetActive(false);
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
                PhoneTheme.Accent, HomePressed, UiCorners.Control);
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

        int StoryIndex()
        {
            for (int i = _stack.Count - 1; i >= 0; i--)
                if (_stack[i] is StoryApp) return i;
            return -1;
        }

        public void RenderStack()
        {
            if (_phoneIsland != null) _phoneIsland.SetExpanded(false, true);
            var top = TopApp;
            int storyIndex = StoryIndex();
            var story = storyIndex >= 0 ? (StoryApp)_stack[storyIndex] : null;

            // 1) 이번 화면의 모드 결정
            PhoneMode mode;
            IPhoneApp phoneApp = null;
            bool conversation = false;
            if (top is TitleApp) mode = PhoneMode.Hidden;
            else if (top is StoryApp topStory)
            {
                conversation = topStory.UsesPhone(this);
                mode = conversation ? PhoneMode.Overlay : PhoneMode.Hidden;
                if (conversation) phoneApp = topStory;
            }
            else if (story != null) { mode = PhoneMode.Overlay; phoneApp = top; }
            else { mode = PhoneMode.Full; phoneApp = top; }

            // 2) 장면(스토리 캔버스)
            bool storyWasActive = _storyCanvas.gameObject.activeSelf;
            if (mode != PhoneMode.Full)
            {
                _storyCanvas.gameObject.SetActive(true);
                UiFactory.Clear(_storyContent);
                if (top is TitleApp) top.Build(_storyContent, this);
                else if (mode == PhoneMode.Hidden) story.Build(_storyContent, this);
                else story.BuildScene(_storyContent, this, interactive: false);
                if (!(top is TitleApp) && mode == PhoneMode.Hidden) AffinityIsland.Create(_storyContent, this);
                if (!storyWasActive && _mode != PhoneMode.Full && Application.isPlaying)
                    _storyFade = 0f;
            }
            if (story == null && !(top is TitleApp)) StorySound.SetMusic(null, false);
            if (story == null || top is TitleApp) StorySound.StopVoice();

            // 3) 휴대폰 화면 내용 (내려가는 중에는 기존 화면을 그대로 둔다)
            bool phoneWasVisible = PhoneVisible;
            if (phoneApp != null)
            {
                _phoneCanvas.gameObject.SetActive(true);
                UiFactory.Clear(_content);
                if (_homeButton != null)
                    _homeButton.gameObject.SetActive(mode == PhoneMode.Full ? _stack.Count > 0 : !conversation);
                phoneApp.Build(_content, this);
                _clock.enabled = _statusMoney.enabled = !(phoneApp is HomeApp);
                RefreshStatus();
            }
            _lowerWanted = mode == PhoneMode.Overlay && !conversation;

            // 4) 전환 애니메이션 목표값
            SetMode(mode, phoneWasVisible);
            GlassBackdrop.Invalidate(mode == PhoneMode.Hidden ? _storyCanvas : _phoneCanvas);
        }

        void SetMode(PhoneMode mode, bool phoneWasVisible)
        {
            var previous = _mode;
            _mode = mode;
            switch (mode)
            {
                case PhoneMode.Overlay:
                    // 완전히 숨어 있던 폰은 화면 아래에서 출발한다. 내려가던 중이면 그 자리에서 다시 올라온다.
                    if (!phoneWasVisible) { _slide = 0f; _dim = 0f; }
                    _fade = 1f;
                    _raising = previous != PhoneMode.Overlay;
                    _slideTarget = 1f; _dimTarget = OverlayDim; _fadeTarget = 1f;
                    break;
                case PhoneMode.Full:
                    if (!phoneWasVisible) { _fade = Application.isPlaying ? 0f : 1f; _slide = 1f; _dim = 1f; }
                    _raising = false;
                    _slideTarget = 1f; _dimTarget = 1f; _fadeTarget = 1f;
                    break;
                default:
                    // Overlay에서는 아래로 내려가고, Full에서는 페이드아웃한다.
                    _raising = false;
                    if (previous == PhoneMode.Overlay) { _slideTarget = 0f; _dimTarget = 0f; _fadeTarget = 1f; }
                    else { _fadeTarget = 0f; _slideTarget = _slide; _dimTarget = _dim; }
                    break;
            }
            if (!Application.isPlaying) { _slide = _slideTarget; _dim = _dimTarget; _fade = _fadeTarget; _storyFade = 1f; }
            AnimatePhone(0f);
        }

        void AnimatePhone(float dt)
        {
            if (_phoneBody == null) return;
            bool moving = !Mathf.Approximately(_slide, _slideTarget);
            _slide = Mathf.MoveTowards(_slide, _slideTarget, dt / (_raising ? RaiseDuration : LowerDuration));
            _dim = Mathf.MoveTowards(_dim, _dimTarget, dt / DimDuration);
            _fade = Mathf.MoveTowards(_fade, _fadeTarget, dt / TransitionDuration);
            _storyFade = Mathf.MoveTowards(_storyFade, 1f, dt / TransitionDuration);

            float hidden = -(Mathf.Max(_phoneRoot.rect.height, RefH) * .5f + PhoneH * .5f + 60f);
            float eased = _raising ? EaseOutBack(_slide) : EaseOutCubic(_slide);
            _phoneBody.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(hidden, 0f, eased));
            var c = PhoneTheme.Backdrop;
            _phoneBackdrop.color = new Color(c.r, c.g, c.b, _dim);
            _phoneTransition.alpha = _fade;
            _storyTransition.alpha = _storyFade;
            if (moving && GlassBackdrop != null) GlassBackdrop.Invalidate();

            // '내려놓기' 버튼은 폰 옆 여백에 놓이므로, 세로로 좁은 창처럼 자리가 없으면 숨긴다(바깥 누르기로 대신 내려놓는다).
            bool fits = _phoneRoot.rect.width >= PhoneW + 2f * 300f;
            if (_lowerButton.activeSelf != (_lowerWanted && fits)) _lowerButton.SetActive(_lowerWanted && fits);

            // 다 내려갔거나 사라진 폰은 비활성화한다.
            if (_mode == PhoneMode.Hidden && _phoneCanvas.gameObject.activeSelf && (_slide <= 0f || _fade <= 0f))
            {
                _phoneCanvas.gameObject.SetActive(false);
                _lowerWanted = false;
                _lowerButton.SetActive(false);
            }
            // 폰이 화면을 완전히 덮으면 뒤의 장면을 정리한다.
            if (_mode == PhoneMode.Full && _storyCanvas.gameObject.activeSelf && _fade >= 1f && _dim >= 1f && _slide >= 1f)
            {
                _storyCanvas.gameObject.SetActive(false);
                UiFactory.Clear(_storyContent);
            }
        }

        static float EaseOutCubic(float t) { t = 1f - t; return 1f - t * t * t; }

        static float EaseOutBack(float t)
        {
            const float c1 = 1.05f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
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

        /// <summary>장면을 보던 중 플레이어가 직접 폰을 꺼낸다.</summary>
        public void RaisePhone()
        {
            if (!(TopApp is StoryApp story) || story.UsesPhone(this)) return;
            PlaySound("Interface");
            _stack.Add(new HomeApp());
            RenderStack();
        }

        bool CanLowerPhone() => _mode == PhoneMode.Overlay && !(TopApp is StoryApp) && StoryIndex() >= 0;

        /// <summary>직접 꺼낸 폰을 내려놓고 장면으로 돌아간다.</summary>
        public void LowerPhone()
        {
            if (!CanLowerPhone()) return;
            int storyIndex = StoryIndex();
            _stack.RemoveRange(storyIndex + 1, _stack.Count - storyIndex - 1);
            PlaySound("Interface");
            RenderStack();
        }

        /// <summary>폰 하단 홈 버튼. 장면 위에 폰을 꺼낸 상태에서는 장면을 지우지 않고 폰 홈으로만 이동한다.</summary>
        void HomePressed()
        {
            int storyIndex = StoryIndex();
            if (storyIndex >= 0 && !(TopApp is StoryApp))
            {
                if (TopApp is HomeApp) { LowerPhone(); return; }
                _stack.RemoveRange(storyIndex + 1, _stack.Count - storyIndex - 1);
                _stack.Add(new HomeApp());
                PlaySound("Interface");
                RenderStack();
                return;
            }
            PushHome();
        }

        public void StartNewGame()
        {
            var options = State;
            Database = PhoneDatabaseLoader.Load();
            State = new PhoneState(Database);
            CopyOptions(options, State);
            _stack.Clear();
            SaveProgress();
            RenderStack();
        }

        /// <summary>자동 저장 위치에서 이어 한다. 진행 중이던 장면이 있으면 그 장면으로 바로 돌아간다.</summary>
        public void ContinueGame()
        {
            _stack.Clear();
            var activity = State.ResumeActivity;
            var progress = string.IsNullOrEmpty(activity) ? null : State.Stories.Find(s => s.activityId == activity);
            if (progress != null && !progress.completed && Stories.Find(activity) != null)
                _stack.Add(new StoryApp(activity));
            RenderStack();
        }

        static void CopyOptions(PhoneState from, PhoneState to)
        {
            to.Sound = from.Sound;
            to.Vibration = from.Vibration;
            to.Notifications = from.Notifications;
            to.AlternateTitleMusic = from.AlternateTitleMusic;
            to.MasterVolume = from.MasterVolume;
            to.MusicVolume = from.MusicVolume;
            to.EffectsVolume = from.EffectsVolume;
            to.TextSpeed = from.TextSpeed;
            from.ShareReadLines(to);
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

        // -------------------------------------------------------------- save / load

        /// <summary>저장 직전에 현재 위치(진행 중인 장면, 장소, 요약)를 상태에 기록한다.</summary>
        void CaptureResume()
        {
            if (TopApp is TitleApp) return;   // 타이틀에서는 마지막 진행 위치를 유지한다.
            int storyIndex = StoryIndex();
            if (storyIndex >= 0)
            {
                var app = (StoryApp)_stack[storyIndex];
                var story = Stories.Find(app.ActivityId);
                var progress = State.Stories.Find(s => s.activityId == app.ActivityId);
                if (story != null && progress != null && !progress.completed)
                {
                    var location = StoryApp.LocationOf(story, progress);
                    State.ResumeActivity = app.ActivityId;
                    State.ResumeLocation = location;
                    State.ResumeSummary = story.title + "  ·  " + location;
                    return;
                }
            }
            State.ResumeActivity = "";
            State.ResumeLocation = "";
            State.ResumeSummary = "휴대폰 · " + (TopApp?.Title ?? "홈");
        }

        public void SaveProgress()
        {
            CaptureResume();
            State.Save(Database);
        }

        public void SaveOptions()
        {
            CaptureResume();
            State.Save(Database, startGame: false);
        }

        public bool SaveToSlot(int slot)
        {
            CaptureResume();
            return State.SaveSlot(Database, slot);
        }

        /// <summary>슬롯(0 = 자동 저장)을 불러와 저장 당시 장면으로 돌아간다. 환경 설정은 유지한다.</summary>
        public bool LoadSlot(int slot)
        {
            var database = PhoneDatabaseLoader.Load();
            var loaded = new PhoneState(database);
            if (!loaded.LoadSlot(database, slot)) return false;
            CopyOptions(State, loaded);
            Database = database;
            State = loaded;
            StorySound.SetLevels(State);
            ContinueGame();
            SaveProgress();
            Toast("기록을 불러왔어요");
            return true;
        }

        /// <summary>저장/불러오기 창을 연다. 타이틀 화면에서는 불러오기만 가능하다.</summary>
        public void OpenSaveLoad(SaveLoadMode mode)
        {
            if (_saveWindow != null) return;
            PlaySound("Interface");
            _saveWindow = SaveLoadWindow.Open(this, mode, allowSave: !(TopApp is TitleApp));
        }

        void OnApplicationPause(bool paused) { if (paused && State?.HasSave == true) SaveProgress(); }
        void OnApplicationQuit() { if (State?.HasSave == true) SaveProgress(); }

        /// <summary>이스터에그: 수박게임 오버레이를 띄운다.</summary>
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
