using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class RankingController : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject rank1Prefab;  
    public GameObject rank2Prefab;  
    public GameObject rank3Prefab;  
    public GameObject rankCommonPrefab;  

    [Header("UI Elements")]
    public Transform scrollViewContent;
    public RectTransform rank1Position;  
    public RectTransform rank2Position;  
    public RectTransform rank3Position;  

    private const string TopUsersUrl = "https://base-maze.vercel.app/api/getTop20"; 

    void Start()
    {
        StartCoroutine(FetchTopUsers());
    }

    private IEnumerator FetchTopUsers()
    {
        UnityWebRequest www = UnityWebRequest.Get(TopUsersUrl);
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Error fetching top users: " + www.error);
        }
        else
        {
            string jsonResponse = www.downloadHandler.text;
            Debug.Log("JSON Response from Server: " + jsonResponse);

            TopUsersResponse topUsersResponse = JsonUtility.FromJson<TopUsersResponse>(jsonResponse);

            if (topUsersResponse == null || topUsersResponse.topUsers == null)
            {
                Debug.LogError("Failed to parse JSON: Response is NULL or empty.");
                yield break; 
            }

            if (topUsersResponse.topUsers.Length == 0)
            {
                Debug.LogWarning("No users found in ranking data.");
                yield break; 
            }

            DisplayRanking(topUsersResponse.topUsers);
        }
    }

    public void DisplayRanking(User[] topUsers)
{
    for (int i = 0; i < 3; i++)
    {
        if (i < topUsers.Length)
        {
            User user = topUsers[i];
            GameObject rankItemPrefab = GetPrefabForRank(i);
            GameObject rankItem = Instantiate(rankItemPrefab);

            RectTransform targetPosition = (i == 0) ? rank1Position :
                                           (i == 1) ? rank2Position :
                                           rank3Position;

            rankItem.transform.SetParent(targetPosition, false);

            TMP_Text rankText = rankItem.transform.Find("Rankbadge/RankText/Text (TMP)").GetComponent<TMP_Text>();
            TMP_Text userNameText = rankItem.transform.Find("Rankbadge/userNameText/Text (TMP)").GetComponent<TMP_Text>();
            TMP_Text balanceText = rankItem.transform.Find("Rankbadge/BalanceText/Text (TMP)").GetComponent<TMP_Text>();
            Image profileImage = rankItem.transform.Find("Rankbadge/ProfileImage/Image").GetComponent<Image>();

            
            rankText.text = (i + 1).ToString();  

            
            userNameText.text = user.userName;
            balanceText.text = user.balance.ToString("N0") + " PCTN";
            StartCoroutine(LoadProfileImage(user.profilePhoto, profileImage));
        }
    }

    
    for (int i = 3; i < topUsers.Length; i++)
    {
        User user = topUsers[i];
        GameObject rankItem = Instantiate(rankCommonPrefab, scrollViewContent);  

        TMP_Text rankText = rankItem.transform.Find("Rankbadge/RankText/Text (TMP)").GetComponent<TMP_Text>();
        TMP_Text userNameText = rankItem.transform.Find("Rankbadge/userNameText/Text (TMP)").GetComponent<TMP_Text>();
        TMP_Text balanceText = rankItem.transform.Find("Rankbadge/BalanceText/Text (TMP)").GetComponent<TMP_Text>();
        Image profileImage = rankItem.transform.Find("Rankbadge/ProfileImage/Image").GetComponent<Image>();

        rankText.text = (i + 1).ToString(); 

        userNameText.text = user.userName;
        balanceText.text = user.balance.ToString("N0") + " PCTN";
        StartCoroutine(LoadProfileImage(user.profilePhoto, profileImage));
    }

    LayoutRebuilder.ForceRebuildLayoutImmediate(scrollViewContent.GetComponent<RectTransform>());
}



    private GameObject GetPrefabForRank(int rank)
    {
        return (rank == 0) ? rank1Prefab :
               (rank == 1) ? rank2Prefab :
               (rank == 2) ? rank3Prefab :
               rankCommonPrefab;
    }

    private IEnumerator LoadProfileImage(string imageUrl, Image imageComponent)
    {
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(imageUrl))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Texture2D texture = ((DownloadHandlerTexture)request.downloadHandler).texture;
                imageComponent.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            }
            else
            {
                Debug.LogError("Failed to load profile image: " + request.error);
            }
        }
    }
}

[System.Serializable]
public class TopUsersResponse
{
    public bool success;
    public User[] topUsers;
}

[System.Serializable]
public class User
{
    public long id;
    public string userName;
    public int balance;
    public string profilePhoto;
}
