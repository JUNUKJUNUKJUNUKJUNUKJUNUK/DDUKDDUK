using System;
using UnityEngine;

namespace TteokBangatgan.Phone.Games.BlackDiamond
{
    public sealed class BlackDiamondGame : ITempleGame
    {
        public const int MapHeight = 3000, ObjectCount = 128;
        const string BestKey = "TempleOS/BlackDiamond/best_score";
        const int Tree = 0, LittleRock = 1, BigRock = 2, Wolf = 3, ChairLift = 4;
        readonly int[] objectX = new int[ObjectCount], objectY = new int[ObjectCount];
        readonly int[] savedX = new int[ObjectCount], savedY = new int[ObjectCount], types = new int[ObjectCount];
        readonly BlackDiamondBitmap[] images = new BlackDiamondBitmap[10];
        readonly TempleCanvas wolfCanvas = new TempleCanvas(48, 38);
        readonly TempleRandom random;
        int chair, x, y, screenTop, penalty, best, scrollTicks, beepTicks, mainTicks;
        bool gameOver, returning, collision;
        double time, accumulator;
        int drawTicks;
        int pendingX, pendingY;
        double heldTime, nextRepeat;
        int lastX, lastY;

        public string Id => "blackdiamond";
        public string Title => "BlackDiamond";
        // BlackDiamond: WinBorder(OFF), WinMax => cols 0..79, rows 1..59.
        public int NativeWidth => 640;
        public int NativeHeight => 472;
        public GameControlProfile ControlProfile => GameControlProfile.Ski;
        public TempleCanvas Canvas { get; } = new TempleCanvas(640, 472);
        public bool WantsExit { get; private set; }
        public int PlayerX => x;
        public int PlayerY => y;
        public int ScreenTop => screenTop;
        public int Penalty => penalty;
        public bool GameOver => gameOver;
        public bool Returning => returning;
        public int Best => best;
        public int ObjectX(int i) => objectX[i];
        public int ObjectY(int i) => objectY[i];
        public int ObjectType(int i) => types[i];

        public BlackDiamondGame(ulong seed = 0)
        {
            random = new TempleRandom(seed == 0 ? (ulong)DateTime.UtcNow.Ticks : seed);
            for (int i = 1; i <= 9; i++) images[i] = new BlackDiamondBitmap(i);
        }

        public static int ReadBest() => PlayerPrefs.GetInt(BestKey, 9999);

        public void StartGame(TempleAudioAdapter audio)
        {
            best = ReadBest();
            WantsExit = false;
            Init();
            Restart();
            audio?.StopAll();
            DrawFrame(audio);
        }

        void Init()
        {
            for (int i = 0; i < ObjectCount; i++)
            {
                savedY[i] = (int)(random.U32() % MapHeight);
                savedX[i] = (int)(random.U32() % 640);
                int j = random.U16();
                types[i] = (j & 7) != 0 ? Tree : (j & 31) != 0 ? LittleRock : (j & 63) != 0 ? BigRock : Wolf;
            }
            Array.Sort(savedY);
            chair = random.U16() % ObjectCount;
            types[chair] = ChairLift;
        }

        void Restart()
        {
            Array.Copy(savedX, objectX, ObjectCount);
            Array.Copy(savedY, objectY, ObjectCount);
            gameOver = returning = collision = false;
            x = 320; y = screenTop = penalty = scrollTicks = beepTicks = 0;
            mainTicks = 0;
            pendingX = pendingY = 0;
            Canvas.Fill(TemplePalette.WHITE);
        }

        public void Step(double dt, GameInputAdapter input, TempleAudioAdapter audio)
        {
            if (input.ExitPressed) { WantsExit = true; return; }
            if (input.NewPressed) { Init(); Restart(); }
            if (input.ActionDown || input.RestartPressed)
            {
                gameOver = true;
                returning = true;
                beepTicks = scrollTicks = 0;
                audio?.Snd(0);
            }
            QueueDirection(input.DirectionX, input.DirectionY, dt);
            accumulator += Math.Max(0, dt);
            // 1ms scheduling preserves the Sleep(1) scroll and return animations.
            while (accumulator >= .001)
            {
                accumulator -= .001;
                time += .001;
                Tick(audio);
                if (++drawTicks >= 33) { drawTicks = 0; DrawFrame(audio); }
            }
        }

        void QueueDirection(int dx, int dy, double dt)
        {
            // TempleOS consumes OS repeated key-down messages, flushing queued input.
            // Unity supplies an explicit 500ms/33ms repeat adapter for held keys/touch.
            if (dx == 0 && dy == 0) { heldTime = 0; nextRepeat = 0; }
            else
            {
                if (dx != lastX || dy != lastY) { heldTime = 0; nextRepeat = 0; }
                heldTime += dt;
                if (heldTime >= nextRepeat)
                {
                    pendingX = dx;
                    pendingY = dx == 0 ? dy : 0;
                    nextRepeat = nextRepeat == 0 ? .5 : nextRepeat + .033;
                }
            }
            lastX = dx; lastY = dy;
        }

        void Tick(TempleAudioAdapter audio)
        {
            if (beepTicks > 0)
            {
                beepTicks--;
                audio?.Snd(beepTicks % 700 >= 200 ? 62 : 0);
                return;
            }
            if (returning)
            {
                screenTop = Math.Max(0, screenTop - 4);
                y = Math.Max(0, y - 4);
                x += Math.Sign(320 - x);
                if (screenTop == 0 && y == 0) Restart();
                return;
            }
            if (scrollTicks > 0)
            {
                screenTop += 2;
                if (y - screenTop <= NativeHeight / 2) scrollTicks = 0;
                return;
            }
            // The main loop sleeps ten milliseconds independently of DrawIt.
            if (++mainTicks < 10) return;
            mainTicks = 0;
            if (!gameOver)
            {
                x += 10 * pendingX;
                if (x >= NativeWidth) x -= NativeWidth;
                if (x < 0) x += NativeWidth;
                y += 10 * pendingY;
                pendingX = pendingY = 0;
                y += 2;
                screenTop++;
                if (y - screenTop > NativeHeight) scrollTicks = 1;
                if (y >= MapHeight)
                {
                    gameOver = true;
                    beepTicks = 700;
                    if (penalty <= best) { best = penalty; beepTicks = 1400; }
                }
            }
        }

        void DrawObject(int i)
        {
            if (types[i] == Wolf && Math.Abs(x - objectX[i]) > 3)
            {
                wolfCanvas.Fill();
                var sprite = time % 1 < .5 ? images[6] : images[7];
                sprite.PlotRotated(wolfCanvas, 24, (int)(.85 * 38), .4 * Math.Sin(7 * time), x < objectX[i]);
                Canvas.Blot(objectX[i] - 24, (int)(objectY[i] - screenTop - .85 * 38), wolfCanvas);
                if (objectY[i] - screenTop >= 0 && objectY[i] - screenTop < 480)
                    objectX[i] += 3 * Math.Sign(x - objectX[i]);
            }
            else
            {
                int id = types[i] == Tree ? 3 : types[i] == LittleRock ? 4 :
                    types[i] == BigRock ? 5 : types[i] == Wolf ? 6 : 9;
                images[id].Plot(Canvas, objectX[i], objectY[i] - screenTop);
            }
        }

        void DrawFrame(TempleAudioAdapter audio)
        {
            Canvas.Fill(TemplePalette.WHITE);
            for (int i = 0; i < ObjectCount; i++)
                if (objectY[i] - 32 <= y && y <= objectY[i]) DrawObject(i);
            collision = images[1].Collisions(Canvas, x, y - screenTop) > 0;
            if (!gameOver)
            {
                if (collision) penalty++;
                audio?.Snd(collision ? 58 : 0);
            }
            bool manDrawn = false;
            for (int i = 0; i < ObjectCount; i++)
            {
                if (!manDrawn && objectY[i] >= y) { DrawMan(); manDrawn = true; }
                DrawObject(i);
            }
            if (!manDrawn) DrawMan();
            DrawUpperChairLift();
            Canvas.Color = TemplePalette.BLACK;
            Canvas.Print(0, 0, "Penalty:" + penalty + " Best:" + best);
            if (gameOver && (int)(time * 2) % 2 == 0)
            {
                Canvas.Color = TemplePalette.RED;
                Canvas.Print((NativeWidth - 9 * 8) / 2, (NativeHeight - 8) / 2, "Game Over");
            }
        }

        void DrawMan() => images[collision ? 2 : 1].Plot(Canvas, x, y - screenTop);

        void DrawUpperChairLift()
        {
            int top = objectY[chair] - screenTop - 595;
            images[8].Plot(Canvas, objectX[chair], top + 13);
            Canvas.Thick = 2;
            // Bitmap plotting preserves CDC's drawing color; Sprite3 restores it.
            Canvas.Color = TemplePalette.BLACK;
            for (int px = -60; px < 640 + 60; px += 2)
            {
                int offset = px - objectX[chair];
                int yy = (int)(top - 400 + Math.Cosh(Math.Log(800) + (Math.Abs(offset) - 13) / 10000.0) + .1 * offset);
                if (offset <= -13 || offset >= 13)
                {
                    Canvas.PlotThick(px - 60, yy);
                    Canvas.PlotThick(px + 60, yy);
                }
            }
            Canvas.Thick = 1;
        }

        public void Render() { }

        public void Shutdown(TempleAudioAdapter audio)
        {
            audio?.StopAll();
            if (Application.isPlaying) { PlayerPrefs.SetInt(BestKey, best); PlayerPrefs.Save(); }
        }

        public static Texture2D CreateIcon()
        {
            var dc = new TempleCanvas(64, 64);
            dc.Fill(TemplePalette.WHITE);
            new BlackDiamondBitmap(1).Plot(dc, 32, 60);
            return dc.CreateTexture();
        }
    }
}
