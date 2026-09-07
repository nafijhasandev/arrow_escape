using UnityEngine;
using UnityEngine.UI;
using TMPro; // 💥 TMP সাপোর্ট করার জন্য এটি যুক্ত করা হয়েছে
using System.Collections.Generic;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance;

    [Header("Level Data")]
    public List<GameObject> levelPrefabs = new List<GameObject>();

    [Tooltip("লেভেল স্পন হওয়ার প্যারেন্ট")]
    public Transform levelContainer;

    [Header("UI Display")]
    public TextMeshProUGUI levelText; // 💥 Text-এর বদলে TextMeshProUGUI ব্যবহার করা হয়েছে

    private int currentLevelIndex = 0;
    private GameObject currentLevelInstance;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        currentLevelIndex = PlayerPrefs.GetInt("CurrentLevelIndex", 0);
        LoadLevel(currentLevelIndex);
    }

    public void LoadLevel(int index)
    {
        if (levelPrefabs == null || levelPrefabs.Count == 0)
        {
            Debug.LogError("LevelManager: কোনো Level Prefab অ্যাসাইন করা নেই!");
            return;
        }

        if (index >= levelPrefabs.Count)
        {
            index = 0;
            currentLevelIndex = 0;
        }

        if (currentLevelInstance != null)
        {
            Destroy(currentLevelInstance);
        }
        UIArrowPuzzle.allActiveArrows.Clear();

        Transform parent = levelContainer != null ? levelContainer : transform;
        currentLevelInstance = Instantiate(levelPrefabs[index], parent);
        currentLevelInstance.transform.SetAsFirstSibling(); 

        if (levelText != null)
        {
            levelText.text = $"LEVEL {index + 1}";
        }

        if (LifeManager.Instance != null)
        {
            LifeManager.Instance.OnLevelLoaded();
        }
    }

    public void NextLevel()
    {
        currentLevelIndex++;
        PlayerPrefs.SetInt("CurrentLevelIndex", currentLevelIndex);
        PlayerPrefs.Save();
        LoadLevel(currentLevelIndex);
    }

    public void RestartCurrentLevel()
    {
        LoadLevel(currentLevelIndex);
    }
}