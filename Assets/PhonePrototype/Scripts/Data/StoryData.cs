using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TteokBangatgan.Phone
{
    [Serializable] public class StoryLibrary
    {
        public List<StoryData> stories = new List<StoryData>();

        public StoryData Find(string activityId) => stories.Find(s => s.activityId == activityId);

        public static StoryLibrary Load()
        {
            try
            {
                var path = Path.Combine(Application.streamingAssetsPath, "soeun_stories.json");
                return JsonUtility.FromJson<StoryLibrary>(File.ReadAllText(path)) ?? new StoryLibrary();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Story] 대본 로드 실패: " + e.Message);
                return new StoryLibrary();
            }
        }
    }

    [Serializable] public class StoryData
    {
        public string id, activityId, title, music, requiresActivity;
        public int minimumAffinity, revision;
        public int[] legacyCursors;
        public bool ending;
        public List<StoryNode> nodes = new List<StoryNode>();

        public string LockedReason(PhoneState state, HeroineData heroine)
        {
            if (state.AffinityOf(heroine) < minimumAffinity)
                return $"호감도 {minimumAffinity} 필요";
            if (!string.IsNullOrEmpty(requiresActivity) &&
                !state.Stories.Exists(s => s.activityId == requiresActivity && s.completed))
                return "모교 방문 완료 후";
            return null;
        }

        public static string EndingFor(int affinity) =>
            affinity >= 100 ? "promise" : affinity >= 70 ? "together" : "seoul";

        /// <summary>대사 한 줄의 음성 키 접두어. 지금 대본 파일(soeun_stories.json)은 임소은 전용이다.</summary>
        public const string VoicePrefix = "soeun";

        /// <summary>
        /// 대사 한 줄을 가리키는 음성 키. 규칙은 Docs/VOICE_NAMING.md.
        /// 노드 id가 있으면 "soeun_" + id, 없으면 "soeun_" + activityId + "_" + 순번(3자리).
        /// </summary>
        public string VoiceKey(int index)
        {
            if (index < 0 || index >= nodes.Count) return null;
            var nodeId = nodes[index].id;
            var tail = string.IsNullOrEmpty(nodeId) ? activityId + "_" + index.ToString("000") : nodeId;
            return VoicePrefix + "_" + SafeKey(tail);
        }

        static string SafeKey(string value)
        {
            var chars = value.ToLowerInvariant().ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (!(chars[i] >= 'a' && chars[i] <= 'z' || chars[i] >= '0' && chars[i] <= '9' || chars[i] == '_'))
                    chars[i] = '_';
            return new string(chars);
        }
    }

    [Serializable] public class StoryNode
    {
        public string id, type, text, speaker, branch, location, result;
        /// <summary>선택 값. 이 대사에서 보여 줄 소은의 표정 ID(SoeunExpression의 E01~E10). 비어 있으면 기본 그림.</summary>
        public string expression;
        public bool phone;
        public List<StoryOption> options = new List<StoryOption>();
    }

    /// <summary>
    /// 임소은(CHR03) 표정 ID. 기준: 전체기획서 통합본 v1.6의 CHR03 표정 세트 E01~E10.
    /// 그림은 Resources/Story/Art/Soeun_&lt;ID&gt;(예: Soeun_E03)에서 찾고, 없으면 기본 그림 Soeun을 쓴다.
    /// </summary>
    public static class SoeunExpression
    {
        public const string Default = "E01";      // 기본
        public const string Greeting = "E02";     // 인사
        public const string Curious = "E03";      // 호기심
        public const string Explaining = "E04";   // 설명
        public const string Satisfied = "E05";    // 작업 만족
        public const string GameConfident = "E06"; // 게임 자신감
        public const string Flustered = "E07";    // 칭찬에 당황
        public const string Laugh = "E08";        // 웃음
        public const string Anxious = "E09";      // 불안
        public const string Affection = "E10";    // 애정

        public static readonly string[] All =
            { Default, Greeting, Curious, Explaining, Satisfied, GameConfident, Flustered, Laugh, Anxious, Affection };

        public const string BaseArt = "Story/Art/Soeun";

        public static bool IsKnown(string id) => !string.IsNullOrEmpty(id) && Array.IndexOf(All, id) >= 0;

        /// <summary>표정 ID에 맞는 초상화를 불러온다. 모르는 ID이거나 그림이 아직 없으면 기본 그림으로 대체한다.</summary>
        public static Texture2D LoadPortrait(string id)
        {
            if (IsKnown(id))
            {
                var art = Resources.Load<Texture2D>(BaseArt + "_" + id);
                if (art != null) return art;
            }
            return Resources.Load<Texture2D>(BaseArt);
        }
    }

    [Serializable] public class StoryOption
    {
        public string text, branch;
    }

    [Serializable] public class StoryProgress
    {
        public string activityId, branch = "", result = "";
        public int cursor, revision;
        public bool completed;
        public List<string> choices = new List<string>();
        public List<string> completedBranches = new List<string>();

        public void Advance(StoryData story, StoryOption option = null)
        {
            if (completed) return;
            if (option != null)
            {
                branch = option.branch;
                choices ??= new List<string>();
                choices.Add(branch);
            }
            cursor++;
            Normalize(story);
        }

        public void Replay()
        {
            cursor = 0;
            branch = "";
            choices = new List<string>();
            completed = false;
        }

        public void Normalize(StoryData story)
        {
            if (revision == 0 && story.revision > 0 && story.legacyCursors?.Length > 0)
            {
                cursor = story.legacyCursors[Mathf.Clamp(cursor, 0, story.legacyCursors.Length - 1)];
                revision = story.revision;
            }
            cursor = Mathf.Clamp(cursor, 0, story.nodes.Count);
            while (cursor < story.nodes.Count)
            {
                var node = story.nodes[cursor];
                var matchesChoice = string.IsNullOrEmpty(node.branch) || node.branch == branch;
                var matchesResult = string.IsNullOrEmpty(node.result) || node.result == result;
                if (matchesChoice && matchesResult) break;
                cursor++;
            }
            if (cursor != story.nodes.Count) return;

            completed = true;
            var path = story.ending ? result : choices != null && choices.Count > 0 ? string.Join("/", choices) : branch;
            if (!string.IsNullOrEmpty(path) && !completedBranches.Contains(path))
                completedBranches.Add(path);
        }
    }
}
