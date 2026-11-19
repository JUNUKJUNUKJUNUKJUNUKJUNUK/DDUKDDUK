#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone.EditorTools
{
    /// <summary>핸드폰 UI를 오프스크린 렌더해 PNG로 저장하는 진단 도구.</summary>
    public static class PhoneDiagnostics
    {
        const int W = 1080;
        const int H = 1920;

        public static void RenderDemo()
        {
            var root = new GameObject("DemoDiagnostics", typeof(PhoneShell));
            var cameraObject = new GameObject("DemoCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            var shell = root.GetComponent<PhoneShell>();
            shell.Initialize();
            var dir = System.Environment.GetEnvironmentVariable("TTEOK_DEMO_DIAGNOSTICS");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Diagnostics");
            Directory.CreateDirectory(dir);

            void Capture(string name, Canvas canvas, int width, int height)
            {
                var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10f;
                try { Shot(camera, canvas, target, texture, Path.Combine(dir, name + ".png")); }
                finally
                {
                    camera.targetTexture = null;
                    Object.DestroyImmediate(target);
                    Object.DestroyImmediate(texture);
                }
            }

            try
            {
                var title = new TitleApp();
                shell.OpenApp(title);
                Capture("01-title", root.GetComponentInChildren<Canvas>(), 1920, 1080);
                SetPrivate(title, "settings", true);
                shell.RenderStack();
                Capture("02-settings", root.GetComponentInChildren<Canvas>(), 1920, 1080);
                shell.PushHome();
                shell.OpenApp(new HeroineApp());
                Capture("03-heroine", root.GetComponentInChildren<Canvas>(), W, H);

                var story = shell.Stories.Find("d_movie");
                var app = new StoryApp(story.activityId);
                var progress = shell.State.Progress(story.activityId);
                progress.revision = story.revision;
                if (app.UsesPhone(shell)) throw new System.InvalidOperationException("The movie prologue opened as a phone conversation.");
                progress.cursor = story.nodes.FindIndex(n => n.speaker == "소은 메시지");
                if (!app.UsesPhone(shell)) throw new System.InvalidOperationException("The movie messages failed to open on the phone.");
                shell.OpenApp(app);
                Capture("04-story-messages", root.GetComponentInChildren<Canvas>(), W, H);
                progress.cursor = story.nodes.FindIndex(n => n.location == "상영관" && n.type == "dialogue" &&
                    string.IsNullOrEmpty(n.branch));
                if (progress.cursor < 0)
                {
                    progress.cursor = story.nodes.FindIndex(n => n.location == "상영관" && n.type == "dialogue");
                    progress.branch = story.nodes[progress.cursor].branch;
                }
                if (app.UsesPhone(shell)) throw new System.InvalidOperationException("The theater scene failed to leave the phone.");
                shell.RenderStack();
                var backdrops = root.GetComponentsInChildren<RawImage>();
                if (!System.Array.Exists(backdrops, image => image.name == "SceneBackdrop" && image.texture.name == "Street"))
                    throw new System.InvalidOperationException("The theater scene did not bind the correct background.");
                Capture("05-cinema", root.GetComponentInChildren<Canvas>(), 1920, 1080);

                shell.PushHome();
                shell.State.RememberScene("상영관");
                shell.State.RememberScene("공원");
                shell.OpenApp(new PhotosApp());
                Capture("06-photos", root.GetComponentInChildren<Canvas>(), W, H);
                var game = SuikaGame.Create();
                try { Capture("07-game", game.GetComponentInChildren<Canvas>(), W, H); }
                finally { Object.DestroyImmediate(game.gameObject); }
                Debug.Log("[DemoDiagnostics] PASS: " + dir);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(cameraObject);
            }
        }

        [MenuItem("떡방앗간/스마트폰 UI 렌더 진단")]
        public static void RenderShots()
        {
            var font = PhoneTheme.GetFont();
            Debug.Log($"[Diag] font='{font.name}' 가={font.HasCharacter('가')} 소={font.HasCharacter('소')} 원={font.HasCharacter('원')}");

            var db = PhoneDatabaseLoader.Load();
            Debug.Log($"[Diag] heroines={db.heroines.Count} weekday={db.weekdayActivities.Count} threads={db.threads.Count} squestMoney={db.startMoney}");

            var shellGo = new GameObject("PhoneShell", typeof(PhoneShell));
            var shell = shellGo.GetComponent<PhoneShell>();
            shell.Initialize();

            foreach (var img in shellGo.GetComponentsInChildren<Image>(true))
            {
                if (img.name == "Screen" || img.name == "PhoneBody")
                {
                    var border = img.sprite != null ? img.sprite.border : Vector4.zero;
                    var srect = img.sprite != null ? img.sprite.rect : Rect.zero;
                    var ppu = img.sprite != null ? img.sprite.pixelsPerUnit : 0f;
                    Debug.Log($"[Diag] {img.name}: type={img.type} border={border} spriteRect={srect} ppu={ppu} mult={img.pixelsPerUnitMultiplier} rt={((RectTransform)img.transform).rect}");
                }
            }

            var canvas = shellGo.GetComponentInChildren<Canvas>();
            var camGo = new GameObject("DiagCamera", typeof(Camera));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.078f, 0.067f, 0.098f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 1000f;
            camGo.transform.position = new Vector3(0f, 0f, -100f);

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 50f;

            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            string dir = Path.Combine(Application.dataPath, "..", "Diagnostics");
            Directory.CreateDirectory(dir);

            // 캔버스 크기가 확정된 뒤 레이아웃되도록 타깃 텍스처를 먼저 연결한다.
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)canvas.transform);

            // 1) 홈
            shell.PushHome();
            Shot(cam, canvas, rt, tex, Path.Combine(dir, "01_home.png"));

            // 2) 메시지 목록
            shell.OpenApp(new MessagesApp());
            Shot(cam, canvas, rt, tex, Path.Combine(dir, "02_messages.png"));

            // 3) 채팅(임소은)
            var msg = new MessagesApp();
            SetPrivate(msg, "_openHeroineId", "soeun");
            shell.OpenApp(msg);
            Shot(cam, canvas, rt, tex, Path.Combine(dir, "03_chat_soeun.png"));

            // 4) 데이트 활동 목록(임소은)
            var date = new DateApp();
            SetPrivate(date, "_heroineId", "soeun");
            shell.OpenApp(date);
            Shot(cam, canvas, rt, tex, Path.Combine(dir, "04_date_soeun.png"));

            // 5) 데이트 확인 팝업
            var date2 = new DateApp();
            SetPrivate(date2, "_heroineId", "soeun");
            var heroine = db.FindHeroine("soeun");
            SetPrivate(date2, "_pending", heroine);
            SetPrivate(date2, "_pendingActivity", heroine.weekendActivities[0]);
            SetPrivate(date2, "_pendingWeekend", true);
            shell.OpenApp(date2);
            Shot(cam, canvas, rt, tex, Path.Combine(dir, "05_date_confirm.png"));

            // 6) 설정
            shell.OpenApp(new SettingsApp());
            Shot(cam, canvas, rt, tex, Path.Combine(dir, "06_settings.png"));

            int texts = shellGo.GetComponentsInChildren<Text>(true).Length;
            int images = shellGo.GetComponentsInChildren<Image>(true).Length;
            Debug.Log($"[Diag] Text={texts} Image={images}");

            cam.targetTexture = null;
            Object.DestroyImmediate(shellGo);
            Object.DestroyImmediate(camGo);
            Debug.Log($"[Diag] 렌더 완료 -> {dir}");
        }

        [MenuItem("떡방앗간/스토리 화면 렌더 진단")]
        public static void RenderStory()
        {
            var shellGo = new GameObject("StoryDiagnostics", typeof(PhoneShell));
            var cameraGo = new GameObject("StoryDiagnosticsCamera", typeof(Camera));
            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
            try
            {
                var shell = shellGo.GetComponent<PhoneShell>();
                shell.Initialize();
                var story = shell.Stories.Find("w_artshop");
                var progress = shell.State.Progress(story.activityId);
                progress.cursor = story.nodes.FindIndex(node => node.type == "dialogue" && node.speaker == "소은");
                shell.OpenApp(new StoryApp(story.activityId));

                var canvas = shellGo.GetComponentInChildren<Canvas>();
                var camera = cameraGo.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10f;
                var dir = Path.Combine(Application.dataPath, "..", "Diagnostics");
                Directory.CreateDirectory(dir);
                Shot(camera, canvas, target, texture, Path.Combine(dir, "08_story_intro.png"));
                progress.cursor = story.nodes.FindIndex(node => node.type == "choice");
                shell.RenderStack();
                Shot(camera, canvas, target, texture, Path.Combine(dir, "09_story_choices.png"));
                progress.cursor = story.nodes.Count;
                shell.RenderStack();
                Shot(camera, canvas, target, texture, Path.Combine(dir, "10_story_complete.png"));
                Debug.Log("[StoryDiagnostics] PASS: " + dir);
            }
            finally
            {
                Object.DestroyImmediate(shellGo);
                Object.DestroyImmediate(cameraGo);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(texture);
            }
        }

        [MenuItem("떡방앗간/수박게임 렌더 진단")]
        public static void RenderSuika()
        {
            var game = SuikaGame.Create();
            var canvas = game.GetComponentInChildren<Canvas>();

            var camGo = new GameObject("DiagCam", typeof(Camera));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.06f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 1000f;
            camGo.transform.position = new Vector3(0f, 0f, -100f);

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 50f;

            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            string dir = Path.Combine(Application.dataPath, "..", "Diagnostics");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "07_suika.png"), tex.EncodeToPNG());
            Debug.Log("[Diag] saved 07_suika.png");

            Object.DestroyImmediate(game.gameObject);
            Object.DestroyImmediate(camGo);
        }

        static void Shot(Camera cam, Canvas canvas, RenderTexture rt, Texture2D tex, string path)
        {
            cam.targetTexture = rt;
            cam.Render();                       // 캔버스 크기/앵커 확정
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)canvas.transform);
            Canvas.ForceUpdateCanvases();

            Audit(canvas, Path.GetFileNameWithoutExtension(path));

            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log($"[Diag] saved {Path.GetFileName(path)}");
        }

        static void Audit(Canvas canvas, string label)
        {
            int negatives = 0, invisibleText = 0, overflow = 0, textOverflow = 0;
            var root = (RectTransform)canvas.transform;

            foreach (var rt in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                var r = rt.rect;
                if (r.width < -0.5f || r.height < -0.5f)
                {
                    negatives++;
                    Debug.LogWarning($"[Audit:{label}] 음수 크기 {NodePath(rt)} {r.width:0.#}x{r.height:0.#}");
                }

                var txt = rt.GetComponent<Text>();
                if (txt != null && (r.height < 5f || r.width < 5f))
                {
                    invisibleText++;
                    Debug.LogWarning($"[Audit:{label}] 텍스트 안보임 '{txt.text}' {NodePath(rt)} {r.width:0.#}x{r.height:0.#}");
                }

                // 텍스트가 박스보다 세로로 길어 넘치는 경우
                if (txt != null && r.height >= 5f)
                {
                    float need = txt.preferredHeight;
                    if (need > r.height + 2f)
                    {
                        textOverflow++;
                        if (textOverflow <= 8)
                            Debug.LogWarning($"[Audit:{label}] 텍스트 넘침 '{Trim(txt.text)}' need={need:0.#} box={r.height:0.#} ({NodePath(rt)})");
                    }
                }

                // 캔버스(폰 스크린) 밖으로 크게 넘치는 요소 (스크롤처럼 클리핑되는 요소는 제외)
                bool clipped = rt.GetComponentInParent<RectMask2D>() != null;
                Vector3[] c = new Vector3[4];
                rt.GetWorldCorners(c);
                var local = root.InverseTransformPoint(c[0]);
                var local2 = root.InverseTransformPoint(c[2]);
                var rr = root.rect;
                if (!clipped && (local2.x > rr.xMax + 40f || local.x < rr.xMin - 40f ||
                    local2.y > rr.yMax + 40f || local.y < rr.yMin - 40f))
                {
                    overflow++;
                    if (overflow <= 6)
                        Debug.LogWarning($"[Audit:{label}] 화면 밖 {NodePath(rt)}");
                }
            }
            Debug.Log($"[Audit:{label}] negative={negatives} invisibleText={invisibleText} textOverflow={textOverflow} overflow={overflow}");
        }

        static string Trim(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\n", " ");
            return s.Length > 16 ? s.Substring(0, 16) + "…" : s;
        }

        static string NodePath(RectTransform rt)
        {
            string s = rt.name;
            var p = rt.parent;
            int guard = 0;
            while (p != null && p.GetComponent<Canvas>() == null && guard++ < 6)
            {
                s = p.name + "/" + s;
                p = p.parent;
            }
            return s;
        }

        static void SetPrivate(object target, string field, object value)
        {
            var f = target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null) f.SetValue(target, value);
            else Debug.LogWarning($"[Diag] 필드 없음: {field}");
        }
    }
}
#endif
