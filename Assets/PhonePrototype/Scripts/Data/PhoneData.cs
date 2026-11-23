using System;
using System.Collections.Generic;
using UnityEngine;

namespace TteokBangatgan.Phone
{
    [Serializable]
    public class PhoneDatabase
    {
        public int startMoney = 100000;
        public int reputation = 0;
        public string demoHeroineId;   // 비어있지 않으면 이 히로인만 표시(데모용)
        public List<HeroineData> heroines = new List<HeroineData>();
        public List<ActivityData> commonWeekend = new List<ActivityData>();
        public List<ActivityData> weekdayActivities = new List<ActivityData>();
        public List<ChatThreadData> threads = new List<ChatThreadData>();

        public HeroineData FindHeroine(string id)
        {
            for (int i = 0; i < heroines.Count; i++)
                if (heroines[i].id == id) return heroines[i];
            return null;
        }

        /// <summary>데모 모드(demoHeroineId 지정)면 해당 히로인만, 아니면 전체를 반환한다.</summary>
        public List<HeroineData> ActiveHeroines()
        {
            if (string.IsNullOrEmpty(demoHeroineId)) return heroines;
            var list = new List<HeroineData>();
            for (int i = 0; i < heroines.Count; i++)
                if (heroines[i].id == demoHeroineId) list.Add(heroines[i]);
            return list;
        }

        public ChatThreadData FindThread(string heroineId)
        {
            for (int i = 0; i < threads.Count; i++)
                if (threads[i].heroineId == heroineId) return threads[i];
            return null;
        }
    }

    [Serializable]
    public class HeroineData
    {
        public string id;
        public string name;
        public string role;
        public string color = "#888888";
        public string initial;
        public int affinity;
        /// <summary>히로인 정보 앱에 그대로 표시하는 프로필 항목. 값이 비어 있으면 빈칸으로 둔다.</summary>
        public List<ProfileEntry> profile = new List<ProfileEntry>();
        public List<ActivityData> weekendActivities = new List<ActivityData>();
    }

    [Serializable]
    public class ProfileEntry
    {
        public string label;
        public string value;
    }

    [Serializable]
    public class ActivityData
    {
        public string id;
        public string name;
        public int cost;
    }

    [Serializable]
    public class ChatThreadData
    {
        public string heroineId;
        public string time;      // 목록에 표시할 마지막 메시지 시각(표시용)
        public int unread;
        public List<ChatMessageData> messages = new List<ChatMessageData>();
        public List<ReplyData> replies = new List<ReplyData>();
    }

    [Serializable]
    public class ChatMessageData
    {
        // "me" = 주인공, "her" = 히로인
        public string from;
        public string text;
    }

    [Serializable]
    public class ReplyData
    {
        public string label;
        public string text;
    }
}
