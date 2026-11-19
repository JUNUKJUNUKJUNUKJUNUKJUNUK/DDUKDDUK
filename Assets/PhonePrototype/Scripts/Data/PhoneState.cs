using System.Collections.Generic;
using System;
using UnityEngine;

namespace TteokBangatgan.Phone
{
    /// <summary>핸드폰 UI의 런타임 상태(보유금·평판·읽음 여부·설정).</summary>
    public class PhoneState
    {
        public int Money;
        public int Reputation;
        public bool Sound = true;
        public bool AlternateTitleMusic;
        public float MasterVolume = 1f;
        public float MusicVolume = .36f;
        public float EffectsVolume = .58f;
        public bool HasDemoAffinity;
        public int DemoAffinity;

        public int AffinityOf(HeroineData heroine) =>
            HasDemoAffinity && heroine.id == "soeun" ? DemoAffinity : heroine.affinity;
        public bool Vibration = true;
        public bool Notifications = true;
        public int VibrationToggles;   // 이스터에그용 진동 토글 횟수

        readonly Queue<double> _soeunGoodbyeTimes = new Queue<double>(10);

        /// <summary>실제 답장 전송을 기록한다. 시간은 일시정지와 무관한 단조 증가 시계를 사용한다.</summary>
        public bool SendChatReply(ChatThreadData thread, string text, double sentAt)
        {
            thread.messages.Add(new ChatMessageData { from = "me", text = text });
            if (thread.heroineId != "soeun" || text != "잘 보고 들어갈게") return false;

            while (_soeunGoodbyeTimes.Count > 0 && sentAt - _soeunGoodbyeTimes.Peek() > 3.0)
                _soeunGoodbyeTimes.Dequeue();
            _soeunGoodbyeTimes.Enqueue(sentAt);
            if (_soeunGoodbyeTimes.Count < 10) return false;

            _soeunGoodbyeTimes.Clear();
            thread.messages.Add(new ChatMessageData { from = "her", text = "닥쳐" });
            return true;
        }

        public List<StoryProgress> Stories = new List<StoryProgress>();
        public List<string> VisitedScenes { get; private set; } = new List<string>();
        public bool HasSave { get; private set; }

        public bool RememberScene(string location)
        {
            if (VisitedScenes.Contains(location)) return false;
            VisitedScenes.Add(location);
            return true;
        }

        public StoryProgress Progress(string activityId)
        {
            var progress = Stories.Find(s => s.activityId == activityId);
            if (progress == null) { progress = new StoryProgress { activityId = activityId }; Stories.Add(progress); }
            return progress;
        }

        const string SaveKey = "TteokBangatgan.Phone.Save.v1";
        [Serializable] class Snapshot
        {
            public int version = 1;
            public int money, reputation;
            public bool sound, vibration, notifications, hasDemoAffinity;
            public int demoAffinity;
            public bool alternateTitleMusic;
            public bool hasAudioLevels;
            public bool tracksGameStarted, gameStarted;
            public float masterVolume, musicVolume, effectsVolume;
            public List<string> visitedScenes;
            public List<StoryProgress> stories;
            public List<ChatThreadData> threads;
        }

        public void Save(PhoneDatabase db, bool startGame = true)
        {
            if (!Application.isPlaying) return;
            foreach (var thread in db.threads) thread.unread = UnreadOf(thread.heroineId);
            var snapshot = new Snapshot { money = Money, reputation = Reputation, sound = Sound,
                vibration = Vibration, notifications = Notifications,
                hasDemoAffinity = HasDemoAffinity, demoAffinity = DemoAffinity,
                alternateTitleMusic = AlternateTitleMusic,
                tracksGameStarted = true, gameStarted = HasSave || startGame,
                hasAudioLevels = true, masterVolume = MasterVolume, musicVolume = MusicVolume,
                effectsVolume = EffectsVolume, visitedScenes = VisitedScenes, stories = Stories, threads = db.threads };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(snapshot));
            PlayerPrefs.Save();
            HasSave = snapshot.gameStarted;
        }

        public void Restore(PhoneDatabase db)
        {
            if (!Application.isPlaying || !PlayerPrefs.HasKey(SaveKey)) return;
            try
            {
                var saved = JsonUtility.FromJson<Snapshot>(PlayerPrefs.GetString(SaveKey));
                if (saved == null || saved.version != 1 || saved.money < 0 || saved.stories == null || saved.threads == null)
                    throw new InvalidOperationException("저장 데이터 형식이 올바르지 않습니다.");
                foreach (var progress in saved.stories)
                    if (progress == null || progress.completedBranches == null || string.IsNullOrEmpty(progress.activityId))
                        throw new InvalidOperationException("대본 진행 데이터가 올바르지 않습니다.");
                foreach (var thread in saved.threads)
                    if (thread == null || thread.messages == null || thread.replies == null)
                        throw new InvalidOperationException("메시지 데이터가 올바르지 않습니다.");
                Money = saved.money; Reputation = saved.reputation;
                Sound = saved.sound; Vibration = saved.vibration; Notifications = saved.notifications;
                AlternateTitleMusic = saved.alternateTitleMusic;
                if (saved.hasAudioLevels)
                {
                    MasterVolume = Mathf.Clamp01(saved.masterVolume);
                    MusicVolume = Mathf.Clamp01(saved.musicVolume);
                    EffectsVolume = Mathf.Clamp01(saved.effectsVolume);
                }
                HasDemoAffinity = saved.hasDemoAffinity;
                DemoAffinity = Mathf.Clamp(saved.demoAffinity, 0, 100);
                Stories = saved.stories;
                db.threads = saved.threads;
                ResetThreads(db);
                VisitedScenes = saved.visitedScenes ?? new List<string>();
                HasSave = !saved.tracksGameStarted || saved.gameStarted;
            }
            catch (Exception e) { Debug.LogWarning("[Phone] 저장 데이터를 읽지 못해 기본값을 사용합니다: " + e.Message); }
        }

        readonly HashSet<string> _readThreads = new HashSet<string>();
        readonly Dictionary<string, int> _unread = new Dictionary<string, int>();

        public PhoneState(PhoneDatabase db)
        {
            Money = db.startMoney;
            Reputation = db.reputation;
            ResetThreads(db);
        }

        public void ResetThreads(PhoneDatabase db)
        {
            _readThreads.Clear();
            _unread.Clear();
            if (db.threads == null) return;
            foreach (var t in db.threads)
            {
                if (!db.ActiveHeroines().Exists(h => h.id == t.heroineId)) continue;
                _unread[t.heroineId] = t.unread;
                if (t.unread <= 0) _readThreads.Add(t.heroineId);
            }
        }

        public int UnreadOf(string heroineId)
        {
            return _unread.TryGetValue(heroineId, out var n) ? n : 0;
        }

        public bool IsRead(string heroineId) => _readThreads.Contains(heroineId);

        public void MarkRead(string heroineId)
        {
            _readThreads.Add(heroineId);
            _unread[heroineId] = 0;
        }

        public int TotalUnread()
        {
            int sum = 0;
            foreach (var kv in _unread) sum += kv.Value;
            return sum;
        }
    }

    public static class PhoneFormat
    {
        public static string Money(int amount)
        {
            return amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + "원";
        }
    }
}
