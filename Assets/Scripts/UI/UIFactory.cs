using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    internal static class UIFactory
    {
        internal static readonly Color Background = new Color32(12, 22, 34, 255);
        internal static readonly Color PanelColor = new Color32(24, 42, 58, 255);
        internal static readonly Color SelectedPanelColor = new Color32(25, 61, 64, 255);
        internal static readonly Color Cyan = new Color32(94, 226, 195, 255);
        internal static readonly Color Green = new Color32(145, 235, 203, 255);
        internal static readonly Color Gold = new Color32(245, 194, 107, 255);
        internal static readonly Color Purple = new Color32(194, 184, 244, 255);
        internal static readonly Color Red = new Color32(255, 145, 140, 255);
        internal static readonly Color White = new Color32(241, 248, 251, 255);
        internal static readonly Color Muted = new Color32(166, 188, 204, 255);
        internal static NeonArt Art => Resources.Load<NeonArt>("NeonArt");

        internal static void ApplyTheme(Transform root)
        {
            // Existing scenes contain serialized colours from earlier versions.
            foreach (var image in root.GetComponentsInChildren<Image>(true))
                image.color = ThemeColor(image.color);
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                label.color = ThemeColor(label.color);
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                var face = button.targetGraphic as Image;
                if (face == null) continue;
                bool primary = face.color == Cyan;
                UIShadedSurface.Apply(face, primary ? .12f : .10f);
                var shadow = button.GetComponent<Shadow>();
                if (shadow != null)
                {
                    shadow.effectColor = new Color(.005f, .012f, .02f, .40f);
                }
                var rim = button.transform.Find("TopRim");
                if (rim) rim.gameObject.SetActive(false);
                var feedback = UIButtonFeedback.Apply(button, shadow);
                feedback.SetShadowRestDistance(new Vector2(0, primary ? -5 : -4));
            }
        }

        private static Color ThemeColor(Color color)
        {
            Color32 rgb = color;
            Color target;
            if (rgb.r == 20 && rgb.g == 40 && rgb.b == 63) target = Background;
            else if (rgb.r == 42 && rgb.g == 69 && rgb.b == 98) target = PanelColor;
            else if (rgb.r == 98 && rgb.g == 226 && rgb.b == 196) target = Cyan;
            else if (rgb.r == 239 && rgb.g == 247 && rgb.b == 251) target = White;
            else if (rgb.r == 174 && rgb.g == 198 && rgb.b == 218) target = Muted;
            else return color;
            target.a = color.a;
            return target;
        }

        internal static RectTransform Rect(string name, Transform parent, float left, float bottom, float right, float top)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        internal static void SetBounds(Transform target, float left, float bottom, float right, float top)
        {
            var rect = (RectTransform)target;
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        internal static void SetSizeAtAnchor(RectTransform rect, Vector2 anchor, Vector2 size, Vector2 offset = default)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
        }

        internal static RectTransform Panel(string name, Transform parent, float left, float bottom, float right, float top, Color color, Sprite sprite = null)
        {
            var rect = Rect(name, parent, left, bottom, right, top);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.type = sprite ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
            return rect;
        }

        internal static Image Artwork(string name, Transform parent, Sprite sprite, float left, float bottom, float right, float top,
            Color color, bool preserveAspect = true)
        {
            var image = Panel(name, parent, left, bottom, right, top, color, sprite).GetComponent<Image>();
            image.type = Image.Type.Simple;
            image.preserveAspect = preserveAspect;
            return image;
        }

        internal static RectTransform Card(string name, Transform parent, float left, float bottom, float right, float top, Sprite sprite)
        {
            var rect = Panel(name, parent, left, bottom, right, top, PanelColor, sprite);
            UIShadedSurface.Apply(rect.GetComponent<Image>(), .10f);
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.015f, .04f, .075f, .36f);
            shadow.effectDistance = new Vector2(0, -4);
            shadow.useGraphicAlpha = true;
            return rect;
        }

        internal static TMP_Text Label(string name, Transform parent, string value, float left, float bottom, float right, float top,
            float size, TMP_FontAsset font, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var rect = Rect(name, parent, left, bottom, right, top);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = value;
            label.color = color;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Max(20, size * .78f);
            label.fontSizeMax = size;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.margin = new Vector4(4, 2, 4, 2);
            label.raycastTarget = false;
            LocalizedCaption.Bind(label, value);
            return label;
        }

        internal static void SetFontRange(TMP_Text label, float minimum, float maximum)
        {
            label.enableAutoSizing = true;
            label.fontSizeMin = minimum;
            label.fontSize = label.fontSizeMax = maximum;
        }

        internal static Button Button(string name, Transform parent, string caption, float left, float bottom, float right, float top,
            TMP_FontAsset font, Sprite sprite, Color color, float fontSize = 44, bool primary = false)
        {
            var rect = Panel(name, parent, left, bottom, right, top, color, sprite);
            var image = rect.GetComponent<Image>();
            image.raycastTarget = true;
            UIShadedSurface.Apply(image, primary ? .12f : .10f);
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.005f, .012f, .02f, .40f);
            shadow.effectDistance = new Vector2(0, primary ? -5 : -4);
            shadow.useGraphicAlpha = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1);
            colors.pressedColor = new Color(.86f, .94f, .96f, 1);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(.48f, .57f, .65f, .8f);
            colors.fadeDuration = .09f;
            button.colors = colors;
            var label = Label("Caption", rect, caption, .035f, .08f, .965f, .92f, fontSize, font, primary ? Background : White);
            if (primary) label.fontStyle = FontStyles.Bold;
            var rim = Panel("TopRim", rect, .055f, .955f, .945f, .977f, new Color(1, 1, 1, primary ? .16f : .055f), sprite);
            rim.SetAsFirstSibling();
            UIButtonFeedback.Apply(button, shadow);
            return button;
        }

        internal static RectTransform Screen(string name, Transform parent, TMP_FontAsset font, Sprite sprite, bool overlay = false)
        {
            var color = Background;
            color.a = overlay ? .97f : 1f;
            var rect = Panel(name, parent, 0, 0, 1, 1, color);
            rect.GetComponent<Image>().raycastTarget = true;
            UIShadedSurface.Apply(rect.GetComponent<Image>(), .10f);
            rect.gameObject.AddComponent<UIScreenMotion>().Configure(.22f, 0f);
            return rect;
        }

        internal static void Heading(Transform parent, string title, string subtitle, TMP_FontAsset font, Color? color = null)
        {
            var label = Label("Heading", parent, title, .08f, .86f, .92f, .923f, 56, font, color ?? White, TextAlignmentOptions.Left);
            label.fontStyle = FontStyles.Bold;
            Label("Subtitle", parent, subtitle, .08f, .805f, .92f, .859f, 29, font, Muted, TextAlignmentOptions.Left);
        }

        internal static void PolishScreenHeader(Transform root)
        {
            var heading = root.Find("Heading")?.GetComponent<TMP_Text>();
            var subtitle = root.Find("Subtitle")?.GetComponent<TMP_Text>();
            if (heading != null)
            {
                heading.rectTransform.anchorMin = new Vector2(.08f, .891f);
                heading.rectTransform.anchorMax = new Vector2(.92f, .961f);
                heading.rectTransform.offsetMin = heading.rectTransform.offsetMax = Vector2.zero;
                heading.fontSize = heading.fontSizeMax = 64;
                heading.fontSizeMin = 50;
                heading.fontStyle = FontStyles.Bold;
                heading.color = White;
            }
            if (subtitle != null)
            {
                subtitle.rectTransform.anchorMin = new Vector2(.08f, .841f);
                subtitle.rectTransform.anchorMax = new Vector2(.92f, .884f);
                subtitle.rectTransform.offsetMin = subtitle.rectTransform.offsetMax = Vector2.zero;
                SetFontRange(subtitle, 30, 36);
                subtitle.color = Muted;
            }
            if (!root.Find("ScreenAccent"))
            {
                var color = Cyan;
                color.a = .75f;
                Panel("ScreenAccent", root, .08f, .827f, .175f, .830f, color);
            }
        }

        internal static UnityEngine.UI.ScrollRect ScrollList(string name, Transform parent, float left, float bottom,
            float right, float top, out RectTransform content)
        {
            var root = Rect(name, parent, left, bottom, right, top);
            var scroll = root.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 45;
            scroll.decelerationRate = .12f;
            var viewport = Rect("Viewport", root, 0, 0, 1, 1);
            var hitArea = viewport.gameObject.AddComponent<UnityEngine.UI.Image>();
            hitArea.color = Color.clear;
            hitArea.raycastTarget = true;
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            content = Rect("Content", viewport, 0, 1, 1, 1);
            content.pivot = new Vector2(.5f, 1);
            var layout = content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 18;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            return scroll;
        }

        internal static RectTransform ListRow(string name, Transform content, float height, Sprite sprite)
        {
            var row = Card(name, content, 0, 0, 1, 1, sprite);
            var element = row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            return row;
        }

        internal static string TimeLeft(double seconds, bool showHours = false)
        {
            long remaining = (long)System.Math.Max(0, System.Math.Ceiling(seconds));
            if (showHours || remaining >= 3600)
                return (remaining / 3600).ToString("00") + ":" + ((remaining / 60) % 60).ToString("00") + ":" + (remaining % 60).ToString("00");
            return (remaining / 60).ToString("00") + ":" + (remaining % 60).ToString("00");
        }

        internal static IEnumerator RevealRow(UnityEngine.UI.ScrollRect scroll, int rowIndex, float rowHeight)
        {
            // Wait for the screen to become active before measuring its layout.
            yield return null;
            if (!scroll || !scroll.gameObject.activeInHierarchy) yield break;
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            Canvas.ForceUpdateCanvases();
            float range = Mathf.Max(0, scroll.content.rect.height - scroll.viewport.rect.height);
            float offset = Mathf.Clamp(8 + rowIndex * (rowHeight + 18) - (scroll.viewport.rect.height - rowHeight) * .5f, 0, range);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = range > 0 ? 1 - offset / range : 1;
        }

        internal static string ModeName(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Levels: return L10n.Tr("Уровни", "Levels");
                case GameMode.Timed: return L10n.Tr("На время", "Timed");
                case GameMode.Daily: return L10n.Tr("Слово дня", "Daily words");
                default: return L10n.Tr("Классика", "Classic");
            }
        }
    }
}
