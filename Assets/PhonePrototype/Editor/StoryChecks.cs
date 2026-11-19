#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone.EditorTools
{
    public static class StoryChecks
    {
        [MenuItem("떡방앗간/소은 대본 흐름 검증")]
        public static void Run()
        {
            try
            {
                var library = StoryLibrary.Load();
                Require(library.stories.Count == 7, "all seven stories load");
                int paths = 0;
                foreach (var story in library.stories)
                {
                    Require(story.nodes.Select(n => n.id).Distinct().Count() == story.nodes.Count, "unique node ids");
                    var results = story.ending ? new[] { "seoul", "together", "promise" } : new[] { "" };
                    foreach (var result in results)
                        paths += CheckPaths(story, new StoryProgress { activityId = story.activityId, result = result });
                    if (story.revision == 1)
                    {
                        var choice = story.nodes.FindIndex(node => node.type == "choice");
                        var legacyChoice = Array.IndexOf(story.legacyCursors, choice);
                        Require(legacyChoice >= 0, "legacy choice is still reachable");
                        var legacy = new StoryProgress { cursor = legacyChoice };
                        legacy.Normalize(story);
                        Require(legacy.cursor == choice && legacy.revision == 1, "old cursor maps onto revised choice");
                        legacy.cursor = story.nodes.Count - 1;
                        legacy.branch = "③";
                        legacy.Normalize(story);
                        Require(legacy.cursor == story.nodes.Count - 1, "revised cursor is migrated once");
                    }
                    if (story.ending)
                    {
                        var savedEnding = new StoryProgress { cursor = 7, result = "seoul" };
                        savedEnding.Normalize(story);
                        Require(story.nodes[savedEnding.cursor].location.Contains("그다음 날") &&
                                savedEnding.result == "seoul", "old ending resumes at the final meeting");
                    }
                    if (!string.IsNullOrEmpty(story.music)) RequireClip(story.music);
                }
                Require(paths == 16, "all branches and endings are reachable");
                RequireClip("Advance");
                RequireClip("Choice");
                RequireClip("Save");
                foreach (var cue in new[] { "Title", "TitleAlt", "Interface", "Confirm", "Message", "Ping" })
                    RequireClip(cue);
                Require(Resources.Load<Texture2D>("Story/Art/TitleArt") != null, "title artwork imports");
                Require(Resources.Load<Texture2D>("Story/Art/Soeun") != null, "portrait imports");

                var go = new GameObject("StoryCheckShell", typeof(PhoneShell));
                try
                {
                    var shell = go.GetComponent<PhoneShell>();
                    shell.Initialize();
                    Require(shell.State.TotalUnread() == 2, "hidden heroines excluded from unread count");
                    var movie = shell.Database.weekdayActivities.Find(a => a.id == "d_movie");
                    var heroine = shell.Database.FindHeroine("soeun");
                    var campus = heroine.weekendActivities.Find(a => a.id == "w_campus");
                    var observatory = heroine.weekendActivities.Find(a => a.id == "w_observatory");

                    shell.OpenApp(new DateApp());
                    var rows = go.GetComponentsInChildren<Button>().Where(b => b.name.StartsWith("A_", StringComparison.Ordinal)).ToArray();
                    Require(rows.Length == 11 && rows.Count(b => b.interactable) == 6, "authored dates enabled; observatory starts locked");

                    int before = shell.State.Money;
                    int messages = shell.Database.FindThread("soeun").messages.Count;
                    Confirm(shell, heroine, movie);
                    Require(shell.State.Money == before - movie.cost, "first movie costs exactly once");
                    shell.State.Money = 0;
                    Confirm(shell, heroine, movie);
                    Require(shell.State.Money == 0, "resume succeeds even with zero balance");
                    Require(shell.Database.FindThread("soeun").messages.Count == messages + 1, "resume does not append another message");

                    shell.State.Stories.Clear();
                    Confirm(shell, heroine, movie);
                    Require(shell.State.Money == 0 && shell.State.Stories.Count == 0, "insufficient funds does not start a story");
                    Confirm(shell, heroine, shell.Database.weekdayActivities.Find(a => a.id == "d_walk"));
                    Require(shell.State.Money == 0 && shell.State.Stories.Count == 1, "free walk works with zero money");
                    Confirm(shell, heroine, heroine.weekendActivities.Find(a => a.id == "w_aquarium"));
                    Require(shell.State.Stories.Count == 1, "unsupported activity cannot start");

                    shell.State.Money = before;
                    Confirm(shell, heroine, observatory);
                    Require(shell.State.Money == before && shell.State.Stories.Count == 1, "ending requires campus completion");
                    shell.State.HasDemoAffinity = true;
                    shell.State.DemoAffinity = 35;
                    Confirm(shell, heroine, campus);
                    Require(shell.State.Stories.Count == 1, "campus requires affinity 40");
                    shell.State.DemoAffinity = 40;
                    Confirm(shell, heroine, campus);
                    var campusProgress = shell.State.Progress("w_campus");
                    campusProgress.cursor = library.Find("w_campus").nodes.Count;
                    campusProgress.Normalize(library.Find("w_campus"));
                    Confirm(shell, heroine, observatory);
                    Require(shell.State.Money == before, "observatory requires affinity 55");
                    shell.State.DemoAffinity = 70;
                    Confirm(shell, heroine, observatory);
                    Require(shell.State.Progress("w_observatory").result == "together", "ending selection is recorded");
                    Require(StoryData.EndingFor(69) == "seoul" && StoryData.EndingFor(99) == "together" &&
                            StoryData.EndingFor(100) == "promise", "ending affinity boundaries");
                }
                finally { UnityEngine.Object.DestroyImmediate(go); }
                Debug.Log("[StoryChecks] PASS: " + paths + " paths; serialization; payment; unlocks; ending thresholds; audio and art.");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
        }

        static int CheckPaths(StoryData story, StoryProgress progress)
        {
            progress.Normalize(story);
            while (!progress.completed)
            {
                var node = story.nodes[progress.cursor];
                Require(string.IsNullOrEmpty(node.branch) || node.branch == progress.branch, "choice isolation");
                Require(string.IsNullOrEmpty(node.result) || node.result == progress.result, "ending isolation");
                if (node.type == "choice")
                {
                    Require(node.options.Count >= 2, "choice offers alternatives");
                    return node.options.Sum(option =>
                    {
                        var next = RoundTrip(progress);
                        next.Advance(story, option);
                        return CheckPaths(story, next);
                    });
                }
                progress.Advance(story);
                progress = RoundTrip(progress);
            }

            var expected = story.ending ? progress.result : string.Join("/", progress.choices);
            Require(string.IsNullOrEmpty(expected) || progress.completedBranches.SequenceEqual(new[] { expected }),
                "completed outcome survives serialization");
            return 1;
        }

        static StoryProgress RoundTrip(StoryProgress progress) =>
            JsonUtility.FromJson<StoryProgress>(JsonUtility.ToJson(progress));

        static void RequireClip(string cue)
        {
            var clip = Resources.Load<AudioClip>("Story/Audio/" + cue);
            Require(clip != null && clip.length > 0, cue + " imports as a playable clip");
        }

        static void Confirm(PhoneShell shell, HeroineData heroine, ActivityData activity)
        {
            var date = new DateApp();
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(DateApp).GetField("_pending", flags).SetValue(date, heroine);
            typeof(DateApp).GetField("_pendingActivity", flags).SetValue(date, activity);
            typeof(DateApp).GetMethod("Confirm", flags).Invoke(date, new object[] { shell });
        }

        static void Require(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("[StoryChecks] FAIL: " + label);
        }
    }
}
#endif
