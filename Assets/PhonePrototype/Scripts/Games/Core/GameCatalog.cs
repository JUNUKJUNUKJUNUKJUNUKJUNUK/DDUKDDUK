using System.Collections.Generic;
using System.Globalization;
using TteokBangatgan.Phone.Games.FlapBat;

namespace TteokBangatgan.Phone.Games
{
    /// <summary>
    /// 스마트폰 게임 앱에 설치된 TempleOS 원본 이식 게임 목록.
    /// 실제로 완전히 구현되어 플레이 가능한 게임만 등록한다.
    /// </summary>
    public static class GameCatalog
    {
        static List<GameDescriptor> _games;

        public static IReadOnlyList<GameDescriptor> InstalledGames
        {
            get
            {
                if (_games == null)
                {
                    _games = new List<GameDescriptor>
                    {
                        new GameDescriptor
                        {
                            Id = "flapbat",
                            Title = "FlapBat",
                            Subtitle = "반딧불이 32마리 채집",
                            SourcePath = "Demo/Games/FlapBat.HC",
                            ControlProfile = GameControlProfile.SingleAction,
                            Factory = () => new FlapBatGame(),
                            BestRecordText = () =>
                            {
                                double best = FlapBatGame.ReadSavedBestScore();
                                return best < 9998.5
                                    ? string.Format(CultureInfo.InvariantCulture, "최고 기록 {0:0.00}초", best)
                                    : "최고 기록 없음";
                            },
                            IconFactory = FlapBatGame.CreateIconTexture
                        }
                    };
                }
                return _games;
            }
        }

        public static GameDescriptor Find(string id)
        {
            var list = InstalledGames;
            for (int i = 0; i < list.Count; i++)
                if (list[i].Id == id) return list[i];
            return null;
        }
    }
}
