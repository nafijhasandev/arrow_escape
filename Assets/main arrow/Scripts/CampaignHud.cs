using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class CampaignHud
{
    private const float Width = 720f;
    private const float Height = 960f;
    private const int ChapterCount = ArrowCampaign.LevelCount / ArrowCampaign.ChapterSize;

    private static readonly Color Backdrop = new Color32(232, 237, 249, 255);
    private static readonly Color Paper = new Color32(252, 253, 255, 255);
    private static readonly Color BoardPaper = new Color32(244, 248, 255, 255);
    private static readonly Color Ink = new Color32(26, 37, 68, 255);
    private static readonly Color Blue = new Color32(48, 65, 127, 255);
    private static readonly Color Muted = new Color32(83, 99, 137, 255);
    private static readonly Color SoftBlue = new Color32(218, 226, 249, 255);
    private static readonly Color Divider = new Color32(204, 214, 237, 255);
    private static readonly Color Mint = new Color32(190, 242, 218, 255);
    private static readonly Color Teal = new Color32(28, 108, 96, 255);
    private static readonly Color Coral = new Color32(250, 218, 208, 255);
    private static readonly Color Rust = new Color32(147, 55, 55, 255);

    private readonly LevelManager manager;
    private readonly TMP_FontAsset font;
    private readonly Texture2D texture;
    private readonly Sprite rounded;
    private readonly RectTransform safe;
    private readonly RectTransform stage;
    private readonly RectTransform modalSafe;
    private readonly RectTransform modalStage;
    private readonly CanvasGroup overlay;
    private readonly CanvasGroup titleScreen;
    private readonly CanvasGroup lobbyScreen;
    private readonly CanvasGroup gameScreen;
    private readonly CanvasGroup resultScreen;
    private readonly Image[] lifeMarkers = new Image[LevelManager.CampaignLives];
    private readonly Button[] levelButtons = new Button[ArrowCampaign.ChapterSize];
    private readonly TextMeshProUGUI[] levelNumbers = new TextMeshProUGUI[ArrowCampaign.ChapterSize];

    private CanvasGroup visible;
    private TextMeshProUGUI resumeChapter;
    private TextMeshProUGUI resumeLevel;
    private TextMeshProUGUI continueLabel;
    private TextMeshProUGUI campaignCount;
    private TextMeshProUGUI chapterTitle;
    private TextMeshProUGUI chapterPage;
    private TextMeshProUGUI soundLabel;
    private Button previousChapter;
    private Button nextChapter;
    private RectTransform campaignProgress;
    private TextMeshProUGUI gameLevel;
    private TextMeshProUGUI livesLabel;
    private TextMeshProUGUI remainingLabel;
    private TextMeshProUGUI guide;
    private TextMeshProUGUI gridLabel;
    private string levelGuide;
    private bool showingHint;
    private RectTransform boardProgress;
    private TextMeshProUGUI resultLevel;
    private TextMeshProUGUI resultTitle;
    private TextMeshProUGUI resultText;
    private TextMeshProUGUI resultAction;
    private RectTransform successMark;
    private RectTransform failureMark;
    private Button lobbyResultButton;
    private Button replayResultButton;
    private RectTransform playControls;
    private RectTransform puzzleHeader;
    private RectTransform puzzleFooter;
    private Action onResultAction;
    private int page;
    private int resume;
    private int cleared;
    private int unlocked;
    private int totalArrows;
    private float targetProgress;
    private float shownProgress;
    private Vector2 previousSize = new Vector2(-1f, -1f);
    private Rect previousSafeArea;
    private float previousVerticalSpace = -1f;

    public ArrowBoard Board { get; private set; }
    public bool IsModalOpen => overlay.gameObject.activeSelf;

    public CampaignHud(Canvas canvas, TMP_FontAsset font, LevelManager manager)
    {
        this.manager = manager;
        this.font = font != null ? font : TMP_Settings.defaultFontAsset;
        texture = MakeRoundedTexture();
        rounded = Sprite.Create(texture, new Rect(0f, 0f, 64f, 64f), Vector2.one * 0.5f, 100f, 0,
            SpriteMeshType.FullRect, new Vector4(24f, 24f, 24f, 24f));

        RectTransform root = Node("Arrow Go interface", canvas.transform);
        Stretch(root);
        Fill(root, Backdrop);
        safe = Node("Safe area", root);
        stage = Center(safe, "Screen layout", Width, Height);
        titleScreen = CreateScreen("Start screen");
        lobbyScreen = CreateScreen("Campaign lobby");
        gameScreen = CreateScreen("Puzzle screen");
        resultScreen = CreateScreen("Result screen");
        BuildTitle(titleScreen.transform);
        BuildLobby(lobbyScreen.transform);
        BuildGame(gameScreen.transform);
        BuildResult(resultScreen.transform);

        RectTransform modal = Node("Restart prompt", root);
        Stretch(modal);
        Fill(modal, new Color32(21, 31, 64, 180)).raycastTarget = true;
        overlay = modal.gameObject.AddComponent<CanvasGroup>();
        modalSafe = Node("Safe area", modal);
        modalStage = Center(modalSafe, "Prompt layout", Width, Height);
        BuildRestart(modalStage);
        ShowTitle();
        Tick(0f);
    }

    private void BuildTitle(Transform parent)
    {
        RectTransform mark = Box(parent, "Arrow Go mark", 324f, 76f, 72f, 72f, Mint);
        Bar(mark, 34f, 37f, 44f, 6f, 45f, Teal);
        Bar(mark, 42f, 21f, 22f, 6f, 0f, Teal);
        Bar(mark, 52f, 31f, 22f, 6f, 90f, Teal);
        Label(parent, "Game title", "Arrow Go", 93f, Ink, 32f, 163f, 656f, 116f);
        Label(parent, "How to play", "Send each arrow through a clear exit.", 29f, Muted, 32f, 277f, 656f, 54f, false);

        Box(parent, "Preview shadow", 32f, 369f, 656f, 355f, Divider);
        RectTransform illustration = Box(parent, "Puzzle preview", 32f, 355f, 656f, 355f, Blue);
        RectTransform preview = Box(illustration, "Preview surface", 13f, 13f, 630f, 329f, SoftBlue);
        ArrowBoard cover = CreateBoard(preview, "Preview arrows", false);
        cover.Load(ArrowCampaign.CreatePreview());

        playControls = Node("Play controls", parent);
        Stretch(playControls);
        Box(playControls, "Play button shadow", 220f, 786f, 280f, 76f, Blue);
        NamedButton(playControls, "Enter lobby", "Play", 220f, 776f, 280f, 76f, Ink, Paper, manager.OpenLobby, out _);
    }

    private void BuildLobby(Transform parent)
    {
        NamedButton(parent, "Back to start", "Title", 32f, 28f, 128f, 59f, Paper, Ink, manager.OpenTitle, out _);
        Label(parent, "Lobby title", "Campaign", 42f, Ink, 172f, 26f, 376f, 65f);
        NamedButton(parent, "Sound toggle", "Sound on", 555f, 28f, 133f, 59f, Paper, Ink, manager.ToggleSound, out soundLabel);

        RectTransform hero = Box(parent, "Continue card", 32f, 114f, 656f, 215f, Ink);
        resumeChapter = Label(hero, "Current chapter", "", 23f, Mint, 28f, 21f, 600f, 36f, true, true);
        resumeLevel = Label(hero, "Continue level", "", 53f, Paper, 25f, 58f, 401f, 67f, true, true);
        NamedButton(hero, "Continue campaign", "Continue", 424f, 63f, 204f, 63f, Mint, Ink, manager.ContinueCampaign, out continueLabel);
        campaignCount = Label(hero, "Campaign progress label", "", 23f, SoftBlue, 28f, 137f, 600f, 36f, false, true);
        campaignProgress = ProgressBar(hero, "Campaign progress", 28f, 184f, 600f, 8f, Blue, Mint);

        RectTransform catalog = Box(parent, "Level catalog", 32f, 353f, 656f, 546f, Paper);
        chapterTitle = Label(catalog, "Chapter name", "", 33f, Ink, 24f, 22f, 608f, 51f, true, true);
        for (int i = 0; i < levelButtons.Length; i++)
        {
            int slot = i;
            levelButtons[i] = NamedButton(catalog, $"Level slot {i + 1}", "", 24f + i % 5 * 123f, 89f + i / 5 * 86f,
                116f, 72f, SoftBlue, Ink, () => manager.SelectLevel(page * ArrowCampaign.ChapterSize + slot), out levelNumbers[i]);
        }

        Box(catalog, "Pagination divider", 24f, 434f, 608f, 2f, Divider, false);
        previousChapter = NamedButton(catalog, "Previous chapter", "Previous", 24f, 454f, 165f, 64f,
            SoftBlue, Ink, () => ChangePage(-1), out _);
        nextChapter = NamedButton(catalog, "Next chapter", "Next", 467f, 454f, 165f, 64f,
            SoftBlue, Ink, () => ChangePage(1), out _);
        chapterPage = Label(catalog, "Chapter page", "", 22f, Muted, 197f, 454f, 262f, 64f, false);
    }

    private void BuildGame(Transform parent)
    {
        puzzleHeader = Node("Puzzle header", parent);
        Stretch(puzzleHeader);
        NamedButton(puzzleHeader, "Puzzle lobby", "Lobby", 32f, 28f, 112f, 53f, Paper, Ink, manager.OpenLobby, out _);
        gameLevel = Label(puzzleHeader, "Level number", "", 43f, Ink, 166f, 26f, 388f, 65f);
        NamedButton(puzzleHeader, "Restart puzzle", "Restart", 576f, 28f, 112f, 53f, Paper, Ink, manager.PromptRestart, out _);

        for (int i = 0; i < lifeMarkers.Length; i++)
        {
            RectTransform marker = Box(puzzleHeader, $"Life {i + 1}", 33f + i * 31f, 114f, 21f, 21f, Teal);
            lifeMarkers[i] = marker.GetComponent<Image>();
        }

        livesLabel = Label(puzzleHeader, "Lives remaining", "", 22f, Muted, 137f, 99f, 245f, 51f, true, true);
        remainingLabel = Label(puzzleHeader, "Arrows remaining", "", 22f, Muted, 398f, 99f, 289f, 51f);
        remainingLabel.alignment = TextAlignmentOptions.MidlineRight;
        boardProgress = ProgressBar(puzzleHeader, "Puzzle progress", 32f, 144f, 656f, 4f, Divider, Teal);

        RectTransform frame = Box(parent, "Puzzle board", 28f, 165f, 664f, 652f, Divider);
        RectTransform surface = Box(frame, "Board inset", 2f, 2f, 660f, 648f, BoardPaper);
        Board = CreateBoard(surface, "Arrow puzzle", true);
        puzzleFooter = Node("Puzzle controls", parent);
        Stretch(puzzleFooter);
        guide = Label(puzzleFooter, "Puzzle guide", "", 22f, Muted, 32f, 823f, 656f, 40f, false);
        NamedButton(puzzleFooter, "Toggle grid", "Grid off", 186f, 873f, 162f, 59f, Paper, Ink, manager.ToggleGrid, out gridLabel);
        NamedButton(puzzleFooter, "Show hint", "Hint", 372f, 873f, 162f, 59f, SoftBlue, Blue, manager.ShowHint, out _);
    }

    private void BuildResult(Transform parent)
    {
        Box(parent, "Result shadow", 52f, 242f, 616f, 496f, Divider);
        RectTransform card = Box(parent, "Result card", 52f, 232f, 616f, 496f, Paper);
        resultLevel = Label(card, "Result level", "", 25f, Muted, 24f, 19f, 568f, 41f);
        successMark = Box(card, "Win mark", 234f, 67f, 148f, 148f, Mint);
        failureMark = Box(card, "Game over mark", 234f, 67f, 148f, 148f, Coral);
        Bar(successMark, 58f, 83f, 38f, 10f, -48f, Teal);
        Bar(successMark, 88f, 69f, 66f, 10f, 46f, Teal);
        Bar(failureMark, 74f, 56f, 54f, 10f, -90f, Rust);
        Bar(failureMark, 63f, 74f, 32f, 10f, -48f, Rust);
        Bar(failureMark, 85f, 74f, 32f, 10f, 48f, Rust);
        Bar(failureMark, 74f, 112f, 74f, 10f, 0f, Rust);
        resultTitle = Label(card, "Result title", "", 49f, Ink, 16f, 222f, 584f, 61f);
        resultText = Label(card, "Result details", "", 23f, Muted, 42f, 286f, 532f, 63f, false);
        resultText.textWrappingMode = TextWrappingModes.Normal;

        NamedButton(card, "Result action", "", 158f, 358f, 300f, 63f, Ink, Paper, () => onResultAction?.Invoke(), out resultAction);
        lobbyResultButton = NamedButton(card, "Result lobby", "Lobby", 158f, 430f, 142f, 50f, SoftBlue, Ink, manager.OpenLobby, out _);
        replayResultButton = NamedButton(card, "Replay level", "Replay", 316f, 430f, 142f, 50f, SoftBlue, Ink,
            manager.RestartCurrentLevel, out _);
    }

    private void BuildRestart(Transform parent)
    {
        RectTransform card = Box(parent, "Restart card", 62f, 322f, 596f, 316f, Paper);
        Label(card, "Restart title", "Restart level?", 43f, Ink, 22f, 34f, 552f, 63f);
        var detail = Label(card, "Restart detail", "Restore all arrows and lives on this board.", 26f, Muted,
            40f, 105f, 516f, 66f, false);
        detail.textWrappingMode = TextWrappingModes.Normal;
        NamedButton(card, "Cancel restart", "Cancel", 27f, 217f, 263f, 67f, SoftBlue, Ink, manager.CloseRestart, out _);
        NamedButton(card, "Confirm restart", "Restart", 306f, 217f, 263f, 67f, Ink, Paper, manager.RestartCurrentLevel, out _);
    }

    public void ShowTitle() => Display(titleScreen);

    public void ShowLobby(int resumeIndex, int highestCleared, int highestUnlocked, bool paused)
    {
        resume = resumeIndex;
        cleared = highestCleared;
        unlocked = highestUnlocked;
        page = resume / ArrowCampaign.ChapterSize;
        resumeChapter.text = ArrowCampaign.ChapterName(resume);
        resumeLevel.text = $"Level {resume + 1:000}";
        continueLabel.text = paused ? "Resume" : cleared == 0 ? "Play" : cleared == ArrowCampaign.LevelCount ? "Play again" : "Continue";
        campaignCount.text = $"{cleared} of {ArrowCampaign.LevelCount} levels cleared";
        SetProgress(campaignProgress, (float)cleared / ArrowCampaign.LevelCount);
        UpdateChapter();
        Display(lobbyScreen);
    }

    public void SetLevel(int index, int count)
    {
        totalArrows = count;
        gameLevel.text = $"Level {index + 1:000}";
        levelGuide = index == 0 ? "Tap an arrow with a clear exit." : index == 1 ?
            "Clear the blocking arrow to open a path." : ArrowCampaign.ChapterName(index);
        showingHint = false;
        guide.text = levelGuide;
        shownProgress = 0f;
        SetProgress(boardProgress, 0f);
        SetRemaining(count);
        SetLives(LevelManager.CampaignLives);
    }

    public void ShowGame() => Display(gameScreen);

    public void ShowResult(int level, int lives, bool won)
    {
        bool finalLevel = won && level == ArrowCampaign.LevelCount - 1;
        resultLevel.text = $"Level {level + 1:000}";
        resultTitle.text = finalLevel ? "Campaign complete" : won ? "Level cleared" : "Game over";
        resultText.text = finalLevel ? "You reached the end of the 200-level campaign." : won ?
            $"{lives} {(lives == 1 ? "life" : "lives")} left. Level {level + 2:000} is ready." :
            "You're out of lives. Clear arrows with open exits first.";
        resultAction.text = finalLevel ? "Back to lobby" : won ? "Next level" : "Try again";
        onResultAction = finalLevel ? manager.OpenLobby : won ? manager.NextLevel : manager.RestartCurrentLevel;
        successMark.gameObject.SetActive(won);
        failureMark.gameObject.SetActive(!won);
        lobbyResultButton.gameObject.SetActive(!finalLevel);
        replayResultButton.gameObject.SetActive(won);
        Place((RectTransform)lobbyResultButton.transform, won ? 158f : 218f, 430f, won ? 142f : 180f, 50f);
        Place((RectTransform)replayResultButton.transform, finalLevel ? 218f : 316f, 430f, finalLevel ? 180f : 142f, 50f);
        Display(resultScreen);
    }

    public void SetRemaining(int count)
    {
        remainingLabel.text = count == 1 ? "1 arrow left" : $"{count} arrows left";
        targetProgress = totalArrows == 0 ? 0f : 1f - (float)count / totalArrows;
    }

    public void SetLives(int lives)
    {
        livesLabel.text = lives == 1 ? "1 life" : $"{lives} lives";
        for (int i = 0; i < lifeMarkers.Length; i++)
            lifeMarkers[i].color = i < lives ? (lives == 1 ? Rust : Teal) : Divider;
    }

    public void SetSound(bool enabled) => soundLabel.text = enabled ? "Sound on" : "Sound off";

    public void SetGrid(bool visible)
    {
        Board.SetGridVisible(visible);
        gridLabel.text = visible ? "Grid on" : "Grid off";
    }

    public void ShowRestart()
    {
        gameScreen.interactable = false;
        overlay.alpha = 0.60f;
        overlay.gameObject.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(null);
    }

    public void HideRestart()
    {
        overlay.gameObject.SetActive(false);
        gameScreen.interactable = true;
    }

    private void Display(CanvasGroup screen)
    {
        HideRestart();
        EventSystem.current?.SetSelectedGameObject(null);
        titleScreen.gameObject.SetActive(screen == titleScreen);
        lobbyScreen.gameObject.SetActive(screen == lobbyScreen);
        gameScreen.gameObject.SetActive(screen == gameScreen);
        resultScreen.gameObject.SetActive(screen == resultScreen);
        visible = screen;
        visible.alpha = 0.7f;
    }

    private void ChangePage(int offset)
    {
        page = Mathf.Clamp(page + offset, 0, ChapterCount - 1);
        UpdateChapter();
    }

    private void UpdateChapter()
    {
        int first = page * ArrowCampaign.ChapterSize;
        chapterTitle.text = ArrowCampaign.ChapterName(first);
        chapterPage.text = $"Chapter {page + 1} of {ChapterCount}";
        previousChapter.interactable = page > 0;
        nextChapter.interactable = page < ChapterCount - 1;
        for (int i = 0; i < levelButtons.Length; i++)
        {
            int level = first + i;
            bool locked = level > unlocked;
            bool selected = level == resume;
            levelButtons[i].interactable = !locked;
            levelButtons[i].image.color = selected ? Blue : locked ? Backdrop : level < cleared ? Mint : SoftBlue;
            levelNumbers[i].text = $"{level + 1:000}";
            levelNumbers[i].color = selected ? Paper : locked ? Muted : Ink;
        }
    }

    public void Tick(float delta)
    {
        var size = new Vector2(Screen.width, Screen.height);
        Rect area = Screen.safeArea;
        if (size.x > 0f && size.y > 0f && (size != previousSize || area != previousSafeArea))
        {
            previousSize = size;
            previousSafeArea = area;
            if (area.width <= 0f || area.height <= 0f)
                area = new Rect(0f, 0f, size.x, size.y);

            safe.anchorMin = modalSafe.anchorMin = area.min / size;
            safe.anchorMax = modalSafe.anchorMax = area.max / size;
            safe.offsetMin = safe.offsetMax = modalSafe.offsetMin = modalSafe.offsetMax = Vector2.zero;
        }

        float scale = Mathf.Max(0.01f, Mathf.Min(safe.rect.width / Width, safe.rect.height / Height));
        if (stage.localScale.x != scale)
            stage.localScale = modalStage.localScale = new Vector3(scale, scale, 1f);

        float verticalSpace = Mathf.Max(0f, (safe.rect.height / scale - Height) * 0.5f);
        if (verticalSpace != previousVerticalSpace)
        {
            previousVerticalSpace = verticalSpace;
            puzzleHeader.anchoredPosition = Vector2.up * verticalSpace;
            puzzleFooter.anchoredPosition = Vector2.down * (verticalSpace * 0.78f);
            playControls.anchoredPosition = Vector2.down * (verticalSpace * 0.52f);
        }

        if (visible.alpha < 1f)
            visible.alpha = Mathf.MoveTowards(visible.alpha, 1f, delta * 4f);

        if (shownProgress != targetProgress)
        {
            shownProgress = Mathf.MoveTowards(shownProgress, targetProgress, delta * 3.2f);
            SetProgress(boardProgress, shownProgress);
        }

        if (IsModalOpen && overlay.alpha < 1f)
            overlay.alpha = Mathf.MoveTowards(overlay.alpha, 1f, delta * 5f);

        if (showingHint != Board.HasHint)
        {
            showingHint = Board.HasHint;
            guide.text = showingHint ? "The blue arrow has a clear exit." : levelGuide;
        }
    }

    public void Dispose()
    {
        UnityEngine.Object.Destroy(rounded);
        UnityEngine.Object.Destroy(texture);
    }

    private CanvasGroup CreateScreen(string name)
    {
        RectTransform screen = Node(name, stage);
        Stretch(screen);
        return screen.gameObject.AddComponent<CanvasGroup>();
    }

    private void Bar(Transform parent, float x, float y, float length, float thickness, float angle, Color color)
    {
        RectTransform rect = Box(parent, "Mark stroke", 0f, 0f, length, thickness, color);
        rect.pivot = Vector2.one * 0.5f;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private static ArrowBoard CreateBoard(RectTransform surface, string name, bool interactive)
    {
        if (!interactive)
            surface.gameObject.AddComponent<RectMask2D>();
        RectTransform rect = Node(name, surface);
        Stretch(rect);
        var board = rect.gameObject.AddComponent<ArrowBoard>();
        board.raycastTarget = interactive;
        board.IsPreview = !interactive;
        board.SetGridVisible(!interactive);
        return board;
    }

    private RectTransform ProgressBar(Transform parent, string name, float x, float y, float width, float height,
        Color trackColor, Color fillColor)
    {
        RectTransform track = Box(parent, name, x, y, width, height, trackColor, false);
        RectTransform fill = Node("Progress fill", track);
        Stretch(fill);
        Fill(fill, fillColor);
        SetProgress(fill, 0f);
        return fill;
    }

    private static void SetProgress(RectTransform fill, float value) => fill.anchorMax = new Vector2(value, 1f);

    private TextMeshProUGUI Label(Transform parent, string name, string copy, float size, Color color,
        float x, float y, float width, float height, bool bold = true, bool left = false)
    {
        return Text(parent, name, copy, size, bold ? FontStyles.Bold : FontStyles.Normal, color,
            left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center, x, y, width, height);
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

    private Button NamedButton(Transform parent, string name, string label, float x, float y, float width, float height,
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
