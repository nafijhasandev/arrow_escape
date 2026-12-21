using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance;

    [Header("Campaign")]
    [SerializeField] private bool playDefaultCampaign;
    [SerializeField] private TMP_FontAsset campaignFont;

    [Header("Prefab levels")]
    public List<GameObject> levelPrefabs = new List<GameObject>();
    public Transform levelContainer;
    public TextMeshProUGUI levelText;

    private const string LegacyLevelKey = "CurrentLevelIndex";
    private const string CampaignLevelKey = "ArrowCampaign.Level";
    private const string UnlockedKey = "ArrowCampaign.Unlocked";
    private enum Round { Playing, Cleared, Lost }

    private int currentLevelIndex;
    private int highestUnlocked;
    private int lives;
    private Round round;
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
        hud = new CampaignHud(canvas, campaignFont, PromptRestart, OpenLevels, ToggleSound, CloseModal, SelectLevel);
        hud.SetSound(audioFeedback.Enabled);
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
        LoadLevel(PlayerPrefs.GetInt(CampaignLevelKey, highestUnlocked));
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
            lives = 3;
            round = Round.Playing;
            hud.Board.Load(layout);
            hud.SetLevel(currentLevelIndex, layout.Paths.Length);
            hud.Board.InputEnabled = true;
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
            if (round == Round.Cleared && currentLevelIndex < ArrowCampaign.LevelCount - 1)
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
        if (round != Round.Playing)
            return;

        audioFeedback.PlayImpact();
        hud.SetLives(--lives);
        if (lives == 0)
        {
            round = Round.Lost;
            hud.Board.InputEnabled = false;
            StartCoroutine(ShowLoss());
        }
    }

    private IEnumerator ShowLoss()
    {
        yield return new WaitForSecondsRealtime(0.28f);
        ShowRoundResult();
    }

    private void OnBoardCleared()
    {
        round = Round.Cleared;
        hud.Board.InputEnabled = false;
        audioFeedback.PlayWin();
        int next = Mathf.Min(currentLevelIndex + 1, ArrowCampaign.LevelCount - 1);
        highestUnlocked = Mathf.Max(highestUnlocked, next);
        SaveCampaign(next);
        ShowRoundResult();
    }

    private void ShowRoundResult()
    {
        if (round == Round.Lost)
        {
            hud.ShowMessage("Out of lives", "Clear the arrows with open exits first.",
                "Try again", RestartCurrentLevel, "Levels", OpenLevels);
        }
        else if (currentLevelIndex == ArrowCampaign.LevelCount - 1)
        {
            hud.ShowMessage("Campaign complete", "You cleared level 200. Pick a board to play again.", "Levels", OpenLevels);
        }
        else
        {
            hud.ShowMessage("Level cleared", $"Level {currentLevelIndex + 2:000} is ready to play.", "Next level", NextLevel,
                "Replay", RestartCurrentLevel);
        }
    }

    private void PromptRestart()
    {
        if (round != Round.Playing)
            return;

        hud.Board.InputEnabled = false;
        hud.ShowMessage("Restart level?", "This restores all arrows and lives on the current board.",
            "Restart", RestartCurrentLevel, "Cancel", CloseModal);
    }

    private void OpenLevels()
    {
        hud.Board.InputEnabled = false;
        hud.ShowLevelPicker(highestUnlocked);
    }

    private void CloseModal()
    {
        if (round == Round.Playing)
        {
            hud.HideModal();
            hud.Board.InputEnabled = true;
        }
        else
        {
            ShowRoundResult();
        }
    }

    private void SelectLevel(int index)
    {
        if (index >= 0 && index <= highestUnlocked)
            LoadLevel(index);
    }

    private void ToggleSound()
    {
        audioFeedback.Toggle();
        hud.SetSound(audioFeedback.Enabled);
    }

    private void SaveCampaign(int resumeIndex)
    {
        PlayerPrefs.SetInt(CampaignLevelKey, resumeIndex);
        PlayerPrefs.SetInt(UnlockedKey, highestUnlocked);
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
