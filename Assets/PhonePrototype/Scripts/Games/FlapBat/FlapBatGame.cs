using System;
using System.Globalization;
using UnityEngine;

namespace TteokBangatgan.Phone.Games.FlapBat
{
    /// <summary>
    /// Terry A. Davis의 TempleOS 원본 게임 Demo/Games/FlapBat.HC 이식판.
    /// 해상도(320x232), 16색 팔레트, 1000Hz 물리 틱, 원본 바이너리 스프라이트(BI=1..5) 보간,
    /// FloodFill 오버플로 가드, 32마리 반딧불이, 초음파 호, 원곡 Play() 시퀀스를 원본 상수 그대로 재현한다.
    /// </summary>
    public sealed class FlapBatGame : ITempleGame
    {
        // Kernel/Display.HC WinDerivedValsUpdate + FlapBat.HC WinHorz(1, TEXT_COLS/2), WinVert(2, TEXT_ROWS/2)
        // TEXT_COLS=80 -> left=1, right=40 -> width=40 cols -> 40*8 = 320 px
        // TEXT_ROWS=60 -> top=2, bottom=30 -> height=29 rows -> 29*8 = 232 px
        public const int WindowWidth = 320;
        public const int WindowHeight = 232;

        // FlapBat.HC 원본 상수
        const int BORDER = 6;
        const double EAT_TIME = 0.5;
        const double FLAP_TIME = 0.5;
        const int BAT_BOX = 10;
        const int BUGS_NUM = 32;
        const double GLOW_PERIOD = 3.0;
        const string BestScoreKey = "TempleOS/FlapBat/best_score";

        // FlapBat.HC SongTask 원본 MML (Terry A. Davis)
        const string OriginalSong =
            "4eB5E4B5C4B5EsEFqE4eB5E4B5C4B5EsEF" +
            "5qE4eA5D4ABA5DsDCqD4eB5E4B5C4B" +
            "5EsEDqE";

        public string Id => "flapbat";
        public string Title => "FlapBat";
        public int NativeWidth => WindowWidth;
        public int NativeHeight => WindowHeight;
        public GameControlProfile ControlProfile => GameControlProfile.SingleAction;
        public TempleCanvas Canvas { get; }
        public bool WantsExit { get; private set; }

        // 테스트·진단용 읽기 전용 상태 노출
        public bool ShowingIntroPopup { get; private set; }
        public int BugsRemaining => _bugCnt;
        public bool IsCompleted => _gameTf > 0.0;
        public double BatX => _batX;
        public double BatY => _batY;
        public double FlapPhase => _flapPhase;
        public double DeltaPhase => _deltaPhase;
        public double ElapsedSeconds => (_gameTf > 0.0 ? _gameTf : _tS) - _gameT0;
        public double BestScore => _bestScore;
        public int BugInitialX(int i) => _bugsX[i];
        public int BugInitialY(int i) => _bugsY[i];

        // 원본 전역 상태 변수 (FlapBat.HC:34-45)
        bool _flapDown;
        bool _flapUp;
        double _flapPhase;
        double _deltaPhase;
        double _batY;
        double _batX;
        double _eatTimeout;
        double _flapTime;
        double _frameX;
        double _gameT0;
        double _gameTf;
        double _bestScore = 9999.0;

        int _bugCnt;
        readonly int[] _bugsX = new int[BUGS_NUM];
        readonly int[] _bugsY = new int[BUGS_NUM];
        readonly bool[] _bugsDead = new bool[BUGS_NUM];
        readonly double[] _bugsGlowPhase = new double[BUGS_NUM];

        // 원본 limit_flood_fill_dc = DCNew(32, 40)
        readonly TempleCanvas _limitFloodFillDc = new TempleCanvas(32, 40);

        // 보간용 재사용 버퍼 (BI=1..4 모두 정확히 355 bytes)
        readonly byte[] _tmps = new byte[FlapBatSprites.Bi1.Length];
        readonly byte[] _tmps2 = new byte[FlapBatSprites.Bi3.Length];
        readonly byte[] _tmps3 = new byte[FlapBatSprites.Bi1.Length];

        // 1000Hz (Sleep(1)) 고정 틱 누적기 및 시뮬레이션 시계(tS)
        double _tS;
        double _tickAccum;
        readonly TempleRandom _rng;
        readonly double _initialTime;
        bool _songSuspended;

        public FlapBatGame(int? seed = null, double? clockStart = null)
        {
            Canvas = new TempleCanvas(WindowWidth, WindowHeight);
            _rng = new TempleRandom(seed.HasValue ? unchecked((ulong)seed.Value) : (ulong)DateTime.UtcNow.Ticks);
            // HolyC tS is system uptime, not time since Init. flap_time=0 must
            // therefore give the first key press full lift after the OS boots.
            _initialTime = clockStart ?? Math.Max(1.0, Time.realtimeSinceStartupAsDouble);
            LoadBestScore();
        }

        public static double ReadSavedBestScore()
        {
            if (PlayerPrefs.HasKey(BestScoreKey))
                return PlayerPrefs.GetFloat(BestScoreKey, 9999f);
            return 9999.0;
        }

        void LoadBestScore()
        {
            _bestScore = ReadSavedBestScore();
        }

        void SaveBestScore()
        {
            if (!Application.isPlaying) return;
            PlayerPrefs.SetFloat(BestScoreKey, (float)_bestScore);
            PlayerPrefs.Save();
        }

        public void StartGame(TempleAudioAdapter audio)
        {
            WantsExit = false;
            _tS = _initialTime;
            _tickAccum = 0.0;

            if (audio != null)
            {
                audio.LoadLoopingSong(OriginalSong, tempo: 2.5, staccatoFactor: 0.9);
                audio.SetSongSuspended(true);
            }

            // FlapBat.HC:219 PopUpOk("Use $$GREEN$$<SPACE>$$FG$$ to flap.\nHold down to glide.");
            ShowingIntroPopup = true;
            // The original calls Init only AFTER PopUpOk returns. Preparing a
            // hidden round here would consume an entire extra set of randoms.
            _bugCnt = BUGS_NUM;
            Render();
        }

        /// <summary>인트로 팝업을 닫고 즉시 본 게임을 시작한다(테스트 및 사용자 확인용).</summary>
        public void DismissIntroPopup(TempleAudioAdapter audio)
        {
            if (!ShowingIntroPopup) return;
            ShowingIntroPopup = false;
            InitState(audio, startSong: true);
        }

        // FlapBat.HC:142-162 Init()
        void InitState(TempleAudioAdapter audio, bool startSong)
        {
            _flapDown = false;
            _flapUp = false;
            _flapPhase = 0.0;
            _batX = WindowWidth >> 3; // 320 >> 3 = 40
            _batY = 0.0;
            _frameX = 0.0;
            _bugCnt = BUGS_NUM;

            for (int i = 0; i < BUGS_NUM; i++)
            {
                _bugsDead[i] = false;
                _bugsX[i] = _rng.U16();
                _bugsY[i] = _rng.U16();
                _bugsGlowPhase[i] = GLOW_PERIOD * _rng.Uniform();
            }

            _flapTime = 0.0;
            _eatTimeout = 0.0;
            _deltaPhase = 0.0;
            _gameTf = 0.0;
            _gameT0 = _tS;
            _tickAccum = 0.0;

            _songSuspended = !startSong;
            if (audio != null)
            {
                audio.ResetSong();
                audio.SetSongSuspended(_songSuspended);
            }
        }

        public void Step(double dt, GameInputAdapter input, TempleAudioAdapter audio)
        {
            if (input.ExitPressed)
            {
                WantsExit = true;
                return;
            }

            if (ShowingIntroPopup)
            {
                _tS += Math.Max(0.0, dt);
                if (input.ActionDown || input.RestartPressed)
                    DismissIntroPopup(audio);
                return;
            }

            if (input.RestartPressed)
            {
                InitState(audio, startSong: true);
                return;
            }

            // FlapBat.HC:237-258 MSG_KEY_DOWN / MSG_KEY_UP CH_SPACE
            if (input.ActionDown) _flapDown = true;
            if (input.ActionUp) _flapUp = true;

            // Keep elapsed simulation time across slow render frames.
            double elapsed = Math.Max(dt, 0.0);
            _tickAccum += elapsed;

            // AnimateTask: 1ms 고정 틱 (Sleep(1), JIFFY_FREQ = 1000Hz)
            const double TickSec = 0.001;
            while (_tickAccum + 1e-12 >= TickSec)
            {
                _tickAccum -= TickSec;
                _tS += TickSec;
                StepAnimateTick(audio);
            }

            audio?.Tick(elapsed);
        }

        // FlapBat.HC:175-196 AnimateTask 1회 반복 (1ms)
        void StepAnimateTick(TempleAudioAdapter audio)
        {
            if (_flapDown)
            {
                _flapDown = false;
                _deltaPhase = -0.005 * Math.Min(1.0, (_tS - _flapTime) / FLAP_TIME);
                _flapTime = _tS;
            }
            else if (_flapUp)
            {
                _flapUp = false;
                _deltaPhase = 0.005;
            }

            if (_deltaPhase < 0.0)
            {
                _batY += 75.0 * _deltaPhase;
                _deltaPhase += 0.000015;
            }
            else
            {
                _batY += 0.15;
            }

            _batY = Clamp(_batY, BORDER, WindowHeight - BORDER);
            _flapPhase = Clamp(_flapPhase + _deltaPhase, 0.0, 1.0);
            CheckBugs(audio);
        }

        // FlapBat.HC:108-140 CheckBugs
        void CheckBugs(TempleAudioAdapter audio)
        {
            int h = Math.Max(1, WindowWidth - 2 * BORDER);
            int v = Math.Max(1, WindowHeight - 2 * BORDER);

            if (_eatTimeout > 0.0 && _eatTimeout - _tS < 0.75 * EAT_TIME)
            {
                if (_songSuspended)
                {
                    _songSuspended = false;
                    audio?.SetSongSuspended(false);
                }
                if (_tS >= _eatTimeout)
                    _eatTimeout = 0.0;
            }

            long batXi = (long)_batX;
            long batYi = (long)_batY;

            for (int i = 0; i < BUGS_NUM; i++)
            {
                if (_bugsDead[i]) continue;
                long x = PositiveMod((long)(_bugsX[i] + _frameX), h) + BORDER;
                long y = (_bugsY[i] % v) + BORDER;
                if (Math.Abs(x - batXi) < BAT_BOX && Math.Abs(y - batYi) < BAT_BOX)
                {
                    _bugsDead[i] = true;
                    _eatTimeout = _tS + EAT_TIME;
                    _songSuspended = true;
                    if (audio != null)
                    {
                        audio.SetSongSuspended(true);
                        audio.Snd(74); // B5 = 987.77 Hz
                    }
                    _bugCnt--;
                }
            }

            if (_gameTf == 0.0 && _bugCnt == 0)
            {
                _gameTf = _tS;
                _songSuspended = true;
                if (audio != null)
                {
                    audio.SetSongSuspended(true);
                    audio.Snd(0);
                }
                double score = _gameTf - _gameT0;
                if (score < _bestScore)
                {
                    _bestScore = score;
                    SaveBestScore();
                }
            }

            _frameX -= 0.1;
            if (_frameX < 0.0)
                _frameX += h;
        }

        // FlapBat.HC:47-106 DrawIt
        public void Render()
        {
            if (ShowingIntroPopup)
            {
                Canvas.Fill(TemplePalette.WHITE);
                DrawIntroPopup();
                return;
            }
            // Fs->text_attr = LTGRAY<<4 + WHITE -> 배경색 LTGRAY (7)
            Canvas.Fill(TemplePalette.LTGRAY);
            Canvas.Thick = 1;

            int h = Math.Max(1, WindowWidth - 2 * BORDER);
            int v = Math.Max(1, WindowHeight - 2 * BORDER);
            double tt = _flapPhase * _flapPhase * _flapPhase;
            double ts = _tS;

            _batX = WindowWidth >> 3;

            // BI=5 초승달: Sprite3(dc, (7*pix_width)>>3, 20, 0, BI=5)
            TempleSprite.Plot(Canvas, (7 * WindowWidth) >> 3, 20, FlapBatSprites.Bi5);

            // 초음파 호: GrCircle(dc, bat_x+5+20*Saw(15*tS,2), bat_y, 10+20*Saw(15*tS,2), 5, -pi/4, pi/2)
            Canvas.Color = TemplePalette.DKGRAY;
            double echoSaw = Saw(15.0 * ts, 2.0);
            Canvas.Circle((int)(_batX + 5.0 + 20.0 * echoSaw), (int)_batY, (int)(10.0 + 20.0 * echoSaw),
                5, -Math.PI / 4.0, Math.PI / 2.0);

            // 박쥐 벡터 스프라이트 보간: SpriteInterpolate(tt, BI=1, BI=2)
            TempleSprite.Interpolate(tt, FlapBatSprites.Bi1, FlapBatSprites.Bi2, _tmps);
            byte[] batSprite = _tmps;

            if (_eatTimeout > 0.0 && ts < _eatTimeout)
            {
                TempleSprite.Interpolate(tt, FlapBatSprites.Bi3, FlapBatSprites.Bi4, _tmps2);
                double eatT = Clamp(1.0 - (_eatTimeout - ts) / EAT_TIME, 0.0, 1.0);
                TempleSprite.Interpolate(eatT, _tmps2, _tmps, _tmps3);
                batSprite = _tmps3;
            }

            // limit_flood_fill_dc(32x40)에 그려 FloodFill 폭주 방지 후 GrBlot (FlapBat.HC:70-76)
            _limitFloodFillDc.Fill(TemplePalette.TRANSPARENT);
            _limitFloodFillDc.Thick = 1;
            TempleSprite.Plot(_limitFloodFillDc, 16, 32, batSprite);
            if (_limitFloodFillDc.Peek(0, 0) != TemplePalette.TRANSPARENT)
            {
                _limitFloodFillDc.Color = TemplePalette.TRANSPARENT;
                _limitFloodFillDc.FloodFill(0, 0);
            }
            Canvas.Blot((int)_batX - 16, (int)_batY - 32, _limitFloodFillDc);

            // 반딧불이 32마리 (FlapBat.HC:79-94)
            for (int i = 0; i < BUGS_NUM; i++)
            {
                if (_bugsDead[i]) continue;
                int x = (int)(PositiveMod((long)(_bugsX[i] + _frameX), h) + BORDER);
                int y = (_bugsY[i] % v) + BORDER;
                if (Saw(ts + _bugsGlowPhase[i], GLOW_PERIOD) < 0.2)
                    Canvas.Color = (i & 1) != 0 ? TemplePalette.YELLOW : TemplePalette.LTGREEN;
                else
                    Canvas.Color = TemplePalette.BLACK;

                Canvas.Plot(x, y);
                Canvas.Plot(x + 1, y);
                Canvas.Color = TemplePalette.BLACK;
                Canvas.Plot(x, y - 1);
            }

            // HUD 텍스트 및 완료 메시지 (FlapBat.HC:95-105)
            double displayTime;
            if (_gameTf > 0.0)
            {
                Canvas.Color = TemplePalette.RED;
                Canvas.Print((WindowWidth - TempleFont.Width * 14) / 2,
                    (WindowHeight - TempleFont.Height) / 2, "Game Completed");
                displayTime = _gameTf;
            }
            else
            {
                Canvas.Color = TemplePalette.BLACK;
                displayTime = ts;
            }

            double pct = 100.0 * (BUGS_NUM - _bugCnt) / BUGS_NUM;
            string hud = string.Format(CultureInfo.InvariantCulture,
                "Bugs:{0,3:0.0}% Time:{1,3:0.00} Best:{2,3:0.00}",
                pct, displayTime - _gameT0, _bestScore);
            Canvas.Print(0, 0, hud);

        }

        void DrawIntroPopup()
        {
            // TempleOS DolDoc PopUpOk 스타일: 흰 배경 + 파란 테두리 + GREEN <SPACE> 강조 + [ OKAY ] 버튼
            const int pw = 232;
            const int ph = 72;
            int px = (WindowWidth - pw) / 2;
            int py = (WindowHeight - ph) / 2;

            Canvas.Color = TemplePalette.BLUE;
            Canvas.Rect(px - 2, py - 2, pw + 4, ph + 4);
            Canvas.Color = TemplePalette.WHITE;
            Canvas.Rect(px, py, pw, ph);
            Canvas.Color = TemplePalette.BLUE;
            Canvas.Line(px + 2, py + 2, px + pw - 3, py + 2, false);
            Canvas.Line(px + 2, py + ph - 3, px + pw - 3, py + ph - 3, false);
            Canvas.Line(px + 2, py + 2, px + 2, py + ph - 3, false);
            Canvas.Line(px + pw - 3, py + 2, px + pw - 3, py + ph - 3, false);

            // "Use " + GREEN "<SPACE>" + BLUE " to flap."
            int line1X = px + 24;
            int line1Y = py + 14;
            Canvas.Color = TemplePalette.BLUE;
            Canvas.Print(line1X, line1Y, "Use ");
            Canvas.Color = TemplePalette.GREEN;
            Canvas.Print(line1X + 4 * 8, line1Y, "<SPACE>");
            Canvas.Color = TemplePalette.BLUE;
            Canvas.Print(line1X + 11 * 8, line1Y, " to flap.");
            Canvas.Print(line1X, line1Y + 12, "Hold down to glide.");

            // [ OKAY ] 버튼
            int bx = px + (pw - 64) / 2;
            int by = py + 44;
            Canvas.Color = TemplePalette.BLUE;
            Canvas.Rect(bx, by, 64, 16);
            Canvas.Color = TemplePalette.WHITE;
            Canvas.Print(bx + 8, by + 4, " OKAY ");
        }

        public void Shutdown(TempleAudioAdapter audio)
        {
            audio?.StopAll();
            SaveBestScore();
        }

        /// <summary>Adam/Snd/ASnd.HC Saw(t, period) 원본 공식.</summary>
        public static double Saw(double t, double period)
        {
            if (period == 0.0) return 0.0;
            if (t >= 0.0) return (t % period) / period;
            return 1.0 + (t % period) / period;
        }

        static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;

        static long PositiveMod(long value, int mod)
        {
            long r = value % mod;
            return r < 0 ? r + mod : r;
        }

        /// <summary>
        /// 게임 목록 아이콘용 원본 스프라이트(BI=1 박쥐 + BI=5 달) 64x64 픽셀 아이콘 생성.
        /// </summary>
        public static Texture2D CreateIconTexture()
        {
            var iconDc = new TempleCanvas(64, 64);
            iconDc.Fill(TemplePalette.LTGRAY);
            TempleSprite.Plot(iconDc, 52, 12, FlapBatSprites.Bi5);

            var batDc = new TempleCanvas(32, 40);
            batDc.Fill(TemplePalette.TRANSPARENT);
            TempleSprite.Plot(batDc, 16, 32, FlapBatSprites.Bi1);
            if (batDc.Peek(0, 0) != TemplePalette.TRANSPARENT)
            {
                batDc.Color = TemplePalette.TRANSPARENT;
                batDc.FloodFill(0, 0);
            }
            iconDc.Blot(12, 18, batDc);

            iconDc.Color = TemplePalette.YELLOW;
            iconDc.Plot(44, 42);
            iconDc.Plot(45, 42);
            iconDc.Color = TemplePalette.BLACK;
            iconDc.Plot(44, 41);

            iconDc.Color = TemplePalette.LTGREEN;
            iconDc.Plot(50, 32);
            iconDc.Plot(51, 32);
            iconDc.Color = TemplePalette.BLACK;
            iconDc.Plot(50, 31);

            return iconDc.CreateTexture();
        }
    }
}
