using UnityEngine;
using UnityEngine.UIElements;

namespace Ghaith.UI
{
    /// <summary>
    /// Shared look for every screen: colors, Arabic font, right-to-left text.
    /// All UI is built in code with UI Toolkit, whose advanced text generator
    /// shapes Arabic letters and handles RTL correctly.
    /// </summary>
    public static class UIFactory
    {
        public static readonly Color Panel = new Color(0.08f, 0.16f, 0.10f, 0.88f);
        public static readonly Color PanelLight = new Color(0.97f, 0.95f, 0.88f, 0.97f);
        public static readonly Color Green = new Color(0.30f, 0.68f, 0.31f);
        public static readonly Color GreenDark = new Color(0.16f, 0.42f, 0.18f);
        public static readonly Color Gold = new Color(0.98f, 0.80f, 0.30f);
        public static readonly Color TextDark = new Color(0.14f, 0.16f, 0.12f);
        public static readonly Color TextLight = new Color(0.97f, 0.97f, 0.93f);
        public static readonly Color Wrong = new Color(0.85f, 0.42f, 0.25f);

        private static Font _font;

        public static Font ArabicFont
        {
            get
            {
                if (_font == null) _font = Resources.Load<Font>("Fonts/GhaithArabic");
                return _font;
            }
        }

        /// <summary>Apply Arabic font + RTL-friendly text settings to a subtree root.</summary>
        public static void ApplyArabic(VisualElement root)
        {
            if (ArabicFont != null) root.style.unityFontDefinition = FontDefinition.FromFont(ArabicFont);
            root.style.unityTextGenerator = TextGeneratorType.Advanced;
            root.languageDirection = LanguageDirection.RTL;
            root.style.color = TextLight;
        }

        public static Label Text(string text, int size, Color color, TextAnchor align = TextAnchor.MiddleRight, bool bold = false)
        {
            var l = new Label(text);
            l.style.fontSize = size;
            l.style.color = color;
            l.style.unityTextAlign = align;
            l.style.whiteSpace = WhiteSpace.Normal;
            if (bold) l.style.unityFontStyleAndWeight = FontStyle.Bold;
            l.style.marginTop = l.style.marginBottom = 4;
            return l;
        }

        public static VisualElement Box(Color bg, float radius = 18, float pad = 20)
        {
            var v = new VisualElement();
            v.style.backgroundColor = bg;
            v.style.borderTopLeftRadius = v.style.borderTopRightRadius =
                v.style.borderBottomLeftRadius = v.style.borderBottomRightRadius = radius;
            v.style.paddingLeft = v.style.paddingRight = pad;
            v.style.paddingTop = v.style.paddingBottom = pad * 0.75f;
            return v;
        }

        public static Button Button(string text, System.Action onClick, Color bg, Color fg, int size = 26)
        {
            var b = new Button(() => { AudioCue.Play(AudioCue.Kind.UiClick); onClick?.Invoke(); }) { text = text };
            b.style.fontSize = size;
            b.style.backgroundColor = bg;
            b.style.color = fg;
            b.style.unityTextAlign = TextAnchor.MiddleCenter;
            b.style.whiteSpace = WhiteSpace.Normal;
            b.style.minHeight = 58;
            b.style.marginTop = b.style.marginBottom = 6;
            b.style.paddingLeft = b.style.paddingRight = 18;
            b.style.borderTopWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = b.style.borderRightWidth = 0;
            b.style.borderTopLeftRadius = b.style.borderTopRightRadius =
                b.style.borderBottomLeftRadius = b.style.borderBottomRightRadius = 14;
            Color hover = Color.Lerp(bg, Color.white, 0.15f);
            b.RegisterCallback<MouseEnterEvent>(_ => b.style.backgroundColor = hover);
            b.RegisterCallback<MouseLeaveEvent>(_ => b.style.backgroundColor = bg);
            return b;
        }

        public static VisualElement FullScreen(bool dim)
        {
            var v = new VisualElement();
            v.style.position = Position.Absolute;
            v.style.left = v.style.right = v.style.top = v.style.bottom = 0;
            v.style.alignItems = Align.Center;
            v.style.justifyContent = Justify.Center;
            if (dim) v.style.backgroundColor = new Color(0f, 0f, 0f, 0.45f);
            return v;
        }

        public static PanelSettings LoadPanelSettings()
        {
            var ps = Resources.Load<PanelSettings>("UI/GhaithPanelSettings");
            if (ps != null) return ps;
            ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.match = 0.5f;
            return ps;
        }
    }
}
