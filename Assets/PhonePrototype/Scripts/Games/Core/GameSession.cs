using System;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone.Games
{
    /// <summary>
    /// 실행 중인 TempleOS 게임 한 세션의 독립 컨테이너.
    /// - 전용 Overlay 캔버스(sortingOrder=300)에서 스마트폰 입력을 완전히 분리한다.
    /// - 게임 화면(RawImage + FilterMode.Point + AspectRatioFitter)에는 Liquid Glass/블러/그림자/그라디언트를 일절 적용하지 않는다.
    /// - 남는 여백에 터치 컨트롤 어댑터를 배치하며 PC 키보드 입력도 동시에 지원한다.
    /// </summary>
    public sealed class GameSession : MonoBehaviour
    {
        const float RefW = 1080f;
        const float RefH = 1920f;
        const float PhoneW = 860f;
        const float PhoneH = 1780f;

        ITempleGame _game;
        PhoneShell _shell;
        Action _onClosed;

        GameInputAdapter _input;
        TempleAudioAdapter _audio;
        Texture2D _frameTexture;
        RawImage _screenImage;
        bool _closed;
        RectTransform _pixelArea;
        Canvas _canvas;

        public ITempleGame Game => _game;
        public GameInputAdapter InputAdapter => _input;
        public TempleAudioAdapter AudioAdapter => _audio;

        public static GameSession Create(ITempleGame game, PhoneShell shell, Action onClosed)
        {
            var go = new GameObject("TempleGameSession_" + game.Id, typeof(GameSession));
            var session = go.GetComponent<GameSession>();
            session.Initialize(game, shell, onClosed);
            return session;
        }

        void Initialize(ITempleGame game, PhoneShell shell, Action onClosed)
        {
            _game = game;
            _shell = shell;
            _onClosed = onClosed;
            _input = new GameInputAdapter();
            _input.SkiMode = game.ControlProfile == GameControlProfile.Ski;
            _input.ResetAll();

            _audio = gameObject.AddComponent<TempleAudioAdapter>();
            SyncAudioSettings();

            _game.StartGame(_audio);
            _frameTexture = _game.Canvas.CreateTexture();

            BuildUi();
        }

        void SyncAudioSettings()
        {
            if (_audio == null || _shell == null || _shell.State == null) return;
            var s = _shell.State;
            _audio.Muted = !s.Sound;
            // PC 스피커 사각파는 청감 음량이 크므로 마스터*효과음 기반으로 적절한 상한 적용
            _audio.Volume = s.MasterVolume * Mathf.Max(s.MusicVolume, s.EffectsVolume) * 0.22f;
        }

        void BuildUi()
        {
            var canvasGo = new GameObject("GameSessionCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            var canvas = _canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            bool landscape = _game.ControlProfile == GameControlProfile.Ski;
            scaler.referenceResolution = landscape ? new Vector2(1920, 1080) : new Vector2(RefW, RefH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (landscape)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor = 1;
            }

            var root = (RectTransform)canvasGo.transform;

            // 스마트폰/외부 입력 완전 차단 오버레이
            var dim = UiFactory.Panel(root, "InputBlocker", new Color(0.06f, 0.05f, 0.05f, 0.92f));
            dim.raycastTarget = true;
            UiFactory.Stretch(dim.rectTransform);

            // 폰 내부 크기에 맞춘 게임 콘솔 컨테이너 (Liquid Glass 미사용)
            var shellBox = UiFactory.Panel(root, "PhoneGameContainer", new Color(0.10f, 0.10f, 0.11f, 1f), true, 48);
            var boxRt = shellBox.rectTransform;
            boxRt.anchorMin = boxRt.anchorMax = boxRt.pivot = new Vector2(0.5f, 0.5f);
            boxRt.sizeDelta = landscape ? new Vector2(1840, 1000) : new Vector2(PhoneW - 24f, PhoneH - 24f);
            boxRt.anchoredPosition = Vector2.zero;
            shellBox.raycastTarget = true;
            if (landscape) UiFactory.Stretch(boxRt, 24, 24, 24, 24);

            // 1) 상단 바 (게임명 · 재시작 · 종료) — 원본 게임 영역 밖
            var topBar = UiFactory.Rect("TopBar", boxRt);
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.sizeDelta = new Vector2(-48f, 96f);
            topBar.anchoredPosition = new Vector2(0f, -24f);

            var title = UiFactory.Label(topBar, "GameTitle", _game.Title, 30, Color.white,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Stretch(title.rectTransform, 12f, 0f, 340f, 0f);

            var restartBtn = UiFactory.Button(topBar, "RestartBtn", "재시작", 24,
                new Color(0.22f, 0.24f, 0.28f, 1f), Color.white, () => _input.TriggerRestart(), 14);
            var rRt = (RectTransform)restartBtn.transform;
            rRt.anchorMin = rRt.anchorMax = new Vector2(1f, 0.5f);
            rRt.pivot = new Vector2(1f, 0.5f);
            rRt.sizeDelta = new Vector2(144f, 64f);
            rRt.anchoredPosition = new Vector2(-156f, 0f);

            var exitBtn = UiFactory.Button(topBar, "ExitBtn", "종료", 24,
                new Color(0.58f, 0.18f, 0.18f, 1f), Color.white, () => _input.TriggerExit(), 14);
            var eRt = (RectTransform)exitBtn.transform;
            eRt.anchorMin = eRt.anchorMax = new Vector2(1f, 0.5f);
            eRt.pivot = new Vector2(1f, 0.5f);
            eRt.sizeDelta = new Vector2(138f, 64f);
            eRt.anchoredPosition = new Vector2(0f, 0f);

            // 2) 원본 게임 화면 영역 (순수 픽셀, Point 필터링, 비율 320:232 엄격 유지, 효과 0)
            var screenBezel = UiFactory.Panel(boxRt, "GameViewportBezel", Color.black);
            var bezelRt = screenBezel.rectTransform;
            bezelRt.anchorMin = new Vector2(0f, landscape ? .13f : .42f);
            bezelRt.anchorMax = new Vector2(1f, 1f);
            bezelRt.offsetMin = new Vector2(24f, 16f);
            bezelRt.offsetMax = new Vector2(-24f, -136f);

            var screenHolder = UiFactory.Rect("NativePixelScreen", bezelRt);
            if (landscape) _pixelArea = bezelRt;
            else
            {
                var fitter = screenHolder.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = (float)_game.NativeWidth / _game.NativeHeight;
            }

            _screenImage = screenHolder.gameObject.AddComponent<RawImage>();
            _screenImage.texture = _frameTexture;
            _screenImage.color = Color.white;
            _screenImage.raycastTarget = true;

            // 단일 액션 게임(FlapBat)은 화면을 직접 터치/홀드해도 동일하게 동작하도록 연결
            if (_game.ControlProfile == GameControlProfile.SingleAction)
            {
                var screenTouch = screenHolder.gameObject.AddComponent<TouchHoldButton>();
                screenTouch.OnStateChanged = pressed => _input.SetTouchAction(pressed);
            }

            // 3) 하단 남는 영역: 스마트폰 터치 조작부
            var controls = UiFactory.Rect("TouchControls", boxRt);
            controls.anchorMin = new Vector2(0f, 0f);
            controls.anchorMax = new Vector2(1f, landscape ? .13f : .42f);
            controls.offsetMin = new Vector2(28f, landscape ? 12f : 32f);
            controls.offsetMax = new Vector2(-28f, -12f);

            BuildControls(controls);
        }

        void BuildControls(RectTransform controls)
        {
            if (_game.ControlProfile == GameControlProfile.Ski)
            {
                var hint = UiFactory.Label(controls, "ControlHint",
                    "방향키 이동\nSPACE 재시작 · ENTER 새 코스",
                    20, Color.white, TextAnchor.MiddleLeft);
                hint.rectTransform.anchorMin = Vector2.zero;
                hint.rectTransform.anchorMax = new Vector2(.21f, 1);
                hint.rectTransform.offsetMin = new Vector2(12, 0);
                hint.rectTransform.offsetMax = Vector2.zero;
                DirectionButton(controls, "Left", "◀", .27f, .50f, -1, 0);
                DirectionButton(controls, "Up", "▲", .43f, .50f, 0, -1);
                DirectionButton(controls, "Down", "▼", .59f, .50f, 0, 1);
                DirectionButton(controls, "Right", "▶", .75f, .50f, 1, 0);
                var fresh = UiFactory.Button(controls, "NewCourse", "새 코스", 24,
                    PhoneTheme.Accent, Color.white, _input.TriggerNew, 14);
                var rect = (RectTransform)fresh.transform;
                rect.anchorMin = new Vector2(.87f, .15f);
                rect.anchorMax = new Vector2(1f, .85f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            if (_game.ControlProfile == GameControlProfile.SingleAction)
            {
                var info = UiFactory.Label(controls, "ControlHint",
                    "SPACE / 아래 버튼 누르기: 날갯짓   ·   길게 누르기: 활강\nENTER: 재시작   ·   ESC: 게임 목록으로 복귀",
                    22, new Color(0.76f, 0.78f, 0.82f, 1f), TextAnchor.MiddleCenter);
                var iRt = info.rectTransform;
                iRt.anchorMin = new Vector2(0f, 0.72f);
                iRt.anchorMax = new Vector2(1f, 1f);
                iRt.offsetMin = iRt.offsetMax = Vector2.zero;

                var pad = UiFactory.Panel(controls, "FlapHoldPad", new Color(0.18f, 0.24f, 0.21f, 1f), true, 28);
                pad.raycastTarget = true;
                var pRt = pad.rectTransform;
                pRt.anchorMin = new Vector2(0.04f, 0.14f);
                pRt.anchorMax = new Vector2(0.96f, 0.68f);
                pRt.offsetMin = pRt.offsetMax = Vector2.zero;

                var padTitle = UiFactory.Label(pRt, "PadTitle", "FLAP / GLIDE", 44, Color.white,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                UiFactory.Stretch(padTitle.rectTransform, 16f, 20f, 16f, 84f);

                var padSub = UiFactory.Label(pRt, "PadSub", "SPACE  (누르면 날갯짓 · 길게 누르면 활강)", 24,
                    new Color(0.72f, 0.90f, 0.78f, 1f), TextAnchor.MiddleCenter);
                UiFactory.Stretch(padSub.rectTransform, 16f, 110f, 16f, 18f);

                var hold = pad.gameObject.AddComponent<TouchHoldButton>();
                hold.OnStateChanged = pressed =>
                {
                    pad.color = pressed ? new Color(0.25f, 0.42f, 0.31f, 1f) : new Color(0.18f, 0.24f, 0.21f, 1f);
                    _input.SetTouchAction(pressed);
                };
            }
        }

        void DirectionButton(RectTransform parent, string name, string text, float x, float y, int dx, int dy)
        {
            var button = UiFactory.Button(parent, name, text, 32, PhoneTheme.Accent, Color.white, null, 14);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(x, y);
            rect.sizeDelta = new Vector2(120, 104);
            var hold = button.gameObject.AddComponent<TouchHoldButton>();
            hold.OnStateChanged = pressed => _input.SetTouchDirection(dx, dy, pressed);
        }

        void Update()
        {
            if (_closed || _game == null) return;

            SyncAudioSettings();
            _input.PollFrame(pollKeyboard: true);
            _game.Step(Time.unscaledDeltaTime, _input, _audio);

            if (_game.WantsExit)
            {
                Close();
                return;
            }

            _game.Render();
            SizeNativeScreen();
            _game.Canvas.FlushToTexture(_frameTexture);
        }

        void OnApplicationFocus(bool focus) { if (!focus) _input?.ResetAll(); }

        /// <summary>진단/오프스크린 테스트용 수동 스텝 및 렌더.</summary>
        public void ForceRenderNow()
        {
            if (_game == null || _frameTexture == null) return;
            _game.Render();
            Canvas.ForceUpdateCanvases();
            SizeNativeScreen();
            _game.Canvas.FlushToTexture(_frameTexture);
        }

        void SizeNativeScreen()
        {
            if (_pixelArea == null || _canvas == null) return;
            float scale = _canvas.scaleFactor;
            var available = _pixelArea.rect.size * scale;
            float fit = Mathf.Min(available.x / _game.NativeWidth, available.y / _game.NativeHeight);
            float integer = fit >= 1 ? Mathf.Floor(fit) : 1f / Mathf.Ceil(1f / Mathf.Max(.01f, fit));
            _screenImage.rectTransform.sizeDelta = new Vector2(_game.NativeWidth, _game.NativeHeight) * integer / scale;
        }

        public void Close()
        {
            if (_closed) return;
            _closed = true;

            _input?.ResetAll();
            _game?.Shutdown(_audio);

            if (_frameTexture != null)
            {
                if (Application.isPlaying) Destroy(_frameTexture);
                else DestroyImmediate(_frameTexture);
                _frameTexture = null;
            }

            var callback = _onClosed;
            _onClosed = null;

            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);

            callback?.Invoke();
        }

        void OnDestroy()
        {
            if (!_closed)
            {
                _closed = true;
                _input?.ResetAll();
                _game?.Shutdown(_audio);
                if (_frameTexture != null)
                {
                    if (Application.isPlaying) Destroy(_frameTexture);
                    else DestroyImmediate(_frameTexture);
                    _frameTexture = null;
                }
            }
        }
    }
}
