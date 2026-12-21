using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static CampaignWidgets;
using DisplayScreen = UnityEngine.Device.Screen;

internal sealed class CampaignHud
{
    private const int ChapterCount = ArrowCampaign.LevelCount / ArrowCampaign.ChapterSize;

    private static readonly Color Backdrop = CampaignPalette.Background;
    private static readonly Color Paper = CampaignPalette.White;
    private static readonly Color BoardPaper = Color.Lerp(CampaignPalette.Background, CampaignPalette.White, 0.45f);
    private static readonly Color Ink = CampaignPalette.Wall;
    private static readonly Color Blue = CampaignPalette.Moss;
    private static readonly Color Muted = Color.Lerp(CampaignPalette.Wall, CampaignPalette.Moss, 0.38f);
    private static readonly Color SoftBlue = CampaignPalette.Grid;
    private static readonly Color Divider = CampaignPalette.Grid;
    private static readonly Color Mint = CampaignPalette.Sky;
    private static readonly Color Teal = CampaignPalette.Moss;
    private static readonly Color Coral = Color.Lerp(CampaignPalette.White, CampaignPalette.Coral, 0.28f);
    private static readonly Color Rust = CampaignPalette.Wall;

    private readonly LevelManager manager;
    private readonly CampaignWidgets ui;
    private readonly RectTransform safe;
    private readonly RectTransform stage;
    private readonly RectTransform modalSafe;
    private readonly RectTransform modalStage;
    private readonly CanvasGroup overlay;
    private readonly CanvasGroup titleScreen;
    private readonly CanvasGroup lobbyScreen;
    private readonly CanvasGroup catalogScreen;
    private readonly CanvasGroup gameScreen;
    private readonly CanvasGroup resultScreen;
    private readonly Image[] lifeMarkers = new Image[LevelManager.CampaignLives];
    private readonly Button[] levelButtons = new Button[ArrowCampaign.ChapterSize];
    private readonly TextMeshProUGUI[] levelNumbers = new TextMeshProUGUI[ArrowCampaign.ChapterSize];

    private CanvasGroup visible;
    private ArrowBoard lobbyPreview;
    private CampaignButton lobbyPlay;
    private float lobbyTime;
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
    private RectTransform restartCard;
    private TextMeshProUGUI restartLevel;
    private float restartTime;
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

    public CampaignHud(Canvas canvas, TMP_FontAsset font, Texture2D icon, LevelManager manager)
    {
        this.manager = manager;
        ui = new CampaignWidgets(font);

        RectTransform root = Node("Arrow Escape interface", canvas.transform);
        Stretch(root);
        Fill(root, Backdrop);
        safe = Node("Safe area", root);
        stage = Center(safe, "Screen layout", Width, Height);
        titleScreen = CreateScreen("Start screen");
        lobbyScreen = CreateScreen("Campaign lobby");
        catalogScreen = CreateScreen("Level browser");
        gameScreen = CreateScreen("Puzzle screen");
        resultScreen = CreateScreen("Result screen");
        playControls = CampaignHome.Build(titleScreen.transform, ui, icon, manager.OpenLobby);
        BuildLobby(lobbyScreen.transform);
        BuildCatalog(catalogScreen.transform);
        BuildGame(gameScreen.transform);
        BuildResult(resultScreen.transform);

        RectTransform modal = Node("Restart prompt", root);
        Stretch(modal);
        Color shade = Ink;
        shade.a = 0.64f;
        Fill(modal, shade).raycastTarget = true;
        overlay = modal.gameObject.AddComponent<CanvasGroup>();
        modalSafe = Node("Safe area", modal);
        modalStage = Center(modalSafe, "Prompt layout", Width, Height);
        BuildRestart(modalStage);
        ShowTitle();
        Tick(0f);
    }

    private void BuildLobby(Transform parent)
    {
        ui.Button(parent, "Back to start", "Home", 32f, 33f, 110f, 51f, Paper, Ink, manager.OpenTitle, out _);
        ui.Label(parent, "Lobby title", CampaignHome.Title, 35f, Ink, 150f, 27f, 410f, 65f);
        ui.Button(parent, "Sound toggle", "Sound on", 554f, 33f, 134f, 51f, Paper, Ink, manager.ToggleSound, out soundLabel);

        ui.Box(parent, "Puzzle card shadow", 38f, 139f, 644f, 347f, Divider);
        RectTransform hero = ui.Box(parent, "Next puzzle", 38f, 128f, 644f, 347f, Ink);
        resumeChapter = ui.Label(hero, "Current chapter", "", 22f, Mint, 25f, 17f, 590f, 33f, true, true);
        resumeLevel = ui.Label(hero, "Continue level", "", 45f, Paper, 23f, 48f, 598f, 61f, true, true);

        RectTransform aperture = ui.Box(hero, "Playable maze preview", 13f, 115f, 618f, 219f, Paper);
        aperture.gameObject.AddComponent<RectMask2D>();
        RectTransform maze = Node("Lobby arrows", aperture);
        Stretch(maze);
        lobbyPreview = maze.gameObject.AddComponent<ArrowBoard>();
        lobbyPreview.raycastTarget = false;
        lobbyPreview.IsPreview = true;
        lobbyPreview.SetGridVisible(true);

        ui.Box(parent, "Play shadow", 190f, 537f, 340f, 75f, Divider);
        lobbyPlay = (CampaignButton)ui.Button(parent, "Continue campaign", "Play", 190f, 526f, 340f, 75f,
            Mint, Ink, manager.ContinueCampaign, out continueLabel);
        var playRect = (RectTransform)lobbyPlay.transform;
        playRect.pivot = Vector2.one * 0.5f;
        playRect.anchoredPosition = new Vector2(360f, -563.5f);
        ui.Bar(playRect, 287f, 32f, 15f, 3.5f, -45f, Ink);
        ui.Bar(playRect, 287f, 42f, 15f, 3.5f, 45f, Ink);

        campaignCount = ui.Label(parent, "Campaign progress label", "", 22f, Muted, 91f, 659f, 538f, 39f, false);
        campaignProgress = ProgressBar(parent, "Campaign progress", 120f, 710f, 480f, 5f, Divider, Teal);
        ui.Button(parent, "Open level browser", "Browse levels", 232f, 777f, 256f, 63f, Paper, Ink,
            () => Display(catalogScreen), out _);
    }

    private void BuildCatalog(Transform parent)
    {
        ui.Button(parent, "Close level browser", "Lobby", 32f, 28f, 128f, 59f, Paper, Ink,
            () => Display(lobbyScreen), out _);
        ui.Label(parent, "Catalog title", "Levels", 42f, Ink, 172f, 26f, 376f, 65f);

        RectTransform catalog = ui.Box(parent, "Level catalog", 32f, 139f, 656f, 546f, Paper);
        chapterTitle = ui.Label(catalog, "Chapter name", "", 33f, Ink, 24f, 22f, 608f, 51f, true, true);
        for (int i = 0; i < levelButtons.Length; i++)
        {
            int slot = i;
            levelButtons[i] = ui.Button(catalog, $"Level slot {i + 1}", "", 24f + i % 5 * 123f, 89f + i / 5 * 86f,
                116f, 72f, SoftBlue, Ink, () => manager.SelectLevel(page * ArrowCampaign.ChapterSize + slot), out levelNumbers[i]);
        }

        ui.Box(catalog, "Pagination divider", 24f, 434f, 608f, 2f, Divider, false);
        previousChapter = ui.Button(catalog, "Previous chapter", "Previous", 24f, 454f, 165f, 64f,
            SoftBlue, Ink, () => ChangePage(-1), out _);
        nextChapter = ui.Button(catalog, "Next chapter", "Next", 467f, 454f, 165f, 64f,
            SoftBlue, Ink, () => ChangePage(1), out _);
        chapterPage = ui.Label(catalog, "Chapter page", "", 22f, Muted, 197f, 454f, 262f, 64f, false);
    }

    private void BuildGame(Transform parent)
    {
        puzzleHeader = Node("Puzzle header", parent);
        Stretch(puzzleHeader);
        ui.Button(puzzleHeader, "Puzzle lobby", "Lobby", 32f, 28f, 112f, 53f, Paper, Ink, manager.OpenLobby, out _);
        gameLevel = ui.Label(puzzleHeader, "Level number", "", 43f, Ink, 166f, 26f, 388f, 65f);
        ui.Button(puzzleHeader, "Restart puzzle", "Restart", 576f, 28f, 112f, 53f, Paper, Ink, manager.PromptRestart, out _);

        for (int i = 0; i < lifeMarkers.Length; i++)
        {
            RectTransform marker = ui.Box(puzzleHeader, $"Life {i + 1}", 33f + i * 31f, 114f, 21f, 21f, Teal);
            lifeMarkers[i] = marker.GetComponent<Image>();
        }

        livesLabel = ui.Label(puzzleHeader, "Lives remaining", "", 22f, Muted, 137f, 99f, 245f, 51f, true, true);
        remainingLabel = ui.Label(puzzleHeader, "Arrows remaining", "", 22f, Muted, 398f, 99f, 289f, 51f);
        remainingLabel.alignment = TextAlignmentOptions.MidlineRight;
        boardProgress = ProgressBar(puzzleHeader, "Puzzle progress", 32f, 144f, 656f, 4f, Divider, Teal);

        RectTransform frame = ui.Box(parent, "Puzzle board", 28f, 165f, 664f, 652f, CampaignPalette.Wall);
        ui.Box(frame, "Board inset", 2f, 2f, 660f, 648f, BoardPaper);
        puzzleFooter = Node("Puzzle controls", parent);
        Stretch(puzzleFooter);
        guide = ui.Label(puzzleFooter, "Puzzle guide", "", 22f, Muted, 32f, 823f, 656f, 40f, false);
        ui.Button(puzzleFooter, "Toggle grid", "Grid off", 186f, 873f, 162f, 59f, Paper, Ink, manager.ToggleGrid, out gridLabel);
        ui.Button(puzzleFooter, "Show hint", "Hint", 372f, 873f, 162f, 59f, CampaignPalette.Amber, Ink, manager.ShowHint, out _);

        // This layer has no board mask. A departing arrow remains visible throughout the viewport.
        RectTransform renderArea = Node("Arrow puzzle", parent);
        Place(renderArea, 30f, 167f, 660f, 648f);
        Board = renderArea.gameObject.AddComponent<ArrowBoard>();
    }

    private void BuildResult(Transform parent)
    {
        ui.Box(parent, "Result shadow", 52f, 242f, 616f, 496f, Divider);
        RectTransform card = ui.Box(parent, "Result card", 52f, 232f, 616f, 496f, Paper);
        resultLevel = ui.Label(card, "Result level", "", 25f, Muted, 24f, 19f, 568f, 41f);
        successMark = ui.Box(card, "Win mark", 234f, 67f, 148f, 148f, Mint);
        failureMark = ui.Box(card, "Game over mark", 234f, 67f, 148f, 148f, Coral);
        ui.Bar(successMark, 58f, 83f, 38f, 10f, -48f, Teal);
        ui.Bar(successMark, 88f, 69f, 66f, 10f, 46f, Teal);
        ui.Bar(failureMark, 74f, 56f, 54f, 10f, -90f, Rust);
        ui.Bar(failureMark, 63f, 74f, 32f, 10f, -48f, Rust);
        ui.Bar(failureMark, 85f, 74f, 32f, 10f, 48f, Rust);
        ui.Bar(failureMark, 74f, 112f, 74f, 10f, 0f, Rust);
        resultTitle = ui.Label(card, "Result title", "", 49f, Ink, 16f, 222f, 584f, 61f);
        resultText = ui.Label(card, "Result details", "", 23f, Muted, 42f, 286f, 532f, 63f, false);
        resultText.textWrappingMode = TextWrappingModes.Normal;

        ui.Button(card, "Result action", "", 158f, 358f, 300f, 63f, Ink, Paper, () => onResultAction?.Invoke(), out resultAction);
        lobbyResultButton = ui.Button(card, "Result lobby", "Lobby", 158f, 430f, 142f, 50f, SoftBlue, Ink, manager.OpenLobby, out _);
        replayResultButton = ui.Button(card, "Replay level", "Replay", 316f, 430f, 142f, 50f, SoftBlue, Ink,
            manager.RestartCurrentLevel, out _);
    }

    private void BuildRestart(Transform parent)
    {
        restartCard = ui.Box(parent, "Restart card", 60f, 254f, 600f, 452f, Paper);
        restartCard.pivot = Vector2.one * 0.5f;
        restartCard.anchoredPosition = new Vector2(Width * 0.5f, -Height * 0.5f);
        RectTransform icon = ui.Box(restartCard, "Restart symbol", 254f, 28f, 92f, 92f, CampaignPalette.Amber);
        ui.Bar(icon, 45f, 65f, 36f, 5f, 0f, Ink);
        ui.Bar(icon, 63f, 50f, 31f, 5f, 90f, Ink);
        ui.Bar(icon, 48f, 35f, 31f, 5f, 0f, Ink);
        ui.Bar(icon, 39f, 30f, 15f, 5f, 42f, Ink);
        ui.Bar(icon, 39f, 40f, 15f, 5f, -42f, Ink);

        restartLevel = ui.Label(restartCard, "Restart level number", "", 22f, Muted, 48f, 132f, 504f, 37f, false);
        ui.Label(restartCard, "Restart title", "Restart this puzzle?", 43f, Ink, 24f, 170f, 552f, 63f);
        var detail = ui.Label(restartCard, "Restart detail", "Restore all arrows and lives on this level.", 24f, Muted,
            40f, 233f, 520f, 60f, false);
        detail.textWrappingMode = TextWrappingModes.Normal;
        ui.Box(restartCard, "Restart divider", 29f, 321f, 542f, 2f, Divider, false);
        ui.Button(restartCard, "Cancel restart", "Keep playing", 29f, 348f, 261f, 67f, SoftBlue, Ink, manager.CloseRestart, out _);
        ui.Button(restartCard, "Confirm restart", "Restart", 310f, 348f, 261f, 67f, Ink, Paper, manager.RestartCurrentLevel, out _);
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
        continueLabel.text = paused ? "Resume" : cleared == ArrowCampaign.LevelCount ? "Play again" : "Play";
        lobbyPreview.Load(ArrowCampaign.Create(resume), showImmediately: true);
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
        gameScreen.blocksRaycasts = false;
        restartLevel.text = gameLevel.text;
        restartTime = 0f;
        AnimateRestart();
        overlay.gameObject.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(null);
    }

    public void HideRestart()
    {
        overlay.gameObject.SetActive(false);
        gameScreen.interactable = true;
        gameScreen.blocksRaycasts = true;
    }

    private void Display(CanvasGroup screen)
    {
        HideRestart();
        EventSystem.current?.SetSelectedGameObject(null);
        titleScreen.gameObject.SetActive(screen == titleScreen);
        lobbyScreen.gameObject.SetActive(screen == lobbyScreen);
        catalogScreen.gameObject.SetActive(screen == catalogScreen);
        gameScreen.gameObject.SetActive(screen == gameScreen);
        resultScreen.gameObject.SetActive(screen == resultScreen);
        visible = screen;
        visible.alpha = 0.7f;
        if (screen == lobbyScreen)
        {
            lobbyTime = 0f;
            lobbyPlay.transform.localScale = Vector3.one;
            lobbyPreview.rectTransform.anchoredPosition = Vector2.zero;
        }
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
        var size = new Vector2(DisplayScreen.width, DisplayScreen.height);
        Rect area = DisplayScreen.safeArea;
        if (size.x > 0f && size.y > 0f && (size != previousSize || area != previousSafeArea))
        {
            previousSize = size;
            previousSafeArea = area;
            SetSafeArea(safe, size, area);
            SetSafeArea(modalSafe, size, area);
        }

        float verticalSpace = FitStage(safe, stage);
        FitStage(modalSafe, modalStage);
        if (verticalSpace != previousVerticalSpace)
        {
            previousVerticalSpace = verticalSpace;
            puzzleHeader.anchoredPosition = Vector2.up * verticalSpace;
            puzzleFooter.anchoredPosition = Vector2.down * (verticalSpace * 0.78f);
            playControls.anchoredPosition = Vector2.down * (verticalSpace * 0.52f);
        }

        if (visible.alpha < 1f)
            visible.alpha = Mathf.MoveTowards(visible.alpha, 1f, delta * 4f);

        if (visible == lobbyScreen)
        {
            lobbyTime += delta;
            lobbyPlay.AnimatePrimary(lobbyTime, delta);
            lobbyPreview.rectTransform.anchoredPosition = Vector2.up * (Mathf.Sin(lobbyTime * 1.7f) * 3f);
        }

        if (shownProgress != targetProgress)
        {
            shownProgress = Mathf.MoveTowards(shownProgress, targetProgress, delta * 3.2f);
            SetProgress(boardProgress, shownProgress);
        }

        if (IsModalOpen && restartTime < 0.23f)
        {
            restartTime = Mathf.Min(0.23f, restartTime + delta);
            AnimateRestart();
        }

        if (showingHint != Board.HasHint)
        {
            showingHint = Board.HasHint;
            guide.text = showingHint ? "The amber arrow has a clear exit." : levelGuide;
        }
    }

    private void AnimateRestart()
    {
        float progress = Mathf.SmoothStep(0f, 1f, restartTime / 0.23f);
        float scale = Mathf.Lerp(0.94f, 1f, progress);
        overlay.alpha = Mathf.Lerp(0.62f, 1f, progress);
        restartCard.localScale = new Vector3(scale, scale, 1f);
        restartCard.anchoredPosition = new Vector2(Width * 0.5f, -Height * 0.5f - 18f * (1f - progress));
    }

    public void Dispose() => ui.Dispose();

    private CanvasGroup CreateScreen(string name)
    {
        RectTransform screen = Node(name, stage);
        Stretch(screen);
        return screen.gameObject.AddComponent<CanvasGroup>();
    }

    private RectTransform ProgressBar(Transform parent, string name, float x, float y, float width, float height,
        Color trackColor, Color fillColor)
    {
        RectTransform track = ui.Box(parent, name, x, y, width, height, trackColor, false);
        RectTransform fill = Node("Progress fill", track);
        Stretch(fill);
        Fill(fill, fillColor);
        SetProgress(fill, 0f);
        return fill;
    }

    private static void SetProgress(RectTransform fill, float value) => fill.anchorMax = new Vector2(value, 1f);

}
