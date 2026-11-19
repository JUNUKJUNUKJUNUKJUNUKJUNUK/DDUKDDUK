#if UNITY_EDITOR
using System;
using System.IO;
using TteokBangatgan.Phone.Games;
using TteokBangatgan.Phone.Games.FlapBat;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone.EditorTools
{
    /// <summary>
    /// TempleOS 원본 FlapBat 이식 검증 및 오프스크린 렌더 캡처 도구.
    /// 시작 팝업, 입력(누름·홀드·뗌·연타), 1000Hz 물리, 스프라이트 보간/FloodFill,
    /// 반딧불이 충돌, 먹기 연출, 완료/최고기록, 재시작, 스마트폰 게임 앱 실행·종료 복귀를 검증한다.
    /// </summary>
    public static class FlapBatChecks
    {
        [MenuItem("떡방앗간/TempleOS FlapBat 이식 검증")]
        public static void Run()
        {
            var outDir = Environment.GetEnvironmentVariable("TTEOK_FLAPBAT_DIAG");
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.Combine(Application.dataPath, "..", "Diagnostics", "FlapBat");
            Directory.CreateDirectory(outDir);

            try
            {
                VerifyOriginalSpecsAndLogic(outDir);
                VerifyFrameCadence();
                VerifySmartphoneAppAndLauncher(outDir);
                Debug.Log("[FlapBatChecks] PASS: all logic, physics, sprites, collisions, completion, restart, and phone launcher checks passed -> " + outDir);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
        }

        static void VerifyFrameCadence()
        {
            var slow = new FlapBatGame(1, 1000);
            var fast = new FlapBatGame(1, 1000);
            slow.StartGame(null); fast.StartGame(null);
            slow.DismissIntroPopup(null); fast.DismissIntroPopup(null);
            Require(fast.BugInitialX(0) == 0x007c && fast.BugInitialY(0) == 0x5b80,
                "first bug uses the official Seed(1) sequence without a hidden extra Init");
            var input = new GameInputAdapter();
            input.PollFrame(false);
            slow.Step(.25, input, null);
            for (int i = 0; i < 25; i++) fast.Step(.01, input, null);
            Require(Math.Abs(slow.BatY - fast.BatY) < 1e-8,
                "a slow render frame retains all 1ms physics ticks");
            Require(slow.BugsRemaining == fast.BugsRemaining,
                "seeded bug capture agrees across render cadences");
            input.SetTouchAction(true); input.PollFrame(false);
            slow.Step(.001, input, null);
            Require(slow.DeltaPhase < -.0049,
                "first flap uses system uptime rather than a reset zero clock");
            slow.Shutdown(null); fast.Shutdown(null);
        }

        static void VerifyOriginalSpecsAndLogic(string outDir)
        {
            // 1) 오디오 공식 검증 (Kernel/KMisc.HC Ona2Freq & Adam/Snd/ASnd.HC Note2Ona)
            Require(Math.Abs(TempleAudioAdapter.Ona2Freq(60) - 440.0) < 1e-6, "Ona2Freq(60) == 440.0Hz");
            Require(TempleAudioAdapter.Note2Ona(3, 4) == 51, "Mid C (note=3, oct=4) == ona 51");
            Require(Math.Abs(FlapBatGame.Saw(0.5, 2.0) - 0.25) < 1e-9, "Saw(0.5, 2.0) == 0.25");

            // 2) 고정 시드로 FlapBat 생성 및 시작 화면 검증
            var game = new FlapBatGame(seed: 12345);
            var input = new GameInputAdapter();
            game.StartGame(null);

            Require(game.NativeWidth == 320 && game.NativeHeight == 232, "native window size 320x232");
            Require(game.ShowingIntroPopup, "starts with PopUpOk intro screen");
            Require(game.BugsRemaining == 32, "32 lightning bugs initialized");
            SaveCanvasPng(game.Canvas, Path.Combine(outDir, "01_flapbat_intro.png"), scale: 3);

            // 3) Space(터치) 다운으로 팝업 닫기
            input.SetTouchAction(true);
            input.PollFrame(pollKeyboard: false);
            game.Step(0.016, input, null);
            Require(!game.ShowingIntroPopup, "intro popup dismissed on action down");

            // 터치 해제 후 600ms 낙하시켜 하강 속도(0.15 px/ms)와 FLAP_TIME(0.5s) 충전 확인
            input.SetTouchAction(false);
            input.PollFrame(pollKeyboard: false);
            game.Step(0.016, input, null);
            double yBeforeFall = game.BatY;
            for (int i = 0; i < 6; i++)
            {
                input.PollFrame(pollKeyboard: false);
                game.Step(0.1, input, null);
            }
            Require(game.BatY > yBeforeFall + 50.0, "bat falls at 0.15 px/ms when not flapping");

            // 4) 날갯짓 누름 + 길게 누르기(활강) 검증
            double yBeforeFlap = game.BatY;
            input.SetTouchAction(true);
            input.PollFrame(pollKeyboard: false);
            Require(input.ActionDown && !input.ActionUp, "ActionDown edge fires once");
            game.Step(0.001, input, null);
            Require(game.DeltaPhase < -0.0049, "full-power flap sets delta_phase near -0.005");

            // 200ms 홀드(활강)
            for (int i = 0; i < 10; i++)
            {
                input.PollFrame(pollKeyboard: false);
                Require(!input.ActionDown && !input.ActionUp && input.ActionHeld, "hold preserves glide without retriggering down");
                game.Step(0.02, input, null);
            }
            Require(game.BatY < yBeforeFlap - 20.0, "bat rises while holding space (gliding)");
            Require(game.DeltaPhase < 0.0 && game.DeltaPhase > -0.003, "delta_phase decays at +0.000015/ms during glide");

            // 5) 렌더링 및 원본 스프라이트 픽셀(초승달 WHITE/DKGRAY, 박쥐 CYAN/LTCYAN/LTRED, 배경 LTGRAY) 확인
            game.Render();
            Require(CountColorInRect(game.Canvas, 268, 18, 20, 26, TemplePalette.WHITE) > 50, "BI=5 moon WHITE pixels rendered");
            Require(CountColorInRect(game.Canvas, 268, 18, 20, 26, TemplePalette.DKGRAY) > 5, "BI=5 moon DKGRAY crater pixels rendered");
            int bx = (int)game.BatX;
            int by = (int)game.BatY;
            Require(CountColorInRect(game.Canvas, bx - 16, by - 32, 32, 40, TemplePalette.CYAN) > 20, "bat CYAN outline rendered");
            Require(CountColorInRect(game.Canvas, bx - 16, by - 32, 32, 40, TemplePalette.LTCYAN) > 10, "bat LTCYAN wing flood-fill rendered");
            Require(CountColorInRect(game.Canvas, bx - 16, by - 32, 32, 40, TemplePalette.LTRED) >= 1, "bat LTRED eye rendered");
            // 배경 대부분이 LTGRAY 유지 (FloodFill 폭주 없음)
            Require(CountColorInRect(game.Canvas, 0, 16, 320, 216, TemplePalette.LTGRAY) > 50000, "LTGRAY background intact (no flood-fill leak)");
            SaveCanvasPng(game.Canvas, Path.Combine(outDir, "02_flapbat_play.png"), scale: 3);

            // 6) 버튼 뗌 -> delta_phase = +0.005 전환 확인
            input.SetTouchAction(false);
            input.PollFrame(pollKeyboard: false);
            Require(input.ActionUp, "ActionUp edge fires on release");
            game.Step(0.001, input, null);
            Require(Math.Abs(game.DeltaPhase - 0.005) < 1e-6, "release sets delta_phase to +0.005");

            // 7) 연타 패널티 검증 (0.1초 만에 다시 누르면 delta_phase 약화)
            input.PollFrame(pollKeyboard: false);
            game.Step(0.099, input, null);
            input.SetTouchAction(true);
            input.PollFrame(pollKeyboard: false);
            game.Step(0.001, input, null);
            Require(game.DeltaPhase < 0.0 && game.DeltaPhase > -0.0035, "rapid tapping weakens flap lift per original FLAP_TIME");
            input.SetTouchAction(false);
            input.PollFrame(pollKeyboard: false);

            // 8) 충돌 및 32마리 채집 완료 시뮬레이션
            // 원본 FLAP_TIME(0.5s) 쿨타임을 지켜 자연스럽게 날갯짓(홀드 350ms + 휴식 200ms)하며 전체 높이 대역을 순회한다.
            bool capturedEat = false;
            double cycleT = 0.0;
            int steps = 0;
            while (!game.IsCompleted && steps < 40000)
            {
                steps++;
                const double dt = 0.02;
                cycleT += dt;
                // 목표 고도를 천천히 6..226 사이로 왕복 스캔
                double sweep = Math.Sin(steps * 0.0035);
                double targetY = 116.0 + 108.0 * sweep;

                bool holding = false;
                if (game.BatY > targetY)
                {
                    // 0.55초 주기로 0.35초 홀드(활강 상승) + 0.20초 해제(FLAP_TIME 회복)
                    double phase = cycleT % 0.55;
                    holding = phase < 0.35;
                }
                else
                {
                    // 하강 시 버튼 해제 상태 유지
                    holding = false;
                    cycleT = 0.0;
                }

                input.SetTouchAction(holding);
                input.PollFrame(pollKeyboard: false);
                game.Step(dt, input, null);

                if (!capturedEat && game.BugsRemaining < 32)
                {
                    game.Render();
                    SaveCanvasPng(game.Canvas, Path.Combine(outDir, "04_flapbat_eat.png"), scale: 3);
                    capturedEat = true;
                }
            }
            Require(capturedEat, "at least one bug collision occurred naturally");
            Require(game.IsCompleted && game.BugsRemaining == 0,
                $"all 32 bugs collected and Game Completed reached (remaining={game.BugsRemaining})");

            game.Render();
            // 완료 시 중앙에 RED "Game Completed" 픽셀 존재 확인
            Require(CountColorInRect(game.Canvas, 100, 108, 120, 16, TemplePalette.RED) > 40, "RED 'Game Completed' text rendered");
            SaveCanvasPng(game.Canvas, Path.Combine(outDir, "05_flapbat_completed.png"), scale: 3);

            // 9) Enter 재시작 검증
            input.SetTouchAction(false);
            input.TriggerRestart();
            input.PollFrame(pollKeyboard: false);
            game.Step(0.016, input, null);
            Require(!game.IsCompleted && game.BugsRemaining == 32, "restart resets bugs=32 and clears completion");
        }

        static void VerifySmartphoneAppAndLauncher(string outDir)
        {
            var shellGo = new GameObject("FlapBatPhoneCheck", typeof(PhoneShell));
            var camGo = new GameObject("FlapBatDiagCam", typeof(Camera));
            var rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1080, 1920, TextureFormat.RGBA32, false);
            try
            {
                var shell = shellGo.GetComponent<PhoneShell>();
                shell.Initialize();

                var cam = camGo.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.06f, 0.05f, 0.05f, 1f);
                cam.orthographic = true;
                cam.targetTexture = rt;

                // 1) 스마트폰 홈 -> 게임 앱(GamesApp) 열기
                shell.PushHome();
                shell.OpenApp(new GamesApp());
                var phoneCanvas = shellGo.GetComponentInChildren<Canvas>();
                CaptureCanvas(cam, phoneCanvas, rt, tex, Path.Combine(outDir, "00_games_app.png"));

                var flapBtn = Array.Find(shellGo.GetComponentsInChildren<Button>(true), b => b.name == "Game_flapbat");
                Require(flapBtn != null && flapBtn.interactable, "GamesApp lists runnable FlapBat entry");

                // 2) GameLauncher로 FlapBat 세션 실행
                var session = GameLauncher.Launch("flapbat", shell);
                Require(session != null && GameLauncher.IsRunning, "GameLauncher creates active FlapBat session");
                var flap = session.Game as FlapBatGame;
                Require(flap != null, "launched game is FlapBatGame");
                flap.DismissIntroPopup(session.AudioAdapter);
                // 0.3초 진행 후 스마트폰 세션 화면 캡처 (원본 비율 + Point Filtering + 하단 터치 컨트롤)
                session.InputAdapter.SetTouchAction(true);
                session.InputAdapter.PollFrame(false);
                flap.Step(0.25, session.InputAdapter, session.AudioAdapter);
                session.ForceRenderNow();

                var sessionCanvas = session.GetComponentInChildren<Canvas>();
                var rawScreen = Array.Find(session.GetComponentsInChildren<RawImage>(true), r => r.name == "NativePixelScreen");
                Require(rawScreen != null && rawScreen.texture != null && rawScreen.texture.filterMode == FilterMode.Point,
                    "game screen uses FilterMode.Point without smoothing");
                Require(session.GetComponentsInChildren<LiquidGlassSurface>(true).Length == 0,
                    "TempleOS game session applies zero LiquidGlass effects");

                CaptureCanvas(cam, sessionCanvas, rt, tex, Path.Combine(outDir, "03_flapbat_phone_session.png"));

                // 3) 종료(Exit) 시 상태 정리 및 게임 목록 복귀 확인
                session.InputAdapter.TriggerExit();
                session.InputAdapter.PollFrame(false);
                flap.Step(0.016, session.InputAdapter, session.AudioAdapter);
                Require(flap.WantsExit, "Exit input sets WantsExit");
                GameLauncher.CloseActive();
                Require(!GameLauncher.IsRunning && GameLauncher.ActiveSession == null, "CloseActive clears session completely");

                // GamesApp가 여전히 스택 최상단에 유지되는지 확인
                var restoredBtn = Array.Find(shellGo.GetComponentsInChildren<Button>(true), b => b.name == "Game_flapbat");
                Require(restoredBtn != null, "closing game returns cleanly to GamesApp list");
            }
            finally
            {
                GameLauncher.CloseActive();
                UnityEngine.Object.DestroyImmediate(shellGo);
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        static int CountColorInRect(TempleCanvas dc, int x0, int y0, int w, int h, byte color)
        {
            int cnt = 0;
            int x1 = Math.Min(dc.Width, x0 + w);
            int y1 = Math.Min(dc.Height, y0 + h);
            for (int y = Math.Max(0, y0); y < y1; y++)
                for (int x = Math.Max(0, x0); x < x1; x++)
                    if (dc.Peek(x, y) == color) cnt++;
            return cnt;
        }

        static void SaveCanvasPng(TempleCanvas dc, string path, int scale)
        {
            int w = dc.Width * scale;
            int h = dc.Height * scale;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < dc.Height; y++)
            {
                for (int x = 0; x < dc.Width; x++)
                {
                    var c = TemplePalette.Get(dc.Peek(x, y));
                    for (int sy = 0; sy < scale; sy++)
                    {
                        int dstY = h - 1 - (y * scale + sy);
                        int row = dstY * w + x * scale;
                        for (int sx = 0; sx < scale; sx++)
                            px[row + sx] = c;
                    }
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        static void CaptureCanvas(Camera cam, Canvas canvas, RenderTexture rt, Texture2D tex, string path)
        {
            var prevMode = canvas.renderMode;
            var prevCam = canvas.worldCamera;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 20f;
            cam.Render();
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)canvas.transform);
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            canvas.renderMode = prevMode;
            canvas.worldCamera = prevCam;
        }

        static void Require(bool cond, string msg)
        {
            if (!cond) throw new InvalidOperationException("[FlapBatChecks] FAIL: " + msg);
        }
    }
}
#endif
