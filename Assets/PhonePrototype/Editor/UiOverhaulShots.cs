#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone.EditorTools
{
    /// <summary>
    /// UI 개선 결과(저장 창, 폰 올리기 오버레이, 히로인·사진·게임 앱)를 오프스크린으로 렌더해 PNG로 저장한다.
    /// Play 모드에 들어가지 않고, 시작하자마자 에디터 오디오를 음소거하므로 소리가 나지 않는다.
    /// 결과: 프로젝트/Diagnostics/UiOverhaul/*.png
    /// 명령줄: Unity -projectPath . -executeMethod TteokBangatgan.Phone.EditorTools.UiOverhaulShots.RunAndExit
    /// </summary>
    public static class UiOverhaulShots
    {
        const string SlotPrefix = "TteokBangatgan.Phone.Slot.";

        [MenuItem("떡방앗간/UI 개선 스크린샷")]
        public static void Run() => Capture();

        public static void RunAndExit()
        {
            int code = 0;
            try { Capture(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        static void Capture()
        {
            EditorUtility.audioMasterMute = true;
            AudioListener.volume = 0f;

            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Diagnostics", "UiOverhaul"));
            Directory.CreateDirectory(dir);
            var createdSlots = new List<string>();
            var root = new GameObject("UiOverhaulShots", typeof(PhoneShell));
            var cameraObject = new GameObject("UiOverhaulCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = PhoneTheme.Backdrop;
            camera.orthographic = true;
            try
            {
                var shell = root.GetComponent<PhoneShell>();
                shell.Initialize();
                PrepareState(shell);

                // 1) 타이틀 + 불러오기 창
                shell.PushHome();
                var titleApp = new TitleApp();
                shell.OpenApp(titleApp);
                Shot(camera, shell, dir, "01_title_menu", 1920, 1080);
                SetField(titleApp, "settings", true);
                shell.RenderStack();
                Shot(camera, shell, dir, "17_title_settings_text_speed", 1920, 1080);
                SetField(titleApp, "settings", false);

                // 2) 장면 (폰 없음, 하단 도구 막대)
                var story = shell.Stories.Find("d_movie");
                var app = new StoryApp(story.activityId);
                var progress = shell.State.Progress(story.activityId);
                progress.revision = story.revision;
                int scene = FindCursor(shell, app, progress, false, 1);
                int talk = FindCursor(shell, app, progress, true, 0);
                SetCursor(progress, scene);
                shell.PushHome();
                shell.OpenApp(app);
                Shot(camera, shell, dir, "02_story_scene_toolbar", 1920, 1080);

                // 대사 로그: 문자 대화를 지난 뒤의 장면에서 연다.
                SetCursor(progress, FindCursor(shell, app, progress, false, talk + 20));
                SetField(app, "backlog", true);
                shell.RenderStack();
                Shot(camera, shell, dir, "16_story_backlog", 1920, 1080);
                SetField(app, "backlog", false);
                SetCursor(progress, scene);
                shell.RenderStack();

                // 3) 저장 슬롯 (예시 기록 두 개를 임시로 만들고 끝나면 지운다)
                WriteSampleSlot(shell, 1, createdSlots);
                SetCursor(progress, talk);
                shell.RenderStack();
                WriteSampleSlot(shell, 2, createdSlots);
                SetCursor(progress, scene);
                shell.RenderStack();
                shell.OpenSaveLoad(SaveLoadMode.Save);
                Shot(camera, shell, dir, "03_save_window", 1920, 1080);
                CloseWindows();
                shell.OpenSaveLoad(SaveLoadMode.Load);
                Shot(camera, shell, dir, "04_load_window", 1920, 1080);
                CloseWindows();

                // 4) 문자 대화: 폰이 장면 위로 올라오는 중간 프레임과 다 올라온 상태
                SetCursor(progress, FindCursor(shell, app, progress, true, talk + 3));
                shell.RenderStack();
                SetSlide(shell, .18f, .22f);
                Shot(camera, shell, dir, "05_phone_rising_midframe", 1920, 1080);
                SetSlide(shell, .72f, .50f);
                Shot(camera, shell, dir, "06_phone_rising_overshoot", 1920, 1080);
                shell.RenderStack();
                Shot(camera, shell, dir, "07_phone_conversation_overlay", 1920, 1080);

                // 5) 장면에서 직접 꺼낸 폰 (홈 + 내려놓기 버튼)
                SetCursor(progress, scene);
                shell.PushHome();
                shell.OpenApp(app);
                shell.RaisePhone();
                Shot(camera, shell, dir, "08_phone_raised_home", 1920, 1080);

                // 6) 앱들 (장면 위 폰, 세로 화면으로 크게)
                shell.OpenApp(new HeroineApp());
                Shot(camera, shell, dir, "09_app_heroine", 1080, 1920);
                ScrollToBottom(shell);
                Shot(camera, shell, dir, "10_app_heroine_records", 1080, 1920);
                shell.Back();
                shell.OpenApp(new PhotosApp());
                Shot(camera, shell, dir, "11_app_photos_album", 1080, 1920);
                shell.Back();
                shell.OpenApp(new PhotosApp("화방"));
                Shot(camera, shell, dir, "12_app_photos_viewer", 1080, 1920);
                shell.Back();
                // 엔딩 앱: 아무 엔딩도 안 본 상태와, 한 엔딩(together)을 본 상태
                shell.OpenApp(new EndingsApp());
                Shot(camera, shell, dir, "18_app_endings_none", 1080, 1920);
                shell.Back();
                var endingStory = shell.Stories.stories.Find(s => s.ending);
                var endingProgress = shell.State.Progress(endingStory.activityId);
                bool addedEnding = !endingProgress.completedBranches.Contains("together");
                if (addedEnding) endingProgress.completedBranches.Add("together");
                shell.OpenApp(new EndingsApp());
                Shot(camera, shell, dir, "19_app_endings_seen", 1080, 1920);
                shell.Back();
                if (addedEnding) endingProgress.completedBranches.Remove("together");
                shell.OpenApp(new Games.GamesApp());
                Shot(camera, shell, dir, "13_app_games", 1080, 1920);
                shell.Back();
                shell.OpenApp(new SettingsApp());
                ScrollToBottom(shell);
                Shot(camera, shell, dir, "14_app_settings_save", 1080, 1920);
                shell.Back();
                shell.Back();
                shell.RaisePhone();
                shell.OpenApp(new HeroineApp());
                Shot(camera, shell, dir, "15_heroine_over_scene", 1920, 1080);
                Debug.Log("[UiOverhaulShots] saved to " + dir);
            }
            finally
            {
                CloseWindows();
                foreach (var key in createdSlots) PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        static void PrepareState(PhoneShell shell)
        {
            var state = shell.State;
            state.HasDemoAffinity = true;
            state.DemoAffinity = 58;
            foreach (var place in new[] { "떡집", "공원", "영화관 로비", "상영관", "걷는 골목", "화방 앞", "화방", "독립서점" })
                state.RememberScene(place);
            foreach (var id in new[] { "d_walk", "w_artshop" })
            {
                var story = shell.Stories.Find(id);
                var p = state.Progress(id);
                p.revision = story.revision;
                p.cursor = story.nodes.Count;
                p.Normalize(story);
            }
            var beer = state.Progress("d_beer");
            beer.revision = shell.Stories.Find("d_beer").revision;
            beer.cursor = 10;
        }

        static int FindCursor(PhoneShell shell, StoryApp app, StoryProgress progress, bool phone, int from)
        {
            var story = shell.Stories.Find(app.ActivityId);
            for (int i = from; i < story.nodes.Count; i++)
            {
                progress.cursor = i;
                progress.completed = false;
                progress.Normalize(story);
                var node = progress.completed ? null : story.nodes[progress.cursor];
                if (node == null) continue;
                if (phone && app.UsesPhone(shell)) { var found = progress.cursor; SetCursor(progress, 0); return found; }
                if (!phone && !app.UsesPhone(shell) && node.type != "stage" && node.type != "choice" && !string.IsNullOrEmpty(node.speaker))
                { var found = progress.cursor; SetCursor(progress, 0); return found; }
            }
            SetCursor(progress, 0);
            return from;
        }

        static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        static void SetCursor(StoryProgress progress, int cursor)
        {
            progress.completed = false;
            progress.cursor = cursor;
        }

        static void WriteSampleSlot(PhoneShell shell, int slot, List<string> created)
        {
            var key = SlotPrefix + slot + ".v1";
            if (PlayerPrefs.HasKey(key)) return;   // 사용자의 실제 기록은 건드리지 않는다.
            typeof(PhoneShell).GetMethod("CaptureResume", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(shell, null);
            var snapshot = typeof(PhoneState).GetMethod("Capture", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(shell.State, new object[] { shell.Database, true });
            PlayerPrefs.SetString(key, JsonUtility.ToJson(snapshot));
            created.Add(key);
        }

        static void SetSlide(PhoneShell shell, float slide, float dim)
        {
            var type = typeof(PhoneShell);
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            type.GetField("_slide", flags).SetValue(shell, slide);
            type.GetField("_dim", flags).SetValue(shell, dim);
            type.GetField("_raising", flags).SetValue(shell, true);
            type.GetMethod("AnimatePhone", flags).Invoke(shell, new object[] { 0f });
        }

        static void ScrollToBottom(PhoneShell shell)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var scroll in shell.GetComponentsInChildren<ScrollRect>())
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                scroll.verticalNormalizedPosition = 0f;
            }
        }

        static void CloseWindows()
        {
            foreach (var window in UnityEngine.Object.FindObjectsByType<SaveLoadWindow>(FindObjectsSortMode.None))
                UnityEngine.Object.DestroyImmediate(window.gameObject);
        }

        /// <summary>활성 캔버스를 정렬 순서대로 한 카메라에 겹쳐 렌더한다.</summary>
        static void Shot(Camera camera, PhoneShell shell, string dir, string name, int width, int height)
        {
            var canvases = new List<Canvas>();
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isActiveAndEnabled && c.isRootCanvas) canvases.Add(c);
            canvases.Sort((a, b) => a.sortingOrder.CompareTo(b.sortingOrder));

            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var modes = new List<RenderMode>();
            try
            {
                camera.targetTexture = target;
                for (int i = 0; i < canvases.Count; i++)
                {
                    modes.Add(canvases[i].renderMode);
                    canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                    canvases[i].worldCamera = camera;
                    canvases[i].planeDistance = 50f - i * 5f;
                }
                camera.Render();
                Canvas.ForceUpdateCanvases();
                foreach (var c in canvases) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)c.transform);
                Canvas.ForceUpdateCanvases();
                // 폰 위치는 캔버스 크기에 따라 계산되므로 레이아웃 확정 후 한 번 더 적용한다.
                typeof(PhoneShell).GetMethod("AnimatePhone", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(shell, new object[] { 0f });
                try
                {
                    var phone = canvases.Find(c => c.name == "PhoneCanvas");
                    var source = phone != null ? phone : canvases.Count > 0 ? canvases[0] : null;
                    if (source != null) shell.GlassBackdrop.CaptureNow(source, width, height);
                }
                catch (Exception e) { Debug.LogWarning("[UiOverhaulShots] glass capture skipped: " + e.Message); }
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), texture.EncodeToPNG());
            }
            finally
            {
                for (int i = 0; i < modes.Count; i++)
                {
                    canvases[i].renderMode = modes[i];
                    canvases[i].worldCamera = null;
                }
                camera.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
#endif
