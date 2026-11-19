#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone.EditorTools
{
    public static class SoeunChatEggChecks
    {
        const string Goodbye = "잘 보고 들어갈게";

        static void Require(bool value, string message)
        {
            if (!value) throw new InvalidOperationException("[SoeunChatEgg] " + message);
        }

        public static void Run()
        {
            var db = new PhoneDatabase();
            var state = new PhoneState(db);
            var thread = new ChatThreadData { heroineId = "soeun" };
            for (int i = 0; i < 9; i++)
                Require(!state.SendChatReply(thread, Goodbye, 100 + i * .2), "nine sends do not trigger");
            Require(state.SendChatReply(thread, Goodbye, 103), "tenth at exactly three seconds triggers");
            Require(thread.messages.Count == 11 && thread.messages[9].from == "me" &&
                thread.messages[10].from == "her" && thread.messages[10].text == "닥쳐", "reply follows tenth send");
            Require(!state.SendChatReply(thread, Goodbye, 103.01), "eleventh send does not spam another reply");
            var restored = JsonUtility.FromJson<ChatThreadData>(JsonUtility.ToJson(thread));
            Require(restored.messages[10].text == "닥쳐" && restored.messages[10].from == "her", "reply survives chat serialization");

            state = new PhoneState(db);
            thread = new ChatThreadData { heroineId = "soeun" };
            for (int i = 0; i < 9; i++) state.SendChatReply(thread, Goodbye, 100 + i * .3);
            Require(!state.SendChatReply(thread, Goodbye, 103.001), "three seconds exceeded does not trigger");
            Require(state.SendChatReply(thread, Goodbye, 103.1), "rolling window retains the nine recent sends");

            state = new PhoneState(db);
            thread = new ChatThreadData { heroineId = "soeun" };
            var other = new ChatThreadData { heroineId = "seokyung" };
            for (int i = 0; i < 12; i++)
            {
                Require(!state.SendChatReply(other, Goodbye, i * .1), "other heroine does not trigger");
                Require(!state.SendChatReply(thread, "다음에 또 보자", i * .1), "other reply does not count");
            }
            // Saved/dummy chat rows must never count as current user input.
            for (int i = 0; i < 20; i++) thread.messages.Add(new ChatMessageData { from = "me", text = Goodbye });
            for (int i = 0; i < 9; i++)
                Require(!state.SendChatReply(thread, Goodbye, 2 + i * .1), "historical rows do not count");
            Require(state.SendChatReply(thread, Goodbye, 2.9), "only ten live Soeun sends count");

            state = new PhoneState(db);
            thread = new ChatThreadData { heroineId = "soeun" };
            int triggers = 0;
            for (int i = 0; i < 20; i++) if (state.SendChatReply(thread, Goodbye, i * .1)) triggers++;
            Require(triggers == 2, "two complete bursts produce two replies");
            VerifyReplyButton();
            Debug.Log("[SoeunChatEggChecks] PASS: threshold, time boundary, rolling window, isolation, serialization and actual reply buttons");
        }

        static void VerifyReplyButton()
        {
            var root = new GameObject("SoeunChatEggValidation", typeof(PhoneShell));
            var cameraRoot = new GameObject("SoeunChatCapture", typeof(Camera));
            var target = new RenderTexture(1080, 1920, 24);
            var capture = new Texture2D(1080, 1920, TextureFormat.RGBA32, false);
            float oldTimeScale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                var shell = root.GetComponent<PhoneShell>();
                shell.Initialize();
                shell.State.Sound = false;
                shell.PushHome(); shell.OpenApp(new MessagesApp());
                Array.Find(root.GetComponentsInChildren<Button>(), b => b.name == "Row_soeun").onClick.Invoke();
                var thread = shell.Database.FindThread("soeun");
                int count = thread.messages.Count;
                int money = shell.State.Money, reputation = shell.State.Reputation;
                int affinity = shell.State.AffinityOf(shell.Database.FindHeroine("soeun"));
                double started = Time.realtimeSinceStartupAsDouble;
                for (int i = 0; i < 10; i++)
                {
                    var chip = Array.Find(root.GetComponentsInChildren<Button>(),
                        b => b.name == "Chip" && b.GetComponentInChildren<Text>().text == Goodbye);
                    Require(chip != null && chip.interactable, "reply remains clickable after rebuild");
                    chip.onClick.Invoke();
                }
                double elapsed = Time.realtimeSinceStartupAsDouble - started;
                Require(elapsed <= 3, "ten real callbacks complete within three seconds");
                Require(thread.messages.Count == count + 11 && thread.messages[thread.messages.Count - 1].text == "닥쳐",
                    "real reply button appends the heroine response with timescale zero");
                Require(shell.State.Money == money && shell.State.Reputation == reputation &&
                    shell.State.AffinityOf(shell.Database.FindHeroine("soeun")) == affinity, "game stats preserved");
                Require(shell.State.UnreadOf("soeun") == 0, "open conversation remains read");
                Require(Array.Exists(root.GetComponentsInChildren<Text>(), t => t.text == "닥쳐"), "response bubble is rendered");

                var canvas = Array.Find(root.GetComponentsInChildren<Canvas>(), c => c.name == "PhoneCanvas");
                var camera = cameraRoot.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.orthographic = true;
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 20;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                capture.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
                capture.Apply();
                RenderTexture.active = previous;
                string dir = Environment.GetEnvironmentVariable("SOEUN_CHAT_EGG_OUTPUT");
                if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Diagnostics", "SoeunChatEgg");
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, "soeun-chat-easter-egg.png"), capture.EncodeToPNG());
                File.WriteAllText(Path.Combine(dir, "ui-check.txt"), "Ten reply callbacks: " + elapsed.ToString("F3") + "s\nLast message: her / 닥쳐\nTime.timeScale: 0\n");
                Debug.Log("[SoeunChatEgg] UI PASS in " + elapsed.ToString("F3") + "s");
            }
            finally
            {
                Time.timeScale = oldTimeScale;
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(cameraRoot);
                UnityEngine.Object.DestroyImmediate(capture);
                target.Release(); UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
#endif
