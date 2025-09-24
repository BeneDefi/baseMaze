using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using DG.Tweening;

public class LevelPanelManager : MonoBehaviour
{
    public GameObject levelPrefab;  
    public Transform levelContainer;  
    public Button nextButton, prevButton;  
    
    private readonly List<LevelButton> levelButtons = new(); 
    
    public LevelProgress[] levelProgress;  
    private int currentPage = 0;
    private readonly int levelsPerPage = 12;
    private int totalPages = 0;
    public GameObject joystickActiveSprite; 
    public GameObject swipeActiveSprite;   
    private const string serverURL = "https://base-maze.vercel.app/api/get-level-progress";
    private long userId;

    void OnEnable()
    {
        Debug.Log("LevelPanelManager: OnEnable called.");

        if (SessionManager.Instance == null)
        {
            Debug.LogError("LevelPanelManager: SessionManager instance is null. Delaying fetch.");
            StartCoroutine(WaitForSessionManager());
            return;
        }
        UserData userData = SessionManager.Instance.GetUserData();
        userId = userData.id;
        if (userId == 0)
        {
            userId = userData.userId;
        }

        Debug.Log($"LevelPanelManager: User ID is {userId}");

        
        if (userId != 0)
        {
            Debug.Log("LevelPanelManager: Fetching level progress from server...");
            StartCoroutine(GetLevelProgress(userId));
        }

        if (!PlayerPrefs.HasKey("GameMode"))
        {
            PlayerPrefs.SetString("GameMode", "joystick");
            PlayerPrefs.Save();
        }

        UpdateActiveMode();

        nextButton.onClick.AddListener(NextPage);
        prevButton.onClick.AddListener(PrevPage);
    }

    public void SetGameMode(string mode)
{
    Debug.Log($"LevelPanelManager: Setting game mode to {mode}");

    PlayerPrefs.SetString("GameMode", mode);
    PlayerPrefs.Save();
    UpdateActiveMode();
}

    private IEnumerator WaitForSessionManager()
    {
        Debug.Log("LevelPanelManager: Waiting for SessionManager...");

        while (SessionManager.Instance == null)
        {
            yield return null;
        }

        Debug.Log("LevelPanelManager: SessionManager found. Fetching user data...");
        UserData userData = SessionManager.Instance.GetUserData();
        userId = userData.id;
        Debug.Log($"LevelPanelManager: userId from SessionManager: {userId}");

        if (userId != 0)
        {
            Debug.Log("LevelPanelManager: Starting GetLevelProgress coroutine.");
            StartCoroutine(GetLevelProgress(userId));
        }
    }

    private IEnumerator GetLevelProgress(long telegramUserId)
    {
        Debug.Log("LevelPanelManager: Fetching level progress from server...");
        string url = $"{serverURL}?telegramUserId={telegramUserId}";

        using UnityWebRequest request = UnityWebRequest.Get(url);
        request.downloadHandler = new DownloadHandlerBuffer();
        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            string jsonResponse = request.downloadHandler.text;
            Debug.Log($"LevelPanelManager: Server response: {jsonResponse}");

            LevelResponse response = JsonUtility.FromJson<LevelResponse>(jsonResponse);

            if (response.success)
            {
                Debug.Log($"LevelPanelManager: Successfully fetched {response.levelProgress.Length} levels.");
                levelProgress = response.levelProgress;
                SaveLevelProgress(levelProgress);
                CreateLevelMenu();
            }
            else
            {
                Debug.LogWarning("LevelPanelManager: Server response unsuccessful.");
            }
        }
        else
        {
            Debug.LogError($"LevelPanelManager: Error fetching level progress: {request.error}");
        }
    }

    private void CreateLevelMenu()
    {
        if (levelProgress == null || levelProgress.Length == 0)
        {
            Debug.LogWarning("LevelPanelManager: No level progress available, cannot create menu.");
            return;
        }

        Debug.Log($"LevelPanelManager: Creating level menu with {levelProgress.Length} levels.");

        totalPages = Mathf.CeilToInt(levelProgress.Length / (float)levelsPerPage);
        GenerateLevelButtons();
        ShowPage(0);
    }

    private void SaveLevelProgress(LevelProgress[] progress)
{
    // Serialize the LevelProgress array to a JSON string
    string json = JsonUtility.ToJson(new LevelProgressWrapper { levelProgress = progress });

    // Save the JSON string to PlayerPrefs
    PlayerPrefs.SetString("LevelProgress", json);
    PlayerPrefs.Save();
}

    private void GenerateLevelButtons()
    {
        Debug.Log("LevelPanelManager: Generating level buttons...");

        levelButtons.Clear();
        foreach (Transform child in levelContainer)
        {
            Destroy(child.gameObject);
        }

        for (int i = 0; i < levelsPerPage; i++)
        {
            GameObject newButton = Instantiate(levelPrefab, levelContainer);
            
            if (!newButton.TryGetComponent<LevelButton>(out var levelButton))
            {
                Debug.LogError("LevelPanelManager: Instantiated prefab does not have a LevelButton script attached!");
                continue;
            }

            levelButtons.Add(levelButton);
            if (newButton.TryGetComponent<Button>(out var button))
            {
                button.onClick.AddListener(() => OnLevelButtonClick());
            }
            else
            {
                Debug.LogWarning("LevelPanelManager: Button component is missing on level button prefab!");
            }
        }
    }

    void UpdateActiveMode()
    {
        Debug.Log("LevelPanelManager: Updating active mode...");

        string selectedMode = PlayerPrefs.GetString("GameMode", "joystick").ToLower(); 
        joystickActiveSprite.SetActive(selectedMode == "joystick");
        swipeActiveSprite.SetActive(selectedMode == "swipe");

        Debug.Log($"LevelPanelManager: Active mode updated to: {selectedMode}");
    }

    private void OnLevelButtonClick()
    {
        Debug.Log("LevelPanelManager: Level button clicked!");

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayEnterLevel();
        }
        else
        {
            Debug.LogWarning("LevelPanelManager: AudioManager instance is null.");
        }
    }

    private void ShowPage(int page)
    {
        Debug.Log($"LevelPanelManager: Showing page {page}");

        if (levelProgress == null || levelProgress.Length == 0)
        {
            Debug.LogWarning("LevelPanelManager: Attempted to show page but levelProgress is null.");
            return;
        }

        currentPage = Mathf.Clamp(page, 0, totalPages - 1);
        int startIndex = currentPage * levelsPerPage;

        for (int i = 0; i < levelButtons.Count; i++)
        {
            int levelIndex = startIndex + i;
            if (levelIndex < levelProgress.Length)
            {
                if (levelButtons[i] == null)
                {
                    Debug.LogError($"LevelPanelManager: Level button at index {i} is null.");
                    continue;
                }

                levelButtons[i].SetupLevel(levelProgress[levelIndex]); 
                levelButtons[i].gameObject.SetActive(true);
            }
            else
            {
                levelButtons[i].gameObject.SetActive(false);
            }
        }

        prevButton.interactable = currentPage > 0;
        nextButton.interactable = currentPage < totalPages - 1;
    }

    private void NextPage(){
        
        
        //nextButton.transform.DOKill();
        nextButton.transform
            .DOScale(0.9f, 0.1f)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                ShowPage(currentPage + 1);
                nextButton.transform
                    .DOScale(1f, 0.1f)
                    .SetEase(Ease.OutBack);
            });
    }
    private void PrevPage(){
        
        //prevButton.transform.DOKill();
        prevButton.transform
            .DOScale(0.9f, 0.1f)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                ShowPage(currentPage - 1);
                prevButton.transform
                    .DOScale(1f, 0.1f)
                    .SetEase(Ease.OutBack);
            });
    }

    public LevelProgress[] GetLevelProgress() => levelProgress;
}



[System.Serializable]
public class LevelProgressWrapper
{
    public LevelProgress[] levelProgress;
}
