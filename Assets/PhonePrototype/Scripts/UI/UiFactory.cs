using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TteokBangatgan.Phone
{
    /// <summary>uGUI 요소를 코드로 생성하는 헬퍼 모음.</summary>
    public static class UiFactory
    {
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            return rt;
        }

        /// <summary>부모를 꽉 채우고 지정한 여백을 둔다.</summary>
        public static RectTransform Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Panel(Transform parent, string name, Color color, bool rounded = false, int radius = 40)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            if (rounded)
            {
                img.sprite = UiSprites.SlicedRounded(radius);
                img.type = Image.Type.Sliced;
            }
            return img;
        }

        public static Image GlassPanel(Transform parent, string name, Color color, bool rounded = true, int radius = 32)
        {
            var image = Panel(parent, name, color, rounded, radius);
            LiquidGlass.Apply(image, rounded ? radius : 0);
            return image;
        }

        public static Button GlassButton(Transform parent, string name, string label, int fontSize,
            Color bg, Color fg, UnityAction onClick, int radius = 32, FontStyle style = FontStyle.Bold)
        {
            var button = Button(parent, name, label, fontSize, bg, fg, onClick, radius, style);
            LiquidGlass.Apply((Image)button.targetGraphic, radius);
            button.transition = Selectable.Transition.None;
            return button;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = PhoneTheme.GetFont();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.1f;
            return t;
        }

        public static Button Button(Transform parent, string name, string label, int fontSize,
            Color bg, Color fg, UnityAction onClick, int radius = 28, FontStyle style = FontStyle.Bold)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UiSprites.SlicedRounded(radius);
            img.type = Image.Type.Sliced;
            img.color = bg;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.06f;
            btn.colors = colors;

            var txt = Label(rt, "Label", label, fontSize, fg, TextAnchor.MiddleCenter, style);
            Stretch((RectTransform)txt.transform, 12, 4, 12, 4);
            txt.raycastTarget = false;

            if (onClick != null) btn.onClick.AddListener(onClick);
            return btn;
        }

        /// <summary>세로 스크롤 영역을 만들고 content RectTransform 을 반환한다.</summary>
        public static ScrollRect Scroll(Transform parent, string name, out RectTransform content, float spacing = 14,
            RectOffset padding = null, bool vertical = true)
        {
            var rootRt = Rect(name, parent);

            var scroll = rootRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = vertical;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.08f;
            scroll.scrollSensitivity = 28f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.12f;

            var viewport = Rect("Viewport", rootRt);
            Stretch(viewport);
            // Empty viewport space also needs to receive scroll and drag events.
            var hitArea = viewport.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            var mask = viewport.gameObject.AddComponent<RectMask2D>();
            mask.padding = Vector4.zero;

            content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);

            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.padding = padding ?? new RectOffset(0, 0, 0, 0);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return scroll;
        }

        public static LayoutElement Size(RectTransform rt, float preferredHeight, float preferredWidth = -1)
        {
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            if (preferredWidth > 0) le.preferredWidth = preferredWidth;
            return le;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var go = t.GetChild(i).gameObject;
                // 에디터(비플레이) 진단에서도 즉시 지워지도록 처리
                if (Application.isPlaying) { go.SetActive(false); Object.Destroy(go); }
                else Object.DestroyImmediate(go);
            }
        }
    }
}
