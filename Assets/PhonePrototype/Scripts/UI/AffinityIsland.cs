using UnityEngine;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>Transient affinity display. Reads the same value used by dates and endings.</summary>
    public sealed class AffinityIsland : MonoBehaviour
    {
        PhoneShell shell;
        RectTransform panel, fill;
        CanvasGroup detail, compact;
        CanvasGroup status;
        GameObject dismiss;
        Text value;
        float expansion;
        int lastAffinity = -1;
        public bool Expanded { get; private set; }
        public int DisplayedAffinity => lastAffinity;

        public static AffinityIsland Create(RectTransform parent, PhoneShell shell)
        {
            var root = UiFactory.Rect("AffinityIsland", parent);
            UiFactory.Stretch(root);
            var island = root.gameObject.AddComponent<AffinityIsland>();
            island.shell = shell;
            island.Build(root);
            return island;
        }

        void Build(RectTransform root)
        {
            var statusBar = root.parent.Find("StatusBar");
            if (statusBar != null)
                status = statusBar.GetComponent<CanvasGroup>() ?? statusBar.gameObject.AddComponent<CanvasGroup>();
            var outside = UiFactory.Panel(root, "DismissAffinity", Color.clear);
            UiFactory.Stretch(outside.rectTransform);
            outside.raycastTarget = true;
            var outsideButton = outside.gameObject.AddComponent<Button>();
            outsideButton.targetGraphic = outside;
            outsideButton.transition = Selectable.Transition.None;
            outsideButton.onClick.AddListener(() => SetExpanded(false));
            dismiss = outside.gameObject;

            var button = UiFactory.GlassButton(root, "ToggleAffinity", "", 28,
                PhoneTheme.Backdrop, PhoneTheme.ScreenAlt, () =>
                {
                    shell.PlaySound("Interface");
                    SetExpanded(!Expanded);
                }, UiCorners.Island);
            panel = (RectTransform)button.transform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, 1);
            panel.anchoredPosition = new Vector2(0, -16);
            var islandGlass = button.GetComponent<LiquidGlassSurface>();
            LiquidGlassSurface.Attach((Image)button.targetGraphic, GlassFinish.Tinted, UiCorners.Island);

            var compactText = UiFactory.Label(panel, "IslandHint", "♥  소은  ›", 26,
                PhoneTheme.ScreenAlt, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch(compactText.rectTransform, 16, 0, 16, 0);
            compact = compactText.gameObject.AddComponent<CanvasGroup>();
            compact.blocksRaycasts = false;

            var details = UiFactory.Rect("AffinityDetails", panel);
            UiFactory.Stretch(details, 32, 22, 32, 22);
            detail = details.gameObject.AddComponent<CanvasGroup>();
            detail.blocksRaycasts = false;
            var name = UiFactory.Label(details, "Heroine", "♥  임소은", 30,
                PhoneTheme.ScreenAlt, TextAnchor.UpperLeft, FontStyle.Bold);
            Place(name.rectTransform, 0, .62f, .6f, 1);
            var close = UiFactory.Label(details, "CloseHint", "닫기 ×", 23,
                PhoneTheme.Gold, TextAnchor.UpperRight);
            Place(close.rectTransform, .7f, .64f, 1, 1);
            var caption = UiFactory.Label(details, "AffinityCaption", "호감도", 25,
                PhoneTheme.Screen, TextAnchor.MiddleLeft);
            Place(caption.rectTransform, 0, .26f, .5f, .65f);
            value = UiFactory.Label(details, "AffinityValue", "", 32,
                PhoneTheme.ScreenAlt, TextAnchor.MiddleRight, FontStyle.Bold);
            Place(value.rectTransform, .5f, .26f, 1, .65f);
            var track = UiFactory.Panel(details, "AffinityTrack", PhoneTheme.AccentWarm, true, 10);
            Place(track.rectTransform, 0, .04f, 1, .14f);
            var progress = UiFactory.Panel(track.transform, "AffinityFill", PhoneTheme.Gold, true, 10);
            fill = progress.rectTransform;
            RefreshValue();
            SetExpanded(false, true);
        }

        void Update()
        {
            RefreshValue();
            if (Expanded && Input.GetKeyDown(KeyCode.Escape)) SetExpanded(false);
            var target = Expanded ? 1f : 0f;
            expansion = Mathf.MoveTowards(expansion, target, Time.unscaledDeltaTime / .28f);
            Layout();
        }

        public void RefreshValue()
        {
            var heroine = shell.Database.FindHeroine("soeun");
            var affinity = heroine == null ? 0 : Mathf.Clamp(shell.State.AffinityOf(heroine), 0, 100);
            if (affinity == lastAffinity) return;
            lastAffinity = affinity;
            value.text = affinity + " / 100";
            Place(fill, 0, 0, affinity / 100f, 1);
            fill.gameObject.SetActive(affinity > 0);
        }

        public void SetExpanded(bool expanded, bool immediate = false)
        {
            Expanded = expanded;
            dismiss.SetActive(expanded);
            if (immediate || !Application.isPlaying) expansion = expanded ? 1 : 0;
            RefreshValue();
            Layout();
        }

        void Layout()
        {
            float t = Mathf.SmoothStep(0, 1, expansion);
            float available = ((RectTransform)transform).rect.width;
            float width = Mathf.Min(640, available > 0 ? available - 48 : 640);
            panel.sizeDelta = Vector2.Lerp(new Vector2(228, 60), new Vector2(width, 224), t);
            detail.alpha = Mathf.InverseLerp(.6f, 1, t);
            compact.alpha = 1 - Mathf.Clamp01(t * 4);
            if (status != null) status.alpha = 1 - Mathf.Clamp01(t * 3);
        }

        static void Place(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
