using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class CampaignHud
{
    private const float StageWidth = 760f;
    private const float StageHeight = 918f;
    private const int ChapterCount = ArrowCampaign.LevelCount / ArrowCampaign.ChapterSize;

    private static readonly Color Backdrop = new Color32(16, 27, 34, 255);
    private static readonly Color Panel = new Color32(26, 43, 51, 255);
    private static readonly Color Border = new Color32(46, 65, 70, 255);
    private static readonly Color Paper = new Color32(244, 242, 230, 255);
    private static readonly Color Muted = new Color32(165, 185, 186, 255);
    private static readonly Color Mint = new Color32(163, 231, 196, 255);
    private static readonly Color Red = new Color32(250, 146, 126, 255);

    private readonly RectTransform safe;
    private readonly RectTransform stage;
    private readonly RectTransform modalSafe;
    private readonly RectTransform modalStage;
    private readonly CanvasGroup overlay;
    private readonly RectTransform dialog;
    private readonly RectTransform picker;
    private readonly TMP_FontAsset font;
    private readonly Texture2D texture;
    private readonly Sprite rounded;
    private readonly TextMeshProUGUI chapterLabel;
    private readonly TextMeshProUGUI levelLabel;
    private readonly TextMeshProUGUI remainingLabel;
    private readonly TextMeshProUGUI instruction;
    private readonly TextMeshProUGUI soundLabel;
    private readonly TextMeshProUGUI title;
    private readonly TextMeshProUGUI description;
    private readonly TextMeshProUGUI primaryLabel;
    private readonly TextMeshProUGUI secondaryLabel;
    private readonly RectTransform secondaryRect;
    private readonly RectTransform primaryRect;
    private readonly RectTransform progress;
    private readonly Image[] hearts = new Image[3];
    private readonly Button[] levelButtons = new Button[ArrowCampaign.ChapterSize];
    private readonly TextMeshProUGUI[] levelNumbers = new TextMeshProUGUI[ArrowCampaign.ChapterSize];
    private readonly TextMeshProUGUI pickerTitle;
    private readonly TextMeshProUGUI pickerPage;
    private readonly Button previousChapter;
    private readonly Button nextChapter;
    private readonly Action<int> selectLevel;
    private Action primaryAction;
    private Action secondaryAction;
    private int page;
    private int current;
    private int unlocked;
    private int total;
    private float desiredProgress;
    private float shownProgress;
    private Vector2 previousSize = new Vector2(-1f, -1f);
    private Rect previousSafeArea;

    public ArrowBoard Board { get; }
    public bool IsModalOpen => overlay.gameObject.activeSelf;

    public CampaignHud(Canvas canvas, TMP_FontAsset font, Action restart, Action openLevels, Action toggleSound,
        Action close, Action<int> selectLevel)
    {
        this.font = font != null ? font : TMP_Settings.defaultFontAsset;
        this.selectLevel = selectLevel;
        texture = MakeRoundedTexture();
        rounded = Sprite.Create(texture, new Rect(0f, 0f, 64f, 64f), Vector2.one * 0.5f, 100f, 0,
            SpriteMeshType.FullRect, new Vector4(24f, 24f, 24f, 24f));

        RectTransform root = Node("Campaign UI", canvas.transform);
        Stretch(root);
        Fill(root, Backdrop);
        safe = Node("Safe area", root);
        stage = Center(safe, "Game layout", StageWidth, StageHeight);

        RectTransform icon = Box(stage, "Arrow Go mark", 16f, 18f, 55f, 55f, Mint);
        RectTransform mark = Center(icon, "Arrow shaft", 32f, 4f);
        mark.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Fill(mark, Backdrop);
        Fill(Center(icon, "Arrow edge", 15f, 4f), Backdrop).rectTransform.anchoredPosition = new Vector2(4f, 11f);
        Fill(Center(icon, "Arrow edge", 4f, 15f), Backdrop).rectTransform.anchoredPosition = new Vector2(11f, 5f);
        Text(stage, "Game name", "ARROW GO", 28f, FontStyles.Bold, Paper, TextAlignmentOptions.MidlineLeft,
            87f, 16f, 230f, 58f, 5f);
        MakeButton(stage, "Levels", 467f, 18f, 129f, 55f, Panel, Paper, openLevels, out _);
        MakeButton(stage, "Sound on", 606f, 18f, 138f, 55f, Panel, Paper, toggleSound, out soundLabel);
        Box(stage, "Header divider", 16f, 87f, 728f, 2f, Border, false);

        chapterLabel = Text(stage, "Chapter", "", 18f, FontStyles.Bold, Mint, TextAlignmentOptions.MidlineLeft,
            17f, 103f, 420f, 26f, 3f);
        levelLabel = Text(stage, "Level number", "", 53f, FontStyles.Bold, Paper, TextAlignmentOptions.MidlineLeft,
            13f, 129f, 495f, 57f);
        Text(stage, "Lives label", "LIVES", 17f, FontStyles.Bold, Muted, TextAlignmentOptions.MidlineRight,
            555f, 112f, 186f, 25f, 3.5f);
        for (int i = 0; i < hearts.Length; i++)
        {
            RectTransform heart = Box(stage, $"Life {i + 1}", 637f + i * 42f, 148f, 21f, 21f, Mint, false);
            heart.localRotation = Quaternion.Euler(0f, 0f, 45f);
            hearts[i] = heart.GetComponent<Image>();
        }

        RectTransform track = Box(stage, "Level progress", 16f, 193f, 728f, 5f, Border, false);
        progress = Node("Cleared progress", track);
        Stretch(progress);
        Fill(progress, Mint);

        Box(stage, "Board shadow", 16f, 227f, 728f, 612f, new Color32(9, 17, 23, 255));
        RectTransform frame = Box(stage, "Board frame", 16f, 219f, 728f, 612f, Paper);
        RectTransform inset = Box(frame, "Board edge", 11f, 11f, 706f, 590f, new Color32(226, 227, 214, 255));
        RectTransform surface = Box(inset, "Board surface", 2f, 2f, 702f, 586f, Paper);
        surface.gameObject.AddComponent<RectMask2D>();
        RectTransform boardRect = Node("Arrow puzzle", surface);
        Stretch(boardRect);
        Board = boardRect.gameObject.AddComponent<ArrowBoard>();
        Board.raycastTarget = true;

        remainingLabel = Text(stage, "Arrows remaining", "", 22f, FontStyles.Bold, Paper, TextAlignmentOptions.MidlineLeft,
            17f, 852f, 540f, 25f);
        instruction = Text(stage, "Guide", "", 22f, FontStyles.Normal, Muted, TextAlignmentOptions.MidlineLeft,
            17f, 878f, 540f, 25f);
        MakeButton(stage, "Restart", 603f, 852f, 141f, 51f, Panel, Paper, restart, out _);

        RectTransform modal = Node("Campaign dialogs", root);
        Stretch(modal);
        Fill(modal, new Color32(8, 15, 20, 219)).raycastTarget = true;
        overlay = modal.gameObject.AddComponent<CanvasGroup>();
        modalSafe = Node("Safe area", modal);
        modalStage = Center(modalSafe, "Dialog layout", StageWidth, StageHeight);

        dialog = Box(modalStage, "Level dialog", 87f, 307f, 586f, 304f, Panel);
        title = Text(dialog, "Title", "", 40f, FontStyles.Bold, Paper, TextAlignmentOptions.Center, 24f, 32f, 538f, 58f);
        description = Text(dialog, "Message", "", 22f, FontStyles.Normal, Muted, TextAlignmentOptions.Center,
            34f, 97f, 518f, 75f);
        description.textWrappingMode = TextWrappingModes.Normal;
        secondaryRect = (RectTransform)MakeButton(dialog, "Cancel", 35f, 212f, 252f, 60f, Border, Paper,
            () => secondaryAction?.Invoke(), out secondaryLabel).transform;
        primaryRect = (RectTransform)MakeButton(dialog, "Continue", 299f, 212f, 252f, 60f, Mint, Backdrop,
            () => primaryAction?.Invoke(), out primaryLabel).transform;

        picker = Box(modalStage, "Campaign level picker", 52f, 169f, 656f, 580f, Panel);
        Text(picker, "Title", "Campaign", 35f, FontStyles.Bold, Paper, TextAlignmentOptions.MidlineLeft, 30f, 24f, 400f, 54f);
        MakeButton(picker, "Close", 509f, 30f, 117f, 44f, Border, Paper, close, out _);
        pickerTitle = Text(picker, "Chapter title", "", 23f, FontStyles.Bold, Mint, TextAlignmentOptions.MidlineLeft,
            31f, 90f, 593f, 42f);
        for (int i = 0; i < levelButtons.Length; i++)
        {
            int slot = i;
            levelButtons[i] = MakeButton(picker, "", 30f + i % 5 * 122f, 146f + i / 5 * 81f, 108f, 68f,
                Border, Paper, () => this.selectLevel(page * ArrowCampaign.ChapterSize + slot), out levelNumbers[i]);
        }

        previousChapter = MakeButton(picker, "Previous", 30f, 500f, 151f, 49f, Border, Paper, () => ChangePage(-1), out _);
        nextChapter = MakeButton(picker, "Next", 475f, 500f, 151f, 49f, Border, Paper, () => ChangePage(1), out _);
        pickerPage = Text(picker, "Chapter page", "", 20f, FontStyles.Normal, Muted, TextAlignmentOptions.Center,
            186f, 500f, 284f, 49f);

        overlay.gameObject.SetActive(false);
        Tick(0f);
    }

    public void SetLevel(int index, int arrowCount)
    {
        current = index;
        total = arrowCount;
        chapterLabel.text = ArrowCampaign.ChapterName(index).ToUpperInvariant();
        levelLabel.text = $"Level {index + 1:000} <size=46%><color=#A5B9BA>/ {ArrowCampaign.LevelCount}</color></size>";
        instruction.text = index == 0 ? "Tap or click an arrow to send it." :
            index == 1 ? "Clear the arrow blocking the way first." : "Follow the arrowhead to find a clear exit.";
        SetProgress(0f);
        SetRemaining(arrowCount);
        SetLives(3);
        HideModal();
    }

    public void SetRemaining(int count)
    {
        remainingLabel.text = count == 1 ? "1 arrow remaining" : $"{count} arrows remaining";
        desiredProgress = total == 0 ? 0f : 1f - (float)count / total;
    }

    public void SetLives(int lives)
    {
        for (int i = 0; i < hearts.Length; i++)
            hearts[i].color = i < lives ? (lives == 1 ? Red : Mint) : Border;
    }

    public void SetSound(bool enabled) => soundLabel.text = enabled ? "Sound on" : "Sound off";

    public void ShowMessage(string heading, string message, string action, Action onAction,
        string alternate = null, Action onAlternate = null)
    {
        title.text = heading;
        description.text = message;
        primaryLabel.text = action;
        secondaryLabel.text = alternate ?? "";
        primaryAction = onAction;
        secondaryAction = onAlternate;
        secondaryRect.gameObject.SetActive(onAlternate != null);
        Place(primaryRect, onAlternate == null ? 35f : 299f, 212f, onAlternate == null ? 516f : 252f, 60f);
        ShowModal(dialog);
    }

    public void ShowLevelPicker(int highestUnlocked)
    {
        unlocked = highestUnlocked;
        page = current / ArrowCampaign.ChapterSize;
        RefreshPicker();
        ShowModal(picker);
    }

    public void HideModal() => overlay.gameObject.SetActive(false);

    private void ShowModal(RectTransform active)
    {
        dialog.gameObject.SetActive(active == dialog);
        picker.gameObject.SetActive(active == picker);
        overlay.alpha = 0f;
        overlay.gameObject.SetActive(true);
    }

    private void ChangePage(int offset)
    {
        page = Mathf.Clamp(page + offset, 0, ChapterCount - 1);
        RefreshPicker();
    }

    private void RefreshPicker()
    {
        int first = page * ArrowCampaign.ChapterSize;
        pickerTitle.text = ArrowCampaign.ChapterName(first);
        pickerPage.text = $"Chapter {page + 1} of {ChapterCount}";
        previousChapter.interactable = page > 0;
        nextChapter.interactable = page < ChapterCount - 1;
        for (int i = 0; i < levelButtons.Length; i++)
        {
            int index = first + i;
            levelButtons[i].interactable = index <= unlocked;
            levelButtons[i].image.color = index == current ? Mint : Border;
            levelNumbers[i].text = $"{index + 1:000}";
            levelNumbers[i].color = index == current ? Backdrop : index <= unlocked ? Paper : Muted;
        }
    }

    public void Tick(float delta)
    {
        var screen = new Vector2(Screen.width, Screen.height);
        Rect area = Screen.safeArea;
        if (screen.x > 0f && screen.y > 0f && (screen != previousSize || area != previousSafeArea))
        {
            previousSize = screen;
            previousSafeArea = area;
            if (area.width <= 0f || area.height <= 0f)
                area = new Rect(0f, 0f, screen.x, screen.y);

            safe.anchorMin = modalSafe.anchorMin = area.min / screen;
            safe.anchorMax = modalSafe.anchorMax = area.max / screen;
            safe.offsetMin = safe.offsetMax = modalSafe.offsetMin = modalSafe.offsetMax = Vector2.zero;
        }

        float scale = Mathf.Max(0.01f, Mathf.Min(safe.rect.width / StageWidth, safe.rect.height / StageHeight));
        if (stage.localScale.x != scale)
            stage.localScale = modalStage.localScale = new Vector3(scale, scale, 1f);

        if (shownProgress != desiredProgress)
            SetProgress(Mathf.MoveTowards(shownProgress, desiredProgress, delta * 3.2f));

        if (IsModalOpen && overlay.alpha < 1f)
            overlay.alpha = Mathf.MoveTowards(overlay.alpha, 1f, delta * 8f);
    }

    private void SetProgress(float fraction)
    {
        shownProgress = fraction;
        progress.anchorMax = new Vector2(fraction, 1f);
    }

    public void Dispose()
    {
        UnityEngine.Object.Destroy(rounded);
        UnityEngine.Object.Destroy(texture);
    }

    private static RectTransform Node(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    private static RectTransform Center(Transform parent, string name, float width, float height)
    {
        RectTransform rect = Node(name, parent);
        rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = Vector2.zero;
        return rect;
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.pivot = rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Image Fill(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private RectTransform Box(Transform parent, string name, float x, float y, float width, float height, Color color,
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
        TextAlignmentOptions alignment, float x, float y, float width, float height, float tracking = 0f)
    {
        RectTransform rect = Node(name, parent);
        Place(rect, x, y, width, height);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = alignment;
        label.characterSpacing = tracking;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        label.text = content;
        return label;
    }

    private Button MakeButton(Transform parent, string label, float x, float y, float width, float height, Color background,
        Color foreground, Action clicked, out TextMeshProUGUI text)
    {
        RectTransform rect = Box(parent, label.Length == 0 ? "Level button" : label, x, y, width, height, background);
        Image image = rect.GetComponent<Image>();
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.92f, 0.92f, 0.92f, 1f);
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.77f, 0.77f, 0.77f, 1f);
        colors.disabledColor = new Color(0.53f, 0.53f, 0.53f, 1f);
        colors.fadeDuration = 0.10f;
        button.colors = colors;
        button.onClick.AddListener(() => clicked());
        text = Text(rect, "Label", label, 20f, FontStyles.Bold, foreground, TextAlignmentOptions.Center,
            0f, 0f, width, height);
        Stretch(text.rectTransform);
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
