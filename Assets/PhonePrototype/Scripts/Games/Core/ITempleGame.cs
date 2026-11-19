using UnityEngine;

namespace TteokBangatgan.Phone.Games
{
    public enum GameControlProfile
    {
        SingleAction,   // FlapBat: Space(Flap/Glide) + Enter(Restart) + Esc(Exit)
        DirectionalBomb // BomberGolf 등 향후 방향키 + 액션용
    }

    public sealed class GameDescriptor
    {
        public string Id;
        public string Title;
        public string Subtitle;
        public string SourcePath;
        public GameControlProfile ControlProfile;
        public System.Func<ITempleGame> Factory;
        public System.Func<string> BestRecordText;
        public System.Func<Texture2D> IconFactory;
    }

    /// <summary>
    /// 독립된 TempleOS 원본 이식 게임 모듈 인터페이스.
    /// 각 게임은 자체 픽셀 버퍼(Canvas), 고정 해상도, 틱/렌더/정리 수명주기를 소유한다.
    /// </summary>
    public interface ITempleGame
    {
        string Id { get; }
        string Title { get; }
        int NativeWidth { get; }
        int NativeHeight { get; }
        GameControlProfile ControlProfile { get; }
        TempleCanvas Canvas { get; }
        bool WantsExit { get; }

        void StartGame(TempleAudioAdapter audio);
        void Step(double dt, GameInputAdapter input, TempleAudioAdapter audio);
        void Render();
        void Shutdown(TempleAudioAdapter audio);
    }
}
