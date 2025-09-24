using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using DG.Tweening;

public class MissionManager : MonoBehaviour
{
    [System.Serializable]
    public class MissionTab
    {
        public Button button;          
        public GameObject panel;       
        public Sprite activeSprite;     
        public Sprite inactiveSprite;   
        
    }
    public MissionTab[] tabs; 
    public enum MissionType { PelletsEaten, PowerPelletsEaten, GhostsEaten, LevelsCleared, SkinsPurchased, MostReferrals, Tormentor }
    public RewardProgress[] rewardProgress;  
    [System.Serializable]
    public class MissionData
    {
        public MissionType type;  
        public string title;  
        public int currentProgress;
        public int[] milestones;
        public int[] rewards;
        public int[] claimableMilestones;
        public List<bool> claimedMilestones;
        public MissionUI missionUI;
    }

    public GameObject missionUIPrefab;
    public Transform missionContentPanel;

    private readonly List<MissionData> missions = new();
    private const string serverURL = "https://base-maze.vercel.app/api/get-reward-progress";
    private long userId;
    private Skins[] skins;
    private int skinsPurchased = 0;
    private int levelsCleared = 0;
    private const string serverURLTwo = "https://base-maze.vercel.app/api/get-level-progress";
    public LevelProgress[] levelProgress; 
    public Referrals[] referrals; 
    private bool isLevelProgressFetched = false;
    private bool isRewardProgressFetched = false;
    private readonly string twitterUsername = "VictorR86240698";
    public RectTransform fireImage;
    public TextMeshProUGUI text;
    public Color flashColor = new(1f, 0.843f, 0f);
    private Color originalColor;
    public float flashDuration = 0.2f;
    public float intervalBetweenLetters = 0.25f;


    public string serverUrl = "https://base-maze.vercel.app/api/followers?screen_name=PacTONofficial";


    private void Start()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i; 
            tabs[i].button.onClick.AddListener(() => ActivateTab(index));
        }
        originalColor = text.color;
        text.ForceMeshUpdate();
        RotateFireForever();
        AnimateLetters();
        ActivateTab(0);
        UserData userData = SessionManager.Instance.GetUserData();
        skins = SessionManager.Instance.GetColouredSkins();
        foreach (Skins skin in skins){
           if (skin.isPurchased){
            skinsPurchased++;
           } 
        }
        Debug.Log($"skinsPurchased: {skinsPurchased}");
        userId = userData.id;
        if (userId == 0)
        {
            userId = userData.userId;
        }
        StartCoroutine(GetLevelProgress(userId));
        StartCoroutine(GetRewardProgress(userId));
        Debug.Log($"MissionManager: User ID is {userId}");
        /* #if UNITY_WEBGL && !UNITY_EDITOR
        InitTwitterListener(gameObject.name, "OnTwitterAuthResult");
        #endif */
    }
    
    void RotateFireForever()
    {
        fireImage.DORotate(new Vector3(0, 360, 0), 1.5f, RotateMode.FastBeyond360)
                 .SetEase(Ease.Linear)
                 .SetLoops(-1, LoopType.Restart);
    }

    void AnimateLetters()
{
    text.ForceMeshUpdate(); // Update internal mesh data
    TMP_TextInfo textInfo = text.textInfo;

    Sequence fullSequence = DOTween.Sequence();

    for (int i = 0; i < text.text.Length; i++)
    {
        int charIndex = i;

        fullSequence.AppendCallback(() =>
        {
            if (charIndex >= textInfo.characterCount) return;

            TMP_CharacterInfo charInfo = textInfo.characterInfo[charIndex];
            if (!charInfo.isVisible) return;

            int meshIndex = charInfo.materialReferenceIndex;
            int vertexIndex = charInfo.vertexIndex;

            Color32[] newVertexColors = textInfo.meshInfo[meshIndex].colors32;
            Color32 originalColor = newVertexColors[vertexIndex];

            DOTween.To(() => 0f, x =>
            {
                Color lerped = Color.Lerp(originalColor, flashColor, Mathf.PingPong(x * 2, 1f));
                for (int j = 0; j < 4; j++)
                    newVertexColors[vertexIndex + j] = lerped;
                text.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
            }, 1f, flashDuration).OnComplete(() =>
            {
                for (int j = 0; j < 4; j++)
                    newVertexColors[vertexIndex + j] = originalColor;
                text.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
            });

        }).AppendInterval(intervalBetweenLetters);
    }

    // 🔁 Add a pause at the end before looping again
    fullSequence.AppendInterval(1f);

    // 🔄 Loop forever
    fullSequence.SetLoops(-1);
}

    public void ActivateTab(int index)
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            bool isActive = (i == index);
            tabs[i].panel.SetActive(isActive);
            Image btnImage = tabs[i].button.GetComponent<Image>();
            btnImage.sprite = isActive ? tabs[i].activeSprite : tabs[i].inactiveSprite;

        }
    }

    
    public void CheckTwitterFollow()
    {
        StartCoroutine(GetFollowers());
    }

    IEnumerator GetFollowers()
    {
        UnityWebRequest www = UnityWebRequest.Get(serverUrl);
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Error: " + www.error);
        }
        else
        {
            Debug.Log("Followers: " + www.downloadHandler.text);
            // You can parse JSON here using JsonUtility or another parser
        }
    }


    private IEnumerator GetLevelProgress(long telegramUserId)
{
    Debug.Log("LevelPanelManager: Fetching level progress from server...");
    string url = $"{serverURLTwo}?telegramUserId={telegramUserId}";

    using (UnityWebRequest request = UnityWebRequest.Get(url))
    {
        request.downloadHandler = new DownloadHandlerBuffer();
        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            string jsonResponse = request.downloadHandler.text;
            Debug.Log($"LevelPanelManager: Server response: {jsonResponse}");

            LevelResponse response = JsonUtility.FromJson<LevelResponse>(jsonResponse);

            if (response.success)
            {
                
                levelProgress = response.levelProgress;
                referrals = response.referrals;
                LevelProgress firstLockedLevel = levelProgress.FirstOrDefault(level => !level.isU);
                
                if (firstLockedLevel != null)
                {
                    Debug.Log($"First locked level ID: {firstLockedLevel.id}");
                    levelsCleared = firstLockedLevel.id - 1;
                } else {
                    Debug.Log($"firstLockedLevel is null: {firstLockedLevel}");
                    levelsCleared = 250;
                }
                isLevelProgressFetched = true; 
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
    CheckIfAllDataFetched();
}


    private IEnumerator GetRewardProgress(long telegramUserId)
    {
        Debug.Log("MissionManager: Fetching reward progress from server...");
        string url = $"{serverURL}?telegramUserId={telegramUserId}";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string jsonResponse = request.downloadHandler.text;
                Debug.Log($"MissionManager: Server response: {jsonResponse}");

                RewardResponse response = JsonUtility.FromJson<RewardResponse>(jsonResponse);

                if (response.success)
                {
                    Debug.Log($"MissionManager: Successfully fetched {response.rewardProgress}.");
                    rewardProgress = response.rewardProgress;
                    isRewardProgressFetched = true;
                    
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
        CheckIfAllDataFetched();
    }

    private void CheckIfAllDataFetched()
{
    if (isLevelProgressFetched && isRewardProgressFetched)
    {
        Debug.Log("✅ Both Level and Reward progress have been fetched successfully!");
        InitializeMissions();
        PrintUnclaimedMilestones();
    }
}

public Dictionary<MissionType, int> GetClaimableMilestoneCounts()
{
    Dictionary<MissionType, int> claimableCounts = new();

    foreach (var mission in missions)
    {
        int count = 0;
        for (int i = 0; i < mission.milestones.Length; i++)
        {
            if (mission.currentProgress >= mission.milestones[i] && !mission.claimedMilestones[i])
            {
                count++;
            }
        }
        claimableCounts[mission.type] = count;
    }

    return claimableCounts;
}

void PrintUnclaimedMilestones()
{
    var claimable = GetClaimableMilestoneCounts();
    foreach (var kvp in claimable)
    {
        Debug.Log($"Mission {kvp.Key} has {kvp.Value} claimable milestones.");
    }
}

    void InitializeMissions()
    {
        UserData userData = SessionManager.Instance.GetUserData();
        CreateMissionUI(MissionType.PelletsEaten, userData.pelletsEaten, new int[] { 250, 500, 1000, 2500, 5000, 10000, 25000, 50000, 100000 }, rewardProgress);
        CreateMissionUI(MissionType.PowerPelletsEaten, userData.powerPelletsEaten, new int[] { 25, 50, 100, 250, 500, 1000, 2500, 5000, 10000 }, rewardProgress);
        CreateMissionUI(MissionType.GhostsEaten, userData.ghostsEaten, new int[] { 5, 10, 25, 50, 100, 250, 500, 1000, 2500, 5000 }, rewardProgress);
        CreateMissionUI(MissionType.LevelsCleared, levelsCleared, new int[] { 10, 25, 50, 75, 100, 125, 150, 175, 200, 250 }, rewardProgress);
        CreateMissionUI(MissionType.SkinsPurchased, skinsPurchased, new int[] { 2, 3, 6, 9, 12 }, rewardProgress);
        CreateMissionUI(MissionType.MostReferrals, referrals.Length, new int[] { 1, 3, 5, 10, 20, 30, 50, 75, 100, 150 }, rewardProgress);
        CreateMissionUI(MissionType.Tormentor, userData.tormentorKillings, new int[] { 1, 5, 10, 25, 50, 100, 250, 500, 1000 }, rewardProgress);
    }


    void CreateMissionUI(MissionType missionType, int initialProgress, int[] milestones, RewardProgress[] rewardProgressData)
{
    GameObject missionObj = Instantiate(missionUIPrefab, missionContentPanel);
    MissionUI missionUI = missionObj.GetComponent<MissionUI>();
    string missionTitle = GetMissionTitle(missionType);
    int[] rewards = GetRewardsForMission(missionTitle, rewardProgressData);

    bool[] claimedMilestones = new bool[milestones.Length];
    List<int> claimableMilestonesList = new();

    for (int i = 0; i < milestones.Length; i++)
    {
        claimedMilestones[i] = false;
        foreach (var rewardProgress in rewardProgressData)
        {
            if (rewardProgress.title == missionTitle && rewardProgress.milestone == milestones[i])
            {
                claimedMilestones[i] = rewardProgress.isClaimed;
                break;
            }
        }

        // Check if this milestone is claimable
        if (initialProgress >= milestones[i] && !claimedMilestones[i])
        {
            claimableMilestonesList.Add(milestones[i]);
        }
    }

    missionUI.SetupMission(missionTitle, initialProgress, milestones, rewards, claimedMilestones);

    MissionData missionData = new MissionData()
    {
        type = missionType,
        currentProgress = initialProgress,
        milestones = milestones,
        rewards = rewards,
        claimedMilestones = new List<bool>(claimedMilestones),
        claimableMilestones = claimableMilestonesList.ToArray(),
        missionUI = missionUI
    };

    missions.Add(missionData);
}


    private int[] GetRewardsForMission(string missionTitle, RewardProgress[] rewardProgressData)
    {
        List<int> rewards = new();

        foreach (var progress in rewardProgressData)
        {
            if (progress.title == missionTitle)
            {
                rewards.Add(progress.reward);
            }
        }

        return rewards.ToArray();
    }



    private string GetMissionTitle(MissionType type)
    {
        return type switch
        {
            MissionType.PelletsEaten => "Pellets Master - Eat Pellets",
            MissionType.PowerPelletsEaten => "Fruit Lover - Eat Power Pellets",
            MissionType.GhostsEaten => "Ghost Hunter - Eat Ghosts",
            MissionType.SkinsPurchased => "Most Elegant - Skins Purchased",
            MissionType.LevelsCleared => "Board Titan - Levels Cleared",
            MissionType.MostReferrals => "Sharing King - Referred Friends",
            MissionType.Tormentor => "Tormentor In Chief - Kill same ghost x3",
            _ => type.ToString(),
        };
    }

    public List<MissionData> GetMissions()
{
    return missions;  
}

    public void ClaimReward(MissionType type)
    {
        foreach (MissionData mission in missions)
        {
            Debug.Log($"mission: {mission}");
            if (mission.type == type)
            {
                for (int i = 0; i < mission.milestones.Length; i++)
                {
                    if (mission.currentProgress >= mission.milestones[i] && !mission.claimedMilestones[i])
                    {
                        mission.claimedMilestones[i] = true;
                        //mission.missionUI.SetClaimButton(false);  
                        Debug.Log($"Reward claimed for {mission.title} at milestone {mission.milestones[i]}");
                    }
                }
            }
        }
    }
}

[System.Serializable]
public class LevelResponse
{
    public bool success;
    public LevelProgress[] levelProgress;
    public Referrals[] referrals;
}
[System.Serializable]
public class RewardResponse
{
    public bool success;
    public RewardProgress[] rewardProgress;
}

[System.Serializable]
public class RewardProgressWrapper
{
    public RewardProgress[] rewardProgress;
}

[System.Serializable]
public class Response
{
    public bool follows;
}
