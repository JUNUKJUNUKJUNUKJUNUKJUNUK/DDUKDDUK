using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TteokBangatgan.Phone
{
    /// <summary>
    /// Assets/StreamingAssets/phone_data.json 을 읽어 폰 데이터를 구성한다.
    /// 파일이 없거나 파싱에 실패하면 코드 내 기본값으로 대체한다.
    /// </summary>
    public static class PhoneDatabaseLoader
    {
        public const string FileName = "phone_data.json";

        public static PhoneDatabase Load()
        {
            try
            {
                string path = Path.Combine(Application.streamingAssetsPath, FileName);
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    var db = JsonUtility.FromJson<PhoneDatabase>(json);
                    if (db != null && db.heroines != null && db.heroines.Count > 0)
                        return db;
                }
                Debug.LogWarning($"[Phone] {FileName} 을 찾지 못해 기본 데이터를 사용합니다: {path}");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Phone] 데이터 로드 실패, 기본값 사용: {e.Message}");
            }
            return BuildFallback();
        }

        static PhoneDatabase BuildFallback()
        {
            var db = new PhoneDatabase();
            db.heroines.Add(new HeroineData
            {
                id = "soeun", name = "임소은", role = "옆집 동생 · 버튜버",
                color = "#8A7BC8", initial = "소", affinity = 55,
                weekendActivities = new List<ActivityData>
                {
                    new ActivityData { id = "w_observatory", name = "천문대 + 별 관측", cost = 80000 }
                }
            });
            db.weekdayActivities = new List<ActivityData>
            {
                new ActivityData { id = "d_walk", name = "산책", cost = 0 },
                new ActivityData { id = "d_beer", name = "간단한 맥주", cost = 25000 },
                new ActivityData { id = "d_movie", name = "영화", cost = 40000 },
                new ActivityData { id = "d_karaoke", name = "노래방", cost = 10000 },
            };
            return db;
        }
    }
}
