#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using TteokBangatgan.Phone.Games;
using TteokBangatgan.Phone.Games.BlackDiamond;

namespace TteokBangatgan.Phone.EditorTools
{
    public static class BlackDiamondChecks
    {
        static void Require(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
            Debug.Log("[BlackDiamond] PASS " + message);
        }

        public static void Run()
        {
            string dir = Environment.GetEnvironmentVariable("TEMPLE_PORT_OUTPUT");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Diagnostics", "BlackDiamond");
            Directory.CreateDirectory(dir);
            CaptureOriginalState(dir);
            var wolf = new TempleCanvas(48, 38);
            new BlackDiamondBitmap(6).PlotRotated(wolf, 24, 32, .2, false);
            File.WriteAllBytes(Path.Combine(dir, "unity-wolf-rotated.raw"), wolf.Body);
            wolf.Fill();
            new BlackDiamondBitmap(6).PlotRotated(wolf, 24, 32, -.3, true);
            File.WriteAllBytes(Path.Combine(dir, "unity-wolf-mirrored.raw"), wolf.Body);
            var random = new TempleRandom(1);
            ulong[] expected = { 0x6c576fac43fd007c, 0x826886b3d8b65b80, 0x80ffbc6b4da8ce85,
                0xc08d37d3a0498718, 0x8d94065547a188c0 };
            foreach (var value in expected) Require(random.Next() == value, "64-bit HolyC deterministic PRNG");
            var game = new BlackDiamondGame(1);
            game.StartGame(null);
            var input = new GameInputAdapter { SkiMode = true };
            Require(game.NativeWidth == 640 && game.NativeHeight == 472, "WinBorder OFF + WinMax yields 640x472");
            int chairCount = 0;
            for (int i = 0; i < 128; i++)
            {
                Require(game.ObjectX(i) >= 0 && game.ObjectX(i) < 640 && game.ObjectY(i) >= 0 && game.ObjectY(i) < 3000,
                    "original object range " + i);
                if (game.ObjectType(i) == 4) chairCount++;
                if (i > 0) Require(game.ObjectY(i) >= game.ObjectY(i - 1), "sorted Y " + i);
            }
            Require(chairCount == 1, "exactly one chair lift");
            int[] savedX = new int[128], savedY = new int[128];
            for (int i = 0; i < 128; i++) { savedX[i] = game.ObjectX(i); savedY[i] = game.ObjectY(i); }
            input.PollFrame(false);
            for (int i = 0; i < 100; i++) game.Step(.01, input, null);
            Require(game.PlayerY == 200 && game.ScreenTop == 100, "100 main ticks produce y=200, scroll=100");
            input.SetTouchDirection(1, 0); input.PollFrame(false);
            game.Step(.01, input, null);
            Require(game.PlayerX == 330, "right key event moves ten pixels");
            input.SetTouchDirection(0, 0); input.PollFrame(false);
            var screen = game.Canvas.CreateTexture();
            File.WriteAllBytes(Path.Combine(dir, "blackdiamond-native.png"), screen.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(screen);

            // Pixel overlap detects only visible nontransparent skier pixels.
            var sprite = new BlackDiamondBitmap(1);
            var collision = new TempleCanvas(100, 100);
            collision.Fill(TemplePalette.WHITE);
            Require(sprite.Collisions(collision, 50, 60) == 0, "white snow does not collide");
            sprite.Plot(collision, 50, 60);
            Require(sprite.Collisions(collision, 50, 60) > 0, "original sprite pixels collide");
            Require(sprite.Collisions(collision, 95, 60) == 0, "transparent sprite margins do not collide");

            input.TriggerRestart(); input.PollFrame(false);
            game.Step(.001, input, null);
            Require(game.Returning, "space-equivalent restart begins return animation");
            input.PollFrame(false);
            for (int i = 0; i < 1000 && game.Returning; i++) game.Step(.001, input, null);
            Require(!game.Returning && game.PlayerY <= 2 && game.Penalty == 0, "restart returns to top with zero penalty");
            for (int i = 0; i < 128; i++) Require(game.ObjectY(i) == savedY[i], "restart keeps course " + i);
            input.TriggerNew(); input.PollFrame(false); game.Step(.001, input, null);
            bool different = false;
            for (int i = 0; i < 128; i++) different |= game.ObjectY(i) != savedY[i];
            Require(different, "Enter-equivalent New generates a new course");
            input.PollFrame(false);
            for (int i = 0; i < 2000 && !game.GameOver; i++) game.Step(.01, input, null);
            Require(game.GameOver && game.PlayerY >= 3000 && game.Best <= game.Penalty, "finish and minimum penalty record");
            input.TriggerExit(); input.PollFrame(false); game.Step(.01, input, null);
            Require(game.WantsExit, "Esc requests exit");
            game.Shutdown(null);
            Debug.Log("[BlackDiamondChecks] PASS");
        }

        static void CaptureOriginalState(string dir)
        {
            // Same source Init/Seed and state as the official TempleOS PixelCheck.
            var game = new BlackDiamondGame(1);
            game.StartGame(null);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            Type type = typeof(BlackDiamondGame);
            var saved = (int[])type.GetField("savedX", flags).GetValue(game);
            var current = (int[])type.GetField("objectX", flags).GetValue(game);
            Array.Copy(saved, current, saved.Length);
            type.GetField("x", flags).SetValue(game, 330);
            type.GetField("y", flags).SetValue(game, 200);
            type.GetField("screenTop", flags).SetValue(game, 100);
            type.GetField("penalty", flags).SetValue(game, 0);
            type.GetField("best", flags).SetValue(game, 9999);
            type.GetMethod("DrawFrame", flags).Invoke(game, new object[] { null });
            File.WriteAllBytes(Path.Combine(dir, "unity-blackdiamond-frame.raw"), game.Canvas.Body);
            var texture = game.Canvas.CreateTexture();
            File.WriteAllBytes(Path.Combine(dir, "unity-blackdiamond-seed1.png"), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            // Record wolf regions separately: these use the original machine's wall clock.
            using (var writer = new StreamWriter(Path.Combine(dir, "wolf-regions.csv")))
                for (int i = 0; i < 128; i++)
                    if (game.ObjectType(i) == 3)
                        writer.WriteLine(saved[i] + "," + (game.ObjectY(i) - 100));
            game.Shutdown(null);
        }
    }
}
#endif
