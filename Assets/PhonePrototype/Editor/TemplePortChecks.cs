#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TteokBangatgan.Phone.Games;
using TteokBangatgan.Phone.Games.BlackDiamond;

namespace TteokBangatgan.Phone.EditorTools
{
    public static class TemplePortChecks
    {
        public static void Run()
        {
            BlackDiamondChecks.Run();
            FlapBatChecks.Run();
            string dir = Environment.GetEnvironmentVariable("TEMPLE_PORT_OUTPUT");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Diagnostics", "TemplePorts");
            Directory.CreateDirectory(dir);
            VerifySession(dir, 1080, 1920);
            VerifySession(dir, 1920, 1080);
            VerifySession(dir, 1440, 900);
            Debug.Log("[TemplePortChecks] PASS");
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("[TemplePortChecks] " + message);
        }

        static void VerifySession(string dir, int width, int height)
        {
            var root = new GameObject("TempleSessionValidation", typeof(PhoneShell));
            var cameraRoot = new GameObject("TempleCaptureCamera", typeof(Camera));
            var target = new RenderTexture(width, height, 24);
            var capture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                var shell = root.GetComponent<PhoneShell>();
                shell.Initialize();
                shell.PushHome(); shell.OpenApp(new GamesApp());
                foreach (var label in root.GetComponentsInChildren<Text>(true))
                    Require(!label.text.Contains("TempleOS") && !label.text.Contains("이식"),
                        "game list contains only player-facing descriptions");
                var camera = cameraRoot.GetComponent<Camera>();
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.targetTexture = target;
                var session = GameLauncher.Launch("blackdiamond", shell);
                var game = (BlackDiamondGame)session.Game;
                var canvas = session.GetComponentInChildren<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 20;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                session.ForceRenderNow();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                var raw = Array.Find(session.GetComponentsInChildren<RawImage>(), r => r.name == "NativePixelScreen");
                Require(raw != null && raw.texture.filterMode == FilterMode.Point, "native point sampling");
                Require(session.GetComponentsInChildren<LiquidGlassSurface>().Length == 0, "no glass in game viewport");
                var nativeRect = raw.rectTransform.rect;
                Require(Mathf.Abs(nativeRect.width / nativeRect.height - 640f / 472) < .0001f, "native aspect ratio");
                var touchLeft = Array.Find(session.GetComponentsInChildren<TouchHoldButton>(), b => b.name == "Left");
                Require(touchLeft != null, "left touch control exists");
                int startX = game.PlayerX;
                touchLeft.OnPointerDown(null);
                session.InputAdapter.PollFrame(false);
                game.Step(.01, session.InputAdapter, session.AudioAdapter);
                touchLeft.OnPointerUp(null);
                session.InputAdapter.PollFrame(false);
                Require(game.PlayerX == startX - 10 && !session.InputAdapter.LeftHeld, "touch input moves and releases");
                game.Step(1.0, session.InputAdapter, session.AudioAdapter);
                session.ForceRenderNow();
                camera.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                capture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                capture.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(dir, "blackdiamond-phone-" + width + "x" + height + ".png"), capture.EncodeToPNG());
                // Top-bar buttons retain their actual onClick callbacks.
                var restart = Array.Find(session.GetComponentsInChildren<Button>(), b => b.name == "RestartBtn");
                restart.onClick.Invoke(); session.InputAdapter.PollFrame(false);
                game.Step(.001, session.InputAdapter, session.AudioAdapter);
                Require(game.Returning, "restart button dispatches same-course return");
                var exit = Array.Find(session.GetComponentsInChildren<Button>(), b => b.name == "ExitBtn");
                exit.onClick.Invoke(); session.InputAdapter.PollFrame(false);
                game.Step(.001, session.InputAdapter, session.AudioAdapter);
                Require(game.WantsExit, "exit button dispatches exit");
                GameLauncher.CloseActive();
                Require(!GameLauncher.IsRunning, "session released");
                Require(Array.Exists(root.GetComponentsInChildren<Button>(true), b => b.name == "Game_blackdiamond"),
                    "exit restores game folder");
                Debug.Log("[TemplePortChecks] session PASS " + width + "x" + height);
            }
            finally
            {
                GameLauncher.CloseActive();
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(cameraRoot);
                UnityEngine.Object.DestroyImmediate(capture);
                target.Release(); UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
#endif
