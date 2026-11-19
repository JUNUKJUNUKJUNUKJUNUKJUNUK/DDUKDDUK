using System.Collections.Generic;

namespace TteokBangatgan.Phone.Games
{
    public static class GameCatalog
    {
        public static GameDescriptor Find(string id)
        {
            foreach (var game in InstalledGames) if (game.Id == id) return game;
            return null;
        }
        // Ports are listed only when an executable module exists.
        public static readonly IReadOnlyList<GameDescriptor> InstalledGames = new[]
        {
            new GameDescriptor
            {
                Id = "blackdiamond", Title = "BlackDiamond", Subtitle = "스키와 장애물 회피",
                SourcePath = "Demo/Games/BlackDiamond.HC", ControlProfile = GameControlProfile.Ski,
                Factory = () => new BlackDiamond.BlackDiamondGame(),
                BestRecordText = () => "최소 페널티 " + BlackDiamond.BlackDiamondGame.ReadBest(),
                IconFactory = BlackDiamond.BlackDiamondGame.CreateIcon
            },
            new GameDescriptor
            {
                Id = "flapbat", Title = "FlapBat", Subtitle = "날갯짓과 벌레 포획",
                SourcePath = "Demo/Games/FlapBat.HC", ControlProfile = GameControlProfile.SingleAction,
                Factory = () => new FlapBat.FlapBatGame(),
                BestRecordText = () => "최고 기록 " + FlapBat.FlapBatGame.ReadSavedBestScore().ToString("F2") + "초",
                IconFactory = FlapBat.FlapBatGame.CreateIconTexture
            }
        };
    }
}
