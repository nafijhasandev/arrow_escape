using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance;
    internal const int CampaignLives = 3;

    [Header("Campaign")]
    [SerializeField] private bool playDefaultCampaign;
    [SerializeField] private TMP_FontAsset campaignFont;
    [SerializeField] private Texture2D campaignIcon;

    [Header("Prefab levels")]
    public List<GameObject> levelPrefabs = new List<GameObject>();
    public Transform levelContainer;
    public TextMeshProUGUI levelText;

    private const string LegacyLevelKey = "CurrentLevelIndex";
    private const string CampaignLevelKey = "ArrowCampaign.Level";
    private const string UnlockedKey = "ArrowCampaign.Unlocked";
    private const string ClearedKey = "ArrowCampaign.Cleared";
    private const string GridKey = "ArrowCampaign.Grid";
    private enum View { Title, Lobby, Game, Win, Loss }

    private int currentLevelIndex;
    private int resumeIndex;
    private int highestUnlocked;
    private int highestCleared;
    private int lives;
    private bool pausedLevel;
    private View view;
    private GameObject currentLevelInstance;
    private CampaignHud hud;
    private CampaignAudio audioFeedback;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (!playDefaultCampaign)
            return;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("The default campaign needs a Canvas above its LevelManager.", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < canvas.transform.childCount; i++)
        {
            Transform child = canvas.transform.GetChild(i);
            if (child != transform && !transform.IsChildOf(child))
                child.gameObject.SetActive(false);
        }

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        audioFeedback = new CampaignAudio(gameObject);
        hud = new CampaignHud(canvas, campaignFont, campaignIcon, this);
        hud.SetSound(audioFeedback.Enabled);
        hud.SetGrid(PlayerPrefs.GetInt(GridKey, 0) != 0);
        hud.Board.Released = OnArrowReleased;
        hud.Board.Hit = OnArrowHit;
        hud.Board.Finished = OnBoardCleared;
    }

    private void Start()
    {
        if (!playDefaultCampaign)
        {
            LoadLevel(PlayerPrefs.GetInt(LegacyLevelKey, 0));
            return;
        }

        int migratedLevel = Mathf.Clamp(PlayerPrefs.GetInt(LegacyLevelKey, 0), 0, Mathf.Max(0, levelPrefabs.Count - 1));
        highestUnlocked = Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, migratedLevel), 0, ArrowCampaign.LevelCount - 1);
        highestCleared = Mathf.Clamp(PlayerPrefs.GetInt(ClearedKey, highestUnlocked), highestUnlocked,
            ArrowCampaign.LevelCount);
        highestUnlocked = Mathf.Min(highestCleared, ArrowCampaign.LevelCount - 1);
        resumeIndex = Mathf.Clamp(PlayerPrefs.GetInt(CampaignLevelKey, highestUnlocked), 0, highestUnlocked);
    }

    public void LoadLevel(int index)
    {
        if (playDefaultCampaign)
        {
            if (hud == null)
                return;

            StopAllCoroutines();
            currentLevelIndex = Mathf.Clamp(index, 0, highestUnlocked);
            ArrowLevel layout = ArrowCampaign.Create(currentLevelIndex);
            lives = CampaignLives;
            pausedLevel = false;
            hud.Board.Load(layout);
            hud.SetLevel(currentLevelIndex, layout.Paths.Length);
            ShowGame();
            SaveCampaign(currentLevelIndex);
            return;
        }

        if (levelPrefabs == null || levelPrefabs.Count == 0)
        {
            Debug.LogError("LevelManager has no level prefabs assigned.", this);
            return;
        }

        currentLevelIndex = index >= 0 && index < levelPrefabs.Count ? index : 0;

        if (currentLevelInstance != null)
        {
            currentLevelInstance.SetActive(false);
            Destroy(currentLevelInstance);
        }

        Transform parent = levelContainer != null ? levelContainer : transform;
        currentLevelInstance = Instantiate(levelPrefabs[currentLevelIndex], parent);
        currentLevelInstance.transform.SetAsFirstSibling();

        if (levelText != null)
            levelText.text = $"LEVEL {currentLevelIndex + 1}";

        if (LifeManager.Instance != null)
            LifeManager.Instance.OnLevelLoaded();
    }

    public void NextLevel()
    {
        if (playDefaultCampaign)
        {
            if (view == View.Win && currentLevelIndex < ArrowCampaign.LevelCount - 1)
                LoadLevel(currentLevelIndex + 1);

            return;
        }

        LoadLevel(currentLevelIndex + 1);
        PlayerPrefs.SetInt(LegacyLevelKey, currentLevelIndex);
        PlayerPrefs.Save();
    }

    public void RestartCurrentLevel() => LoadLevel(currentLevelIndex);

    private void Update() => hud?.Tick(Time.unscaledDeltaTime);

    private void OnArrowReleased(int remaining)
    {
        hud.SetRemaining(remaining);
        audioFeedback.PlayRelease();
    }

    private void OnArrowHit()
    {
        if (view != View.Game)
            return;

        audioFeedback.PlayImpact();
        hud.SetLives(--lives);
        if (lives == 0)
        {
            view = View.Loss;
            hud.Board.InputEnabled = false;
            StartCoroutine(ShowLoss());
        }
    }

    private IEnumerator ShowLoss()
    {
        yield return new WaitForSecondsRealtime(0.28f);
        hud.ShowResult(currentLevelIndex, lives, false);
    }

    private void OnBoardCleared()
    {
        view = View.Win;
        hud.Board.InputEnabled = false;
        audioFeedback.PlayWin();
        int next = Mathf.Min(currentLevelIndex + 1, ArrowCampaign.LevelCount - 1);
        highestUnlocked = Mathf.Max(highestUnlocked, next);
        highestCleared = Mathf.Max(highestCleared, currentLevelIndex + 1);
        SaveCampaign(next);
        hud.ShowResult(currentLevelIndex, lives, true);
    }

    internal void OpenTitle()
    {
        view = View.Title;
        hud.ShowTitle();
    }

    internal void OpenLobby()
    {
        if (view == View.Game)
            pausedLevel = true;

        StopAllCoroutines();
        view = View.Lobby;
        hud.Board.InputEnabled = false;
        hud.ShowLobby(resumeIndex, highestCleared, highestUnlocked, pausedLevel);
    }

    internal void ContinueCampaign() => SelectLevel(resumeIndex);

    internal void SelectLevel(int index)
    {
        if (view != View.Lobby || index < 0 || index > highestUnlocked)
            return;

        if (pausedLevel && currentLevelIndex == index)
        {
            pausedLevel = false;
            ShowGame();
        }
        else
        {
            LoadLevel(index);
        }
    }

    private void ShowGame()
    {
        view = View.Game;
        hud.ShowGame();
        hud.Board.InputEnabled = true;
    }

    internal void PromptRestart()
    {
        if (view != View.Game)
            return;

        hud.Board.InputEnabled = false;
        hud.ShowRestart();
    }

    internal void CloseRestart()
    {
        if (view != View.Game)
            return;

        hud.HideRestart();
        hud.Board.InputEnabled = true;
    }

    internal void ToggleSound()
    {
        audioFeedback.Toggle();
        hud.SetSound(audioFeedback.Enabled);
    }

    internal void ToggleGrid()
    {
        bool visible = !hud.Board.GridVisible;
        hud.SetGrid(visible);
        PlayerPrefs.SetInt(GridKey, visible ? 1 : 0);
        PlayerPrefs.Save();
    }

    internal void ShowHint() => hud.Board.ShowHint();

    private void SaveCampaign(int nextIndex)
    {
        resumeIndex = nextIndex;
        PlayerPrefs.SetInt(CampaignLevelKey, resumeIndex);
        PlayerPrefs.SetInt(UnlockedKey, highestUnlocked);
        PlayerPrefs.SetInt(ClearedKey, highestCleared);
        PlayerPrefs.Save();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        hud?.Dispose();
        audioFeedback?.Dispose();
    }
}
