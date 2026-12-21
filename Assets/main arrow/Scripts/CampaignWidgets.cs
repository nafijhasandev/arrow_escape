using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class CampaignWidgets
{
    internal const float Width = 720f;
    internal const float Height = 960f;

    private readonly TMP_FontAsset font;
    private readonly Texture2D texture;
    private readonly Sprite rounded;

    internal CampaignWidgets(TMP_FontAsset font)
    {
        this.font = font != null ? font : TMP_Settings.defaultFontAsset;
        texture = MakeRoundedTexture();
        texture.hideFlags = HideFlags.HideAndDontSave;
        rounded = Sprite.Create(texture, new Rect(0f, 0f, 64f, 64f), Vector2.one * 0.5f, 100f, 0,
            SpriteMeshType.FullRect, new Vector4(24f, 24f, 24f, 24f));
        rounded.hideFlags = HideFlags.HideAndDontSave;
    }

    internal void Dispose()
    {
        Destroy(rounded);
        Destroy(texture);
    }

    internal static void Destroy(UnityEngine.Object obj)
    {
        if (obj == null)
            return;

        if (Application.isPlaying)
            UnityEngine.Object.Destroy(obj);
        else
            UnityEngine.Object.DestroyImmediate(obj);
    }

    internal static void SetSafeArea(RectTransform rect, Vector2 screen, Rect area)
    {
        if (screen.x <= 0f || screen.y <= 0f || area.width <= 0f || area.height <= 0f)
        {
            Stretch(rect);
            return;
        }

        rect.anchorMin = area.min / screen;
        rect.anchorMax = area.max / screen;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    internal static float FitStage(RectTransform safeRect, RectTransform stage)
    {
        float scale = Mathf.Max(0.01f, Mathf.Min(safeRect.rect.width / Width, safeRect.rect.height / Height));
        if (stage.localScale.x != scale)
            stage.localScale = new Vector3(scale, scale, 1f);

        return Mathf.Max(0f, (safeRect.rect.height / scale - Height) * 0.5f);
    }

    internal void Bar(Transform parent, float x, float y, float length, float thickness, float angle, Color color)
    {
        RectTransform rect = Box(parent, "Mark stroke", 0f, 0f, length, thickness, color);
        rect.pivot = Vector2.one * 0.5f;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    internal TextMeshProUGUI Label(Transform parent, string name, string copy, float size, Color color,
        float x, float y, float width, float height, bool bold = true, bool left = false)
    {
        return Text(parent, name, copy, size, bold ? FontStyles.Bold : FontStyles.Normal, color,
            left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center, x, y, width, height);
    }

    internal static RectTransform Node(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    internal static RectTransform Center(Transform parent, string name, float width, float height)
    {
        RectTransform rect = Node(name, parent);
        rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = Vector2.zero;
        return rect;
    }

    internal static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.pivot = rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    internal static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    internal static Image Fill(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    internal RectTransform Box(Transform parent, string name, float x, float y, float width, float height, Color color,
        bool round = true)
    {
        RectTransform rect = Node(name, parent);
        Place(rect, x, y, width, height);
        Image image = Fill(rect, color);
        if (round)
        {
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.45f;
        }

        return rect;
    }

    private TextMeshProUGUI Text(Transform parent, string name, string content, float size, FontStyles style, Color color,
        TextAlignmentOptions alignment, float x, float y, float width, float height)
    {
        RectTransform rect = Node(name, parent);
        Place(rect, x, y, width, height);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        label.text = content;
        return label;
    }

    internal Button Button(Transform parent, string name, string label, float x, float y, float width, float height,
        Color background, Color foreground, Action clicked, out TextMeshProUGUI text)
    {
        RectTransform rect = Box(parent, name, x, y, width, height, background);
        Image image = rect.GetComponent<Image>();
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<CampaignButton>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.93f, 0.96f, 1f);
        colors.pressedColor = new Color(0.78f, 0.83f, 0.94f);
        colors.disabledColor = new Color(0.95f, 0.96f, 0.99f);
        colors.fadeDuration = 0.10f;
        button.colors = colors;
        if (clicked != null)
            button.onClick.AddListener(() => clicked());
        text = Text(rect, "Label", label, height >= 70f ? 28f : 23f, FontStyles.Bold, foreground, TextAlignmentOptions.Center,
            0f, 0f, width, height);
        Stretch(text.rectTransform);
        button.Label = text.rectTransform;
        return button;
    }

    private static Texture2D MakeRoundedTexture()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Campaign rounded panel";
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                var edge = new Vector2(Mathf.Max(23.5f - x, x - 39.5f), Mathf.Max(23.5f - y, y - 39.5f));
                edge = Vector2.Max(Vector2.zero, edge);
                byte alpha = (byte)(Mathf.Clamp01(24f - edge.magnitude) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }
}
