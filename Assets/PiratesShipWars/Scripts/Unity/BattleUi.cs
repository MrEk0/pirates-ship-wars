using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PSW.Unity
{
    internal sealed class BattleUi : IDisposable
    {
        internal static readonly Color Ink = Rgb(0x0B2131);
        internal static readonly Color Panel = Rgb(0x143348);
        internal static readonly Color Slate = Rgb(0x225069);
        internal static readonly Color White = Rgb(0xF5FBF6);
        internal static readonly Color Muted = Rgb(0xB0CED9);
        internal static readonly Color Gold = Rgb(0xFFCA61);
        internal static readonly Color Blue = Rgb(0x84D7FF);
        internal static readonly Color Red = Rgb(0xFF9582);
        internal static readonly Color Mint = Rgb(0x7BE5BB);

        private readonly Sprite _round;
        private readonly Texture2D _mask;

        internal Sprite RoundedSprite => _round;

        internal BattleUi()
        {
            // One small nine-slice shared by every panel, pill and interaction target in this scene.
            const int size = 48;
            _mask = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    float distance = new Vector2(x - 23.5f, y - 23.5f).magnitude;
                    _mask.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(24 - distance)));
                }
            }

            _mask.Apply(false, true);
            _round = Sprite.Create(_mask, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100,
                0, SpriteMeshType.FullRect, Vector4.one * 23);
        }

        internal static Color Rgb(int rgb)
        {
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        internal static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Place(rect, x, y, w, h);
            return rect;
        }

        internal static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.pivot = Vector2.one * 0.5f;
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x + w * 0.5f, -y - h * 0.5f);
        }

        internal Image Box(Transform parent, string name, float x, float y, float w, float h, Color color,
            float radius = 14)
        {
            Image image = Node(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            if (radius > 0)
            {
                image.sprite = _round;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 23f / radius;
            }

            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        internal static Image Picture(Transform parent, Sprite sprite, float x, float y, float w, float h,
            float rotation = 0)
        {
            Image image = Node(parent, sprite.name, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.rectTransform.localRotation = Quaternion.Euler(0, 0, rotation);
            return image;
        }

        internal static TMP_Text Label(Transform parent, string name, float x, float y, float w, float h,
            string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center,
            bool bold = true)
        {
            TMP_Text label = Node(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.fontSize = size;
            label.fontSizeMin = size * 0.8f;
            label.fontSizeMax = size;
            label.enableAutoSizing = true;
            label.color = color;
            label.alignment = align;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            label.richText = false;
            label.text = text;
            return label;
        }

        internal Button Button(Transform parent, string name, float x, float y, float w, float h, string title,
            Action onClick, bool primary = false, int size = 26)
        {
            Image face = Box(parent, name, x, y, w, h, primary ? Gold : Slate, 12);
            face.raycastTarget = true;
            Button button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());
            Label(face.transform, "Label", 3, 0, w - 6, h, title, size, primary ? Ink : White);
            return button;
        }

        internal TMP_InputField Number(Transform parent, string name, float x, float y, float width, int length)
        {
            Image background = Box(parent, name, x, y, width, 64, Ink);
            background.raycastTarget = true;
            TMP_Text text = Label(background.transform, "Value", 12, 4, width - 24, 56, "", 29, White);
            TMP_InputField field = background.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = background;
            field.textViewport = background.rectTransform;
            field.textComponent = text;
            field.characterLimit = length;
            field.contentType = TMP_InputField.ContentType.IntegerNumber;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.caretColor = White;
            return field;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_round);
            UnityEngine.Object.Destroy(_mask);
        }
    }
}
