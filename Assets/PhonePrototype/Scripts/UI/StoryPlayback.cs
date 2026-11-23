using System;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>
    /// 장면 대사 한 줄의 재생을 맡는다.
    ///  - 글자 속도 설정에 따라 한 글자씩 표시(타자 효과). 남은 글자는 투명 처리해 줄바꿈·글자 크기가 흔들리지 않게 한다.
    ///  - 자동 진행: 다 표시된 뒤 글 길이에 비례해 잠시 기다렸다가 다음으로 넘어간다.
    ///  - 스킵: 이미 읽은 대사만 빠르게 넘기고, 처음 보는 대사·선택지에서는 저절로 꺼진다.
    /// 장면을 다시 그릴 때마다 새로 만들어진다.
    /// </summary>
    public sealed class StoryPlayback : MonoBehaviour
    {
        const float SkipInterval = .07f;
        const float AutoBaseDelay = 1.1f;
        const float AutoPerChar = .045f;

        PhoneShell shell;
        Text line;
        string full = "";
        float cps;
        float shown;
        float wait;
        bool canAdvance;
        bool wasRead;
        Action advance;
        Text autoLabel, skipLabel;

        public bool Typing => shown < full.Length;

        public static StoryPlayback Attach(GameObject host, PhoneShell shell, Text line, string text, bool canAdvance,
            bool wasRead, Action advance, Text autoLabel, Text skipLabel)
        {
            var playback = host.AddComponent<StoryPlayback>();
            playback.shell = shell;
            playback.line = line;
            playback.full = text ?? "";
            playback.cps = shell.State.TextCharsPerSecond;
            playback.canAdvance = canAdvance;
            playback.wasRead = wasRead;
            playback.advance = advance;
            playback.autoLabel = autoLabel;
            playback.skipLabel = skipLabel;
            line.supportRichText = true;
            // 즉시 표시 설정, 에디터 진단, 스킵 중인 읽은 대사는 처음부터 전부 보여준다.
            bool instant = playback.cps <= 0f || !Application.isPlaying || (shell.SkipRead && wasRead);
            playback.shown = instant ? playback.full.Length : 0f;
            if (shell.SkipRead && !CanSkip(playback)) shell.SkipRead = false;
            playback.Apply();
            playback.RefreshLabels();
            return playback;
        }

        static bool CanSkip(StoryPlayback p) => p.wasRead && p.canAdvance;

        /// <summary>대사창의 '다음' 버튼: 표시 중이면 끝까지 보여주고, 다 보였으면 넘어간다.</summary>
        public void Click()
        {
            if (Typing) { shown = full.Length; Apply(); return; }
            advance?.Invoke();
        }

        public void ToggleAuto()
        {
            shell.AutoPlay = !shell.AutoPlay;
            if (shell.AutoPlay) shell.SkipRead = false;
            wait = 0f;
            RefreshLabels();
        }

        public void ToggleSkip()
        {
            shell.SkipRead = !shell.SkipRead && CanSkip(this);
            if (shell.SkipRead) { shell.AutoPlay = false; shown = full.Length; Apply(); }
            wait = 0f;
            RefreshLabels();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Typing)
            {
                shown = Mathf.Min(full.Length, shown + cps * dt);
                Apply();
                return;
            }
            if (!canAdvance) { if (shell.SkipRead) { shell.SkipRead = false; RefreshLabels(); } return; }

            if (shell.SkipRead)
            {
                if (!wasRead) { shell.SkipRead = false; RefreshLabels(); return; }
                wait += dt;
                if (wait >= SkipInterval) { wait = 0f; advance?.Invoke(); }
            }
            else if (shell.AutoPlay)
            {
                wait += dt;
                if (wait >= AutoBaseDelay + full.Length * AutoPerChar) { wait = 0f; advance?.Invoke(); }
            }
        }

        void Apply()
        {
            if (line == null) return;
            int count = Mathf.Clamp(Mathf.FloorToInt(shown), 0, full.Length);
            line.text = count >= full.Length
                ? Escape(full)
                : Escape(full.Substring(0, count)) + "<color=#00000000>" + Escape(full.Substring(count)) + "</color>";
        }

        void RefreshLabels()
        {
            if (autoLabel != null) autoLabel.text = shell.AutoPlay ? "자동: 켬" : "자동: 끔";
            if (skipLabel != null) skipLabel.text = shell.SkipRead ? "스킵: 켬" : "스킵: 끔";
        }

        // 대사에 '<'가 있으면 리치 텍스트 태그로 해석되지 않도록 비슷한 모양의 문자로 바꾼다.
        static string Escape(string s) => s.Replace("<", "‹").Replace(">", "›");
    }
}
