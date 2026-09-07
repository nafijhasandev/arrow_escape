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

    
   
    public List<GameObject> heartObjects = new List<GameObject>();

   
    public GameObject gameOverPanel;

   
    public GameObject winPanel;

    [Tooltip("বোর্ড অবজেক্ট (ঐচ্ছিক)ok")]
    public GameObject gameBoard;

    [HideInInspector]
    public bool isGameOver = false;

    [HideInInspector]
    public bool isGameWon = false;

    private bool hasGameStarted = false;
    public GameObject Restart;
  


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
        Restart.SetActive(false);
    }

    IEnumerator InitGameStart()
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

  
    IEnumerator TriggerFastWinRoutine()
    {
        isGameWon = true;

      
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
    public void Reset(){
       Restart.SetActive(true);
    }
    public void YesReset(){
      RestartGame();

    }
    public void NoReset(){
      Restart.SetActive(false);
    }

}