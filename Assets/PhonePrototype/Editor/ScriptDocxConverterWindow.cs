using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TteokBangatgan.Phone.EditorTools
{
    /// <summary>
    /// 메뉴 "떡방앗간/대본 변환 (docx → JSON)". .docx 대본을 StoryData JSON으로 바꿔 별도 파일로 저장한다.
    /// 기존 StreamingAssets/soeun_stories.json은 읽기만 하고(비교용) 덮어쓰지 않는다.
    /// 규칙과 한계: Assets/PhonePrototype/Docs/SCRIPT_CONVERTER.md
    /// </summary>
    public sealed class ScriptDocxConverterWindow : EditorWindow
    {
        const string ExistingJson = "Assets/StreamingAssets/soeun_stories.json";

        string docxPath = "";
        string activityIds = "";
        string outputPath = "";
        string log = "";
        Vector2 scroll;

        [MenuItem("떡방앗간/대본 변환 (docx → JSON)")]
        static void Open() => GetWindow<ScriptDocxConverterWindow>("대본 변환");

        void OnGUI()
        {
            EditorGUILayout.LabelField("작가 대본(.docx)을 soeun_stories.json 형식으로 바꿉니다. 기존 JSON은 덮어쓰지 않습니다.",
                EditorStyles.wordWrappedLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                docxPath = EditorGUILayout.TextField("대본 파일", docxPath);
                if (GUILayout.Button("찾기", GUILayout.Width(52)))
                {
                    var picked = EditorUtility.OpenFilePanel("대본 선택", Path.GetDirectoryName(docxPath) ?? "", "docx");
                    if (!string.IsNullOrEmpty(picked))
                    {
                        docxPath = picked;
                        if (string.IsNullOrEmpty(outputPath)) outputPath = DefaultOutput(picked);
                    }
                }
            }
            activityIds = EditorGUILayout.TextField(new GUIContent("activityId",
                "문서 안 이야기 순서대로 쉼표로 구분. 예: d_walk, d_movie. 비교는 같은 activityId의 기존 이야기와 합니다."), activityIds);
            outputPath = EditorGUILayout.TextField("출력 JSON", outputPath);

            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(docxPath)))
            {
                if (GUILayout.Button("변환하고 기존 JSON과 비교"))
                    log = Run(docxPath, activityIds.Split(',').Select(s => s.Trim()).ToArray(), outputPath);
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.TextArea(log, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }

        static string DefaultOutput(string docx) => Path.GetFullPath(Path.Combine(Application.dataPath, "..",
            "Diagnostics", "ScriptConverter", Path.GetFileNameWithoutExtension(docx) + ".json"));

        /// <summary>변환 → JSON 저장 → 같은 activityId의 기존 이야기와 비교한 보고서(.report.txt)를 옆에 저장한다.</summary>
        public static string Run(string docx, string[] ids, string output)
        {
            try
            {
                if (string.IsNullOrEmpty(output)) output = DefaultOutput(docx);
                var full = Path.GetFullPath(output);
                if (string.Equals(full, Path.GetFullPath(ExistingJson), StringComparison.OrdinalIgnoreCase))
                    return "기존 soeun_stories.json에는 쓰지 않습니다. 다른 출력 경로를 지정해 주세요.";

                var result = ScriptDocxConverter.Convert(ScriptDocxConverter.ReadParagraphs(docx), ids);
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.WriteAllText(full, ScriptDocxConverter.ToJson(result.stories), new UTF8Encoding(false));

                var report = new StringBuilder();
                report.AppendLine($"대본: {docx}");
                report.AppendLine($"출력: {full}");
                foreach (var s in result.stories)
                    report.AppendLine($"이야기 {s.activityId}: \"{s.title}\" {s.nodes.Count}줄");
                foreach (var w in result.warnings) report.AppendLine("경고: " + w);

                // 쓴 파일을 게임과 같은 방식(JsonUtility)으로 다시 읽어 형식이 맞는지 확인한다.
                var reloaded = JsonUtility.FromJson<StoryLibrary>(File.ReadAllText(full));
                report.AppendLine($"JsonUtility 재로드: 이야기 {reloaded?.stories.Count ?? 0}개, 줄 {reloaded?.stories.Sum(s => s.nodes.Count) ?? 0}개");

                var existing = JsonUtility.FromJson<StoryLibrary>(File.ReadAllText(ExistingJson));
                foreach (var s in result.stories)
                {
                    var old = existing?.Find(s.activityId);
                    report.AppendLine(old == null
                        ? $"== {s.activityId}: 기존 JSON에 같은 activityId가 없어 비교하지 않음"
                        : ScriptDocxConverter.Compare(s, old));
                }
                var text = report.ToString();
                File.WriteAllText(Path.ChangeExtension(full, ".report.txt"), text, new UTF8Encoding(false));
                return text;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return "변환 실패: " + e.Message;
            }
        }

        /// <summary>
        /// 바탕 화면 대본 5편을 한 번에 변환·비교한다(검증용). 결과: Diagnostics/ScriptConverter/
        /// 명령줄: -executeMethod TteokBangatgan.Phone.EditorTools.ScriptDocxConverterWindow.VerifySamplesAndExit
        /// </summary>
        public static void VerifySamplesAndExit()
        {
            int code = 0;
            try
            {
                var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
                var samples = new (string file, string[] ids)[]
                {
                    ("임소은 평일데이트 - 노래방 개정본.docx", new[] { "d_karaoke" }),
                    ("임소은 평일데이트 - 간단한 맥주 개정본.docx", new[] { "d_beer" }),
                    ("임소은 주말데이트 - 화방과 독립서점.docx", new[] { "w_artshop" }),
                    ("임소은_평일_산책과영화_데이트_수정본.docx", new[] { "d_walk", "d_movie" }),
                };
                foreach (var (file, ids) in samples)
                {
                    var path = Path.Combine(folder, file);
                    if (!File.Exists(path)) { Debug.LogWarning("[ScriptConverter] 없음: " + path); continue; }
                    Debug.Log("[ScriptConverter]\n" + Run(path, ids, DefaultOutput(path)));
                }
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
