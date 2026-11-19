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
    }

    [Serializable] public class StoryNode
    {
        public string id, type, text, speaker, branch, location, result;
        public bool phone;
        public List<StoryOption> options = new List<StoryOption>();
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
