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

        // ---------------------------------------------------------------- 글자 속도
        public static readonly string[] TextSpeedNames = { "느리게", "보통", "빠르게", "즉시" };
        static readonly float[] TextSpeedCps = { 20f, 40f, 80f, 0f };
        /// <summary>0=느리게 1=보통 2=빠르게 3=즉시. 환경 설정이므로 슬롯을 불러와도 바뀌지 않는다.</summary>
        public int TextSpeed = 1;
        /// <summary>초당 표시 글자 수. 0이면 한 번에 표시한다.</summary>
        public float TextCharsPerSecond => TextSpeedCps[Mathf.Clamp(TextSpeed, 0, TextSpeedCps.Length - 1)];
        public string TextSpeedName => TextSpeedNames[Mathf.Clamp(TextSpeed, 0, TextSpeedNames.Length - 1)];

        // ---------------------------------------------------------------- 읽은 대사 (스킵용)
        // 어느 저장 슬롯을 불러와도 공유하는 시스템 기록이므로 별도 키에 둔다.
        const string ReadLinesKey = "TteokBangatgan.Phone.ReadLines.v1";
        HashSet<string> _readLines;

        HashSet<string> ReadLines
        {
            get
            {
                if (_readLines != null) return _readLines;
                _readLines = new HashSet<string>();
                if (Application.isPlaying && PlayerPrefs.HasKey(ReadLinesKey))
                    foreach (var key in PlayerPrefs.GetString(ReadLinesKey).Split('\n'))
                        if (key.Length > 0) _readLines.Add(key);
                return _readLines;
            }
        }

        public static string LineKey(string activityId, int cursor) => activityId + ":" + cursor;
        public bool IsLineRead(string key) => ReadLines.Contains(key);
        public void MarkLineRead(string key) => ReadLines.Add(key);
        public void ShareReadLines(PhoneState other) => other._readLines = ReadLines;

        void SaveReadLines()
        {
            if (_readLines == null) return;
            PlayerPrefs.SetString(ReadLinesKey, string.Join("\n", _readLines));
        }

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
        const string SlotKeyPrefix = "TteokBangatgan.Phone.Slot.";
        /// <summary>수동 저장 슬롯 개수. 슬롯 번호 0은 자동 저장을 뜻한다.</summary>
        public const int ManualSlotCount = 6;
        public const int AutoSlot = 0;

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
            // 저장 창 표시 및 이어 하기 위치 (이전 저장 데이터에는 없을 수 있음)
            public long savedAtTicks;
            public string summary, location, resumeActivity;
            public bool hasTextSpeed;
            public int textSpeed;
        }

        /// <summary>저장 시점의 진행 위치. 셸이 저장 직전에 갱신한다.</summary>
        public string ResumeActivity { get; set; } = "";
        public string ResumeSummary { get; set; } = "";
        public string ResumeLocation { get; set; } = "";

        static string KeyFor(int slot) => slot == AutoSlot ? SaveKey : SlotKeyPrefix + slot + ".v1";

        Snapshot Capture(PhoneDatabase db, bool gameStarted)
        {
            foreach (var thread in db.threads) thread.unread = UnreadOf(thread.heroineId);
            return new Snapshot { money = Money, reputation = Reputation, sound = Sound,
                vibration = Vibration, notifications = Notifications,
                hasDemoAffinity = HasDemoAffinity, demoAffinity = DemoAffinity,
                alternateTitleMusic = AlternateTitleMusic,
                tracksGameStarted = true, gameStarted = gameStarted,
                hasAudioLevels = true, masterVolume = MasterVolume, musicVolume = MusicVolume,
                effectsVolume = EffectsVolume, visitedScenes = VisitedScenes, stories = Stories, threads = db.threads,
                savedAtTicks = DateTime.Now.Ticks, summary = ResumeSummary ?? "", location = ResumeLocation ?? "",
                resumeActivity = ResumeActivity ?? "", hasTextSpeed = true, textSpeed = TextSpeed };
        }

        /// <summary>자동 저장.</summary>
        public void Save(PhoneDatabase db, bool startGame = true)
        {
            if (!Application.isPlaying) return;
            var snapshot = Capture(db, HasSave || startGame);
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(snapshot));
            SaveReadLines();
            PlayerPrefs.Save();
            HasSave = snapshot.gameStarted;
        }

        /// <summary>수동 저장 슬롯(1..ManualSlotCount)에 현재 진행을 기록한다.</summary>
        public bool SaveSlot(PhoneDatabase db, int slot)
        {
            if (!Application.isPlaying || slot < 1 || slot > ManualSlotCount) return false;
            PlayerPrefs.SetString(KeyFor(slot), JsonUtility.ToJson(Capture(db, true)));
            PlayerPrefs.Save();
            return true;
        }

        public static void DeleteSlot(int slot)
        {
            if (slot < 1 || slot > ManualSlotCount) return;
            PlayerPrefs.DeleteKey(KeyFor(slot));
            PlayerPrefs.Save();
        }

        public void Restore(PhoneDatabase db)
        {
            if (!Application.isPlaying || !PlayerPrefs.HasKey(SaveKey)) return;
            try { Apply(db, Parse(PlayerPrefs.GetString(SaveKey)), applyOptions: true); }
            catch (Exception e) { Debug.LogWarning("[Phone] 저장 데이터를 읽지 못해 기본값을 사용합니다: " + e.Message); }
        }

        /// <summary>슬롯을 불러온다. 소리·볼륨 같은 환경 설정은 덮어쓰지 않는다.</summary>
        public bool LoadSlot(PhoneDatabase db, int slot)
        {
            if (!Application.isPlaying || !PlayerPrefs.HasKey(KeyFor(slot))) return false;
            try
            {
                Apply(db, Parse(PlayerPrefs.GetString(KeyFor(slot))), applyOptions: false);
                HasSave = true;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Phone] 슬롯 " + slot + "을 불러오지 못했습니다: " + e.Message);
                return false;
            }
        }

        static Snapshot Parse(string json)
        {
            var saved = JsonUtility.FromJson<Snapshot>(json);
            if (saved == null || saved.version != 1 || saved.money < 0 || saved.stories == null || saved.threads == null)
                throw new InvalidOperationException("저장 데이터 형식이 올바르지 않습니다.");
            foreach (var progress in saved.stories)
                if (progress == null || progress.completedBranches == null || string.IsNullOrEmpty(progress.activityId))
                    throw new InvalidOperationException("대본 진행 데이터가 올바르지 않습니다.");
            foreach (var thread in saved.threads)
                if (thread == null || thread.messages == null || thread.replies == null)
                    throw new InvalidOperationException("메시지 데이터가 올바르지 않습니다.");
            return saved;
        }

        void Apply(PhoneDatabase db, Snapshot saved, bool applyOptions)
        {
            Money = saved.money; Reputation = saved.reputation;
            if (applyOptions)
            {
                Sound = saved.sound; Vibration = saved.vibration; Notifications = saved.notifications;
                AlternateTitleMusic = saved.alternateTitleMusic;
                if (saved.hasAudioLevels)
                {
                    MasterVolume = Mathf.Clamp01(saved.masterVolume);
                    MusicVolume = Mathf.Clamp01(saved.musicVolume);
                    EffectsVolume = Mathf.Clamp01(saved.effectsVolume);
                }
                if (saved.hasTextSpeed) TextSpeed = Mathf.Clamp(saved.textSpeed, 0, TextSpeedNames.Length - 1);
            }
            HasDemoAffinity = saved.hasDemoAffinity;
            DemoAffinity = Mathf.Clamp(saved.demoAffinity, 0, 100);
            Stories = saved.stories;
            db.threads = saved.threads;
            ResetThreads(db);
            VisitedScenes = saved.visitedScenes ?? new List<string>();
            HasSave = !saved.tracksGameStarted || saved.gameStarted;
            ResumeActivity = saved.resumeActivity ?? "";
            ResumeSummary = saved.summary ?? "";
            ResumeLocation = saved.location ?? "";
        }

        /// <summary>저장 창에 표시할 슬롯 요약. 데이터를 적용하지 않고 읽기만 한다.</summary>
        public static SaveSlotInfo PeekSlot(int slot, PhoneDatabase db)
        {
            var info = new SaveSlotInfo { Slot = slot };
            var key = KeyFor(slot);
            if (!PlayerPrefs.HasKey(key)) return info;
            info.Exists = true;
            try
            {
                var saved = Parse(PlayerPrefs.GetString(key));
                if (slot == AutoSlot && saved.tracksGameStarted && !saved.gameStarted) { info.Exists = false; return info; }
                info.SavedAt = saved.savedAtTicks > 0 ? new DateTime(saved.savedAtTicks) : (DateTime?)null;
                info.Summary = string.IsNullOrEmpty(saved.summary) ? "휴대폰 홈" : saved.summary;
                info.Location = saved.location ?? "";
                info.Money = saved.money;
                var heroine = db?.FindHeroine("soeun");
                info.Affinity = saved.hasDemoAffinity ? saved.demoAffinity : heroine != null ? heroine.affinity : 0;
                info.CompletedDates = saved.stories.FindAll(s => s.completed).Count;
            }
            catch { info.Corrupt = true; }
            return info;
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

    public sealed class SaveSlotInfo
    {
        public int Slot;
        public bool Exists, Corrupt;
        public DateTime? SavedAt;
        public string Summary = "", Location = "";
        public int Money, Affinity, CompletedDates;
    }

    public static class PhoneFormat
    {
        public static string Money(int amount)
        {
            return amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + "원";
        }
    }
}
