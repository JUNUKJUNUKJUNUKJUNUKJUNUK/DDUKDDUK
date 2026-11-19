using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone.Games
{
    /// <summary>
    /// 스마트폰 '게임' 앱.
    /// 기존 스마트폰 UI 디자인 시스템(크림·그린·브라운 팔레트 + Liquid Glass 헤더)을 유지하면서
    /// 설치된 TempleOS 원본 이식 게임 목록을 폴더처럼 표시하고 실행한다.
    /// </summary>
    public sealed class GamesApp : IPhoneApp
    {
        public string Title => "게임";

        static readonly Dictionary<string, Texture2D> IconCache = new Dictionary<string, Texture2D>();

        public void Build(RectTransform container, PhoneShell shell)
        {
            shell.CreateAppScreen(container, Title, true, out var body);

            var scroll = UiFactory.Scroll(body, "GamesFolder", out var content, 16f, new RectOffset(32, 32, 24, 28));
            UiFactory.Stretch((RectTransform)scroll.transform);

            var caption = UiFactory.Label(content, "FolderCaption",
                "설치된 게임", 24, PhoneTheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Size(caption.rectTransform, 40f);

            var games = GameCatalog.InstalledGames;
            for (int i = 0; i < games.Count; i++)
                BuildGameCard(content, games[i], shell);
        }

        static void BuildGameCard(RectTransform parent, GameDescriptor desc, PhoneShell shell)
        {
            var card = UiFactory.Panel(parent, "Game_" + desc.Id, PhoneTheme.ScreenAlt, true, UiCorners.Card);
            var rt = card.rectTransform;
            UiFactory.Size(rt, 168f);
            card.raycastTarget = true;

            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.96f, 0.96f, 0.94f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.85f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(() => GameLauncher.Launch(desc.Id, shell));

            // 원본 픽셀 아이콘 (Point 필터링, 왜곡 없음)
            var iconFrame = UiFactory.Panel(rt, "IconFrame", PhoneTheme.Backdrop, true, 20);
            var iRt = iconFrame.rectTransform;
            iRt.anchorMin = iRt.anchorMax = new Vector2(0f, 0.5f);
            iRt.pivot = new Vector2(0f, 0.5f);
            iRt.sizeDelta = new Vector2(116f, 116f);
            iRt.anchoredPosition = new Vector2(24f, 0f);

            var iconTex = GetIcon(desc);
            if (iconTex != null)
            {
                var raw = UiFactory.Rect("Icon", iRt).gameObject.AddComponent<RawImage>();
                raw.texture = iconTex;
                raw.raycastTarget = false;
                UiFactory.Stretch(raw.rectTransform, 6f, 6f, 6f, 6f);
            }

            var name = UiFactory.Label(rt, "Title", desc.Title, 34, PhoneTheme.TextPrimary,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            var nRt = name.rectTransform;
            nRt.anchorMin = new Vector2(0f, 0f);
            nRt.anchorMax = new Vector2(1f, 1f);
            nRt.offsetMin = new Vector2(164f, 102f);
            nRt.offsetMax = new Vector2(-148f, -16f);

            var sub = UiFactory.Label(rt, "Subtitle", desc.Subtitle, 21, PhoneTheme.TextMuted, TextAnchor.MiddleLeft);
            var sRt = sub.rectTransform;
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.offsetMin = new Vector2(164f, 56f);
            sRt.offsetMax = new Vector2(-148f, -66f);

            string record = desc.BestRecordText != null ? desc.BestRecordText() : "";
            var meta = UiFactory.Label(rt, "Meta", record, 19,
                PhoneTheme.AccentWarm, TextAnchor.MiddleLeft, FontStyle.Bold);
            var mRt = meta.rectTransform;
            mRt.anchorMin = new Vector2(0f, 0f);
            mRt.anchorMax = new Vector2(1f, 1f);
            mRt.offsetMin = new Vector2(164f, 16f);
            mRt.offsetMax = new Vector2(-148f, -110f);

            var playBadge = UiFactory.Panel(rt, "PlayBadge", PhoneTheme.Accent, true, UiCorners.Control);
            var pRt = playBadge.rectTransform;
            pRt.anchorMin = pRt.anchorMax = new Vector2(1f, 0.5f);
            pRt.pivot = new Vector2(1f, 0.5f);
            pRt.sizeDelta = new Vector2(110f, 58f);
            pRt.anchoredPosition = new Vector2(-24f, 0f);
            var pTxt = UiFactory.Label(pRt, "PlayText", "실행", 24, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch(pTxt.rectTransform);
        }

        static Texture2D GetIcon(GameDescriptor desc)
        {
            if (desc.IconFactory == null) return null;
            if (!IconCache.TryGetValue(desc.Id, out var tex) || tex == null)
            {
                tex = desc.IconFactory();
                IconCache[desc.Id] = tex;
            }
            return tex;
        }
    }
}
