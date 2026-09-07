using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class LifeManager : MonoBehaviour
{
    public static LifeManager Instance;

    [Header("Life Settings")]
    public int maxLives = 3;
    private int currentLives;

    [Header("UI References")]
    [Tooltip("৩টি লাভ ইমেজের GameObject এখানে ক্রমানুসারে টেনে দিন")]
    public List<GameObject> heartObjects = new List<GameObject>();

    [Tooltip("Game Over Panel GameObject")]
    public GameObject gameOverPanel;

    [Tooltip("Win / Victory Panel GameObject")]
    public GameObject winPanel;

    [Tooltip("বোর্ড অবজেক্ট (ঐচ্ছিক)")]
    public GameObject gameBoard;

    [HideInInspector]
    public bool isGameOver = false;

    [HideInInspector]
    public bool isGameWon = false;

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
    }

    void Start()
    {
        currentLives = maxLives;

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (winPanel != null) winPanel.SetActive(false);

        StartCoroutine(InitGameStart());
    }

    IEnumerator InitGameStart()
    {
        yield return new WaitForSeconds(0.2f);
        hasGameStarted = true;
    }

    void Update()
    {
        // সব অ্যারো বের হওয়া শুরু করলেই সাথে সাথে উইন ট্রিগার হবে
        if (hasGameStarted && !isGameOver && !isGameWon)
        {
            if (CheckAllArrowsCleared())
            {
                StartCoroutine(TriggerFastWinRoutine());
            }
        }
    }

    // স্মার্ট চেক: সব অ্যারো অলরেডি স্ক্রিনের বাইরে ছুটছে কি না
    bool CheckAllArrowsCleared()
    {
        if (UIArrowPuzzle.allActiveArrows.Count == 0) return true;

        foreach (var arrow in UIArrowPuzzle.allActiveArrows)
        {
            if (arrow != null && !arrow.isClearing)
            {
                return false; // এখনও বোর্ডে কোনো অ্যারো বসে আছে
            }
        }
        return true;
    }

    public void LoseLife()
    {
        if (isGameOver || isGameWon) return;

        currentLives--;

        if (heartObjects.Count > 0)
        {
            int lastIndex = heartObjects.Count - 1;
            GameObject heartToDestroy = heartObjects[lastIndex];
            heartObjects.RemoveAt(lastIndex);

            if (heartToDestroy != null)
            {
                Destroy(heartToDestroy);
            }
        }

        if (currentLives <= 0)
        {
            TriggerGameOver();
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

        if (gameBoard != null) gameBoard.SetActive(false);

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
    }

    // 💥 সুপার ফাস্ট উইন: শেষ অ্যারো স্ক্রিনের সীমানা পার হওয়ার সাথে সাথেই প্যানেল ওপেন হবে
    IEnumerator TriggerFastWinRoutine()
    {
        isGameWon = true;

        // শেষ অ্যারোটি স্ক্রিন ছাড়ার ঠিক ০.২৫ সেকেন্ডের মাথায় উইন প্যানেল আসবে
        yield return new WaitForSeconds(0.25f);

        if (gameBoard != null) gameBoard.SetActive(false);

        if (winPanel != null)
        {
            winPanel.SetActive(true);
        }
        Debug.Log("<color=green>Fantastic! Level Complete!</color>");
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void NextLevel()
    {
        int nextSceneIndex = SceneManager.GetActiveScene().buildIndex + 1;
        if (nextSceneIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextSceneIndex);
        }
        else
        {
            RestartGame();
        }
    }
}