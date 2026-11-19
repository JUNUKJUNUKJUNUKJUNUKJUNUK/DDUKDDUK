using System;

namespace TteokBangatgan.Phone.Games
{
    /// <summary>
    /// 스마트폰 게임 앱에서 선택한 게임을 실행하고, 종료 시 상태·입력을 정리한 뒤 게임 목록으로 복귀시킨다.
    /// </summary>
    public static class GameLauncher
    {
        static GameSession _activeSession;

        public static bool IsRunning => _activeSession != null;
        public static GameSession ActiveSession => _activeSession;

        public static GameSession Launch(string gameId, PhoneShell shell, Action onClosed = null)
        {
            var descriptor = GameCatalog.Find(gameId);
            if (descriptor == null || descriptor.Factory == null) return null;

            // 이전 게임 상태나 입력이 남지 않도록 기존 세션이 있으면 완전히 정리한다.
            if (_activeSession != null)
            {
                _activeSession.Close();
                _activeSession = null;
            }

            if (shell != null)
            {
                shell.PlaySound("Interface");
                shell.StorySound?.SetMusic(null, false);
            }

            var game = descriptor.Factory();
            _activeSession = GameSession.Create(game, shell, () =>
            {
                _activeSession = null;
                onClosed?.Invoke();
                if (shell != null)
                {
                    shell.PlaySound("Interface");
                    shell.RenderStack();
                }
            });
            return _activeSession;
        }

        public static void CloseActive()
        {
            if (_activeSession == null) return;
            var s = _activeSession;
            _activeSession = null;
            s.Close();
        }
    }
}
