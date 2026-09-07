using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class LifeManager : MonoBehaviour
{
    public static LifeManager Instance;

    [Header("Life Settings")]
    public int maxLives = 3;
    private int currentLives;

    [Header("UI Panels & Hearts")]
    public List<GameObject> heartObjects = new List<GameObject>();
    public GameObject gameOverPanel;
    public GameObject winPanel;
    public GameObject resetDialog;

    [HideInInspector] public bool isGameOver = false;
    [HideInInspector] public bool isGameWon = false;
    private bool hasGameStarted = false;

   void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        // গেম চালু হওয়া মাত্রই রিসেট প্যানেল বন্ধ নিশ্চিত করা
        if (resetDialog != null) resetDialog.SetActive(false);
    }

    void Start()
    {
        // গেম শুরুর সময় সব প্যানেল বন্ধ রাখা
        if (resetDialog != null) resetDialog.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (winPanel != null) winPanel.SetActive(false);
    }

    
    public void OnLevelLoaded()
    {
        currentLives = maxLives;
        isGameOver = false;
        isGameWon = false;
        hasGameStarted = false;

        UpdateHeartsUI();

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (winPanel != null) winPanel.SetActive(false);
        if (resetDialog != null) resetDialog.SetActive(false);

        StartCoroutine(EnableGameplayDelayed());
    }

    IEnumerator EnableGameplayDelayed()
    {
        yield return new WaitForSeconds(0.2f);
        hasGameStarted = true;
    }

    void Update()
    {
        if (hasGameStarted && !isGameOver && !isGameWon)
        {
            if (CheckAllArrowsCleared())
            {
                StartCoroutine(TriggerWinRoutine());
            }
        }
    }

    bool CheckAllArrowsCleared()
    {
        if (UIArrowPuzzle.allActiveArrows.Count == 0) return true;

        foreach (var arrow in UIArrowPuzzle.allActiveArrows)
        {
            if (arrow != null && !arrow.isClearing)
            {
                return false;
            }
        }
        return true;
    }

    public void LoseLife()
    {
        if (isGameOver || isGameWon) return;

        currentLives--;
        UpdateHeartsUI();

        if (currentLives <= 0)
        {
            TriggerGameOver();
        }
    }

    void UpdateHeartsUI()
    {
        for (int i = 0; i < heartObjects.Count; i++)
        {
            if (heartObjects[i] != null)
            {
                heartObjects[i].SetActive(i < currentLives);
            }
        }
    }

    void TriggerGameOver()
    {
        isGameOver = true;

        foreach (var arrow in UIArrowPuzzle.allActiveArrows)
        {
            if (arrow != null && arrow.lineRenderer != null)
            {
                arrow.lineRenderer.enabled = false;
            }
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
    }

    IEnumerator TriggerWinRoutine()
    {
        isGameWon = true;
        yield return new WaitForSeconds(0.25f);

        if (winPanel != null)
        {
            winPanel.SetActive(true);
        }
    }

    
    public void OnClickNextLevel()
    {
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.NextLevel();
        }
    }

    public void OnClickRestart()
    {
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.RestartCurrentLevel();
        }
    }

    public void OpenResetDialog()
    {
        if (resetDialog != null) resetDialog.SetActive(true);
    }

    public void CloseResetDialog()
    {
        if (resetDialog != null) resetDialog.SetActive(false);
    }
}